// 租户切换 API 契约测试（node:test + 已构建 dist，零额外依赖）
// 覆盖：POST 查询参数（tenantId=0 不丢失）、非零编号、失败原样传播
const { test } = require('node:test');
const assert = require('node:assert/strict');
const core = require('../dist/index.cjs');

/** 内存 Token 存储，避免依赖浏览器 document */
function memToken(initial) {
  let token = initial;
  return {
    getToken: () => token,
    setToken: (value) => { token = value; },
    clearToken: () => { token = undefined; },
  };
}

/**
 * 通过真实 createApiClient + axios 适配器捕获请求，并用 client.getUri 复现最终 URL（含查询串）。
 * @param {(config: object) => object} reply 根据请求返回 { data, status?, headers? }
 */
function createHarness(reply = () => ({ data: { code: 0, data: true } })) {
  const calls = [];
  const client = core.createApiClient({
    baseURL: 'http://host:5000',
    tokenManager: new core.TokenManager(memToken('tok')),
  });
  client.defaults.adapter = async (config) => {
    calls.push({ config, url: client.getUri(config) });
    const res = reply(config) || {};
    const status = res.status ?? 200;
    if (status >= 400) {
      const err = new Error('Request failed with status code ' + status);
      err.isAxiosError = true;
      err.config = config;
      err.response = { status, data: res.data, headers: res.headers ?? {}, config };
      return Promise.reject(err);
    }
    return { data: res.data, status, statusText: 'OK', headers: res.headers ?? {}, config, request: {} };
  };
  return { api: core.createUserApi(core.createRequest(client)), calls };
}

/** 断言 switchTenant 以 POST 查询参数下发，且不携带 JSON body */
function assertSwitchRequest(call, tenantId) {
  assert.equal(call.config.method, 'post');
  assert.ok(call.config.params, '应通过 params 传参');
  assert.equal(call.config.params.tenantId, tenantId);
  assert.equal(call.config.data, undefined, '不应携带 JSON body');
  const url = new URL(call.url);
  assert.equal(url.pathname, '/Auth/SwitchTenant');
  assert.equal(url.searchParams.get('tenantId'), String(tenantId));
}

test('switchTenant(0): POST /Auth/SwitchTenant?tenantId=0（0 不丢失、无请求体）', async () => {
  const { api, calls } = createHarness();
  const res = await api.switchTenant(0);
  assert.equal(calls.length, 1);
  assertSwitchRequest(calls[0], 0);
  assert.deepEqual(res, { code: 0, data: true });
});

test('switchTenant(42): 非零编号同样走查询参数', async () => {
  const { api, calls } = createHarness();
  await api.switchTenant(42);
  assert.equal(calls.length, 1);
  assertSwitchRequest(calls[0], 42);
});

test('switchTenant: 请求失败原样传播', async () => {
  const boom = new Error('network down');
  const api = core.createUserApi(() => Promise.reject(boom));
  await assert.rejects(api.switchTenant(7), (err) => err === boom);
});

test('switchTenant: 后端业务失败以 ApiError 传播', async () => {
  const { api } = createHarness(() => ({ data: { code: 500, message: 'switch failed' } }));
  await assert.rejects(api.switchTenant(7), (err) => {
    assert.equal(err.name, 'ApiError');
    assert.equal(err.code, 500);
    assert.equal(err.message, 'switch failed');
    return true;
  });
});
