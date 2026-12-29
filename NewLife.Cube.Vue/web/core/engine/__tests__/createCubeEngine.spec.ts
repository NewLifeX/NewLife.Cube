/**
 * `createCubeEngine` 纯工厂单测（引擎行为的验收矩阵）
 *
 * 按 `docs/architecture/cube-engine.md` §6 的测试矩阵覆盖：首查、分页、关键字、
 * 条件过滤、删除端点、批量删除降级、提交校验与清洗、详情回显、导入 0 行降级、
 * 导出文件名、失败分支、reload 换实体。
 *
 * 依赖全部注入假实现（`vi.fn`），不发真实请求、不依赖配置与后端
 * （规范见 `docs/standards/testing-standard.md`：MSW 禁用，用 `vi.mock` + 依赖注入）。
 *
 * 运行：pnpm test:unit core/engine/__tests__/createCubeEngine.spec.ts
 */
import { describe, expect, it, vi } from 'vitest';
import i18n from '../../i18n';
import { createCubeEngine } from '../createCubeEngine';
import type { CubeEngineDeps, CubePageMeta } from '../types';

/** 引擎提示文案跟随当前 locale，断言用同一份字典拼期望值 */
const t = (key: string, named?: Record<string, unknown>): string =>
  named ? i18n.global.t(key, named) : i18n.global.t(key);

/** 与后端 EntityController 一致的假响应：列表 `GET {type}`、详情 `GET {type}/{id}` */
const LIST_BODY = { code: 0, data: [{ id: 1, name: 'admin' }], page: { totalCount: 1 } };
const DETAIL_BODY = { code: 0, data: { id: 7, name: '详细名', enable: 'true' } };

