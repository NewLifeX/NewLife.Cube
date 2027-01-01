/**
 * 数据工坊 E2E：数据工坊工作台（AI 建议 / AI 生成 / 页面版本）与 AI 建议人工处理。
 *
 * 隔离库未开启 AI（AISwitch=false），因此：
 * - 通过产品自带的标准数据页 API 注册一张 E2E_ 辅助资源映射 DataStudio 自己的建议表，
 *   以接口方式种入两条 Pending 的 SQL 建议（目标为两条停用的 E2E 查询），验证列表展示、接受、驳回真实落库；
 * - 在「AI 生成」页签真实选择数据表并点击生成，断言接口返回 AI 未启用错误、界面出现明确提示且不崩溃。
 *
 * 清理：建议行、页面、查询、辅助资源在 afterAll 按依赖顺序删除。
 */
import { test, expect, type APIRequestContext } from '@playwright/test';
import {
  adminToken,
  apiData,
  cleanupTable,
  createApiContext,
  createColumn,
  tryApi,
  type ColumnSeed,
} from './datastudio-helpers';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const pageCode = `e2e_ai_${stamp}`;
const pageDisplay = `E2E_AI页_${stamp}`;
const queryAName = `E2E_Q_Accept_${stamp}`;
const queryBName = `E2E_Q_Reject_${stamp}`;
const seedResource = `E2E_AiSeed_${stamp}`;

const acceptSql = 'SELECT Id, Provider, Action, Remark FROM OAuthLog ORDER BY Id DESC';
const rejectSql = 'SELECT Id, Provider FROM OAuthLog ORDER BY Id DESC';
const acceptResult = JSON.stringify({
  sql: acceptSql,
  parameters: [],
  fields: [
    { name: 'Id', label: '编号', type: 'Int64' },
    { name: 'Provider', label: '提供商', type: 'String' },
    { name: 'Action', label: '操作', type: 'String' },
    { name: 'Remark', label: '备注', type: 'String' },
  ],
  notes: 'E2E 接受流程',
});
const rejectResult = JSON.stringify({
  sql: rejectSql,
  parameters: [],
  fields: [
    { name: 'Id', label: '编号', type: 'Int64' },
    { name: 'Provider', label: '提供商', type: 'String' },
  ],
  notes: 'E2E 驳回流程',
});

let api: APIRequestContext;
let token: string;
let pageId = 0;
let queryAId = 0;
let queryBId = 0;
let seedTableId = 0;
const seedColumnIds: number[] = [];
const suggestionIds: number[] = [];

/** 种入一条 Pending 的 SQL 建议（标准数据页接口，落库到 DataStudio 建议表） */
async function seedSuggestion(targetId: number, targetName: string, resultJson: string): Promise<number> {
  const row = await apiData<Record<string, unknown>>(api, token, 'post', `/api/DataStudio/Data/${seedResource}`, {
    Kind: 'sql',
    TargetId: targetId,
    TargetName: targetName,
    ResultJson: resultJson,
    Status: 'Pending',
    Model: 'E2E-Model',
    Prompt: 'E2E prompt',
    PromptHash: `e2e${stamp}`,
    CreateUserId: 1,
    UpdateUserId: 1,
    CreateUser: '管理员',
    UpdateUser: '管理员',
    CreateTime: '2027-01-01 10:00:00',
    UpdateTime: '2027-01-01 10:00:00',
  });
  const id = Number(row?.Id ?? row?.id);
  expect(id, '种入建议后应返回自增主键').toBeGreaterThan(0);
  suggestionIds.push(id);
  return id;
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);

  const databases = await apiData<Array<{ id: number; name: string }>>(api, token, 'get', '/api/DataStudio/StudioDatabase?pageSize=100');
  const cubeDb = (databases ?? []).find((db) => db.name === 'Cube');
  expect(cubeDb, '应存在 Cube 连接').toBeTruthy();

  // 辅助种子资源：映射 StudioAiSuggestion 物理表，仅用于本 E2E 种入建议行并在最后删除
  const seedTable = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cubeDb!.id,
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

  // 目标页面与两条「停用」查询（接受 SQL 草稿只写停用查询，不会自动启用或发布）
  const page = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: pageCode,
    Name: pageDisplay,
    DisplayName: pageDisplay,
    Kind: 'query',
    Enable: true,
    Sort: 0,
  });
  pageId = page.id;

  const createDisabledQuery = async (name: string, displayName: string): Promise<number> => {
    const q = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioQuery', {
      PageId: pageId,
      DatabaseId: cubeDb!.id,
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
  queryAId = await createDisabledQuery(queryAName, 'E2E待接受查询');
  queryBId = await createDisabledQuery(queryBName, 'E2E待驳回查询');
});

