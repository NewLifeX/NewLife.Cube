/**
 * 数据工坊 E2E：数据表列表、字段配置抽屉、表设置与行级权限、删除级联、标准数据页。
 *
 * 用 API 创建 E2E 专属 StudioTable（映射真实 OAuthLog）与 4 个 StudioColumn，随后：
 * 1) 列表搜索/状态筛选、行点击与「配置字段」打开抽屉、字段显示名与列表显示保存并回查接口；
 * 2) 表设置（显示名、行级权限、豁免角色）保存并回查接口；关闭抽屉后权限筛选生效；
 * 3) 打开数据页（新标签 /DataStudio/Data/{Name}）并验证标准数据页接口 CRUD 真实落库；
 * 4) 抽屉内删除数据表（勾选已知悉）并验证字段级联清理。
 */
import { test, expect, type APIRequestContext, type Locator, type Page } from '@playwright/test';
import {
  adminToken,
  apiData,
  cleanupTable,
  createApiContext,
  createColumn,
  rawApi,
  pollUntil,
  pollUntilGone,
  tryApi,
  type ColumnSeed,
} from './datastudio-helpers';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const tableName = `E2E_Orders_${stamp}`;
const tableDisplay = `E2E订单表_${stamp}`;
const tableDisplayEdited = `E2E订单表_已改_${stamp}`;
const remarkDisplayEdited = `E2E备注_已改_${stamp}`;

let api: APIRequestContext;
let token: string;
let tableId = 0;
let remarkColumnId = 0;
let actionColumnId = 0;
const columnIds: number[] = [];

async function pickOption(page: Page, select: Locator, optionText: string): Promise<void> {
  await select.click();
  const option = page.locator('.el-select-dropdown__item:visible', { hasText: optionText }).first();
  await expect(option).toBeVisible({ timeout: 10000 });
  await option.click();
}

async function searchTable(page: Page, keyword: string): Promise<void> {
  const input = page.locator('.ds-filter-search input').first();
  await expect(input).toBeVisible({ timeout: 20000 });
  await input.fill(keyword);
}

function tableRow(page: Page, keyword: string): Locator {
  return page.locator('.ds-table tbody tr').filter({ hasText: keyword }).first();
}

/** 标准数据页由 /meta 驱动：等元数据列头真正渲染出来（初始只有勾选与操作列） */
async function waitDataPageReady(p: Page): Promise<void> {
  await expect(p.locator('.cube-table')).toBeVisible({ timeout: 30000 });
  await expect(p.locator('.ctg th .cell', { hasText: '提供商' }).first()).toBeVisible({ timeout: 30000 });
  await expect(p.locator('.ctg th .cell', { hasText: '编号' }).first()).toBeVisible({ timeout: 30000 });
}

async function getTable(): Promise<Record<string, unknown>> {
  return apiData<Record<string, unknown>>(api, token, 'get', `/api/DataStudio/StudioTable/${tableId}`);
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);

  const databases = await apiData<Array<{ id: number; name: string }>>(api, token, 'get', '/api/DataStudio/StudioDatabase?pageSize=100');
  const cube = (databases ?? []).find((db) => db.name === 'Cube');
  expect(cube, '应存在启动同步的 Cube 连接').toBeTruthy();

  const table = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cube!.id,
    Name: tableName,
    DisplayName: tableDisplay,
    TableName: 'OAuthLog',
    Enable: true,
    Sort: 0,
  });
  tableId = table.id;
  expect(tableId).toBeTruthy();

  const columns: ColumnSeed[] = [
    { TableId: tableId, Name: 'Id', DisplayName: '编号', DataType: 'Int64', PrimaryKey: true, ShowInList: true, ShowInDetailForm: true, Sort: 1, Enable: true },
    { TableId: tableId, Name: 'Provider', DisplayName: '提供商', DataType: 'String', Length: 50, ShowInList: true, ShowInSearch: true, ShowInAddForm: true, ShowInEditForm: true, ShowInDetailForm: true, Sort: 2, Enable: true },
    { TableId: tableId, Name: 'Action', DisplayName: '操作', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, ShowInEditForm: true, ShowInDetailForm: true, Sort: 3, Enable: true },
    { TableId: tableId, Name: 'Remark', DisplayName: '备注', DataType: 'String', Length: 500, ShowInList: true, ShowInSearch: true, ShowInAddForm: true, ShowInEditForm: true, ShowInDetailForm: true, Sort: 4, Enable: true },
  ];
  for (const column of columns) {
    const id = await createColumn(api, token, column);
    columnIds.push(id);
    if (column.Name === 'Remark') remarkColumnId = id;
    if (column.Name === 'Action') actionColumnId = id;
  }
});