const META: CubePageMeta = {
  setting: { enableAdd: true, enableSelect: true },
  list: [
    { name: 'Id', displayName: '编号', typeName: 'Int32', primaryKey: true },
    { name: 'Name', displayName: '名称', typeName: 'String', length: 50 },
  ],
  search: [
    { name: 'q', kind: 'keyword', displayName: '关键字', typeName: 'String' },
    { name: 'Name', displayName: '名称', typeName: 'String', length: 50 },
    { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
  ],
  addForm: [{ name: 'Name', displayName: '名称', typeName: 'String', nullable: false, required: true }],
  editForm: [
    { name: 'Name', displayName: '名称', typeName: 'String', nullable: false, required: true },
    { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
  ],
  detail: [],
};

interface RecordedCall {
  url: string;
  method?: string;
  params?: Record<string, unknown>;
  data?: unknown;
  headers?: Record<string, string>;
}

function makeHttp(overrides: { blob?: Blob; detail?: unknown } = {}) {
  const calls: RecordedCall[] = [];
  const respond = (config: RecordedCall): unknown => {
    if (config.method === 'get' && config.url.endsWith('/export')) {
      return overrides.blob ?? new Blob(['x'], { type: 'text/csv' });
    }
    if (config.method === 'get' && /\/[^/]+$/.test(config.url) && config.url !== TYPE && !config.url.endsWith('/export')) {
      return overrides.detail ?? DETAIL_BODY;
    }
    // 每次返回**新数组**：假响应体若被各用例共享同一引用，
    // 前一个用例写过的行会串进后一个用例（跨用例污染，红得查不到原因）
    if (config.method === 'get') return { ...LIST_BODY, data: [...LIST_BODY.data] };
    return { code: 0, data: null, message: 'ok' };
  };
  const send = vi.fn((config: RecordedCall) => {
    calls.push(config);
    return Promise.resolve(respond(config));
  });
  const withVerb = (method: string) =>
    vi.fn((url: string, arg?: unknown, config?: Record<string, unknown>) => {
      // axios 形态：post(url, data, config) / get & put & delete(url, config)
      const isBodyVerb = method === 'post' || method === 'put';
      const config2 = {
        url,
        method,
        data: isBodyVerb ? arg : undefined,
        ...(isBodyVerb ? config ?? {} : (arg as Record<string, unknown>) ?? {}),
      };
      calls.push(config2);
      return Promise.resolve(respond(config2));
    });

  return Object.assign(send, {
    calls,
    get: withVerb('get'),
    post: withVerb('post'),
    put: withVerb('put'),
    delete: withVerb('delete'),
  });
}

function makeNotify() {
  return { success: vi.fn(), warning: vi.fn(), error: vi.fn(), info: vi.fn() };
}

function makeDeps(overrides: Partial<CubeEngineDeps> = {}) {
  const http = (overrides.http ?? makeHttp()) as ReturnType<typeof makeHttp>;
  const getPage = overrides.getPage ?? vi.fn(async () => META);
  const notify = overrides.notify ?? makeNotify();
  // 除以上三项默认值外，其余可选依赖（getDetail / importFile / exportFile /
  // deleteSelect）按原样注入，未被覆盖时保持 undefined 走引擎内置实现
  const deps = {
    ...overrides,
    http,
    getPage,
    notify,
  } as CubeEngineDeps;
  return { http, getPage, notify, deps };
}

const ROUTE = '/device/device-profile';
/** routeToApiPrefix 会把路由派生的实体请求补上 /api */
const TYPE = '/api/Device/DeviceProfile';

/** 找出某方法的最后一次调用 */
function lastCall(http: ReturnType<typeof makeHttp>, method: string) {
  return [...http.calls].reverse().find((c) => (c.method ?? 'get') === method);
}

describe('createCubeEngine 元数据驱动初始化', () => {
  it('应该拉 meta 后自动首查 当 init 成功时', async () => {
    const { deps, http, getPage } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    expect(ctx.schemaReady.value).toBe(false);

    await ctx.init();

    expect(getPage).toHaveBeenCalledWith(TYPE);
    expect(ctx.schemaReady.value).toBe(true);
    expect(ctx.error.value).toBeNull();
    expect(ctx.list.value).toEqual(LIST_BODY.data);
    expect(ctx.total.value).toBe(1);
    const listCall = lastCall(http, 'get');
    expect(listCall?.url).toBe(TYPE);
    // 第一页与默认每页 20 条不写进请求参数，后端缺省值与之相同
    expect(listCall?.params).toEqual({});
    expect(ctx.page.value).toBe(1);
    expect(ctx.pageSize.value).toBe(20);
  });

  it('应该不发起列表请求 当 autoQuery 为 false 时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE, autoQuery: false }, deps);
    await ctx.init();
    expect(ctx.schemaReady.value).toBe(true);
    expect(http.calls.filter((c) => c.method === 'get')).toHaveLength(0);
  });

  it('应该在 meta 之后合并 preset 的字段与页面设置', async () => {
    const preset = {
      setting: { enableAdd: false },
      list: {
        remove: ['Id'],
        patch: { NAME: { label: '设备名', width: 180 } },
        append: [{ name: 'Extra', displayName: '扩展', typeName: 'String' }],
      },
      form: { columns: 1 as const },
      search: { remove: ['q'] },
    };
    const { deps } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE, preset }, deps);
    await ctx.init();

    expect(ctx.preset.value).toEqual(preset);
    expect(ctx.pageSetting.value.enableAdd).toBe(false);
    expect(ctx.listFields.value.map((item) => item.name)).toEqual(['Name', 'Extra']);
    expect(ctx.listFields.value[0]).toMatchObject({ header: '设备名', width: 180 });
    // 关键字查询项被移除后，首查不再携带 q
    expect(ctx.hasKeyword.value).toBe(false);
  });

  it('应该置错并停在未就绪态 当 meta 失败时', async () => {
    const { deps, http } = makeDeps({ getPage: vi.fn(async () => { throw new Error('boom'); }) });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    expect(ctx.error.value).toBe('boom');
    expect(ctx.schemaReady.value).toBe(false);
    expect(http.calls.filter((c) => c.method === 'get')).toHaveLength(0);
  });

  it('应该把搜索模型全部初始化为 undefined 当元数据含布尔字段时', async () => {
    // Boolean 搜索默认 false 会让首查莫名带上「否」条件，页面打开看到的不是全量
    const { deps } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    expect(ctx.searchModel.Name).toBeUndefined();
    expect(ctx.searchModel.Enable).toBeUndefined();
  });

  it('应该过滤主键与 Guid 当生成搜索字段时', async () => {
    const { deps } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    expect(ctx.searchFields.value.map((f) => f.name)).toEqual(['Name', 'Enable']);
    expect(ctx.listFields.value.map((f) => f.name)).toEqual(['Id', 'Name']);
  });

  it('应该不请求 meta 当传入前端字段覆盖（配置驱动）时', async () => {
    const { deps, getPage } = makeDeps();
    const ctx = createCubeEngine(
      {
        apiPrefix: TYPE,
        fields: {
          setting: {},
          listFields: [{ name: 'Code', displayName: '编号', typeName: 'String' }],
          addFields: [{ name: 'Code', displayName: '编号', typeName: 'String', nullable: false, required: true }],
        },
      },
      deps,
    );
    await ctx.init();
    expect(getPage).not.toHaveBeenCalled();
    expect(ctx.listFields.value.map((f) => f.name)).toEqual(['Code']);
    // 未显式给 searchFields 时由列表字段按口径过滤得到
    expect(ctx.searchFields.value.map((f) => f.name)).toEqual(['Code']);
  });

  it('应该拒绝并给出可读错误 当既没 routePath 也没 apiPrefix 时', async () => {
    const { deps } = makeDeps();
    const ctx = createCubeEngine({}, deps);
    await ctx.init();
    expect(ctx.error.value).toContain(t('engine.missingRoutePath'));
  });
});

