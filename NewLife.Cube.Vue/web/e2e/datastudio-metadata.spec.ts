/**
 * 数据工坊 E2E：元数据父子级联删除与引用保护。
 *
 * 覆盖：
 * - 删除数据表后，从属字段被同步清理，不留下孤立元数据；
 * - 删除数据页面后，从属查询与 HTML 版本被同步清理；
 * - 仍被数据表引用的数据连接拒绝删除，并返回明确错误；解除引用后可正常删除。
 *
 * 运行：
 * PLAYWRIGHT_BASE_URL=http://localhost:5187 PLAYWRIGHT_API_URL=http://localhost:7199
 * pnpm exec playwright test e2e/datastudio-metadata.spec.ts --timeout=180000 --global-timeout=180000
 */
import { test, expect } from '@playwright/test';
import {
  adminToken,
  apiData,
  cleanupTable,
  createApiContext,
  createColumn,
  rawApi,
  tryApi,
} from './datastudio-helpers';
import type { APIRequestContext } from '@playwright/test';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const tableName = `E2E_CascadeTable_${stamp}`;
const pageCode = `e2e_cascade_page_${stamp}`;
const helperName = `E2E_CascadeVersionView_${stamp}`;

let api: APIRequestContext;
let token: string;
let cubeDatabaseId = 0;
let databaseId = 0;
let tableId = 0;
let helperTableId = 0;
let pageId = 0;
const columnIds: number[] = [];
const helperColumnIds: number[] = [];

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);

  const databases = await apiData<Array<{ id: number; name: string }>>(
    api,
    token,
    'get',
    '/api/DataStudio/StudioDatabase?pageSize=100',
  );
  const cubeDb = (databases ?? []).find((db) => db.name === 'Cube');
  expect(cubeDb, '启动同步应生成 Cube 连接').toBeTruthy();
  cubeDatabaseId = cubeDb!.id;
});

