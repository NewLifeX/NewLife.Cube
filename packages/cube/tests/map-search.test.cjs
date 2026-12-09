// 关联字段远程模糊搜索公共逻辑单测（node:test + 已构建 dist）
const { test } = require('node:test');
const assert = require('node:assert/strict');
const {
  USER_SEARCH_PATH,
  MAP_SEARCH_LIMIT,
  readMapProvider,
  hasMapProvider,
  mapProviderArea,
  mapProviderPath,
  mapProviderParams,
  buildMapSearchRequest,
  toMapKey,
  toMapOption,
  normalizeMapOptions,
  extractMapRows,
  mergeMapOptions,
} = require('../dist/index.cjs');

test('readMapProvider: 有 entity 或 table 才算关联表信息', () => {
  assert.equal(readMapProvider({ mapProvider: { entity: 'Tenant' } }).entity, 'Tenant');
  assert.equal(readMapProvider({ mapProvider: { table: 'Tenant' } }).table, 'Tenant');
  // PascalCase 与 JSON 字符串形态同样能读出来
  const pascal = readMapProvider({ mapProvider: { Entity: 'Tenant', Key: 'Id', Display: 'Name', Table: 'Tenant' } });
  assert.deepEqual(
    { entity: pascal.entity, key: pascal.key, display: pascal.display, table: pascal.table },
    { entity: 'Tenant', key: 'Id', display: 'Name', table: 'Tenant' },
  );
  const json = readMapProvider({ mapProvider: '{"entity":"Tenant","display":"Name"}' });
  assert.equal(json.entity, 'Tenant');
  assert.equal(json.display, 'Name');
  assert.equal(readMapProvider({ mapProvider: 'not-json' }), null);
  assert.equal(readMapProvider({ mapProvider: { foo: 1 } }), null);
  assert.equal(readMapProvider({ mapProvider: {} }), null);
  assert.equal(readMapProvider({ mapProvider: null }), null);
  assert.equal(readMapProvider({}), null);
  assert.equal(readMapProvider(null), null);
});

test('hasMapProvider: 必须同时有 mapField 与 mapProvider', () => {
  assert.equal(hasMapProvider({ mapField: 'TenantId', mapProvider: { entity: 'Tenant' } }), true);
  assert.equal(hasMapProvider({ mapField: 'TenantId' }), false);
  assert.equal(hasMapProvider({ mapProvider: { entity: 'Tenant' } }), false);
});

test('mapProviderArea: 下发 area 优先，缺失退回 Admin', () => {
  assert.equal(mapProviderArea({ entity: 'Tenant', area: 'Admin' }), 'Admin');
  assert.equal(mapProviderArea({ entity: 'Order', area: 'Order' }), 'Order');
  assert.equal(mapProviderArea({ entity: 'Tenant' }), 'Admin');
  assert.equal(mapProviderArea({ entity: 'Tenant', area: '  ' }), 'Admin');
  assert.equal(mapProviderArea(null), 'Admin');
});

test('mapProviderPath: 用户走专用接口，其余走标准列表接口', () => {
  assert.equal(mapProviderPath({ entity: 'Tenant' }), '/api/Admin/Tenant');
  assert.equal(mapProviderPath({ entity: 'Order', area: 'Order' }), '/api/Order/Order');
  assert.equal(mapProviderPath({ entity: 'User' }), USER_SEARCH_PATH);
  // 实体名大小写不敏感
  assert.equal(mapProviderPath({ entity: 'user' }), USER_SEARCH_PATH);
  assert.equal(mapProviderPath({ entity: 'USER' }), USER_SEARCH_PATH);
  assert.equal(mapProviderPath({}), '');
  assert.equal(mapProviderPath(null), '');
});

test('mapProviderParams: 关键字统一用 key，实体检索限条数', () => {
  assert.deepEqual(mapProviderParams({ entity: 'User' }, '石头'), { key: '石头' });
  assert.deepEqual(mapProviderParams({ entity: 'User' }, ''), {});
  assert.deepEqual(mapProviderParams({ entity: 'Tenant' }, 'ZT05'), { key: 'ZT05', pageSize: MAP_SEARCH_LIMIT });
  assert.deepEqual(mapProviderParams({ entity: 'Tenant' }, '  '), { pageSize: MAP_SEARCH_LIMIT });
  // 关键字去首尾空格
  assert.deepEqual(mapProviderParams({ entity: 'Tenant' }, '  ZT05  '), { key: 'ZT05', pageSize: MAP_SEARCH_LIMIT });
});

test('buildMapSearchRequest: 组装完整请求描述', () => {
  assert.deepEqual(buildMapSearchRequest({ entity: 'Tenant' }, 'ZT05'), {
    kind: 'entity',
    url: '/api/Admin/Tenant',
    params: { key: 'ZT05', pageSize: MAP_SEARCH_LIMIT },
  });
  assert.deepEqual(buildMapSearchRequest({ entity: 'User' }, 'abc'), {
    kind: 'user',
    url: USER_SEARCH_PATH,
    params: { key: 'abc' },
  });
  assert.equal(buildMapSearchRequest(null, 'x').url, '');
});