test.afterAll(async () => {
  // 建议行 → 查询 → 页面 → 种子字段/表
  for (const id of suggestionIds) {
    await tryApi(api, token, 'delete', `/api/DataStudio/Data/${seedResource}/${id}`);
  }
  if (queryAId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${queryAId}`);
  if (queryBId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${queryBId}`);
  if (pageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
  await cleanupTable(api, token, seedTableId, seedColumnIds);
  await api?.dispose();
});

test('工作台三页签可切换，AI 建议空状态为「暂无生成记录」', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));

  await page.goto('/DataStudio/Ai');
  await expect(page.locator('.ds-workspace')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-workspace-header h2')).toHaveText('数据工坊工作台');

  const tabs = page.locator('.ds-tabs .el-tabs__item');
  await expect(tabs).toHaveCount(3);
  expect((await tabs.allInnerTexts()).map((text) => text.trim())).toEqual(['AI 建议', 'AI 生成', '页面版本']);

  // 默认 AI 建议：空状态
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
  const empty = page.locator('.ds-ai-panel .el-table__empty-text');
  await expect(empty).toHaveText('暂无生成记录', { timeout: 20000 });
  await expect(page.locator('.ds-ai-panel .ds-pager .el-pagination')).toBeVisible();

  // 切到 AI 生成：四类生成卡片与元数据入口可见
  await page.locator('.ds-tabs .el-tabs__item', { hasText: 'AI 生成' }).click();
  await expect(page.locator('.ds-generate')).toBeVisible({ timeout: 20000 });
  await expect(page.locator('.ds-generate .el-card').first()).toContainText('元数据建议');
  expect(await page.locator('.ds-generate .el-card').count()).toBeGreaterThanOrEqual(5);

  // 切到页面版本：面板可见
  await page.locator('.ds-tabs .el-tabs__item', { hasText: '页面版本' }).click();
  await expect(page.locator('.ds-version-panel')).toBeVisible({ timeout: 20000 });

  // 切回 AI 建议
  await page.locator('.ds-tabs .el-tabs__item', { hasText: 'AI 建议' }).click();
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
  expect(pageErrors, `页签切换不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
});

test('AI 建议列表展示类型/目标/状态，接受写入停用查询，驳回记录原因', async ({ page }) => {
  // 种入两条 Pending 建议
  const acceptTarget = `${pageCode}/${queryAName}`;
  const rejectTarget = `${pageCode}/${queryBName}`;
  const acceptId = await seedSuggestion(queryAId, acceptTarget, acceptResult);
  const rejectId = await seedSuggestion(queryBId, rejectTarget, rejectResult);

  await page.goto('/DataStudio/Ai');
  await expect(page.locator('.ds-workspace')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });

  const rows = page.locator('.ds-ai-panel tbody tr');
  const acceptRow = rows.filter({ hasText: acceptTarget }).first();
  const rejectRow = rows.filter({ hasText: rejectTarget }).first();
  await expect(acceptRow).toBeVisible({ timeout: 30000 });
  await expect(rejectRow).toBeVisible({ timeout: 20000 });

  // 列表展示类型/目标/状态/模型
  await expect(acceptRow).toContainText('SQL 草稿');
  await expect(acceptRow).toContainText('待处理');
  await expect(acceptRow).toContainText('E2E-Model');
  await expect(rejectRow).toContainText('SQL 草稿');
  await expect(rejectRow).toContainText('待处理');

  // 配额标签存在（非空）
  const quotaTag = page.locator('.ds-ai-panel .ds-toolbar .el-tag').first();
  await expect(quotaTag).toBeVisible();
  expect((await quotaTag.innerText()).trim().length).toBeGreaterThan(0);

  // 接受：打开预览弹窗，确认后接口成功、状态已接受、查询 SQL 被写入但仍保持停用
  await acceptRow.getByRole('button', { name: '接受', exact: true }).click();
  const acceptDialog = page.locator('.el-dialog:visible');
  await expect(acceptDialog).toBeVisible({ timeout: 10000 });
  await expect(acceptDialog).toContainText(`接受SQL 草稿 #${acceptId}`);
  await expect(acceptDialog.locator('.ds-pre').first()).toContainText('SELECT Id, Provider, Action, Remark FROM OAuthLog');
  const acceptResponsePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ai/${acceptId}/accept`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await acceptDialog.getByRole('button', { name: '确认接受', exact: true }).click();
  const acceptResponse = await acceptResponsePromise;
  expect(acceptResponse.ok(), '接受建议接口应成功').toBeTruthy();
  await expect(acceptDialog).toBeHidden({ timeout: 20000 });
  await expect(rows.filter({ hasText: acceptTarget }).first()).toContainText('已接受', { timeout: 30000 });
  await expect(rows.filter({ hasText: rejectTarget }).first()).toContainText('待处理');

  // 回查接口：建议状态 Accepted；查询 SQL 已写入且 enable 仍为 false
  const accepted = await apiData<{ status: string; reviewedBy: string }>(api, token, 'get', `/api/DataStudio/Ai/${acceptId}`);
  expect(accepted.status).toBe('Accepted');
  expect(accepted.reviewedBy).toBeTruthy();
  const queryA = await apiData<{ sql: string; enable: boolean }>(api, token, 'get', `/api/DataStudio/StudioQuery/${queryAId}`);
  expect(queryA.sql).toBe(acceptSql);
  expect(queryA.enable, '接受 SQL 草稿不得自动启用查询').toBe(false);

  // 驳回：弹窗填写原因 → 确认 → 状态已驳回、原因落库
  await rejectRow.getByRole('button', { name: '驳回', exact: true }).click();
  const rejectDialog = page.locator('.el-dialog:visible');
  await expect(rejectDialog).toBeVisible({ timeout: 10000 });
  await expect(rejectDialog).toContainText('驳回建议');
  await rejectDialog.locator('textarea').first().fill('E2E 驳回原因');
  const rejectResponsePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Ai/${rejectId}/reject`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await rejectDialog.getByRole('button', { name: '确认驳回', exact: true }).click();
  const rejectResponse = await rejectResponsePromise;
  expect(rejectResponse.ok(), '驳回建议接口应成功').toBeTruthy();
  await expect(rejectDialog).toBeHidden({ timeout: 20000 });
  await expect(rows.filter({ hasText: rejectTarget }).first()).toContainText('已驳回', { timeout: 30000 });

  const rejected = await apiData<{ status: string; remark: string }>(api, token, 'get', `/api/DataStudio/Ai/${rejectId}`);
  expect(rejected.status).toBe('Rejected');
  expect(rejected.remark).toContain('E2E 驳回原因');
  // 被驳回的建议不会修改查询 B 的 SQL
  const queryB = await apiData<{ sql: string; enable: boolean }>(api, token, 'get', `/api/DataStudio/StudioQuery/${queryBId}`);
  expect(queryB.sql).toBe('SELECT Id FROM OAuthLog');
  expect(queryB.enable).toBe(false);
});