describe('createCubeEngine 分页与查询', () => {
  it('应该用新页码请求 当 changePage 后', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.changePage(3);
    const listCall = lastCall(http, 'get');
    expect(listCall?.params).toEqual({ pageIndex: 3 });
    expect(ctx.page.value).toBe(3);
  });

  it('应该把小于等于 1 的页码归一为第一页且不写分页参数 当 changePage 时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.changePage(0);
    expect(ctx.page.value).toBe(1);
    expect(lastCall(http, 'get')?.params).toEqual({});
  });

  it('应该回第 1 页并带上条数 当 changePageSize 后', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.changePage(4);
    await ctx.changePageSize(50);
    expect(lastCall(http, 'get')?.params).toEqual({ pageSize: 50 });
    expect(ctx.pageSize.value).toBe(50);
  });

  it('应该把关键字作为 q 发送 当 searchByKeyword 时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.searchByKeyword('  泵  ');
    expect(lastCall(http, 'get')?.params).toEqual({ q: '泵' });
  });

  it.each([false, true])('显式字段页面只有声明关键字元数据才发送 q（声明=%s）', async (declareKeyword) => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({
      apiPrefix: '/Demo/Entity/Mine',
      keyword: true,
      fields: { listFields: META.list, searchFields: [{ name: 'status', typeName: 'Int32' }] },
      preset: declareKeyword ? { search: { append: [{ name: 'q', kind: 'keyword', typeName: 'String' }] } } : undefined,
    }, deps);
    await ctx.init();
    expect(ctx.hasKeyword.value).toBe(declareKeyword);
    ctx.searchModel.status = 10;
    await ctx.searchByKeyword('REC20991231000001');
    const query = lastCall(http, 'get')?.params;
    expect(query).toMatchObject({ status: 10 });
    if (declareKeyword) expect(query).toMatchObject({ q: 'REC20991231000001' });
    else expect(query).not.toHaveProperty('q');
    await ctx.resetSearch();
    expect(lastCall(http, 'get')?.params).not.toHaveProperty('q');
  });

  it('应该不带 q 当关闭 keyword 选项时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE, keyword: false }, deps);
    await ctx.searchByKeyword('泵');
    expect(lastCall(http, 'get')?.params).not.toHaveProperty('q');
  });

  it('应该丢弃空条件并保留 0 当 setFilter 提交筛选时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.searchModel.Name = '';
    await ctx.setFilter('Count', 0);
    const params = lastCall(http, 'get')?.params ?? {};
    expect(params).not.toHaveProperty('Name');
    expect(params).toHaveProperty('Count', 0);
  });

  it('固定路由范围始终提交，清空和重置不会移除该范围', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE, extraQuery: () => ({ userId: '2' }) }, deps);
    await ctx.init();
    ctx.searchModel.Name = '草稿';
    ctx.searchModel.userId = '99';
    await ctx.search();
    expect(lastCall(http, 'get')?.params).toMatchObject({ userId: '2', Name: '草稿' });
    await ctx.searchByKeyword('测试');
    expect(lastCall(http, 'get')?.params).toEqual({ userId: '2', q: '测试', Name: '草稿' });
    await ctx.resetSearch();
    expect(lastCall(http, 'get')?.params).toEqual({ userId: '2' });
  });

  it('固定路由范围随下钻更新，不锁定新列表的分享快照', async () => {
    const exportFile = vi.fn(async () => new Blob(['x']));
    const base = makeDeps({ exportFile });
    const { deps, http } = base;
    deps.http = (async (config: RecordedCall) => {
      if (config.url.endsWith('/share')) {
        http.calls.push(config);
        return { code: 0, data: { url: 'https://example.test/shared', token: 'link' } };
      }
      return base.http(config);
    }) as unknown as CubeEngineDeps['http'];
    const ctx = createCubeEngine({ routePath: ROUTE, extraQuery: () => ({ userId: '2' }) }, deps);
    await ctx.init();
    expect(ctx.searchModel).not.toHaveProperty('userId');
    await ctx.searchByKeyword('测试');
    await ctx.exportFile('csv');
    expect(exportFile).toHaveBeenLastCalledWith(TYPE, { format: 'csv', userId: '2', q: '测试' });
    const shareResult = await ctx.shareList();
    expect(shareResult?.url).toBe('https://example.test/shared');
    const share = http.calls.at(-1);
    expect(share?.url).toMatch(/\/share$/);
    expect(share?.params).toEqual({ q: '测试' });
    ctx.setRouteQuery?.({ userId: '3' }, true);
    await ctx.search();
    expect(lastCall(http, 'get')?.params).toMatchObject({ userId: '3' });
    expect(ctx.fixedQuery?.value).toEqual({ userId: '3' });
  });

  it('应该清空关键字与条件并回首页 当 resetSearch 时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.searchModel.Name = 'x';
    await ctx.changePage(5);
    await ctx.resetSearch();
    expect(ctx.keyword.value).toBe('');
    expect(ctx.searchModel.Name).toBeUndefined();
    expect(lastCall(http, 'get')?.params).toEqual({});
  });

  it('应该把多选角色数组拼成逗号参数而不是 roleId[0] 当查询时', async () => {
    const multiMeta: CubePageMeta = {
      ...META,
      search: [
        ...META.search!,
        {
          name: 'RoleId',
          queryName: 'roleId',
          displayName: '角色',
          typeName: 'Int32',
          itemType: 'multipleSelect',
          multiple: true,
          dataSource: { '5': '新生命', '6': '租户管理员' },
        },
      ],
    };
    const exportFile = vi.fn(async () => new Blob(['x']));
    const { deps, http } = makeDeps({ getPage: vi.fn(async () => multiMeta), exportFile });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    // 搜索模型沿用 queryName 小驼峰；元数据的字段名是 PascalCase RoleId
    ctx.searchModel.roleId = [5, 6];
    await ctx.search();

    const params = lastCall(http, 'get')?.params ?? {};
    expect(params).toEqual({ roleId: '5,6' });
    expect(Object.keys(params)).not.toContain('roleId[0]');
    expect(params).not.toHaveProperty('pageIndex');
    expect(params).not.toHaveProperty('pageSize');

    await ctx.exportFile('csv');
    expect(exportFile).toHaveBeenLastCalledWith(TYPE, { format: 'csv', roleId: '5,6' });

    await ctx.shareList();
    const share = lastCall(http, 'get');
    expect(share?.url).toBe(`${TYPE}/share`);
    expect(share?.params).toEqual({ roleId: '5,6' });
  });

  it('应该换实体重新初始化 当 reload 指定新 apiPrefix 时', async () => {
    const { deps, http, getPage } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.reload({ apiPrefix: '/api/Molds/Mold' });
    expect(ctx.apiPrefix.value).toBe('/api/Molds/Mold');
    expect(getPage).toHaveBeenLastCalledWith('/api/Molds/Mold');
    expect(lastCall(http, 'get')?.url).toBe('/api/Molds/Mold');
  });
});