test('toMapKey: 数字键转数字，空值不筛选', () => {
  assert.equal(toMapKey('12'), 12);
  assert.equal(toMapKey(12), 12);
  assert.equal(toMapKey(0), 0);
  assert.equal(toMapKey(' 12 '), 12);
  assert.equal(toMapKey('abc'), 'abc');
  assert.equal(toMapKey(''), undefined);
  assert.equal(toMapKey('   '), undefined);
  assert.equal(toMapKey(null), undefined);
  assert.equal(toMapKey(undefined), undefined);
  assert.equal(toMapKey(Number.NaN), undefined);
});

test('toMapOption: 键取 provider.key，显示取 provider.display', () => {
  const provider = { key: 'Id', display: 'Name' };
  assert.deepEqual(toMapOption(provider, { Id: 3, Name: '管理员' }), { value: 3, label: '管理员' });
});

test('toMapOption: 默认键 Id、默认显示 Name', () => {
  assert.deepEqual(toMapOption({}, { Id: 1, Name: '默认' }), { value: 1, label: '默认' });
});

test('toMapOption: 大小写不敏感读取，显示字段逐级退回', () => {
  const provider = { key: 'Id', display: 'Title' };
  // 行数据是小驼峰
  assert.deepEqual(toMapOption(provider, { id: 7, title: '工单' }), { value: 7, label: '工单' });
  // 没有 display 字段时退回 displayName / name
  assert.deepEqual(toMapOption(provider, { Id: 8, Name: '兜底' }), { value: 8, label: '兜底' });
  // 都没有时用键本身，避免出现空标签
  assert.deepEqual(toMapOption(provider, { Id: 9 }), { value: 9, label: '9' });
});

test('toMapOption: 键为空时返回 null', () => {
  assert.equal(toMapOption({ key: 'Id' }, { Id: null }), null);
  assert.equal(toMapOption({ key: 'Id' }, { Id: '' }), null);
  assert.equal(toMapOption({ key: 'Id' }, null), null);
});

test('extractMapRows: 兼容裸数组、data、data.data 等形态', () => {
  assert.deepEqual(extractMapRows([{ Id: 1 }]), [{ Id: 1 }]);
  assert.deepEqual(extractMapRows({ data: [{ Id: 1 }] }), [{ Id: 1 }]);
  assert.deepEqual(extractMapRows({ items: [{ Id: 1 }] }), [{ Id: 1 }]);
  assert.deepEqual(extractMapRows({ rows: [{ Id: 1 }] }), [{ Id: 1 }]);
  // 魔方统一响应体 { code, data: { data: [] } }
  assert.deepEqual(extractMapRows({ code: 0, data: { data: [{ Id: 2 }] } }), [{ Id: 2 }]);
  assert.deepEqual(extractMapRows({ code: 0, data: { items: [{ Id: 3 }] } }), [{ Id: 3 }]);
  assert.deepEqual(extractMapRows(null), []);
  assert.deepEqual(extractMapRows({}), []);
  assert.deepEqual(extractMapRows('x'), []);
});

test('normalizeMapOptions: 剥壳后转选项并剔除无键行', () => {
  const provider = { key: 'Id', display: 'Name' };
  const rows = normalizeMapOptions(provider, {
    data: [
      { Id: 1, Name: '甲' },
      { Id: null, Name: '无效' },
      { Id: 2, Name: '乙' },
    ],
  });
  assert.deepEqual(rows, [
    { value: 1, label: '甲' },
    { value: 2, label: '乙' },
  ]);
});

test('mergeMapOptions: 已选项不在新一批候选里时补回，避免回显丢值', () => {
  const merged = mergeMapOptions([{ value: 2, label: 'B' }], [{ value: 1, label: 'A' }], 1);
  assert.deepEqual(merged, [
    { value: 1, label: 'A' },
    { value: 2, label: 'B' },
  ]);
});

test('mergeMapOptions: 已选项在候选里时不重复，未选中时原样返回', () => {
  const next = [{ value: 1, label: 'A' }, { value: 2, label: 'B' }];
  assert.deepEqual(mergeMapOptions(next, [], 1), next);
  assert.deepEqual(mergeMapOptions(next, [{ value: 9, label: 'X' }], undefined), next);
  assert.deepEqual(mergeMapOptions(next, [{ value: 9, label: 'X' }], ''), next);
});

test('mergeMapOptions: 数字与字符串键视作同一值', () => {
  const merged = mergeMapOptions([{ value: 2, label: 'B' }], [{ value: 1, label: 'A' }], '1');
  assert.equal(merged.length, 2);
  assert.deepEqual(merged[0], { value: 1, label: 'A' });
});