test.afterAll(async () => {
  // 兜底清理：若测试已删除表，则表不存在；字段随表级联
  if (tableId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioTable/${tableId}`);
  await cleanupTable(api, token, 0, columnIds);
  await api?.dispose();
});

test('数据表列表搜索/筛选；抽屉编辑字段保存并回查；表设置与行级权限保存；关闭抽屉', async ({ page }) => {
  await page.goto('/DataStudio/StudioTable');
  await expect(page.locator('.ds-page')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-table')).toBeVisible({ timeout: 30000 });

  // 1) 关键字搜索：按本次创建的唯一资源编码搜索，应恰好命中这一张表
  await searchTable(page, tableName);
  const row = tableRow(page, tableName);
  await expect(row).toBeVisible({ timeout: 20000 });
  await expect(row).toContainText(tableDisplay);
  await expect(row).toContainText('OAuthLog');
  await expect(page.locator('.ds-table tbody tr')).toHaveCount(1, { timeout: 20000 });

  // 2) 状态筛选：本表已启用，切到已停用后不可见
  const statusSeg = page.locator('.ds-filter-bar .ds-seg');
  await statusSeg.locator('.ds-seg-btn', { hasText: '已停用' }).click();
  await expect(statusSeg.locator('.ds-seg-btn', { hasText: '已停用' })).toHaveClass(/is-active/);
  await expect(page.locator('.ds-table tbody tr').filter({ hasText: tableName })).toHaveCount(0);
  await statusSeg.locator('.ds-seg-btn', { hasText: '已启用' }).click();
  await expect(tableRow(page, tableName)).toBeVisible({ timeout: 20000 });
  await statusSeg.locator('.ds-seg-btn').filter({ hasText: /^全部/ }).click();

  // 3) 行点击打开字段抽屉
  await row.locator('.ds-table-name-title').click();
  const drawer = page.locator('.ds-drawer-root');
  await expect(drawer).toBeVisible({ timeout: 20000 });
  await expect(drawer.locator('.ds-drawer-title')).toHaveText(tableDisplay);
  await expect(drawer.locator('.ds-drawer-code')).toHaveText(tableName);
  // 关闭抽屉（此时未修改，不应出现放弃确认）
  await drawer.locator('button[aria-label="关闭抽屉"]').click();
  await expect(drawer).toBeHidden({ timeout: 10000 });

  // 4) 通过「配置字段」按钮重新打开抽屉，字段列表应展示本表 4 个字段
  await tableRow(page, tableName).getByRole('button', { name: '配置字段', exact: true }).click();
  await expect(drawer).toBeVisible({ timeout: 20000 });
  await expect(drawer.locator('.ds-field-item')).toHaveCount(4, { timeout: 20000 });
  const fieldCodes = (await drawer.locator('.ds-field-item-code').allInnerTexts()).map((s) => s.trim());
  expect(fieldCodes.sort()).toEqual(['Action', 'Id', 'Provider', 'Remark']);

  // 5) 选中 Remark 字段只改显示名；选中 Action 字段关闭「列表显示」（保留 Remark 列表列供后续数据页用例使用）
  await drawer.locator('.ds-field-item').filter({ hasText: 'Remark' }).click();
  const editor = drawer.locator('.ds-field-editor');
  await expect(editor.locator('.ds-field-editor-name code')).toHaveText('Remark', { timeout: 10000 });
  const displayNameInput = editor
    .locator('.ds-fctl')
    .filter({ has: page.locator('.ds-fctl-label', { hasText: '显示名' }) })
    .locator('input')
    .first();
  await displayNameInput.fill(remarkDisplayEdited);

  await drawer.locator('.ds-field-item').filter({ hasText: 'Action' }).click();
  await expect(editor.locator('.ds-field-editor-name code')).toHaveText('Action', { timeout: 10000 });
  const listToggleTile = editor.locator('.ds-toggle-tile').filter({ has: page.locator('.ds-toggle-title', { hasText: '列表显示' }) });
  const listSwitch = listToggleTile.locator('.el-switch').first();
  await expect(listSwitch).toHaveClass(/is-checked/);
  await listSwitch.click();
  await expect(listSwitch).not.toHaveClass(/is-checked/);

  // 保存字段配置：等待 PUT 真正成功，再回查字段接口
  const fieldUpdatePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/StudioColumn/${remarkColumnId}`) && r.request().method() === 'PUT',
    { timeout: 30000 },
  );
  const saveFieldsButton = drawer.locator('.ds-drawer-foot .ds-foot-actions .el-button--primary');
  await expect(saveFieldsButton).toBeEnabled({ timeout: 10000 });
  await expect(saveFieldsButton).toHaveText('保存字段配置');
  await saveFieldsButton.click();
  const fieldUpdate = await fieldUpdatePromise;
  expect(fieldUpdate.ok(), '字段更新接口应成功').toBeTruthy();
  const updatedColumns = await pollUntil(async () => {
    const [remarkCol, actionCol] = await Promise.all([
      apiData<{ displayName: string; showInList: boolean }>(api, token, 'get', `/api/DataStudio/StudioColumn/${remarkColumnId}`),
      apiData<{ displayName: string; showInList: boolean }>(api, token, 'get', `/api/DataStudio/StudioColumn/${actionColumnId}`),
    ]);
    return remarkCol.displayName === remarkDisplayEdited && actionCol.showInList === false
      ? { remarkCol, actionCol }
      : undefined;
  }, '字段显示名与列表显示应已落库');
  expect(updatedColumns.remarkCol.showInList, 'Remark 仍保留在列表').toBe(true);
  expect(updatedColumns.actionCol.showInList, 'Action 的列表显示已关闭').toBe(false);

  // 6) 切到「表设置与行级权限」页签并保存显示名、行级权限、豁免角色
  await drawer.locator('.ds-drawer-tabs .el-tabs__item', { hasText: '表设置与行级权限' }).click();
  const settings = drawer.locator('.ds-settings');
  await expect(settings).toBeVisible({ timeout: 20000 });
  const settingsName = settings
    .locator('.ds-fctl')
    .filter({ has: page.locator('.ds-fctl-label', { hasText: /^显示名/ }) })
    .locator('input')
    .first();
  await settingsName.fill(tableDisplayEdited);
  const rowFilterInput = settings
    .locator('.ds-fctl')
    .filter({ has: page.locator('.ds-fctl-label', { hasText: '过滤表达式' }) })
    .locator('textarea')
    .first();
  await rowFilterInput.fill('Id > 0');
  const rolesInput = settings
    .locator('.ds-fctl')
    .filter({ has: page.locator('.ds-fctl-label', { hasText: '豁免角色' }) })
    .locator('input')
    .first();
  await rolesInput.fill('管理员');
  await expect(settings.locator('.ds-perm-summary')).toContainText('Id > 0');

  const tableUpdatePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/StudioTable/${tableId}`) && r.request().method() === 'PUT',
    { timeout: 30000 },
  );
  const saveSettingsButton = drawer.locator('.ds-drawer-foot .ds-foot-actions .el-button--primary');
  await expect(saveSettingsButton).toBeEnabled({ timeout: 10000 });
  await expect(saveSettingsButton).toHaveText('保存表设置');
  await saveSettingsButton.click();
  const tableUpdate = await tableUpdatePromise;
  expect(tableUpdate.ok(), '表设置更新接口应成功').toBeTruthy();
  const updatedTable = await pollUntil(async () => {
    const t = await getTable();
    return t.displayName === tableDisplayEdited && t.rowFilter === 'Id > 0' && t.systemRoles === '管理员' ? t : undefined;
  }, '表显示名、行级权限与豁免角色应已落库');
  expect(updatedTable.rowFilter).toBe('Id > 0');
  expect(updatedTable.systemRoles).toBe('管理员');

  // 7) 关闭抽屉（已保存，无未保存确认），列表刷新为新的显示名
  await drawer.locator('button[aria-label="关闭抽屉"]').click();
  await expect(drawer).toBeHidden({ timeout: 10000 });
  await expect(tableRow(page, tableName)).toContainText(tableDisplayEdited, { timeout: 20000 });

  // 8) 行级权限筛选：已配置命中，未配置不命中
  const permSelect = page.locator('.ds-filter-perm');
  await pickOption(page, permSelect, '已配置行级权限');
  await expect(tableRow(page, tableName)).toBeVisible({ timeout: 20000 });
  await pickOption(page, permSelect, '未配置行级权限');
  await expect(page.locator('.ds-table tbody tr').filter({ hasText: tableName })).toHaveCount(0);
  await page.locator('.ds-filter-bar').getByRole('button', { name: '清空筛选', exact: true }).click();
});

test('打开数据页（新标签 /DataStudio/Data/{Name}），标准数据页接口 CRUD 落库', async ({ page }) => {
  const remarkNew = `E2E_NEW_${stamp}`;
  const remarkEdit = `E2E_EDIT_${stamp}`;
  let dataId: string | number | undefined;

  try {
    await page.goto('/DataStudio/StudioTable');
    await expect(page.locator('.ds-table')).toBeVisible({ timeout: 30000 });
    await searchTable(page, tableName);
    const row = tableRow(page, tableName);
    await expect(row).toBeVisible({ timeout: 20000 });

    // 新标签打开标准数据页（window.open）
    const pagePromise = page.context().waitForEvent('page', { timeout: 30000 });
    await row.getByRole('button', { name: '打开数据页', exact: true }).click();
    const dataPage = await pagePromise;
    await dataPage.waitForLoadState('domcontentloaded').catch(() => undefined);
    expect(new URL(dataPage.url()).pathname).toBe(`/DataStudio/Data/${tableName}`);
    await waitDataPageReady(dataPage);
    const headers = (await dataPage.locator('.ctg th .cell').allInnerTexts()).map((t) => t.trim());
    // 元数据驱动：Id / Provider / Remark 在列表，Action 的「列表显示」已在上一条用例关闭，只剩操作列
    expect(headers, `标准数据页表头应只包含启用的列表字段与操作列: ${JSON.stringify(headers)}`).toEqual([
      '',
      '编号',
      '提供商',
      // 上一条用例修改后的字段显示名应直接体现在标准数据页表头
      remarkDisplayEdited,
      '操作',
    ]);

    // 标准数据页接口：新增
    const created = await apiData<Record<string, unknown>>(api, token, 'post', `/api/DataStudio/Data/${tableName}`, {
      Provider: 'E2EProvider',
      Action: 'E2E_Create',
      Remark: remarkNew,
    });
    dataId = created?.Id as string | number;
    expect(dataId, '新增后应返回主键').toBeTruthy();

    // 查询接口回查并确认字段值；数据页刷新后通过搜索框能查到
    const rows = await apiData<Array<Record<string, unknown>>>(
      api,
      token,
      'get',
      `/api/DataStudio/Data/${tableName}?q=${encodeURIComponent(remarkNew)}&pageSize=100`,
    );
    const inserted = (rows ?? []).find((r) => String(r.Remark) === remarkNew);
    expect(inserted, '标准数据页接口应能查到新增行').toBeTruthy();
    expect(String(inserted!.Provider)).toBe('E2EProvider');
    // Action 字段在上一条用例关闭了「列表显示」，标准数据页列表接口不再返回它（符合元数据白名单）
    expect(inserted).not.toHaveProperty('Action');

    await dataPage.reload();
    await waitDataPageReady(dataPage);
    const search = dataPage.locator('.cts-wrap .el-input__inner').first();
    await expect(search).toBeVisible({ timeout: 20000 });
    await search.fill(remarkNew);
    await search.press('Enter');
    const uiRow = dataPage.locator('.ctg tbody tr', { hasText: remarkNew }).first();
    await expect(uiRow).toBeVisible({ timeout: 20000 });
    expect(await uiRow.innerText()).toContain('E2EProvider');

    // 编辑（只改 Remark）：接口回查，保证不是前端假成功
    await apiData(api, token, 'put', `/api/DataStudio/Data/${tableName}/${dataId}`, {
      Provider: 'E2EProvider',
      Action: 'E2E_Create',
      Remark: remarkEdit,
    });
    const updatedRows = await pollUntil(async () => {
      const list = await apiData<Array<Record<string, unknown>>>(
        api,
        token,
        'get',
        `/api/DataStudio/Data/${tableName}?q=${encodeURIComponent(remarkEdit)}&pageSize=100`,
      );
      return (list ?? []).some((r) => String(r.Remark) === remarkEdit) ? list : undefined;
    }, '编辑后的 Remark 应能查到');
    expect(updatedRows.length).toBeGreaterThan(0);
    expect(String(updatedRows[0].Provider)).toBe('E2EProvider');

    await dataPage.reload();
    await waitDataPageReady(dataPage);
    const search2 = dataPage.locator('.cts-wrap .el-input__inner').first();
    await search2.fill(remarkEdit);
    await search2.press('Enter');
    await expect(dataPage.locator('.ctg tbody tr', { hasText: remarkEdit }).first()).toBeVisible({ timeout: 20000 });

    // 删除：接口删除后查询接口与数据页都不再出现
    await apiData(api, token, 'delete', `/api/DataStudio/Data/${tableName}/${dataId}`);
    dataId = undefined;
    await pollUntilGone(async () => {
      const list = await apiData<Array<Record<string, unknown>>>(
        api,
        token,
        'get',
        `/api/DataStudio/Data/${tableName}?q=${encodeURIComponent(remarkEdit)}&pageSize=100`,
      );
      return (list ?? []).some((r) => String(r.Remark) === remarkEdit);
    }, '删除后查询接口不应再返回该行');

    await dataPage.reload();
    await waitDataPageReady(dataPage);
    const search3 = dataPage.locator('.cts-wrap .el-input__inner').first();
    await search3.fill(remarkEdit);
    await search3.press('Enter');
    await expect(dataPage.locator('.ctg tbody tr', { hasText: remarkEdit })).toHaveCount(0);
    await dataPage.close();
  } finally {
    if (dataId) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${tableName}/${dataId}`);
  }
});

