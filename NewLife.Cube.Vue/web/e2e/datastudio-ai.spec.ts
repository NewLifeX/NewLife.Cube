/**
 * 数据工坊 E2E：AI 工作台（AI 建议 / 生成草稿 / HTML 版本）。
 *
 * 隔离库 AISwitch=false，没有公开插入建议的接口，因此通过标准数据页注册一张 E2E_ 辅助资源
 * 映射 StudioAiSuggestion 物理表，以接口种入 metadata / sql / html / ddl 建议（均可自清）。
 * 覆盖：三页签与空状态；类型/状态筛选；建议详情；四类建议的接受按钮文案；
 * 元数据接受、SQL 接受（写停用查询）、HTML 接受（生成草稿版本）、DDL 审批通过 + 二次确认执行；
 * SQL 驳回（原因必填）与状态落库；AI 未启用生成失败仅单次 toast + 卡片内联错误。
 */
import { test, expect, type APIRequestContext, type Locator, type Page } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';
import {
  adminToken,
  apiData,
  cleanupTable,
  createApiContext,
  createColumn,
  rawApi,
  tryApi,
  type ColumnSeed,
} from './datastudio-helpers';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const targetTableName = `E2E_AiTarget_${stamp}`;
const pageCode = `e2e_ai_${stamp}`;
const pageDisplay = `E2E_AI页_${stamp}`;
const acceptQueryName = `E2E_AiAccept_${stamp}`;
const rejectQueryName = `E2E_AiReject_${stamp}`;
const customCode = `e2e_ai_custom_${stamp}`;
const ddlDbName = `E2E_DdlDb_${stamp}`;
const ddlTableName = `E2E_Ddl_${stamp}`;
const seedResource = `E2E_AiSeed_${stamp}`;
const ddlDir = path.join('C:\\X\\NewLife.Cube', '.tmp', 'datastudio-e2e');
const ddlDbFile = path.join(ddlDir, `E2E_Ddl_${stamp}.db`);
const acceptSql = 'SELECT Id, Provider, Action, Remark FROM OAuthLog ORDER BY Id DESC';
const rejectSql = 'SELECT Id, Provider FROM OAuthLog ORDER BY Id DESC';
const htmlDraft = '<!DOCTYPE html><html><head><meta charset="utf-8"></head><body><h1 id="e2e-ai-html">E2E_AI_HTML_DRAFT</h1></body></html>';

let api: APIRequestContext;
let token: string;
let cubeId = 0;
let targetTableId = 0;
let pageId = 0;
let acceptQueryId = 0;
let rejectQueryId = 0;
let customPageId = 0;
let ddlDbId = 0;
let seedTableId = 0;
const seedColumnIds: number[] = [];
const suggestionIds: number[] = [];
const ids: Record<string, number> = {};

function suggestItem(page: Page, keyword: string): Locator {
  return page.locator('.ds-ai-suggest-item').filter({ hasText: keyword }).first();
}

function detail(page: Page): Locator {
  return page.locator('.ds-ai-detail');
}

function visibleDialog(page: Page): Locator {
  return page.locator('.el-dialog:visible').last();
}

async function pickStatus(page: Page, label: string): Promise<void> {
  await page.locator('.ds-ai-suggest-list .el-select').first().click();
  const option = page.locator('.el-select-dropdown__item:visible', { hasText: label }).first();
  await expect(option).toBeVisible({ timeout: 10000 });
  await option.click();
}

