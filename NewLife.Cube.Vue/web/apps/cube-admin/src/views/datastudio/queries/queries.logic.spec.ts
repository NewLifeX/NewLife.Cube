import { describe, expect, it } from 'vitest';
import {
  PAGE_KIND_FILTERS,
  PAGE_KIND_OPTIONS,
  buildDatabaseOptions,
  buildPageListItems,
  buildPagePayload,
  buildQueryPayload,
  buildTableOptions,
  countPendingHtmlVersions,
  countQueriesByPage,
  createPageFormState,
  createQueryFormState,
  filterPageList,
  findPageIdByFocus,
  hasQueryFlag,
  normalizePageKind,
  pageCodeError,
  pageKindCounts,
  pageKindTone,
  pageLayoutError,
  pageNameError,
  pageTitle,
  pageToForm,
  parseQueryFields,
  parseQueryParameters,
  queriesForPage,
  queryFieldsError,
  queryLimitViews,
  queryNameError,
  queryParametersError,
  queryTitle,
  queryToForm,
  resolvePageRoute,
  validatePageForm,
  validateQueryForm,
  type QueryFormState,
} from './queries.logic';
import type { DataStudioHtmlVersion, DataStudioPage, StudioDatabase, StudioQuery, StudioTable } from '../api';

const iso = (year: number, month: number, day: number, hour: number, minute: number): string =>
  new Date(year, month - 1, day, hour, minute, 0).toISOString();
const now = new Date(2027, 0, 1, 12, 0, 0);

const pages: DataStudioPage[] = [
  {
    id: 1,
    code: 'order-list',
    name: '销售订单查询',
    displayName: '销售订单查询',
    kind: 'query',
    route: '/sp/order-list',
    enable: true,
    sort: 2,
    updateTime: iso(2027, 1, 1, 11, 30),
    description: '订单明细',
  },
  {
    id: 2,
    code: 'visit-board',
    name: '客户回访看板',
    kind: 'dashboard',
    enable: true,
    sort: 1,
    updateTime: iso(2026, 12, 29, 16, 30),
  },
  {
    id: 3,
    code: 'portal-home',
    name: '客户门户首页',
    displayName: '客户门户首页',
    kind: 'custom',
    enable: false,
    publishedVersion: 4,
    sort: 3,
    updateTime: iso(2027, 1, 1, 9, 0),
  },
];

const queries: StudioQuery[] = [
  { id: 12, pageId: 1, databaseId: 1, name: 'order_status_summary', displayName: '按状态汇总', enable: false, sort: 2 },
  {
    id: 11,
    pageId: 1,
    databaseId: 1,
    name: 'order_detail',
    displayName: '订单明细列表',
    enable: true,
    sort: 1,
    timeout: 15,
    maxRows: 500,
    cacheSeconds: 60,
  },
  { id: 13, pageId: 2, databaseId: 1, name: 'visit_stats', displayName: '回访统计', enable: true, sort: 1 },
];