describe('createCubeEngine 删除', () => {
  it('应该用路径主键删除单条 当调用 remove 时', async () => {
    // 后端 DELETE /api/[area]/[controller]/{id}（EntityController.Delete）
    const { deps, http, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    const before = http.calls.length;
    const ok = await ctx.remove({ id: 9 });
    expect(ok).toBe(true);
    const del = http.calls.slice(before).reverse().find((c) => c.method === 'delete');
    expect(del?.url).toBe(`${TYPE}/9`);
    expect(del?.params).toBeUndefined();
    expect(notify.success).toHaveBeenCalledWith(t('engine.deleteSuccess'));
  });

  it('应该按元数据主键取值 当主键列名不是 id 时', async () => {
    const { deps, http } = makeDeps({
      getPage: vi.fn(async () => ({
        ...META,
        list: [{ name: 'EquipmentId', displayName: '设备', typeName: 'Int32', primaryKey: true }],
      })),
    });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.remove({ EquipmentId: 12 });
    const del = [...http.calls].reverse().find((c) => c.method === 'delete');
    expect(del?.url).toBe(`${TYPE}/12`);
    expect(del?.params).toBeUndefined();
  });

  it('应该拒绝并提示 当行数据没有主键时', async () => {
    const { deps, http, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    const before = http.calls.length;
    expect(await ctx.remove({ name: 'x' })).toBe(false);
    expect(http.calls).toHaveLength(before);
    expect(notify.error).toHaveBeenCalled();
  });

  it('应该走批量删除依赖 当提供 ids 批量端点时', async () => {
    const deleteSelect = vi.fn(async () => undefined);
    const { deps, http } = makeDeps({ deleteSelect });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.setSelected([{ id: 1 }, { id: 2 }, { name: '无主键' }]);
    expect(await ctx.removeSelected()).toBe(true);
    expect(deleteSelect).toHaveBeenCalledWith(TYPE, [1, 2]);
    expect(http.calls.some((c) => c.method === 'delete')).toBe(false);
    expect(ctx.selected.value).toEqual([]);
  });

  it('应该逐条降级删除 当未提供批量删除依赖时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.setSelected([{ id: 1 }, { id: 2 }]);
    expect(await ctx.removeSelected()).toBe(true);
    const dels = http.calls.filter((c) => c.method === 'delete');
    expect(dels).toHaveLength(2);
    expect(dels.map((c) => c.url)).toEqual([`${TYPE}/1`, `${TYPE}/2`]);
  });

  it('应该拒绝空勾选 当未选中任何行时', async () => {
    const { deps, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    expect(await ctx.removeSelected()).toBe(false);
    expect(notify.warning).toHaveBeenCalled();
  });
});

describe('createCubeEngine 删除全部与开发工具', () => {
  it('应该拒绝删除全部 当没有查询条件时', async () => {
    const { deps, http, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    const before = http.calls.length;

    expect(await ctx.removeAll()).toBe(false);
    expect(http.calls).toHaveLength(before);
    expect(notify.warning).toHaveBeenCalledWith(t('engine.deleteAllNeedQuery'));
  });

  it('应该按当前查询条件删除全部并刷新 当有关键字时', async () => {
    const { deps, http, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.keyword.value = '阀';
    ctx.searchModel.Name = '泵';
    ctx.setSelected([{ id: 1 }]);

    const before = http.calls.length;
    expect(await ctx.removeAll()).toBe(true);

    const del = http.calls.slice(before).reverse().find((c) => c.method === 'delete');
    expect(del?.url).toBe(TYPE);
    expect(del?.params).toEqual({ q: '阀', Name: '泵' });
    expect(notify.success).toHaveBeenCalledWith('ok');
    expect(ctx.selected.value).toEqual([]);
    expect(http.calls.some((c) => c.method === 'get' && c.url === TYPE)).toBe(true);
  });

  it('应该备份并下载 gz 文件 当调用 developAction BackupAndExport 时', async () => {
    const http = makeHttp();
    http.get = vi.fn(async () => new Blob(['backup'], { type: 'application/gzip' }));
    const { deps, notify } = makeDeps({ http });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();

    expect(await ctx.developAction('BackupAndExport')).toBe(true);
    expect(http.get).toHaveBeenCalledWith(`${TYPE}/Develop`, {
      responseType: 'blob',
      params: { act: 'BackupAndExport' },
    });
    expect(ctx.pendingBlob.value?.name.endsWith('.gz')).toBe(true);
    expect(notify.success).toHaveBeenCalledWith(t('engine.backupExportSuccess'));
  });

  it('应该调用 Develop 端点并在清空后刷新 当调用 developAction Clear 时', async () => {
    const { deps, http, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    const before = http.calls.length;

    expect(await ctx.developAction('Clear')).toBe(true);
    const call = http.calls.slice(before).find((c) => c.method === 'get' && c.url === `${TYPE}/Develop`);
    expect(call?.params).toEqual({ act: 'Clear' });
    expect(notify.success).toHaveBeenCalled();
    expect(http.calls.slice(before).some((c) => c.method === 'get' && c.url === TYPE)).toBe(true);
  });
});

describe('createCubeEngine 表单提交', () => {
  it('应该以 POST 新增并给 Boolean 默认 false 当打开新增并提交时', async () => {
    const { deps, http, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.openCreate();
    expect(ctx.formMode.value).toBe('add');
    expect(ctx.dialogTitle.value).toBe(t('engine.add'));
    ctx.formModel.Name = '新记录';
    ctx.formModel.Enable = false;
    expect(await ctx.submitForm()).toBe(true);
    const post = lastCall(http, 'post');
    expect(post?.url).toBe(TYPE);
    expect(post?.data).toMatchObject({ Name: '新记录' });
    expect(notify.success).toHaveBeenCalledWith(t('engine.createSuccess'));
    expect(ctx.dialogVisible.value).toBe(false);
  });

  it('应该拦截提交并提示字段名 当必填项留空时', async () => {
    const { deps, http, notify } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.openCreate();
    expect(await ctx.submitForm()).toBe(false);
    expect(notify.warning).toHaveBeenCalledWith(t('engine.required', { field: '名称' }));
    expect(http.calls.some((c) => c.method === 'post')).toBe(false);
    expect(ctx.dialogVisible.value).toBe(true);
  });

  it('应该取详情回显并把字符串布尔还原 当打开编辑时', async () => {
    const { deps } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.openEdit({ id: 7, name: '列表投影值' });
    expect(ctx.formMode.value).toBe('edit');
    // 列表行是显示态投影，编辑初值必须来自详情接口
    expect(ctx.formModel.name).toBe('详细名');
    expect(ctx.formModel.enable).toBe(true);
    expect(ctx.formFields.value.map((f) => f.name)).toEqual(['Name', 'Enable']);
  });

  it('应该走路径主键 PUT 且清洗 PascalCase 重复键 当编辑提交时', async () => {
    const { deps, http, notify } = makeDeps({
      getDetail: async () => ({ id: 5, name: 'a', enable: false, Enable: 1 }),
    });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.openEdit({ id: 5 });
    // 表单模型键名跟随详情回包（camelCase），组件层用 resolveKey 写回同一键
    ctx.formModel.name = 'b';
    expect(await ctx.submitForm()).toBe(true);
    const put = lastCall(http, 'put');
    // 后端 PUT /api/[area]/[controller]/{id}（EntityController.Update）
    expect(put?.url).toBe(`${TYPE}/5`);
    expect(put?.data).not.toHaveProperty('Enable');
    expect(put?.data).toMatchObject({ id: 5, name: 'b', enable: false });
    expect(notify.success).toHaveBeenCalledWith(t('engine.updateSuccess'));
  });

  it('应该只保留 camelCase 布尔键 当详情同时下发 PascalCase 副本时', async () => {
    const { deps, http } = makeDeps({
      getDetail: async () => ({ id: 5, name: 'a', enable: true, Enable: 1 }),
    });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.openEdit({ id: 5 });

    // 表单模型只剩 camelCase 键，字段组件按 resolveKey 回写同一键
    expect(ctx.formModel.enable).toBe(true);
    expect('Enable' in ctx.formModel).toBe(false);

    // 模拟开关关闭：新值不能被详情里的旧 PascalCase 副本吃掉（否则接口成功但库内不变）
    ctx.formModel.enable = false;
    expect(await ctx.submitForm()).toBe(true);
    const put = lastCall(http, 'put');
    expect(put?.data).toMatchObject({ id: 5, enable: false });
    expect(put?.data).not.toHaveProperty('Enable');
  });

  it('应该只关闭弹窗 当查看模式提交时', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    await ctx.openView({ id: 7 });
    expect(ctx.formMode.value).toBe('view');
    const before = http.calls.length;
    expect(await ctx.submitForm()).toBe(true);
    expect(ctx.dialogVisible.value).toBe(false);
    expect(http.calls).toHaveLength(before);
  });
});

describe('createCubeEngine 导入导出', () => {
  it('应该把 0 行导入降级为警示 当后端文案是「共0行」时', async () => {
    const importFile = vi.fn(async () => ({ code: 0, message: '导入[点检项目.xlsx] 共0行' }));
    const { deps, notify } = makeDeps({ importFile });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    const result = await ctx.importFile(new File(['x'], 'a.xlsx'));
    expect(result?.rows).toBe(0);
    expect(notify.warning).toHaveBeenCalled();
    expect(notify.success).not.toHaveBeenCalled();
  });

  it('应该把空结构化报告降级为警示 当 total 与 success 都为 0 时', async () => {
    const importFile = vi.fn(async () => ({
      code: 0,
      message: '导入[空模板.xlsx] 共0行',
      data: { total: 0, success: 0, failed: 0, notWritten: 0, unchanged: 0 },
    }));
    const { deps, notify } = makeDeps({ importFile });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();

    await ctx.importFile(new File(['x'], 'empty.xlsx'));

    expect(notify.warning).toHaveBeenCalledTimes(1);
    expect(notify.success).not.toHaveBeenCalled();
  });

  it('应该从结构化报告生成零写入摘要', async () => {
    const message = '已读取[用户导入模板.xlsx]中的5行数据，未写入任何记录。';
    const { deps, notify } = makeDeps({
      importFile: vi.fn(async () => ({
        code: 0,
        message,
        data: { total: 5, success: 0, invalid: 0, failed: 0, errors: [] },
      })),
    });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();

    const result = await ctx.importFile(new File(['x'], 'users.xlsx'));

    expect(result?.rows).toBe(0);
    expect(notify.warning).toHaveBeenCalledWith(t('engine.importCounts', {
      total: 5, success: 0, failed: 0, notWritten: 5,
    }));
    expect(notify.success).not.toHaveBeenCalled();
  });

  it('应该报告零写入的失败数量并保留批次明细', async () => {
    const message = '本批数据保存失败。';
    const { deps, notify } = makeDeps({
      importFile: vi.fn(async () => ({
        code: 0,
        message: '已导入[用户导入模板.xlsx]，共0行。',
        data: { total: 5, success: 0, failed: 5, errors: [{ row: 0, message }] },
      })),
    });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();

    const result = await ctx.importFile(new File(['x'], 'users.xlsx'));

    expect(result?.failures).toMatchObject([{ batch: true, message }]);
    expect(notify.error).toHaveBeenCalledWith(t('engine.importCounts', {
      total: 5, success: 0, failed: 5, notWritten: 5,
    }));
    expect(notify.warning).not.toHaveBeenCalled();
  });

  it('应该提示部分成功并列出确认未变更的行数', async () => {
    const { deps, notify } = makeDeps({
      importFile: vi.fn(async () => ({
        code: 0,
        data: { total: 5, success: 1, failed: 1, notWritten: 4, unchanged: 3 },
      })),
    });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();

    await ctx.importFile(new File(['x'], 'users.xlsx'));

    const counts = { total: 5, success: 1, failed: 1, notWritten: 4, unchanged: 3 };
    expect(notify.warning).toHaveBeenCalledWith(`${t('engine.importCounts', counts)} ${t('engine.importUnchanged', counts)}`);
    expect(notify.success).not.toHaveBeenCalled();
  });

  it('应该提示成功并重查列表 当导入有行数时', async () => {
    const { deps, http, notify } = makeDeps({
      importFile: vi.fn(async () => ({ code: 0, message: '导入[a.xlsx] 共3行' })),
    });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    const before = http.calls.length;
    await ctx.importFile(new File(['x'], 'a.xlsx'));
    expect(notify.success).toHaveBeenCalledWith('导入[a.xlsx] 共3行');
    expect(http.calls.length).toBeGreaterThan(before);
  });

  it('应该把 blob 与文件名交给视图层下载 当导出时', async () => {
    const blob = new Blob(['x'], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' });
    const exportFile = vi.fn(async () => blob);
    const { deps, notify } = makeDeps({ exportFile });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    const name = await ctx.exportFile();
    expect(ctx.error.value).toBeNull();
    expect(exportFile).toHaveBeenCalledWith(TYPE, { format: 'xlsx' });
    // 修正点：xlsx 不能再落成 .bin
    expect(name).toMatch(/^DeviceProfile_\d{14}\.xlsx$/);
    expect(ctx.pendingBlob.value).toEqual({ blob, name });
    expect(notify.success).toHaveBeenCalledWith(t('engine.exportSuccess'));
  });

  it('应该带上当前关键字与筛选 当导出参数拼装时', async () => {
    const exportFile = vi.fn(async () => new Blob(['x']));
    const { deps } = makeDeps({ exportFile });
    const ctx = createCubeEngine({ routePath: ROUTE }, deps);
    await ctx.init();
    ctx.searchModel.Name = '泵';
    await ctx.searchByKeyword('阀');
    await ctx.exportFile('csv');
    expect(exportFile).toHaveBeenLastCalledWith(TYPE, { format: 'csv', q: '阀', Name: '泵' });
  });

  it('分享列表把凭据放在请求头里', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE, shareToken: 'tok' }, deps);
    await ctx.init();

    const listCall = [...http.calls].reverse().find((call) => call.url.endsWith('/shared'));
    expect(listCall?.headers).toEqual({ 'X-Share': 'tok' });
    expect(listCall?.params).not.toHaveProperty('share');
    expect(listCall?.params).not.toHaveProperty('token');
    expect(ctx.sharing.value).toBe(true);
    expect(ctx.pageSetting.value.isReadOnly).toBe(true);

    await ctx.shareList();
    const shareCall = [...http.calls].reverse().find((call) => call.url.endsWith('/share'));
    expect(shareCall?.params).not.toHaveProperty('token');
    expect(shareCall?.params).not.toHaveProperty('share');
  });

  it('分享列表沿用链接里锁定的查询条件', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine(
      { routePath: ROUTE, shareToken: 'tok', shareQuery: { ds: '20261208', dtStart: '2026-12-01T00:00:00' } },
      deps,
    );
    await ctx.init();

    const listCall = [...http.calls].reverse().find((call) => call.url.endsWith('/shared'));
    expect(listCall?.params).toMatchObject({ ds: '20261208', dtStart: '2026-12-01T00:00:00' });
    expect(listCall?.params).not.toHaveProperty('share');
  });

  it('未带 shareQuery 的分享令牌不会发出空条件', async () => {
    const { deps, http } = makeDeps();
    const ctx = createCubeEngine({ routePath: ROUTE, shareToken: 'tok' }, deps);
    await ctx.init();

    const listCall = [...http.calls].reverse().find((call) => call.url.endsWith('/shared'));
    expect(listCall?.params).toEqual({});
  });

  it('分享列表不渲染依赖登录接口的卡片、图表与后端工具栏', async () => {
    const sharedMeta: CubePageMeta = {
      ...META,
      cards: [
        {
          key: 'total',
          title: '总数',
          url: 'stats/overview',
          layout: { row: -1, col: -1, span: 6, height: 0, toolbar: true },
        },
      ],
      charts: [{ key: 'logins', title: '登录趋势', mode: 'dialog' }],
      toolbar: [{ name: 'Sync', kind: 'request', action: 'sync' }],
    };
    const http = vi.fn(async (config: RecordedCall) => {
      if (config.url.endsWith('/shared/meta')) return { code: 0, data: sharedMeta };
      return { ...LIST_BODY, data: [...LIST_BODY.data] };
    });
    const { deps } = makeDeps({ http: http as unknown as CubeEngineDeps['http'] });
    const ctx = createCubeEngine({ routePath: ROUTE, shareToken: 'tok' }, deps);
    await ctx.init();

    expect(ctx.sharing.value).toBe(true);
    expect(ctx.cards.value).toEqual([]);
    expect(ctx.charts.value).toEqual([]);
    expect(ctx.toolbar.value).toEqual([]);
    expect(http).not.toHaveBeenCalledWith(expect.objectContaining({ url: `${TYPE}/stats/overview` }));
  });

  it('取消的列表不算失败，重试发原查询和原页码，且保留旧统计', async () => {
    const responses: Array<{ resolve: (value: any) => void; reject: (reason: unknown) => void }> = [];
    const request = (config: RecordedCall): Promise<any> => {
      if (config.url !== TYPE) return Promise.resolve({ code: 0, data: null, stat: { Total: 1 } });
      return new Promise((resolve, reject) => { responses.push({ resolve, reject }); });
    };
    const { deps, notify, http } = makeDeps({ http: makeHttp() });
    deps.http = ((config: RecordedCall) => request(config)) as unknown as CubeEngineDeps['http'];
    const ctx = createCubeEngine({ apiPrefix: TYPE, fields: { listFields: META.list, searchFields: META.search } }, deps);
    const first = ctx.init();
    await new Promise(resolve => setTimeout(resolve, 0));
    expect(responses.length).toBe(1);
    responses[0].reject({ code: 'ERR_CANCELED' });
    await first;
    expect(ctx.listFailed!.value).toBe(false);
    const firstCall = responses.length;
    const pending = ctx.search();
    await new Promise(resolve => setTimeout(resolve, 0));
    const sent = [...http.calls].reverse().find(call => call.method === 'post')?.data;
    expect(responses.length).toBe(firstCall + 1);
    responses[firstCall].reject(new Error('暂不可用'));
    await pending;
    expect(ctx.listFailed!.value).toBe(true);
    expect(notify.error).toHaveBeenCalledTimes(1);
    const before = responses.length;
    const retrying = ctx.retryList!();
    await new Promise(resolve => setTimeout(resolve, 0));
    expect(responses.length).toBe(before + 1);
    const retryCall = [...http.calls].reverse().find(call => call.method === 'post')?.data;
    expect(retryCall).toEqual(sent);
    responses[before].resolve({ code: 1, message: '统计暂不可用' });
    await retrying;
    expect(ctx.listFailed!.value).toBe(true);
    expect(ctx.loading.value).toBe(false);
  });

  it('失败重试不覆盖尚未发送的新草稿，旧查询迟到不覆盖新数据状态', async () => {
    const responses: Array<{ resolve: (value: any) => void; reject: (reason: unknown) => void }> = [];
    const request = (config: RecordedCall): Promise<any> => {
      if (config.url !== TYPE) return Promise.resolve({ code: 0, data: null });
      return new Promise((resolve, reject) => { responses.push({ resolve, reject }); });
    };
    const { deps } = makeDeps({ http: makeHttp() });
    deps.http = ((config: RecordedCall) => request(config)) as unknown as CubeEngineDeps['http'];
    const ctx = createCubeEngine({ apiPrefix: TYPE, fields: { listFields: META.list, searchFields: META.search } }, deps);
    const first = ctx.init();
    await new Promise(resolve => setTimeout(resolve, 0));
    ctx.keyword.value = '已输入但尚未查询';
    responses[0].reject(new Error('失败'));
    await first;
    const retry = ctx.retryList!();
    await new Promise(resolve => setTimeout(resolve, 0));
    expect(ctx.loading.value).toBe(true);
    expect(responses[1]).toBeDefined();
    responses[1].resolve({ code: 0, data: [{ Id: 2 }], stat: { Total: 2 } });
    await retry;
    expect(ctx.keyword.value).toBe('已输入但尚未查询');
    expect(ctx.listQuery?.value).not.toHaveProperty('q');
    expect(ctx.stat.value).toEqual({ Total: 2 });
  });

  it('表单详情回包过期不得覆盖另一条记录，保存期间不重复写入', async () => {
    const details: Array<{ resolve: (value: Record<string, unknown>) => void }> = [];
    const writes: Array<{ resolve: () => void }> = [];
    const getDetail = vi.fn(() => new Promise<Record<string, unknown>>(resolve => details.push({ resolve })));
    const { deps, http } = makeDeps({ getDetail });
    deps.http = ((config: RecordedCall) => {
      http.calls.push(config);
      if (config.method === 'post' || config.method === 'put') {
        return new Promise<void>(resolve => writes.push({ resolve }));
      }
      return Promise.resolve({ data: [], stat: {} });
    }) as unknown as CubeEngineDeps['http'];
    const ctx = createCubeEngine({ apiPrefix: TYPE }, deps);
    const older = ctx.openEdit({ id: 1 });
    const latest = ctx.openEdit({ id: 2 });
    details[1].resolve({ id: 2, name: '新记录' });
    await latest;
    details[0].resolve({ id: 1, name: '旧记录' });
    await older;
    expect(ctx.formId.value).toBe(2);
    expect(ctx.formModel.name).toBe('新记录');

    const save = ctx.submitForm();
    const duplicate = ctx.submitForm();
    expect(await duplicate).toBe(false);
    expect(await ctx.remove({ id: 2 })).toBe(false);
    expect(await ctx.developAction('Clear')).toBe(false);
    writes[0].resolve();
    expect(await save).toBe(true);
    expect(http.calls.filter(call => call.method === 'put' || call.method === 'post' && call.url === TYPE)).toHaveLength(1);
  });

});