async function seedSuggestion(
  kind: string,
  targetId: number,
  targetName: string,
  resultJson: string,
  prompt: string,
): Promise<number> {
  const row = await apiData<Record<string, unknown>>(api, token, 'post', `/api/DataStudio/Data/${seedResource}`, {
    Kind: kind,
    TargetId: targetId,
    TargetName: targetName,
    ResultJson: resultJson,
    Status: 'Pending',
    Model: 'E2E-Model',
    Prompt: prompt,
    PromptHash: `e2e${stamp}`,
    CreateUserId: 1,
    UpdateUserId: 1,
    CreateUser: '管理员',
    UpdateUser: '管理员',
    CreateTime: '2027-01-01 10:00:00',
    UpdateTime: '2027-01-01 10:00:00',
  });
  const id = Number(row?.Id ?? row?.id);
  expect(id, '种入建议应返回自增主键').toBeGreaterThan(0);
  suggestionIds.push(id);
  return id;
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);
  const databases = await apiData<Array<{ id: number; name: string }>>(api, token, 'get', '/api/DataStudio/StudioDatabase?pageSize=100');
  cubeId = (databases ?? []).find((db) => db.name === 'Cube')!.id;

  // 1) 目标数据表（元数据建议的接受对象），映射 OAuthLog
  const table = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cubeId,
    Name: targetTableName,
    DisplayName: `E2E订单表_${stamp}`,
    TableName: 'OAuthLog',
    Enable: true,
    Sort: 0,
  });
  targetTableId = table.id;
  const cols: ColumnSeed[] = [
    { TableId: targetTableId, Name: 'Id', DisplayName: '编号', DataType: 'Int64', PrimaryKey: true, ShowInList: true, Enable: true, Sort: 1 },
    { TableId: targetTableId, Name: 'Provider', DisplayName: '提供商', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, ShowInSearch: true, Enable: true, Sort: 2 },
    { TableId: targetTableId, Name: 'Action', DisplayName: '操作', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, Enable: true, Sort: 3 },
    { TableId: targetTableId, Name: 'Remark', DisplayName: '备注', DataType: 'String', Length: 500, ShowInList: true, ShowInAddForm: true, ShowInSearch: true, Enable: true, Sort: 4 },
  ];
  for (const col of cols) await createColumn(api, token, col);

  // 2) 页面 + 两条停用查询（SQL 建议目标）
  const page = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: pageCode,
    Name: pageDisplay,
    DisplayName: pageDisplay,
    Kind: 'query',
    Enable: true,
    Sort: 0,
  });
  pageId = page.id;
  const addDisabledQuery = async (name: string, displayName: string): Promise<number> => {
    const q = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioQuery', {
      PageId: pageId,
      DatabaseId: cubeId,
      Name: name,
      DisplayName: displayName,
      Sql: 'SELECT Id FROM OAuthLog',
      Parameters: '[]',
      Fields: '[{"name":"Id","label":"编号","type":"Int64"}]',
      Enable: false,
      Sort: 0,
    });
    return q.id;
  };
  acceptQueryId = await addDisabledQuery(acceptQueryName, 'E2E待接受查询');
  rejectQueryId = await addDisabledQuery(rejectQueryName, 'E2E待驳回查询');

  // 3) 自定义 HTML 页面（HTML 建议接受后在其下创建草稿版本）
  const custom = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: customCode,
    Name: `E2E_AI自定义_${stamp}`,
    DisplayName: `E2E_AI自定义_${stamp}`,
    Kind: 'custom',
    Enable: true,
    Sort: 0,
  });
  customPageId = custom.id;

  // 4) 手工 SQLite 连接（DDL 建议的执行对象，指向本次运行独占的临时 SQLite 文件）
  fs.mkdirSync(ddlDir, { recursive: true });
  fs.writeFileSync(ddlDbFile, Buffer.alloc(0));
  const ddlDb = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioDatabase', {
    Name: ddlDbName,
    DisplayName: `E2E DDL库_${stamp}`,
    IsManual: true,
    DbType: 'SQLite',
    ConnectionString: `${ddlDbFile.replace(/\\/g, '/')};provider=sqlite`,
    Enable: true,
    Sort: 0,
  });
  ddlDbId = ddlDb.id;
  const testResult = await rawApi(api, token, 'post', `/api/DataStudio/StudioDatabase/${ddlDbId}/test`);
  expect(testResult.body.code).toBe(0);
  expect((testResult.body.data as { success?: boolean })?.success, `临时 SQLite 连接应可用: ${JSON.stringify(testResult.body).slice(0, 200)}`).toBe(true);

  // 5) 种子辅助资源：映射 StudioAiSuggestion 物理表，仅用于种入与清理建议行
  const seedTable = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cubeId,
    Name: seedResource,
    DisplayName: `E2E建议种子_${stamp}`,
    TableName: 'StudioAiSuggestion',
    Enable: true,
    Sort: 0,
  });
  seedTableId = seedTable.id;
  const seedColumns: ColumnSeed[] = [
    { TableId: seedTableId, Name: 'Id', DisplayName: '编号', DataType: 'Int32', PrimaryKey: true, ShowInList: true, Enable: true, Sort: 1 },
    { TableId: seedTableId, Name: 'Kind', DisplayName: '类型', DataType: 'String', Length: 20, ShowInList: true, ShowInAddForm: true, Enable: true, Sort: 2 },
    { TableId: seedTableId, Name: 'TargetId', DisplayName: '目标编号', DataType: 'Int32', ShowInAddForm: true, Enable: true, Sort: 3 },
    { TableId: seedTableId, Name: 'TargetName', DisplayName: '目标', DataType: 'String', Length: 100, ShowInList: true, ShowInAddForm: true, Enable: true, Sort: 4 },
    { TableId: seedTableId, Name: 'ResultJson', DisplayName: '结果', DataType: 'String', ShowInAddForm: true, Enable: true, Sort: 5 },
    { TableId: seedTableId, Name: 'Status', DisplayName: '状态', DataType: 'String', Length: 20, ShowInList: true, ShowInAddForm: true, Enable: true, Sort: 6 },
    { TableId: seedTableId, Name: 'Model', DisplayName: '模型', DataType: 'String', Length: 100, ShowInList: true, ShowInAddForm: true, Enable: true, Sort: 7 },
    { TableId: seedTableId, Name: 'Prompt', DisplayName: '提示', DataType: 'String', Length: 2000, ShowInAddForm: true, Enable: true, Sort: 8 },
    { TableId: seedTableId, Name: 'PromptHash', DisplayName: '提示摘要', DataType: 'String', Length: 64, ShowInAddForm: true, Enable: true, Sort: 9 },
    { TableId: seedTableId, Name: 'CreateUser', DisplayName: '创建人', DataType: 'String', Length: 100, ShowInAddForm: true, Enable: true, Sort: 10 },
    { TableId: seedTableId, Name: 'CreateUserId', DisplayName: '创建者', DataType: 'Int32', ShowInAddForm: true, Enable: true, Sort: 11 },
    { TableId: seedTableId, Name: 'UpdateUser', DisplayName: '更新人', DataType: 'String', Length: 100, ShowInAddForm: true, Enable: true, Sort: 12 },
    { TableId: seedTableId, Name: 'UpdateUserId', DisplayName: '更新者', DataType: 'Int32', ShowInAddForm: true, Enable: true, Sort: 13 },
    { TableId: seedTableId, Name: 'CreateTime', DisplayName: '创建时间', DataType: 'DateTime', ShowInAddForm: true, Enable: true, Sort: 14 },
    { TableId: seedTableId, Name: 'UpdateTime', DisplayName: '更新时间', DataType: 'DateTime', ShowInAddForm: true, Enable: true, Sort: 15 },
  ];
  for (const col of seedColumns) seedColumnIds.push(await createColumn(api, token, col));
});