describe('queries.logic 页面列表', () => {
  it('类型筛选标签、计数与归一化规则稳定', () => {
    expect(PAGE_KIND_FILTERS.map((item) => item.label)).toEqual(['全部', '标准查询页', '数据看板', '自定义 HTML']);
    expect(PAGE_KIND_OPTIONS.map((item) => item.value)).toEqual(['query', 'dashboard', 'custom']);
    expect(normalizePageKind(' DASHBOARD ')).toBe('dashboard');
    expect(normalizePageKind('custom')).toBe('custom');
    expect(normalizePageKind('unknown')).toBe('query');
    expect(normalizePageKind(undefined)).toBe('query');
    expect(pageKindTone('query')).toBe('primary');
    expect(pageKindTone('dashboard')).toBe('success');
    expect(pageKindTone('custom')).toBe('info');
    expect(pageKindCounts(pages)).toEqual({ all: 3, query: 1, dashboard: 1, custom: 1 });
  });

  it('按类型与关键字筛选，关键字匹配显示名、名称与编码', () => {
    expect(filterPageList(pages, 'custom', '').map((page) => page.id)).toEqual([3]);
    expect(filterPageList(pages, 'all', 'ORDER').map((page) => page.id)).toEqual([1]);
    expect(filterPageList(pages, 'all', '客户').map((page) => page.id)).toEqual([2, 3]);
    expect(filterPageList(pages, 'query', '客户')).toEqual([]);
    expect(filterPageList(pages, 'all', '   ').map((page) => page.id)).toEqual([1, 2, 3]);
    expect(filterPageList(pages, 'query', 'visit-board')).toEqual([]);
  });

  it('左侧列表项汇总查询数量、启用状态与相对时间', () => {
    const items = buildPageListItems(pages, queries, now);
    expect(items[0]).toEqual({
      id: '1',
      title: '销售订单查询',
      code: 'order-list',
      kind: 'query',
      kindLabel: '标准查询页',
      kindTag: 'primary',
      kindTone: 'primary',
      enabled: true,
      queryCount: 2,
      updatedText: '30 分钟前',
      updatedFull: '2027-01-01 11:30',
      publishedVersion: 0,
    });
    expect(items[1]).toMatchObject({
      id: '2',
      title: '客户回访看板',
      kindLabel: '数据看板',
      kindTag: 'success',
      kindTone: 'success',
      enabled: true,
      queryCount: 1,
      updatedText: '2 天前',
      updatedFull: '2026-12-29 16:30',
    });
    expect(items[2]).toMatchObject({
      id: '3',
      title: '客户门户首页',
      kindLabel: '自定义 HTML',
      kindTag: 'warning',
      kindTone: 'info',
      enabled: false,
      queryCount: 0,
      updatedText: '今天 09:00',
      publishedVersion: 4,
    });
  });

  it('页面查询按排序号分组；标题与路由有兜底', () => {
    expect(queriesForPage(queries, 1).map((query) => query.id)).toEqual([11, 12]);
    expect(queriesForPage(queries, '2').map((query) => query.id)).toEqual([13]);
    expect(queriesForPage(queries, undefined)).toEqual([]);
    expect(countQueriesByPage(queries)).toEqual({ '1': 2, '2': 1 });
    expect(queryTitle(queries[0])).toBe('按状态汇总');
    expect(queryTitle({ name: 'order_detail' })).toBe('order_detail');
    expect(queryTitle({ id: 5 })).toBe('查询 #5');
    expect(queryTitle(null)).toBe('未命名查询');

    expect(resolvePageRoute(pages[0])).toBe('/sp/order-list');
    expect(resolvePageRoute(pages[1])).toBe('/DataStudio/Page/visit-board');
    expect(resolvePageRoute({ code: 'a b' })).toBe('/DataStudio/Page/a%20b');
    expect(resolvePageRoute(null)).toBe('');
    expect(pageTitle(pages[0])).toBe('销售订单查询');
    expect(pageTitle({ id: 9 })).toBe('页面 #9');
    expect(pageTitle(null)).toBe('未命名页面');
  });

  it('focus 定位页面与 create 开关解析', () => {
    expect(findPageIdByFocus(pages, '2')).toBe('2');
    expect(findPageIdByFocus(pages, 'visit-board')).toBe('2');
    expect(findPageIdByFocus(pages, ['3'])).toBe('3');
    expect(findPageIdByFocus(pages, '')).toBe('');
    expect(findPageIdByFocus(pages, undefined)).toBe('');
    expect(findPageIdByFocus(pages, 'missing')).toBe('');
    expect(hasQueryFlag('1')).toBe(true);
    expect(hasQueryFlag(['0', '1'])).toBe(true);
    expect(hasQueryFlag('0')).toBe(false);
    expect(hasQueryFlag(null)).toBe(false);
    expect(hasQueryFlag('1', '1')).toBe(true);
  });
});

