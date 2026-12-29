// 请求客户端行为单元测试（node:test + 已构建 dist，零额外依赖）
// 运行：在 packages/api-core 目录 `node --test tests/`（需先 `pnpm build` 生成 dist）
const { test } = require('node:test');
const assert = require('node:assert/strict');
const core = require('../dist/index.cjs');

// 内存 Token 存储，避免依赖浏览器 document
function memToken(initial) {
  let t = initial;
  return {
    getToken: () => t,
    setToken: (v) => { t = v; },
    clearToken: () => { t = undefined; },
    _get: () => t,
  };
}

// axios 自定义 adapter 工厂：根据 handler 返回 {data,status,headers}；
// status>=400 时按 axios 行为 reject 一个带 response 的错误对象（复刻 validateStatus）。
function makeAdapter(handler) {
  return (config) => {
    const r = handler(config) || {};
    const { status = 200, data, headers = {} } = r;
    if (status >= 400) {
      const err = new Error(`Request failed with status code ${status}`);
      err.isAxiosError = true;
      err.config = config;
      err.response = { status, data, headers, config };
      err.code = status === 401 ? 'ERR_BAD_REQUEST' : 'ERR_BAD_RESPONSE';
      return Promise.reject(err);
    }
    return Promise.resolve({ data, status, statusText: 'OK', headers, config, request: {} });
  };
}

function makeClient(opts = {}) {
  const storage = opts.__storage || memToken('tok');
  const tokenManager = new core.TokenManager(storage);
  const client = core.createApiClient({ tokenManager, ...opts });
  return { client, storage };
}

// 捕获最终请求 config 的 adapter
function capturingAdapter(initialDataResolver) {
  const captured = { config: null };
  const handler = (config) => {
    captured.config = config;
    return initialDataResolver ? initialDataResolver(config) : { data: { code: 0, data: 'ok' } };
  };
  return { adapter: makeAdapter(handler), captured };
}

test('URL 解析：实体补 /api', async () => {
  const { adapter, captured } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000' });
  client.defaults.adapter = adapter;
  await client.get('/Admin/Lov');
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/Lov');
});

test('URL 解析：服务接口不带 /api', async () => {
  const { adapter, captured } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000' });
  client.defaults.adapter = adapter;
  await client.get('/Auth/Login');
  assert.equal(captured.config.url, 'http://host:5000/Auth/Login');
});

test('token 注入 + tokenHeaderPrefix', async () => {
  const { adapter, captured } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000', tokenHeaderPrefix: 'bearer ' });
  client.defaults.adapter = adapter;
  await client.get('/Admin/Lov');
  assert.equal(captured.config.headers.Authorization, 'bearer tok');
});

test('additionalRequestHeaders 合并', async () => {
  const { adapter, captured } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000', additionalRequestHeaders: { 'X-App': 'cube' } });
  client.defaults.adapter = adapter;
  await client.get('/Admin/Lov');
  assert.equal(captured.config.headers['X-App'], 'cube');
});

test('additionalRequestHeaders 支持函数式', async () => {
  const { adapter, captured } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000', additionalRequestHeaders: () => ({ 'X-Tenant': 't1' }) });
  client.defaults.adapter = adapter;
  await client.get('/Admin/Lov');
  assert.equal(captured.config.headers['X-Tenant'], 't1');
});

test('withCredentials 透传', async () => {
  const { adapter, captured } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000', withCredentials: true });
  client.defaults.adapter = adapter;
  await client.get('/Admin/Lov');
  assert.equal(captured.config.withCredentials, true);
});

test('unwrapResponse=true 返回 ApiResponse（response.data）', async () => {
  const { adapter } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const r = await client.get('/Admin/Lov');
  assert.deepEqual(r, { code: 0, data: 'ok' });
});

test('unwrapResponse=false 返回完整 AxiosResponse', async () => {
  const { adapter } = capturingAdapter();
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: false });
  client.defaults.adapter = adapter;
  const r = await client.get('/Admin/Lov');
  assert.equal(r.status, 200);
  assert.deepEqual(r.data, { code: 0, data: 'ok' });
});