test.afterAll(async () => {
  // 建议行 → 目标数据表（级联字段）→ 查询 → 页面（级联版本）→ 手工 DDL 连接 → 种子资源 → 临时 SQLite 文件
  for (const id of suggestionIds) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${seedResource}/${id}`);
  if (targetTableId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioTable/${targetTableId}`);
  if (acceptQueryId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${acceptQueryId}`);
  if (rejectQueryId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${rejectQueryId}`);
  if (pageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
  if (customPageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${customPageId}`);
  if (ddlDbId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioDatabase/${ddlDbId}`);
  await cleanupTable(api, token, seedTableId, seedColumnIds);
  for (const suffix of ['', '-wal', '-shm', '-journal']) {
    try {
      fs.rmSync(`${ddlDbFile}${suffix}`, { force: true });
    } catch {
      // 忽略清理失败
    }
  }
  await api?.dispose();
});

test('AI 工作台三页签可切换，AI 建议空状态正常', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));

  await page.goto('/DataStudio/Ai');
  await expect(page.locator('.ds-page-title')).toHaveText('AI 工作台', { timeout: 30000 });
  const tabs = page.locator('.ds-ai-tabs .el-tabs__item');
  await expect(tabs).toHaveCount(3);
  expect((await tabs.allInnerTexts()).map((text) => text.trim())).toEqual(['AI 建议', '生成草稿', 'HTML 版本']);

  // 默认 AI 建议：默认状态筛选为待处理，无数据时给出可理解空状态
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
  const listEmpty = page.locator('.ds-ai-list-empty');
  await expect(listEmpty).toBeVisible({ timeout: 20000 });
  await expect(listEmpty).toContainText('没有符合条件的建议');
  // 切到全部状态后展示「暂无生成记录」类空状态
  await pickStatus(page, '全部状态');
  await expect(page.locator('.ds-ai-list-empty')).toContainText('暂无生成记录', { timeout: 20000 });
  await expect(page.locator('.ds-ai-suggest-item')).toHaveCount(0);

  // 生成草稿：4 类草稿卡片与生成按钮
  await tabs.filter({ hasText: '生成草稿' }).click();
  await expect(page.locator('.ds-generate')).toBeVisible({ timeout: 20000 });
  await expect(page.locator('.ds-ai-gen-card')).toHaveCount(4, { timeout: 20000 });
  for (const title of ['元数据建议', 'SQL 草稿', '自定义 HTML 草稿', 'AI 建模 / DDL 草稿']) {
    await expect(page.locator('.ds-ai-gen-title', { hasText: title }).first()).toBeVisible();
  }

  // HTML 版本
  await tabs.filter({ hasText: 'HTML 版本' }).click();
  await expect(page.locator('.ds-version-panel')).toBeVisible({ timeout: 20000 });
  // 切回 AI 建议
  await tabs.filter({ hasText: 'AI 建议' }).click();
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
  expect(pageErrors, `页签切换不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
});

test('建议筛选/详情/按类型接受与驳回（驳回原因必填），DDL 审批后二次确认执行', async ({ page }) => {
  // 种入 5 条 Pending 建议：metadata / sql(接受) / sql(驳回) / html / ddl
  const metadataResult = JSON.stringify({
    table: { displayName: `E2E订单表_AI改名_${stamp}`, description: 'E2E AI 元数据建议' },
    columns: [{ name: 'Remark', displayName: `E2E备注_AI_${stamp}`, description: 'E2E 说明', showInList: true, showInSearch: true }],
  });
  ids.metadata = await seedSuggestion('metadata', targetTableId, targetTableName, metadataResult, 'E2E 元数据建议');
  ids.sqlAccept = await seedSuggestion(
    'sql',
    acceptQueryId,
    `${pageCode}/${acceptQueryName}`,
    JSON.stringify({
      sql: acceptSql,
      parameters: [],
      fields: [
        { name: 'Id', label: '编号', type: 'Int64' },
        { name: 'Provider', label: '提供商', type: 'String' },
        { name: 'Action', label: '操作', type: 'String' },
        { name: 'Remark', label: '备注', type: 'String' },
      ],
      notes: 'E2E 接受流程',
    }),
    'E2E SQL 接受流程',
  );
  ids.sqlReject = await seedSuggestion(
    'sql',
    rejectQueryId,
    `${pageCode}/${rejectQueryName}`,
    JSON.stringify({
      sql: rejectSql,
      parameters: [],
      fields: [
        { name: 'Id', label: '编号', type: 'Int64' },
        { name: 'Provider', label: '提供商', type: 'String' },
      ],
      notes: 'E2E 驳回流程',
    }),
    'E2E SQL 驳回流程',
  );
  ids.html = await seedSuggestion(
    'html',
    customPageId,
    customCode,
    JSON.stringify({ html: htmlDraft, notes: 'E2E HTML 建议' }),
    'E2E HTML 建议流程',
  );
  ids.ddl = await seedSuggestion(
    'ddl',
    ddlDbId,
    ddlTableName,
    JSON.stringify({
      databaseId: ddlDbId,
      databaseName: ddlDbName,
      dbType: 'SQLite',
      tableName: ddlTableName,
      summary: 'E2E DDL 建表测试',
      statements: [`CREATE TABLE ${ddlTableName} (Id INTEGER PRIMARY KEY, Name TEXT)`],
      rollback: [`DROP TABLE ${ddlTableName}`],
    }),
    'E2E DDL 流程',
  );

  await page.goto('/DataStudio/Ai');
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-ai-suggest-item')).toHaveCount(5, { timeout: 30000 });

  // 1) 类型筛选：SQL 只剩 2 条；回到全部 5 条
  await page.locator('.ds-ai-chip').filter({ hasText: /^SQL$/ }).click();
  await expect(page.locator('.ds-ai-suggest-item')).toHaveCount(2, { timeout: 20000 });
  const sqlItems = await page.locator('.ds-ai-suggest-item').allInnerTexts();
  expect(sqlItems.every((text) => text.includes('SQL 草稿'))).toBeTruthy();
  expect(sqlItems.some((text) => text.includes(targetTableName))).toBeFalsy();
  await page.locator('.ds-ai-chip').filter({ hasText: /^全部类型$/ }).click();
  await expect(page.locator('.ds-ai-suggest-item')).toHaveCount(5, { timeout: 20000 });

  // 2) 状态筛选：已接受为空 → 回到待处理
  await pickStatus(page, '已接受');
  await expect(page.locator('.ds-ai-list-empty')).toContainText('没有符合条件的建议', { timeout: 20000 });
  await pickStatus(page, '待处理');
  await expect(page.locator('.ds-ai-suggest-item')).toHaveCount(5, { timeout: 20000 });

  // 3) 元数据建议：详情 + 接受按钮「接受建议」→ 接受后字段展示配置落库
  await suggestItem(page, targetTableName).click();
  let d = detail(page);
  await expect(d.locator('.ds-ai-detail-title')).toHaveText(targetTableName, { timeout: 20000 });
  await expect(d).toContainText('元数据建议');
  await expect(d).toContainText('E2E AI 元数据建议');
  const metaAccept = d.locator('.ds-ai-detail-actions').getByRole('button', { name: '接受建议', exact: true });
  await expect(metaAccept).toBeVisible();
  await metaAccept.click();
  let dialog = visibleDialog(page);
  await expect(dialog).toBeVisible({ timeout: 10000 });
  await expect(dialog.locator('.ds-ai-accept-row')).toHaveCount(1);
  await expect(dialog.locator('.ds-ai-accept-row')).toContainText(`E2E备注_AI_${stamp}`);
  const metaAcceptPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ai/${ids.metadata}/accept`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await dialog.locator('.ds-ai-dialog-footer').getByRole('button', { name: '接受建议', exact: true }).click();
  const metaAcceptResponse = await metaAcceptPromise;
  expect(metaAcceptResponse.ok(), '接受元数据建议接口应成功').toBeTruthy();
  const metaAcceptBody = await metaAcceptResponse.json();
  expect(metaAcceptBody.code, `接受元数据建议业务码: ${JSON.stringify(metaAcceptBody).slice(0, 300)}`).toBe(0);
  expect(metaAcceptBody.data?.status).toBe('Accepted');
  await expect(dialog).toBeHidden({ timeout: 20000 });
  await expect(suggestItem(page, targetTableName)).toContainText('已接受', { timeout: 30000 });
  const metaDone = await apiData<{ status: string }>(api, token, 'get', `/api/DataStudio/Ai/${ids.metadata}`);
  expect(metaDone.status).toBe('Accepted');
  const tableAfterMeta = await apiData<{ displayName: string }>(api, token, 'get', `/api/DataStudio/StudioTable/${targetTableId}`);
  expect(tableAfterMeta.displayName).toBe(`E2E订单表_AI改名_${stamp}`);
  const colsAfterMeta = await apiData<Array<{ name: string; displayName: string }>>(
    api,
    token,
    'get',
    `/api/DataStudio/StudioColumn?TableId=${targetTableId}&pageSize=100`,
  );
  expect(colsAfterMeta.find((c) => c.name === 'Remark')?.displayName).toBe(`E2E备注_AI_${stamp}`);

  // 4) SQL 建议：详情预览 + 接受按钮「接受草稿」→ 写入停用查询
  await suggestItem(page, `${pageCode}/${acceptQueryName}`).click();
  d = detail(page);
  await expect(d.locator('.ds-ai-detail-actions').getByRole('button', { name: '接受草稿', exact: true })).toBeVisible({ timeout: 20000 });
  await expect(d).toContainText('SQL 草稿');
  await expect(d).toContainText('只读查询草稿');
  await d.locator('.ds-ai-detail-actions').getByRole('button', { name: '接受草稿', exact: true }).click();
  dialog = visibleDialog(page);
  await expect(dialog).toBeVisible({ timeout: 10000 });
  await expect(dialog).toContainText('SELECT Id, Provider, Action, Remark FROM OAuthLog');
  const sqlAcceptPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ai/${ids.sqlAccept}/accept`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await dialog.locator('.ds-ai-dialog-footer').getByRole('button', { name: '接受草稿', exact: true }).click();
  const sqlAcceptResponse = await sqlAcceptPromise;
  expect(sqlAcceptResponse.ok(), '接受 SQL 建议接口应成功').toBeTruthy();
  const sqlAcceptBody = await sqlAcceptResponse.json();
  expect(sqlAcceptBody.code, `接受 SQL 建议业务码: ${JSON.stringify(sqlAcceptBody).slice(0, 300)}`).toBe(0);
  expect(sqlAcceptBody.data?.status).toBe('Accepted');
  await expect(dialog).toBeHidden({ timeout: 20000 });
  await expect(suggestItem(page, `${pageCode}/${acceptQueryName}`)).toContainText('已接受', { timeout: 30000 });
  const queryAfterSql = await apiData<{ sql: string; enable: boolean }>(api, token, 'get', `/api/DataStudio/StudioQuery/${acceptQueryId}`);
  expect(queryAfterSql.sql).toBe(acceptSql);
  expect(queryAfterSql.enable, '接受 SQL 草稿不得自动启用查询').toBe(false);

  // 5) HTML 建议：接受按钮「创建草稿版本」→ 在目标页面生成草稿版本
  await suggestItem(page, customCode).click();
  d = detail(page);
  await expect(d.locator('.ds-ai-detail-actions').getByRole('button', { name: '创建草稿版本', exact: true })).toBeVisible({ timeout: 20000 });
  await expect(d).toContainText('HTML 草稿');
  await d.locator('.ds-ai-detail-actions').getByRole('button', { name: '创建草稿版本', exact: true }).click();
  dialog = visibleDialog(page);
  await expect(dialog).toBeVisible({ timeout: 10000 });
  await expect(dialog).toContainText('E2E_AI_HTML_DRAFT');
  const htmlAcceptPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ai/${ids.html}/accept`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await dialog.locator('.ds-ai-dialog-footer').getByRole('button', { name: '创建草稿版本', exact: true }).click();
  const htmlAcceptResponse = await htmlAcceptPromise;
  expect(htmlAcceptResponse.ok(), '接受 HTML 建议接口应成功').toBeTruthy();
  const htmlAcceptBody = await htmlAcceptResponse.json();
  expect(htmlAcceptBody.code, `接受 HTML 建议业务码: ${JSON.stringify(htmlAcceptBody).slice(0, 300)}`).toBe(0);
  expect(htmlAcceptBody.data?.status).toBe('Accepted');
  await expect(dialog).toBeHidden({ timeout: 20000 });
  await expect(suggestItem(page, customCode)).toContainText('已接受', { timeout: 30000 });
  const versionsAfterHtml = await apiData<Array<{ version: number; status: string; content: string }>>(
    api,
    token,
    'get',
    `/api/DataStudio/Html/${customCode}/versions`,
  );
  expect(versionsAfterHtml.length, 'HTML 建议接受后应生成 1 个草稿版本').toBe(1);
  expect(versionsAfterHtml[0].status).toBe('Draft');
  expect(versionsAfterHtml[0].content).toContain('E2E_AI_HTML_DRAFT');

  // 6) DDL 建议：接受按钮「审批通过」→ 状态已接受且出现「执行 DDL」→ 勾选确认后执行成功
  await suggestItem(page, ddlTableName).click();
  d = detail(page);
  await expect(d.locator('.ds-ai-detail-actions').getByRole('button', { name: '审批通过', exact: true })).toBeVisible({ timeout: 20000 });
  await expect(d).toContainText('DDL 草稿');
  await expect(d).toContainText(`CREATE TABLE ${ddlTableName}`);
  await d.locator('.ds-ai-detail-actions').getByRole('button', { name: '审批通过', exact: true }).click();
  dialog = visibleDialog(page);
  await expect(dialog).toBeVisible({ timeout: 10000 });
  await expect(dialog).toContainText('接受只代表审批通过');
  await expect(dialog).toContainText('审批通过');
  const ddlAcceptPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ai/${ids.ddl}/accept`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await dialog.locator('.ds-ai-dialog-footer').getByRole('button', { name: '审批通过', exact: true }).click();
  const ddlAcceptResponse = await ddlAcceptPromise;
  expect(ddlAcceptResponse.ok(), '审批 DDL 建议接口应成功').toBeTruthy();
  const ddlAcceptBody = await ddlAcceptResponse.json();
  expect(ddlAcceptBody.code, `审批 DDL 建议业务码: ${JSON.stringify(ddlAcceptBody).slice(0, 300)}`).toBe(0);
  expect(ddlAcceptBody?.data?.status).toBe('Accepted');
  await expect(dialog).toBeHidden({ timeout: 20000 });
  await expect(suggestItem(page, ddlTableName)).toContainText('已接受', { timeout: 30000 });

  // 详情保留选中（selectedSnapshot）；执行 DDL 按钮出现
  const executeButton = detail(page).locator('.ds-ai-detail-actions').getByRole('button', { name: '执行 DDL', exact: true });
  await expect(executeButton).toBeVisible({ timeout: 20000 });
  await executeButton.click();
  dialog = visibleDialog(page);
  await expect(dialog).toBeVisible({ timeout: 10000 });
  await expect(dialog).toContainText('执行 DDL 到');
  await expect(dialog).toContainText('物理结构变更 · 不可自动撤销');
  const ddlConfirmButton = dialog.locator('.ds-ai-dialog-footer').getByRole('button', { name: '确认执行 DDL', exact: true });
  await expect(ddlConfirmButton).toBeDisabled();
  await dialog.locator('.ds-ai-ddl-check').click();
  await expect(ddlConfirmButton).toBeEnabled();
  const ddlExecutePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ddl/${ids.ddl}/execute`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await ddlConfirmButton.click();
  const ddlExecuteResponse = await ddlExecutePromise;
  const ddlExecuteBody = await ddlExecuteResponse.json();
  expect(ddlExecuteBody.code, `DDL 执行应成功: HTTP ${ddlExecuteResponse.status()} ${JSON.stringify(ddlExecuteBody).slice(0, 300)}`).toBe(0);
  expect(ddlExecuteBody.data?.status, 'DDL 建议状态应变为已执行').toBe('Executed');
  await expect(dialog).toBeHidden({ timeout: 20000 });
  await expect(suggestItem(page, ddlTableName)).toContainText('已执行', { timeout: 30000 });
  const ddlDone = await apiData<{ status: string; backupPath?: string; executedBy?: string }>(api, token, 'get', `/api/DataStudio/Ai/${ids.ddl}`);
  expect(ddlDone.status).toBe('Executed');
  expect(ddlDone.backupPath, '执行前应生成结构备份文件路径').toBeTruthy();

  // 7) 驳回 SQL 建议：原因必填，未填写不发送请求；填写后驳回成功并落库
  await suggestItem(page, `${pageCode}/${rejectQueryName}`).click();
  d = detail(page);
  await expect(d.locator('.ds-ai-detail-actions').getByRole('button', { name: '驳回', exact: true })).toBeVisible({ timeout: 20000 });
  await d.locator('.ds-ai-detail-actions').getByRole('button', { name: '驳回', exact: true }).click();
  dialog = visibleDialog(page);
  await expect(dialog).toBeVisible({ timeout: 10000 });
  await expect(dialog).toContainText('驳回SQL 草稿');
  const rejectConfirm = dialog.locator('.ds-ai-dialog-footer').getByRole('button', { name: '确认驳回', exact: true });
  await rejectConfirm.click();
  await expect(dialog.locator('.ds-ai-draft-error')).toContainText('请填写驳回原因', { timeout: 10000 });
  await expect(dialog).toBeVisible();
  await dialog.locator('textarea').first().fill('E2E 驳回原因');
  const rejectPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ai/${ids.sqlReject}/reject`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await rejectConfirm.click();
  const rejectResponse = await rejectPromise;
  expect(rejectResponse.ok(), '驳回建议接口应成功').toBeTruthy();
  const rejectBody = await rejectResponse.json();
  expect(rejectBody.code, `驳回建议业务码: ${JSON.stringify(rejectBody).slice(0, 300)}`).toBe(0);
  expect(rejectBody.data?.status).toBe('Rejected');
  await expect(dialog).toBeHidden({ timeout: 20000 });
  await expect(suggestItem(page, `${pageCode}/${rejectQueryName}`)).toContainText('已驳回', { timeout: 30000 });
  const rejected = await apiData<{ status: string; remark?: string }>(api, token, 'get', `/api/DataStudio/Ai/${ids.sqlReject}`);
  expect(rejected.status).toBe('Rejected');
  expect(rejected.remark).toContain('E2E 驳回原因');
  // 被驳回的建议不修改查询 B
  const queryB = await apiData<{ sql: string; enable: boolean }>(api, token, 'get', `/api/DataStudio/StudioQuery/${rejectQueryId}`);
  expect(queryB.sql).toBe('SELECT Id FROM OAuthLog');
  expect(queryB.enable).toBe(false);

  // 8) 状态筛选：已驳回只剩该条
  await pickStatus(page, '已驳回');
  await expect(page.locator('.ds-ai-suggest-item')).toHaveCount(1, { timeout: 20000 });
  await expect(page.locator('.ds-ai-suggest-item').first()).toContainText(`${pageCode}/${rejectQueryName}`);
});

test('AI 未启用：生成失败单次错误提示 + 卡片内联错误，页面不崩溃', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));

  await page.goto('/DataStudio/Ai?tab=generate');
  await expect(page.locator('.ds-generate')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-ai-gen-card')).toHaveCount(4, { timeout: 20000 });

  // 等基础数据加载完成（默认选择已就绪，按钮可用）
  const metaCard = page.locator('.ds-ai-gen-card').filter({ has: page.locator('.ds-ai-gen-title', { hasText: '元数据建议' }) }).first();
  const generateButton = metaCard.getByRole('button', { name: '生成元数据建议', exact: true });
  await expect(generateButton).toBeEnabled({ timeout: 20000 });
  // 显式选择本 spec 自建且存续到 afterAll 的目标数据表：
  // 不能依赖自动选中的“第一张表”，否则并行 spec 删除自己的表后会先得到 Table was not found 而不是 AI 未启用。
  const tableSelect = metaCard.locator('.el-select').first();
  await expect(tableSelect).toBeVisible({ timeout: 20000 });
  await tableSelect.click();
  const ourOption = page.locator('.el-select-dropdown__item:visible', { hasText: targetTableName }).first();
  await expect(ourOption, `应能选择本 spec 自建的 ${targetTableName}`).toBeVisible({ timeout: 20000 });
  await ourOption.click();
  await expect(tableSelect).toContainText(targetTableName, { timeout: 10000 });

  const responsePromise = page.waitForResponse(
    (r) => r.url().includes('/api/DataStudio/Ai/metadata') && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await generateButton.click();
  const response = await responsePromise;
  const requestBody = response.request().postDataJSON() as Record<string, unknown>;
  expect(Number(requestBody.tableId ?? requestBody.TableId), '生成请求应指向自建目标数据表').toBe(targetTableId);
  const body = await response.json();
  expect(body.code, `未启用 AI 应返回业务错误: ${JSON.stringify(body).slice(0, 200)}`).not.toBe(0);
  expect(String(body.message)).toContain('AI is not enabled');

  // 统一请求层只弹一次错误 toast（面板把错误保留为卡片内联，不再重复 toast）
  const errorToast = page.locator('.el-message--error', { hasText: /AI is not enabled|AISwitch/ });
  await expect(errorToast).toHaveCount(1, { timeout: 15000 });
  await page.waitForTimeout(250);
  await expect(errorToast, 'AI 未启用生成失败应只出现一次错误 toast').toHaveCount(1);
  await expect(errorToast.first()).toBeVisible();
  // 卡片内联错误展示同一服务端消息
  const inlineError = metaCard.locator('.ds-ai-gen-alert');
  await expect(inlineError).toBeVisible({ timeout: 10000 });
  await expect(inlineError).toContainText('AI is not enabled');

  // 页面未崩溃：四张卡片与三页签仍在，可切回 AI 建议
  await expect(page.locator('.ds-ai-gen-card')).toHaveCount(4);
  await expect(page.locator('.ds-ai-tabs .el-tabs__item')).toHaveCount(3);
  await page.locator('.ds-ai-tabs .el-tabs__item', { hasText: 'AI 建议' }).click();
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
  expect(pageErrors, `AI 生成失败不应产生未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
});