describe('queries.logic SQL 定义解析与限制展示', () => {
  it('解析参数定义 JSON，跳过无效项', () => {
    const text = JSON.stringify([
      { name: 'Status', label: '订单状态', type: 'String', required: false, description: '不选则查询全部状态' },
      { name: 'BeginDate', displayName: '开始日期', type: 'DateTime', required: true, default: '2026-12-01' },
      { name: 'TenantId', type: 'Int32', required: true, default: 0 },
      { label: '缺少名称' },
      'bad',
    ]);
    const result = parseQueryParameters(text);
    expect(result.ok).toBe(true);
    expect(result.error).toBe('');
    expect(result.items).toEqual([
      {
        name: 'Status',
        label: '订单状态',
        type: 'String',
        required: false,
        defaultText: '',
        description: '不选则查询全部状态',
      },
      {
        name: 'BeginDate',
        label: '开始日期',
        type: 'DateTime',
        required: true,
        defaultText: '2026-12-01',
        description: '',
      },
      {
        name: 'TenantId',
        label: 'TenantId',
        type: 'Int32',
        required: true,
        defaultText: '0',
        description: '',
      },
    ]);
    const minimal = parseQueryParameters('[{"name":"x"}]');
    expect(minimal.items[0]).toEqual({
      name: 'x',
      label: 'x',
      type: 'String',
      required: false,
      defaultText: '',
      description: '',
    });
  });

  it('非法参数定义友好降级并保留原文', () => {
    const empty = parseQueryParameters('');
    expect(empty).toEqual({ ok: true, items: [], error: '', raw: '' });
    const broken = parseQueryParameters('not json');
    expect(broken.ok).toBe(false);
    expect(broken.items).toEqual([]);
    expect(broken.error).toContain('JSON');
    expect(broken.raw).toBe('not json');
    const notArray = parseQueryParameters('{"name":"Status"}');
    expect(notArray.ok).toBe(false);
    expect(notArray.error).toContain('JSON 数组');
    expect(notArray.raw).toBe('{"name":"Status"}');
    expect(queryParametersError('not json')).toContain('JSON');
    expect(queryParametersError('[]')).toBe('');
  });

  it('解析结果字段白名单：支持字段名与对象混写', () => {
    const text = JSON.stringify([
      { name: 'OrderNo', label: '订单号', type: 'String' },
      'Amount',
      { name: 'Status', displayName: '订单状态' },
      { label: 'bad' },
      42,
    ]);
    const result = parseQueryFields(text);
    expect(result.ok).toBe(true);
    expect(result.items).toEqual([
      { name: 'OrderNo', label: '订单号', type: 'String' },
      { name: 'Amount', label: 'Amount', type: '' },
      { name: 'Status', label: '订单状态', type: '' },
    ]);
    const broken = parseQueryFields('not json');
    expect(broken.ok).toBe(false);
    expect(broken.raw).toBe('not json');
    expect(broken.error).toContain('JSON');
    expect(queryFieldsError('not json')).toContain('JSON');
    const notArray = parseQueryFields('{"name":"OrderNo"}');
    expect(notArray.ok).toBe(false);
    expect(notArray.error).toContain('JSON 数组');
    expect(queryFieldsError('[]')).toBe('');
  });

  it('超时、最大行数与缓存展示', () => {
    expect(queryLimitViews({ timeout: 15, maxRows: 500, cacheSeconds: 60 })).toEqual({
      timeout: '15 秒',
      maxRows: '500 行',
      cacheSeconds: '60 秒',
    });
    expect(queryLimitViews({ timeout: 0, maxRows: 0, cacheSeconds: 0 })).toEqual({
      timeout: '服务端默认',
      maxRows: '服务端默认',
      cacheSeconds: '未开启',
    });
    expect(queryLimitViews({})).toEqual({
      timeout: '服务端默认',
      maxRows: '服务端默认',
      cacheSeconds: '未开启',
    });
  });

  it('自定义页面待审批草稿只统计 Draft 状态', () => {
    const versions: DataStudioHtmlVersion[] = [
      { id: 1, version: 4, status: 'Approved', content: '', actionAllowList: [], published: true },
      { id: 2, version: 5, status: 'Draft', content: '', actionAllowList: [], published: false },
      { id: 3, version: 6, status: 'draft', content: '', actionAllowList: [], published: false },
      { id: 4, version: 3, status: 'Rejected', content: '', actionAllowList: [], published: false },
    ];
    expect(countPendingHtmlVersions(versions)).toBe(2);
    expect(countPendingHtmlVersions([])).toBe(0);
  });
});