test('抽屉内删除数据表（二次确认）并校验字段级联清理', async ({ page }) => {
  await page.goto('/DataStudio/StudioTable');
  await expect(page.locator('.ds-table')).toBeVisible({ timeout: 30000 });
  await searchTable(page, tableName);
  await expect(tableRow(page, tableName)).toBeVisible({ timeout: 20000 });

  await tableRow(page, tableName).getByRole('button', { name: '配置字段', exact: true }).click();
  const drawer = page.locator('.ds-drawer-root');
  await expect(drawer).toBeVisible({ timeout: 20000 });
  await drawer.locator('.ds-drawer-tabs .el-tabs__item', { hasText: '表设置与行级权限' }).click();
  const settings = drawer.locator('.ds-settings');
  await expect(settings).toBeVisible({ timeout: 20000 });
  await settings.getByRole('button', { name: '删除数据表', exact: true }).click();

  // 删除确认弹窗：必须先勾选已知悉，确认按钮才可用
  const confirmDialog = page.locator('.el-dialog:visible');
  await expect(confirmDialog).toBeVisible({ timeout: 10000 });
  await expect(confirmDialog).toContainText('删除数据表');
  const confirmButton = confirmDialog.getByRole('button', { name: '确认删除', exact: true });
  await expect(confirmButton).toBeDisabled();
  await confirmDialog.locator('.el-checkbox').click();
  await expect(confirmButton).toBeEnabled();

  const deletePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/StudioTable/${tableId}`) && r.request().method() === 'DELETE',
    { timeout: 30000 },
  );
  await confirmButton.click();
  const deleteResponse = await deletePromise;
  expect(deleteResponse.ok(), '删除数据表接口应成功').toBeTruthy();
  await expect(confirmDialog).toBeHidden({ timeout: 20000 });
  await expect(drawer).toBeHidden({ timeout: 20000 });

  // 接口回查：表已不存在；字段已随表级联删除（按编号逐个查询应返回非 0 业务码）
  const tableGone = await rawApi(api, token, 'get', `/api/DataStudio/StudioTable/${tableId}`);
  expect(tableGone.body.code, '数据表应已被删除').not.toBe(0);
  for (const id of columnIds) {
    const gone = await rawApi(api, token, 'get', `/api/DataStudio/StudioColumn/${id}`);
    expect(gone.body.code, `字段 ${id} 应随数据表级联删除`).not.toBe(0);
  }
  // 列表刷新后搜索不到该表
  await searchTable(page, tableName);
  await expect(page.locator('.ds-table tbody tr').filter({ hasText: tableName })).toHaveCount(0);
  tableId = 0;
  columnIds.length = 0;
});