test.afterAll(async () => {
  // 按父级清理，任何一步失败都不阻塞后续清理
  if (pageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
  if (helperTableId) {
    await tryApi(api, token, 'delete', `/api/DataStudio/StudioTable/${helperTableId}`);
  }
  for (const id of helperColumnIds) await tryApi(api, token, 'delete', `/api/DataStudio/StudioColumn/${id}`);
  await cleanupTable(api, token, tableId, columnIds);
  if (databaseId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioDatabase/${databaseId}`);
  await api?.dispose();
});

test('元数据删除：连接被引用时拒绝，删除数据表同步清理字段', async () => {
  const database = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioDatabase', {
    Name: `E2E_CascadeDb_${stamp}`,
    DisplayName: `E2E级联库_${stamp}`,
    IsManual: true,
    DbType: 'SQLite',
    ConnectionString: `Data Source=E2E_${stamp}.db;provider=sqlite`,
    Enable: true,
  });
  databaseId = database.id;

  const table = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: databaseId,
    Name: tableName,
    DisplayName: `E2E级联表_${stamp}`,
    TableName: 'Orders',
    Enable: true,
  });
  tableId = table.id;

  columnIds.push(
    await createColumn(api, token, {
      TableId: tableId,
      Name: 'Id',
      DisplayName: '编号',
      DataType: 'Int64',
      PrimaryKey: true,
      ShowInList: true,
      Enable: true,
      Sort: 1,
    }),
    await createColumn(api, token, {
      TableId: tableId,
      Name: 'OrderNo',
      DisplayName: '订单号',
      DataType: 'String',
      Length: 50,
      ShowInList: true,
      Enable: true,
      Sort: 2,
    }),
  );

  // 仍被数据表引用：连接删除必须失败并保留记录
  const rejected = await rawApi(api, token, 'delete', `/api/DataStudio/StudioDatabase/${databaseId}`);
  expect(rejected.body.code, `被引用连接应拒绝删除: ${JSON.stringify(rejected.body).slice(0, 300)}`).toBe(409);
  const stillThere = await apiData<Array<Record<string, unknown>>>(
    api,
    token,
    'get',
    `/api/DataStudio/StudioDatabase?q=${encodeURIComponent(`E2E_CascadeDb_${stamp}`)}&pageSize=20`,
  );
  expect((stillThere ?? []).some((row) => row.id === databaseId), '拒绝删除后连接记录应保留').toBeTruthy();

  // 删除数据表：同步清理从属字段
  await apiData(api, token, 'delete', `/api/DataStudio/StudioTable/${tableId}`);
  tableId = 0;
  // 直接按字段编号确认已删除（删除接口再次调用应返回不存在错误）
  for (const id of columnIds) {
    const gone = await rawApi(api, token, 'get', `/api/DataStudio/StudioColumn/${id}`);
    expect(gone.body.code, `字段 ${id} 应随父表删除`).not.toBe(0);
  }
  columnIds.length = 0;

  // 解除引用后连接可删除
  await apiData(api, token, 'delete', `/api/DataStudio/StudioDatabase/${databaseId}`);
  databaseId = 0;
});

test('元数据删除：删除页面同步清理查询与 HTML 版本', async () => {
  const page = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: pageCode,
    Name: `E2E级联页面_${stamp}`,
    DisplayName: `E2E级联页面_${stamp}`,
    Kind: 'custom',
    Enable: true,
  });
  pageId = page.id;

  const draft = await apiData<{ version: number }>(
    api,
    token,
    'post',
    `/api/DataStudio/Html/${pageCode}/versions`,
    {
      Content: '<!DOCTYPE html><html><body><p>E2E_CASCADE_VERSION</p></body></html>',
      ActionAllowList: [],
      Remark: 'E2E 级联删除版本',
    },
  );
  expect(draft.version).toBe(1);

  const query = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioQuery', {
    PageId: pageId,
    DatabaseId: cubeDatabaseId,
    Name: `E2E_Q_${stamp}`,
    DisplayName: 'E2E级联查询',
    Sql: 'SELECT 1 AS Value',
    Parameters: '[]',
    Fields: '[{"name":"Value","label":"值"}]',
    Enable: true,
  });

  // 临时把 StudioPageVersion 映射为只读数据表，用标准数据页 API 核验版本是否真的被清理
  const helper = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cubeDatabaseId,
    Name: helperName,
    DisplayName: 'E2E版本核验',
    TableName: 'StudioPageVersion',
    Enable: true,
  });
  helperTableId = helper.id;
  helperColumnIds.push(
    await createColumn(api, token, {
      TableId: helperTableId,
      Name: 'Id',
      DisplayName: '编号',
      DataType: 'Int64',
      PrimaryKey: true,
      ShowInList: true,
      Enable: true,
      Sort: 1,
    }),
    await createColumn(api, token, {
      TableId: helperTableId,
      Name: 'PageId',
      DisplayName: '页面',
      DataType: 'Int32',
      ShowInList: true,
      ShowInSearch: true,
      Enable: true,
      Sort: 2,
    }),
    await createColumn(api, token, {
      TableId: helperTableId,
      Name: 'Version',
      DisplayName: '版本',
      DataType: 'Int32',
      ShowInList: true,
      Enable: true,
      Sort: 3,
    }),
    await createColumn(api, token, {
      TableId: helperTableId,
      Name: 'Status',
      DisplayName: '状态',
      DataType: 'String',
      ShowInList: true,
      Enable: true,
      Sort: 4,
    }),
  );
  const before = await apiData<Array<Record<string, unknown>>>(
    api,
    token,
    'get',
    `/api/DataStudio/Data/${helperName}?PageId=${pageId}&pageSize=20`,
  );
  expect((before ?? []).length, '删除页面之前应能核验到 1 个版本').toBe(1);

  await apiData(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
  const deletedPageId = pageId;
  pageId = 0;

  // 从属查询记录应已被清理
  const queries = await apiData<Array<Record<string, unknown>>>(
    api,
    token,
    'get',
    `/api/DataStudio/StudioQuery?q=${encodeURIComponent(`E2E_Q_${stamp}`)}&pageSize=20`,
  );
  expect((queries ?? []).length, '删除页面后从属查询应被清理').toBe(0);
  // 直接按查询编号确认不存在
  const gone = await rawApi(api, token, 'get', `/api/DataStudio/StudioQuery/${query.id}`);
  expect(gone.body.code, '从属查询编号应不可再查询').not.toBe(0);

  // 从属 HTML 版本记录应已被清理
  // 页面已删除，使用原页面编号关联的所有版本都不应存在
  const remaining = await apiData<Array<Record<string, unknown>>>(
    api,
    token,
    'get',
    `/api/DataStudio/Data/${helperName}?PageId=${deletedPageId}&pageSize=20`,
  );
  expect((remaining ?? []).length, '删除页面后 HTML 版本应被清理').toBe(0);
});