describe('queries.logic 页面表单', () => {
  it('新建默认值与已有页面回填', () => {
    const defaults = createPageFormState();
    expect(defaults).toEqual({
      code: '',
      name: '',
      displayName: '',
      kind: 'query',
      route: '',
      layout: '',
      enable: true,
      sort: 0,
      description: '',
    });
    expect(pageToForm(null)).toEqual(defaults);
    expect(pageToForm(pages[0])).toEqual({
      code: 'order-list',
      name: '销售订单查询',
      displayName: '销售订单查询',
      kind: 'query',
      route: '/sp/order-list',
      layout: '',
      enable: true,
      sort: 2,
      description: '订单明细',
    });
    expect(pageToForm(pages[2])).toMatchObject({ kind: 'custom', enable: false, sort: 3 });
  });

  it('页面编码、名称与布局 JSON 校验', () => {
    expect(pageCodeError('order-list')).toBe('');
    expect(pageCodeError('')).toContain('请填写页面编码');
    expect(pageCodeError('1bad')).toContain('字母开头');
    expect(pageCodeError('bad code')).toContain('字母开头');
    expect(pageCodeError('a'.repeat(51))).toContain('50');
    expect(pageNameError('')).toContain('请填写页面名称');
    expect(pageNameError('客户回访看板')).toBe('');
    expect(pageLayoutError('query', 'not json')).toBe('');
    expect(pageLayoutError('dashboard', 'not json')).toContain('不是合法的 JSON');
    expect(pageLayoutError('dashboard', '[]')).toContain('对象');
    expect(pageLayoutError('dashboard', '')).toBe('');
    expect(pageLayoutError('dashboard', '{"widgets":[]}')).toBe('');
    const valid = {
      ...createPageFormState(),
      code: 'visit-board',
      name: '客户回访看板',
      kind: 'dashboard' as const,
      layout: '{"widgets":[]}',
    };
    expect(validatePageForm(valid).valid).toBe(true);
    const invalid = validatePageForm({
      ...valid,
      code: '1bad',
      name: ' ',
      layout: 'oops',
      description: 'x'.repeat(501),
    });
    expect(invalid.valid).toBe(false);
    expect(invalid.errors.code).toContain('字母开头');
    expect(invalid.errors.name).toContain('请填写页面名称');
    expect(invalid.errors.layout).toContain('不是合法的 JSON');
    expect(invalid.errors.description).toContain('500');
  });

  it('提交体去掉首尾空白，非看板不提交布局', () => {
    const dashboardForm = {
      ...createPageFormState(),
      code: ' visit-board ',
      name: ' 客户回访看板 ',
      displayName: ' 客户回访看板 ',
      kind: 'dashboard' as const,
      route: ' /DataStudio/Page/visit-board ',
      layout: ' {"widgets":[]} ',
      enable: false,
      sort: 3,
      description: ' 看板 ',
    };
    expect(buildPagePayload(dashboardForm)).toEqual({
      code: 'visit-board',
      name: '客户回访看板',
      displayName: '客户回访看板',
      kind: 'dashboard',
      route: '/DataStudio/Page/visit-board',
      layout: '{"widgets":[]}',
      enable: false,
      sort: 3,
      description: '看板',
    });
    const queryForm = { ...dashboardForm, kind: 'query' as const, layout: '{"widgets":[]}' };
    expect(buildPagePayload(queryForm).layout).toBe('');
  });
});