test('AI 生成：未配置 AI 时点击生成出现明确错误提示且页面不崩溃', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));

  await page.goto('/DataStudio/Ai');
  await expect(page.locator('.ds-workspace')).toBeVisible({ timeout: 30000 });
  await page.locator('.ds-tabs .el-tabs__item', { hasText: 'AI 生成' }).click();
  await expect(page.locator('.ds-generate')).toBeVisible({ timeout: 20000 });

  // 等「元数据建议」卡片的数据表下拉加载完成，选择本用例的 E2E 辅助表
  const tableSelect = page.locator('.ds-generate .el-card').first().locator('.el-select').first();
  await expect(tableSelect).toBeVisible({ timeout: 20000 });
  await tableSelect.click();
  const option = page.locator('.el-select-dropdown__item:visible', { hasText: seedResource }).first();
  await expect(option).toBeVisible({ timeout: 20000 });
  await option.click();

  const metadataResponsePromise = page.waitForResponse(
    (r) => r.url().includes('/api/DataStudio/Ai/metadata') && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await page.getByRole('button', { name: '生成元数据建议', exact: true }).click();
  const metadataResponse = await metadataResponsePromise;
  const metadataBody = await metadataResponse.json();
  // 服务端约定：未启用 AI 时业务码 400 + 明确消息
  expect(metadataBody.code, `未启用 AI 应返回业务错误: ${JSON.stringify(metadataBody).slice(0, 200)}`).not.toBe(0);
  expect(String(metadataBody.message)).toContain('AI is not enabled');

  // 界面出现明确的服务端错误提示（统一请求层与面板各自提示，至少一条含该消息）
  const errorToast = page.locator('.el-message--error', { hasText: /AI is not enabled|AISwitch/ }).first();
  await expect(errorToast).toBeVisible({ timeout: 20000 });

  // 页面未崩溃：生成面板、页码签仍在，可切回 AI 建议
  await expect(page.locator('.ds-generate')).toBeVisible();
  await expect(page.locator('.ds-tabs .el-tabs__item')).toHaveCount(3);
  await page.locator('.ds-tabs .el-tabs__item', { hasText: 'AI 建议' }).click();
  await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
  await expect(page.locator('.ds-ai-panel tbody tr').filter({ hasText: `${pageCode}/${queryBName}` }).first()).toContainText('已驳回', {
    timeout: 20000,
  });
  expect(pageErrors, `AI 生成失败不应产生未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
});
