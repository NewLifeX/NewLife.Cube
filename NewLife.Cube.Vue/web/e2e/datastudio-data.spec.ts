/**
 * 数据工坊 E2E：元数据驱动的标准数据页、父子跳转、查询看板。
 *
 * 用一张 E2E_ 前缀的 StudioTable（映射真实 OAuthLog 表）走完：
 * 1) 数据表列表 → 点击名称链接 → 字段列表按 tableId 过滤；
 * 2) 标准数据页新增 → 刷新可查 → 搜索 → 编辑 → 删除（每步回查接口确认真实落库）；
 * 3) 查询页/看板页加载、查询结果包含 E2E 数据、页面与接口不泄露 SQL 文本。
 *
 * 测试数据：StudioTable/StudioColumn/StudioPage/StudioQuery 通过接口自建，afterAll 按父子顺序清理；
 * OAuthLog 数据行由用例通过标准数据页接口/界面写入，结束即删。
 */
import { test, expect, type APIRequestContext, type Page } from '@playwright/test';
import {
  adminToken,
  apiData,
  cleanupTable,
  createApiContext,
  createColumn,
  pollUntil,
  pollUntilGone,
  tryApi,
  type ColumnSeed,
} from './datastudio-helpers';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const tableName = `E2E_Orders_${stamp}`;
const tableDisplay = `E2E订单_${stamp}`;
const pageCode = `e2e_board_${stamp}`;
const pageDisplay = `E2E看板_${stamp}`;
const queryName = `E2E_Query_${stamp}`;

let api: APIRequestContext;
let token: string;
let tableId = 0;
const columnIds: number[] = [];
let pageId = 0;
let queryId = 0;

/** 侧栏展开「数据工坊」并确认固定入口里没有「数据列」 */
async function assertNoColumnMenu(page: Page): Promise<void> {
  const group = page
    .locator('.vue-sidebar .vue-nav-group')
    .filter({ has: page.locator('.vue-group-head', { hasText: '数据工坊' }) })
    .first();
  await expect(group).toBeVisible({ timeout: 20000 });
  const head = group.locator(':scope > .vue-group-head');
  if ((await head.getAttribute('aria-expanded')) !== 'true') await head.click();
  await expect(group.locator(':scope > .vue-subnav > .vue-nav-item').first()).toBeVisible({ timeout: 10000 });
  const baseline = (await group.locator(':scope > .vue-subnav > .vue-nav-item > .vue-nav-text').allInnerTexts())
    .map((text) => text.trim())
    .filter((text) => !text.startsWith('E2E'));
  expect(baseline.sort()).toEqual(['数据查询', '数据表', '数据连接', '数据页面', '数据工坊工作台'].sort());
  expect(baseline).not.toContain('数据列');
}

/** 标准数据页 / 标准数据接口里读取某条 E2E 行（按唯一 Remark 过滤） */
async function findDataRow(remark: string): Promise<Record<string, unknown> | undefined> {
  const rows = await apiData<Array<Record<string, unknown>>>(
    api,
    token,
    'get',
    `/api/DataStudio/Data/${tableName}?q=${encodeURIComponent(remark)}&pageSize=100`,
  );
  return (rows ?? []).find((row) => String(row.Remark ?? '') === remark);
}