describe('queries.logic 查询表单', () => {
  it('新建默认停用，规格使用服务端默认值', () => {
    const form = createQueryFormState(5);
    expect(form).toEqual({
      pageId: 5,
      databaseId: 0,
      tableId: 0,
      name: '',
      displayName: '',
      sql: '',
      parameters: '',
      fields: '',
      timeout: 30,
      maxRows: 1000,
      cacheSeconds: 0,
      enable: false,
      sort: 0,
      description: '',
    });
    expect(createQueryFormState('7').pageId).toBe(7);
    expect(createQueryFormState(undefined).pageId).toBe(0);
  });

  it('查询编码与 JSON 校验', () => {
    expect(queryNameError('order_detail')).toBe('');
    expect(queryNameError('订单查询')).toBe('');
    expect(queryNameError('#tmp')).toBe('');
    expect(queryNameError('')).toContain('请填写查询编码');
    expect(queryNameError('1bad')).toContain('开头');
    expect(queryNameError('bad-name')).toContain('开头');
    expect(queryNameError('a'.repeat(101))).toContain('100');
  });

  it('表单校验：必填、启用前必须有 SQL、JSON 可空但不能非法', () => {
    const empty = validateQueryForm(createQueryFormState(1));
    expect(empty.valid).toBe(false);
    expect(empty.errors.name).toContain('请填写查询编码');
    expect(empty.errors.databaseId).toContain('请选择所属数据连接');
    expect(empty.errors.sql).toBeUndefined();

    const valid: QueryFormState = {
      ...createQueryFormState(1),
      name: 'order_detail',
      databaseId: 1,
      sql: 'SELECT 1',
      parameters: '[]',
      fields: '[]',
      enable: true,
    };
    expect(validateQueryForm(valid)).toEqual({ valid: true, errors: {} });
    expect(validateQueryForm({ ...valid, sql: '' }).errors.sql).toContain('SQL');
    expect(validateQueryForm({ ...valid, parameters: 'oops' }).errors.parameters).toContain('JSON');
    expect(validateQueryForm({ ...valid, fields: '{}' }).errors.fields).toContain('JSON 数组');
    expect(validateQueryForm({ ...valid, name: '1bad' }).errors.name).toContain('开头');
    expect(validateQueryForm({ ...valid, pageId: 0 }).errors.pageId).toContain('页面');
    expect(validateQueryForm({ ...valid, timeout: -1 }).errors.timeout).toContain('不能小于 0');
    expect(validateQueryForm({ ...valid, maxRows: -1 }).errors.maxRows).toContain('不能小于 0');
    expect(validateQueryForm({ ...valid, cacheSeconds: -1 }).errors.cacheSeconds).toContain('不能小于 0');
  });

  it('编辑回填与提交体拼装', () => {
    expect(queryToForm(queries[1], 1)).toEqual({
      pageId: 1,
      databaseId: 1,
      tableId: 0,
      name: 'order_detail',
      displayName: '订单明细列表',
      sql: '',
      parameters: '',
      fields: '',
      timeout: 15,
      maxRows: 500,
      cacheSeconds: 60,
      enable: true,
      sort: 1,
      description: '',
    });
    expect(queryToForm(undefined, 9)).toEqual(createQueryFormState(9));

    const form: QueryFormState = {
      ...createQueryFormState(1),
      name: ' order_detail ',
      displayName: ' 订单明细 ',
      databaseId: 2,
      tableId: 0,
      sql: ' SELECT 1 ',
      parameters: ' [] ',
      fields: ' [] ',
      timeout: 15,
      maxRows: 500,
      cacheSeconds: 60,
      enable: false,
      sort: 4,
      description: ' 说明 ',
    };
    expect(buildQueryPayload(form)).toEqual({
      pageId: 1,
      databaseId: 2,
      tableId: 0,
      name: 'order_detail',
      displayName: '订单明细',
      sql: 'SELECT 1',
      parameters: '[]',
      fields: '[]',
      timeout: 15,
      maxRows: 500,
      cacheSeconds: 60,
      enable: false,
      sort: 4,
      description: '说明',
    });
    expect(buildQueryPayload({ ...form, tableId: 3 }).tableId).toBe(3);
  });

  it('数据连接与数据表选项按连接过滤并过滤无效主键', () => {
    const databases: StudioDatabase[] = [
      { id: 1, name: 'prod', displayName: '生产订单库', dbType: 'SqlServer', enable: true },
      { id: 2, name: 'crm', enable: true },
      { id: 0, name: 'bad' },
    ];
    expect(buildDatabaseOptions(databases)).toEqual([
      { id: 1, label: '生产订单库' },
      { id: 2, label: 'crm' },
    ]);
    const tables: StudioTable[] = [
      { id: 10, databaseId: 1, name: 'orders', displayName: '订单表', tableName: 'Orders' },
      { id: 11, databaseId: 1, name: 'customers', tableName: 'Customers' },
      { id: 12, databaseId: 2, name: 'visits', displayName: '回访表' },
    ];
    expect(buildTableOptions(tables, 1)).toEqual([
      { id: 10, label: '订单表' },
      { id: 11, label: 'customers' },
    ]);
    expect(buildTableOptions(tables, 2)).toEqual([{ id: 12, label: '回访表' }]);
    expect(buildTableOptions(tables, 0)).toEqual([]);
  });
});