test('content-type 二进制透传（octet-stream）', async () => {
  const buf = Buffer.from([1, 2, 3, 4]);
  const { adapter } = capturingAdapter(() => ({ data: buf, headers: { 'content-type': 'application/octet-stream' } }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const r = await client.get('/x');
  assert.ok(Buffer.isBuffer(r));
});

test('content-type 透传（arraybuffer）', async () => {
  const ab = new ArrayBuffer(8);
  const { adapter } = capturingAdapter(() => ({ data: ab, headers: { 'content-type': 'arraybuffer' } }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const r = await client.get('/x');
  assert.ok(r instanceof ArrayBuffer);
});

test('204 返回 undefined（风险2：createRequest 不崩溃）', async () => {
  const { adapter } = capturingAdapter(() => ({ status: 204, data: '' }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const r = await client.get('/x');
  assert.equal(r, undefined);
});

test('createCubeApi 链路 204 经 createRequest 不崩溃（风险2 回归）', async () => {
  const { adapter } = capturingAdapter(() => ({ status: 204, data: '' }));
  const api = core.createCubeApi({ baseURL: 'http://host:5000', tokenStorage: memToken('tok') });
  // entityClient 经 createRequest，204 原返回 undefined，createRequest 需 res?.data 不会崩
  api.client.defaults.adapter = adapter;
  const r = await api.client.request({ url: '/Admin/User', method: 'get' });
  assert.equal(r, undefined);
});

test('业务错误 code≠0：onBusinessError 触发 + reject ApiError + onResponseError 不触发（防重复弹窗）', async () => {
  const { adapter } = capturingAdapter(() => ({ data: { code: 500, message: 'boom' } }));
  let biz = null, respErr = null;
  const { client } = makeClient({
    baseURL: 'http://host:5000', unwrapResponse: true,
    onBusinessError: (c, m) => { biz = { c, m }; },
    onResponseError: () => { respErr = true; },
  });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/x'), (e) => e.name === 'ApiError' && e.code === 500);
  assert.ok(biz && biz.c === 500 && biz.m === 'boom');
  assert.equal(respErr, null, '业务错误不应触发 onResponseError（避免重复弹窗）');
});

test('POST /Auth/Login code=-6：返回完整验证码响应且不抛 ApiError/toast', async () => {
  const challenge = {
    code: -6,
    message: '需要验证码',
    data: { captchaRequired: true, captchaId: 'cid-1', image: 'data:image/png;base64,abc', captchaUrl: '/Auth/Captcha' },
  };
  const { adapter } = capturingAdapter(() => ({ data: challenge }));
  let businessError = false;
  const { client } = makeClient({
    baseURL: 'http://host:5000',
    unwrapResponse: true,
    onBusinessError: () => { businessError = true; },
  });
  client.defaults.adapter = adapter;

  const result = await client.post('/Auth/Login', { username: 'admin', password: 'pwd' });

  assert.deepEqual(result, challenge, '调用方应收到后端完整业务响应');
  assert.equal(businessError, false, '验证码挑战不得触发通用业务错误 toast');
});

test('系统级 code=-6：非登录接口同样返回完整验证码响应', async () => {
  const challenge = {
    code: -6,
    message: '需要验证码',
    data: { captchaRequired: true, captchaId: 'cid-other', image: 'data:image/png;base64,other' },
  };
  const { adapter } = capturingAdapter(() => ({ data: challenge }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;

  const result = await client.post('/Auth/Register', { username: 'new-user' });

  assert.deepEqual(result, challenge, '系统级 -6 不应按请求路径限制特殊处理');
});

test('登录交互状态 code=-7：返回完整 MFA 响应且不抛 ApiError/toast', async () => {
  const challenge = {
    code: -7,
    message: '需要二次验证',
    data: { mfaToken: 'mfa-token-1' },
  };
  const { adapter } = capturingAdapter(() => ({ data: challenge }));
  let businessError = false;
  const { client } = makeClient({
    baseURL: 'http://host:5000',
    unwrapResponse: true,
    onBusinessError: () => { businessError = true; },
  });
  client.defaults.adapter = adapter;

  const result = await client.post('/Auth/Login', {});

  assert.deepEqual(result, challenge);
  assert.equal(businessError, false);
});

test('登录账号禁用 code=-8：返回完整响应且不触发通用业务错误 toast', async () => {
  const challenge = {
    code: -8,
    message: 'User is disabled.',
    data: null,
  };
  const { adapter } = capturingAdapter(() => ({ data: challenge }));
  let businessError = false;
  const { client } = makeClient({
    baseURL: 'http://host:5000',
    unwrapResponse: true,
    onBusinessError: () => { businessError = true; },
  });
  client.defaults.adapter = adapter;

  const result = await client.post('/Auth/Login', {});

  assert.deepEqual(result, challenge);
  assert.equal(businessError, false);
});

test('登录账号未激活 code=-9：返回完整响应并交由页面进入激活流程', async () => {
  const challenge = {
    code: -9,
    message: 'Account is not activated.',
    data: null,
  };
  const { adapter } = capturingAdapter(() => ({ data: challenge }));
  let businessError = false;
  const { client } = makeClient({
    baseURL: 'http://host:5000',
    unwrapResponse: true,
    onBusinessError: () => { businessError = true; },
  });
  client.defaults.adapter = adapter;

  const result = await client.post('/Auth/Login', {});

  assert.deepEqual(result, challenge);
  assert.equal(businessError, false);
});

test('POST /Auth/Login code=-1：仍抛出 ApiError', async () => {
  const { adapter } = capturingAdapter(() => ({ data: { code: -1, message: '验证码错误' } }));
  let businessCode = null;
  const { client } = makeClient({
    baseURL: 'http://host:5000',
    unwrapResponse: true,
    onBusinessError: (code) => { businessCode = code; },
  });
  client.defaults.adapter = adapter;

  await assert.rejects(() => client.post('/Auth/Login', {}), (error) => {
    assert.equal(error.name, 'ApiError');
    assert.equal(error.code, -1);
    return true;
  });
  assert.equal(businessCode, -1, '普通业务错误仍走既有 onBusinessError');
});

test('GET /Auth/Captcha code=-1：验证码接口仍按普通业务错误抛出 ApiError', async () => {
  const { adapter } = capturingAdapter(() => ({ data: { code: -1, message: '验证码无效' } }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;

  await assert.rejects(() => client.get('/Auth/Captcha'), (error) => {
    assert.equal(error.name, 'ApiError');
    assert.equal(error.code, -1);
    assert.equal(error.response.message, '验证码无效');
    return true;
  });
});

test('风险1：业务错误（非 401）触发 onResponseHook', async () => {
  const { adapter } = capturingAdapter(() => ({ data: { code: 500, message: 'boom' } }));
  let hooked = false;
  const { client } = makeClient({
    baseURL: 'http://host:5000', unwrapResponse: true,
    onResponseHook: () => { hooked = true; },
  });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/x'));
  assert.equal(hooked, true, '业务错误（非401）应触发 onResponseHook');
});

test('成功路径触发 onResponseHook', async () => {
  const { adapter } = capturingAdapter();
  let hooked = false;
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true, onResponseHook: () => { hooked = true; } });
  client.defaults.adapter = adapter;
  await client.get('/Admin/Lov');
  assert.equal(hooked, true);
});

test('HTTP 500：onResponseError 触发且 message/description 正确', async () => {
  const { adapter } = capturingAdapter(() => ({ status: 500, data: { description: 'd', detailsMessage: 'dt', code: 600, message: 'm600' } }));
  let info = null;
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true, onResponseError: (i) => { info = i; } });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/x'));
  assert.ok(info, '应触发 onResponseError');
  assert.equal(info.isNetwork, false);
  assert.equal(info.message, 'm600');
  assert.ok(info.description.includes('d') && info.description.includes('dt'));
});

test('网络错误：onResponseError isNetwork=true', async () => {
  const adapter = () => {
    const err = new Error('Network Error');
    err.isAxiosError = true;
    err.code = 'ERR_NETWORK';
    err.config = {};
    err.response = undefined;
    return Promise.reject(err);
  };
  let info = null;
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true, onResponseError: (i) => { info = i; } });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/x'));
  assert.ok(info && info.isNetwork === true);
});

test('401 业务码：onUnauthorized 触发且 token 清除', async () => {
  const { adapter } = capturingAdapter(() => ({ data: { code: 401, message: 'no' } }));
  let url = null;
  const storage = memToken('tok');
  const { client } = makeClient({ __storage: storage, baseURL: 'http://host:5000', unwrapResponse: true, onUnauthorized: (u) => { url = u; } });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/Admin/User/Info'));
  assert.equal(url, 'http://host:5000/api/Admin/User/Info');
  assert.equal(storage._get(), undefined, 'token 应被清除');
});

test('401 HTTP：onUnauthorized 触发且 token 清除', async () => {
  const { adapter } = capturingAdapter(() => ({ status: 401, data: { message: 'no' } }));
  let url = null;
  const storage = memToken('tok');
  const { client } = makeClient({ __storage: storage, baseURL: 'http://host:5000', unwrapResponse: true, onUnauthorized: (u) => { url = u; } });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/Admin/User/Info'));
  assert.equal(url, 'http://host:5000/api/Admin/User/Info');
  assert.equal(storage._get(), undefined, 'token 应被清除');
});

test('403 HTTP：清除 token 不触发 onUnauthorized（仅提示）', async () => {
  const { adapter } = capturingAdapter(() => ({ status: 403, data: { message: 'forbidden' } }));
  let unauthorized = false;
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true, onUnauthorized: () => { unauthorized = true; } });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/x'));
  assert.equal(unauthorized, false);
});

test('createCubeApi：entity 与 service 地址派生正确', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  // 实体接口走 entityClient（baseURL 含 /api）
  await api.client.request({ url: '/Admin/Lov', method: 'get' });
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/Lov');
});

test('service 客户端（getServiceBaseUrl 派生）地址解析：服务不带 /api', async () => {
  const { adapter, captured } = capturingAdapter();
  // 等价于 createCubeApi 内部 serviceClient：baseURL 由 getServiceBaseUrl 派生
  const { client } = makeClient({ baseURL: core.getServiceBaseUrl('http://host:5000/api') });
  client.defaults.adapter = adapter;
  await client.get('/Auth/Login');
  assert.equal(captured.config.url, 'http://host:5000/Auth/Login');
});

test('createCubeApi：page.getExportUrl 返回 host/api/...export?format=', () => {
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  const url = api.page.getExportUrl('Admin/User', 'xlsx');
  assert.equal(url, 'http://host:5000/api/Admin/User/export?format=xlsx');
});

// ── 反向断言：收敛审查盲区 ──────────────────────────────────────────

test('反向断言：401 业务码不触发 onResponseHook（仅触发 onUnauthorized）', async () => {
  const { adapter } = capturingAdapter(() => ({ data: { code: 401, message: 'no' } }));
  let hooked = false, unauthorized = false;
  const { client } = makeClient({
    baseURL: 'http://host:5000', unwrapResponse: true,
    onResponseHook: () => { hooked = true; },
    onUnauthorized: () => { unauthorized = true; },
  });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/Admin/User/Info'));
  assert.equal(hooked, false, '401 业务码不应触发 onResponseHook');
  assert.equal(unauthorized, true);
});

test('反向断言：HTTP 500 错误路径触发 onResponseHook', async () => {
  const { adapter } = capturingAdapter(() => ({ status: 500, data: { message: 'x' } }));
  let hooked = false;
  const { client } = makeClient({
    baseURL: 'http://host:5000', unwrapResponse: true,
    onResponseHook: () => { hooked = true; },
  });
  client.defaults.adapter = adapter;
  await assert.rejects(() => client.get('/x'));
  assert.equal(hooked, true, 'HTTP 错误路径应触发 onResponseHook');
});

test('登录结果字段归一化：大写 Token/RefreshToken/ExpireIn → 小驼峰', async () => {
  const { adapter } = capturingAdapter(() => ({
    data: { code: 0, data: { Token: 't', RefreshToken: 'r', ExpireIn: 3600 } },
  }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const res = await client.post('/Auth/Login');
  assert.equal(res.data.accessToken, 't');
  assert.equal(res.data.refreshToken, 'r');
  assert.equal(res.data.expireIn, 3600);
});

test('登录结果字段归一化：snake_case access_token/refresh_token/expire_in → 小驼峰（真实后端 Demo 返回）', async () => {
  const { adapter } = capturingAdapter(() => ({
    data: { code: 0, data: { access_token: 'at-xyz', refresh_token: 'rt-xyz', expire_in: 7200 } },
  }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const res = await client.post('/Auth/Login');
  assert.equal(res.data.accessToken, 'at-xyz', 'snake_case access_token 必须归一为 accessToken');
  assert.equal(res.data.refreshToken, 'rt-xyz');
  assert.equal(res.data.expireIn, 7200);
});

test('注册结果归一化：保留 pendingActivation/channels/targets 业务字段', async () => {
  const { adapter } = capturingAdapter(() => ({
    data: {
      code: 0,
      message: '待激活',
      data: { accessToken: '', pendingActivation: true, channels: ['mail'], targets: ['a***@example.com'] },
    },
  }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const res = await client.post('/Auth/Register', {});
  assert.equal(res.data.pendingActivation, true, '归一化不能丢失待激活标记');
  assert.deepEqual(res.data.channels, ['mail']);
  assert.deepEqual(res.data.targets, ['a***@example.com']);
  assert.equal(res.data.accessToken, '');
});

test('登录结果字段归一化：snake_case 缺失 access_token 时回退空串，不误取 undefined', async () => {
  const { adapter } = capturingAdapter(() => ({
    data: { code: 0, data: { code: 0, message: 'ok' } }, // 无令牌字段（异常登录响应）
  }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const res = await client.post('/Auth/Login');
  assert.equal(res.data.accessToken, '', '无令牌时应回退空串而非 undefined');
});

test('content-type text 分支：非字符串 data 经 JSON.stringify 透传', async () => {
  const payload = { a: 1, b: 'x' };
  const { adapter } = capturingAdapter(() => ({ data: payload, headers: { 'content-type': 'text' } }));
  const { client } = makeClient({ baseURL: 'http://host:5000', unwrapResponse: true });
  client.defaults.adapter = adapter;
  const res = await client.get('/x');
  assert.equal(typeof res, 'string');
  assert.deepEqual(JSON.parse(res), payload);
});

// ── 读/删端点（详情 GET {type}/{id}；删除统一到基路径：/{id} 单条、?ids= 批量、?<条件> 条件删除）──

test('page.getDetail 走 GET {type}/{id} 路径主键', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.getDetail('/Admin/User', 125);
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/125');
  assert.equal(captured.config.method, 'get');
  assert.equal(captured.config.params, undefined);
});

test('page.getDetail 附加查询参数透传', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.getDetail('/Admin/User', 125, { fields: 'all' });
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/125');
  assert.deepEqual(captured.config.params, { fields: 'all' });
});

test('page.update 走 PUT {type}/{id}，主键取自 data.id', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.update('/Admin/User', { id: 125, name: '小明' });
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/125');
  assert.equal(captured.config.method, 'put');
  assert.deepEqual(JSON.parse(captured.config.data), { id: 125, name: '小明' });
});

test('page.update 支持 PascalCase 主键与显式主键', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.update('/Admin/User', { Id: 7, name: 'a' });
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/7');

  // 全大写 ID（XCode 实体的字段名原样下发到表单模型）
  await api.page.update('/Admin/User', { ID: 8, name: 'c' });
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/8');

  await api.page.update('/Admin/User', { name: 'b' }, 9);
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/9');
});

test('page.update 缺少主键时拒绝请求', async () => {
  const { adapter } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await assert.rejects(() => api.page.update('/Admin/User', { name: 'a' }), /缺少主键/);
});

test('page.remove 走 DELETE {type}/{id} 路径主键', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.remove('/Admin/User', 125);
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/125');
  assert.equal(captured.config.method, 'delete');
  assert.equal(captured.config.params, undefined, '主键走路径，不再带 query');
});

test('page.restore 走 DELETE {type}/{id}?restore=true', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.restore('/Admin/User', 125);
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User/125');
  assert.deepEqual(captured.config.params, { restore: true });
});

test('page.deleteSelect 走基路径并传逗号分隔 ids', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.deleteSelect('/Admin/User', [125, 124, 123]);
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User', '批量删除走基路径删除端点');
  assert.equal(captured.config.method, 'delete');
  assert.deepEqual(captured.config.params, { ids: '125,124,123' });
});

test('page.deleteSelect 超过单次上限时自动分片', async () => {
  const calls = [];
  const { adapter } = capturingAdapter((config) => {
    calls.push(config.params.ids.split(',').length);
    return { data: { code: 0, data: 'ok' } };
  });
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  const keys = Array.from({ length: 250 }, (_, i) => i + 1);
  await api.page.deleteSelect('/Admin/User', keys);
  assert.deepEqual(calls, [100, 100, 50], '每片最多 100 个主键');
});

test('page.deleteAll 走基路径并透传搜索条件', async () => {
  const { adapter, captured } = capturingAdapter();
  const api = core.createCubeApi({ baseURL: 'http://host:5000/api', tokenStorage: memToken('tok') });
  api.client.defaults.adapter = adapter;
  await api.page.deleteAll('/Admin/User', { name: 'admin' });
  assert.equal(captured.config.url, 'http://host:5000/api/Admin/User', '按条件删除走基路径删除端点');
  assert.equal(captured.config.method, 'delete');
  assert.deepEqual(captured.config.params, { name: 'admin' });
});