async function searchStandardPage(page: Page, keyword: string): Promise<void> {
  const input = page.locator('.cts-wrap .el-input__inner').first();
  await expect(input).toBeVisible({ timeout: 20000 });
  await input.fill(keyword);
  await input.press('Enter');
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);

  // 连接 Cube 由启动同步创建，按名称取真实 Id，避免写死
  const databases = await apiData<Array<{ id: number; name: string }>>(api, token, 'get', '/api/DataStudio/StudioDatabase?pageSize=100');
  const cubeDb = (databases ?? []).find((db) => db.name === 'Cube');
  expect(cubeDb, '应存在启动同步创建的 Cube 连接').toBeTruthy();

  const table = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cubeDb!.id,
    Name: tableName,
    DisplayName: tableDisplay,
    TableName: 'OAuthLog',
    Enable: true,
    Sort: 0,
  });
  tableId = table.id;
  expect(tableId).toBeTruthy();

  const columns: ColumnSeed[] = [
    {
      TableId: tableId,
      Name: 'Id',
      DisplayName: '编号',
      DataType: 'Int64',
      PrimaryKey: true,
      ShowInList: true,
      ShowInDetailForm: true,
      Sort: 1,
      Enable: true,
    },
    {
      TableId: tableId,
      Name: 'Provider',
      DisplayName: '提供商',
      DataType: 'String',
      Length: 50,
      ShowInList: true,
      ShowInSearch: true,
      ShowInAddForm: true,
      ShowInEditForm: true,
      ShowInDetailForm: true,
      Sort: 2,
      Enable: true,
    },
    {
      TableId: tableId,
      Name: 'Action',
      DisplayName: '操作',
      DataType: 'String',
      Length: 50,
      ShowInList: true,
      ShowInAddForm: true,
      ShowInEditForm: true,
      ShowInDetailForm: true,
      Sort: 3,
      Enable: true,
    },
    {
      TableId: tableId,
      Name: 'Remark',
      DisplayName: '备注',
      DataType: 'String',
      Length: 500,
      ShowInList: true,
      ShowInSearch: true,
      ShowInAddForm: true,
      ShowInEditForm: true,
      ShowInDetailForm: true,
      Sort: 4,
      Enable: true,
    },
  ];
  for (const column of columns) {
    columnIds.push(await createColumn(api, token, column));
  }

  // 看板页 + 引用它的只读查询（SQL 只在后端，前端定义接口不返回 SQL）
  const layout = JSON.stringify({
    widgets: [{ query: queryName, type: 'table', title: 'E2E订单查询', span: 24 }],
  });
  const page = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: pageCode,
    Name: pageDisplay,
    DisplayName: pageDisplay,
    Kind: 'dashboard',
    Layout: layout,
    Enable: true,
    Sort: 0,
  });
  pageId = page.id;
  expect(pageId).toBeTruthy();

  const fields = JSON.stringify([
    { name: 'Id', label: '编号', type: 'Int64' },
    { name: 'Provider', label: '提供商', type: 'String' },
    { name: 'Action', label: '操作', type: 'String' },
    { name: 'Remark', label: '备注', type: 'String' },
  ]);
  const query = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioQuery', {
    PageId: pageId,
    DatabaseId: cubeDb!.id,
    TableId: tableId,
    Name: queryName,
    DisplayName: 'E2E订单查询',
    Sql: 'SELECT Id, Provider, Action, Remark FROM OAuthLog ORDER BY Id DESC',
    Parameters: '[]',
    Fields: fields,
    Enable: true,
    Sort: 0,
  });
  queryId = query.id;
  expect(queryId).toBeTruthy();
});

test.afterAll(async () => {
  // 父子顺序：查询 → 页面 → 字段 → 数据表；数据行由各用例自己的 finally 清理
  if (queryId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${queryId}`);
  if (pageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
  await cleanupTable(api, token, tableId, columnIds);
  await api?.dispose();
});

test('数据表名称链接跳到字段列表，且只显示该表的字段', async ({ page }) => {
  await page.goto('/DataStudio/StudioTable');
  await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });

  // 通过关键字搜索定位本次创建的表，避免并行用例的数据干扰
  const search = page.locator('.cts-wrap .el-input__inner').first();
  await expect(search).toBeVisible({ timeout: 20000 });
  await search.fill(tableName);
  await search.press('Enter');

  const row = page.locator('.el-table__body tr', { hasText: tableName }).first();
  await expect(row).toBeVisible({ timeout: 20000 });

  // 名称列是链接，地址带 Id；点击进入该表的字段配置
  const link = row.locator('a').first();
  await expect(link).toBeVisible();
  expect(await link.getAttribute('href')).toContain(`/DataStudio/StudioColumn?tableId=${tableId}`);
  await Promise.all([page.waitForURL(/\/DataStudio\/StudioColumn\?tableId=\d+/), link.click()]);

  await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
  const url = new URL(page.url());
  expect(url.pathname).toBe('/DataStudio/StudioColumn');
  expect(url.searchParams.get('tableId')).toBe(String(tableId));

  const waitRows = await pollUntil(async () => {
    // 注意：当前 Element Plus 版本的表头也落在 .el-table__body 表内，按行计数必须限定 tbody
    const count = await page.locator('.ctg tbody tr').count();
    return count === columnIds.length ? count : undefined;
  }, '字段列表应只显示本表的 4 个字段');
  expect(waitRows).toBe(4);

  // 列表按 tableId 过滤：4 个字段全部属于本表命名空间，不多不少
  const headerCells = page.locator('.ctg th .cell');
  await expect(headerCells.first()).toBeVisible({ timeout: 20000 });
  const headers = (await headerCells.allInnerTexts()).map((text) => text.trim());
  expect(headers).toContain('字段名');

  const rowTexts = await page.locator('.ctg tbody tr').allInnerTexts();
  for (const name of ['Id', 'Provider', 'Action', 'Remark']) {
    expect(rowTexts.some((text) => text.includes(name)), `字段列表应包含 ${name}`).toBeTruthy();
  }
  // 该表之外不应出现别的 TableId 数据：逐行断言 TableId 列（首列勾选框 + 编号之后）为本表 Id
  const tableIdCells = await page.locator('.ctg tbody tr td:nth-child(3)').allInnerTexts();
  expect(tableIdCells.map((text) => text.trim())).toEqual([String(tableId), String(tableId), String(tableId), String(tableId)]);

  // 侧栏依然不出现「数据列」
  await assertNoColumnMenu(page);

  // 返回数据表列表确认入口仍可回查
  await page.goto('/DataStudio/StudioTable');
  await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
  await search.fill(tableName);
  await search.press('Enter');
  await expect(page.locator('.el-table__body tr', { hasText: tableName }).first()).toBeVisible({ timeout: 20000 });
});

test('标准数据页：新增、刷新可查、搜索、编辑、删除均真实落库', async ({ page }) => {
  const remarkNew = `E2E_NEW_${stamp}`;
  const remarkEdit = `E2E_EDIT_${stamp}`;
  let rowId: string | number | undefined;

  try {
    await page.goto(`/DataStudio/Data/${tableName}`);
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });

    // 表头来自 StudioColumn 元数据（当前 Element Plus 版本表头单元格是 th，不保证带 .el-table__header 类）
    await expect(page.locator('.ctg th .cell').first()).toBeVisible({ timeout: 30000 });
    await expect
      .poll(
        async () => {
          const texts = (await page.locator('.ctg th .cell').allInnerTexts()).map((text) => text.trim());
          return ['编号', '提供商', '操作', '备注'].every((label) => texts.includes(label));
        },
        { timeout: 20000, message: '标准数据页表头应包含 编号/提供商/操作/备注' },
      )
      .toBeTruthy();

    // 初始状态：要么是友好的空状态，要么已有数据行
    const initialRows = await page.locator('.ctg tbody tr').count();
    if (initialRows === 0) {
      await expect(page.locator('.ctg .el-table__empty-text')).toBeVisible({ timeout: 15000 });
    } else {
      expect(initialRows).toBeGreaterThan(0);
    }

    // 新增
    await page.locator('[data-role="add"]').click();
    const addDialog = page.locator('.cube-form-surface:visible');
    await expect(addDialog.locator('#fmc-Remark')).toBeVisible({ timeout: 20000 });
    await addDialog.locator('#fmc-Provider').fill('E2EProvider');
    await addDialog.locator('#fmc-Action').fill('E2E_Create');
    await addDialog.locator('#fmc-Remark').fill(remarkNew);
    const addResponsePromise = page.waitForResponse(
      (r) =>
        r.url().includes(`/api/DataStudio/Data/${tableName}`) &&
        r.request().method() === 'POST' &&
        !r.url().includes('/export'),
      { timeout: 30000 },
    );
    await addDialog.locator('.fsf-actions .el-button--primary').click();
    const addResponse = await addResponsePromise;
    expect(addResponse.ok(), '新增接口应成功').toBeTruthy();
    await expect(addDialog).toBeHidden({ timeout: 20000 });

    // 接接口确认落库
    const created = await pollUntil(() => findDataRow(remarkNew), '新增记录应能通过数据接口查到');
    rowId = created?.Id as string | number;
    expect(rowId).toBeTruthy();
    expect(String(created!.Provider)).toBe('E2EProvider');
    expect(String(created!.Action)).toBe('E2E_Create');

    // 刷新页面后按唯一 Remark 搜索，仍能查到（不是前端内存态）
    await page.reload();
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
    await searchStandardPage(page, remarkNew);
    const newRow = page.locator('.ctg tbody tr', { hasText: remarkNew }).first();
    await expect(newRow).toBeVisible({ timeout: 20000 });
    expect(await newRow.innerText()).toContain('E2EProvider');

    // 编辑：可写行的第一个操作按钮是编辑
    await newRow.locator('.ctg-actions button').first().click();
    const editDialog = page.locator('.cube-form-surface:visible');
    await expect(editDialog.locator('#fmc-Remark')).toBeVisible({ timeout: 20000 });
    await expect(editDialog.locator('#fmc-Remark')).toHaveValue(remarkNew);
    await editDialog.locator('#fmc-Remark').fill(remarkEdit);
    const editResponsePromise = page.waitForResponse(
      (r) =>
        r.url().includes(`/api/DataStudio/Data/${tableName}/${rowId}`) && r.request().method() === 'PUT',
      { timeout: 30000 },
    );
    await editDialog.locator('.fsf-actions .el-button--primary').click();
    const editResponse = await editResponsePromise;
    expect(editResponse.ok(), '编辑接口应成功').toBeTruthy();
    await expect(editDialog).toBeHidden({ timeout: 20000 });

    const updated = await pollUntil(() => findDataRow(remarkEdit), '编辑后的 Remark 应能通过数据接口查到');
    expect(String(updated!.Provider), '编辑只改 Remark，不应覆盖 Provider').toBe('E2EProvider');
    expect(String(updated!.Id)).toBe(String(rowId));

    // 刷新 + 搜索新值，确认落库
    await page.reload();
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
    await searchStandardPage(page, remarkEdit);
    const editedRow = page.locator('.ctg tbody tr', { hasText: remarkEdit }).first();
    await expect(editedRow).toBeVisible({ timeout: 20000 });
    // 旧值已不存在于列表
    await expect(page.locator('.ctg tbody tr', { hasText: remarkNew })).toHaveCount(0);

    // 删除：第二个操作按钮，确认后接口删除真实生效
    await editedRow.locator('.ctg-actions button').nth(1).click();
    const confirm = page.locator('.el-message-box:visible');
    await expect(confirm).toBeVisible({ timeout: 10000 });
    const deleteResponsePromise = page.waitForResponse(
      (r) =>
        r.url().includes(`/api/DataStudio/Data/${tableName}/${rowId}`) && r.request().method() === 'DELETE',
      { timeout: 30000 },
    );
    await confirm.locator('.el-button--primary').click();
    const deleteResponse = await deleteResponsePromise;
    expect(deleteResponse.ok(), '删除接口应成功').toBeTruthy();
    await pollUntilGone(() => findDataRow(remarkEdit), '删除后数据接口不应再返回该记录');

    // 刷新 + 搜索，界面确认消失并出现空状态
    await page.reload();
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
    await searchStandardPage(page, remarkEdit);
    await expect(page.locator('.ctg tbody tr', { hasText: remarkEdit })).toHaveCount(0);
    await expect(page.locator('.ctg .el-table__empty-text')).toBeVisible({ timeout: 20000 });
    rowId = undefined;
  } finally {
    if (rowId) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${tableName}/${rowId}`);
  }
});

test('看板页加载查询结果并显示 E2E 数据，页面定义与页面文本均不泄露 SQL', async ({ page }) => {
  const dashRemark = `E2E_DASH_${stamp}`;
  let dashRowId: string | number | undefined;

  try {
    // 通过标准数据页接口自建一行真实 OAuthLog 数据，供查询看板读取
    const inserted = await apiData<Record<string, unknown>>(api, token, 'post', `/api/DataStudio/Data/${tableName}`, {
      Provider: 'E2EProvider',
      Action: 'E2E_Dashboard',
      Remark: dashRemark,
    });
    dashRowId = inserted?.Id as string | number;
    expect(dashRowId, '通过数据接口新增的 OAuthLog 行应有主键').toBeTruthy();

    const definitionResponsePromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/Page/${pageCode}`) && r.request().method() === 'GET',
      { timeout: 30000 },
    );
    await page.goto(`/DataStudio/Page/${pageCode}`);
    const definitionResponse = await definitionResponsePromise;
    expect(definitionResponse.ok(), '页面定义接口应成功').toBeTruthy();
    const definitionText = await definitionResponse.text();
    // 页面定义契约不携带 SQL 文本
    expect(definitionText).not.toContain('SELECT');
    expect(definitionText).not.toContain('"sql"');
    expect(definitionText).toContain(queryName);

    await expect(page.locator('.ds-runtime')).toBeVisible({ timeout: 30000 });
    await expect(page.locator('.ds-runtime-title h2')).toHaveText(pageDisplay, { timeout: 20000 });

    const widget = page.locator('.ds-widget').first();
    await expect(widget).toBeVisible({ timeout: 30000 });
    await expect(widget.locator('.ds-widget-title')).toHaveText('E2E订单查询');

    // 查询返回的数据表格包含刚写入的 E2E 行
    const dashRow = widget.locator('.el-table__body tr', { hasText: dashRemark }).first();
    await expect(dashRow).toBeVisible({ timeout: 30000 });
    expect(await dashRow.innerText()).toContain('E2EProvider');

    // 字段白名单标签来自查询定义
    await expect(widget.locator('th .cell').first()).toBeVisible({ timeout: 20000 });
    const headers = (await widget.locator('th .cell').allInnerTexts()).map((text) => text.trim());
    for (const label of ['编号', '提供商', '操作', '备注']) {
      expect(headers).toContain(label);
    }

    // 页面可见文本中不得出现 SQL 关键字/原句
    const runtimeText = await page.locator('.ds-runtime').innerText();
    expect(runtimeText).not.toContain('SELECT');
    expect(runtimeText).not.toContain('FROM OAuthLog');
  } finally {
    if (dashRowId) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${tableName}/${dashRowId}`);
  }
});
