/**
 * 数据工坊 E2E：自定义 HTML 页面版本、审批、发布、沙箱运行与工作台操作。
 *
 * 链路：接口创建 StudioPage(Kind=custom) + 接口创建 HTML 草稿 v1 →
 * 工作台「页面版本」页签审批通过 → 发布 → 访问 /p/{code} 断言 iframe sandbox=allow-scripts、
 * 内部静态文本与脚本执行结果可见、不泄露旧内容 → 工作台新建草稿 v2 并驳回。
 *
 * 清理：StudioPage 删除后 StudioPageVersion 没有对外删除接口，也没有级联删除，
 * 这里用标准数据页注册一张 E2E_ 前缀的辅助资源映射 DataStudio 自己的版本表，
 * 通过产品自带 Data API 按 PageId 查出并删除本用例创建的版本行，再删辅助资源与页面。
 */
import { test, expect, type APIRequestContext, type Page } from '@playwright/test';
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
const pageCode = `e2e_custom_${stamp}`;
const pageDisplay = `E2E自定义页_${stamp}`;
const cleanupResource = `E2E_VersionClean_${stamp}`;

const htmlV1 = [
  '<!DOCTYPE html>',
  '<html><head><meta charset="utf-8"><title>E2E v1</title></head>',
  '<body><h1 id="e2e-title">E2E_SANDBOX_OK</h1><p id="e2e-js">E2E_JS_PENDING</p>',
  "<script>document.getElementById('e2e-js').textContent = 'E2E_JS_RAN';</script>",
  '</body></html>',
].join('\n');
const htmlV2 = '<!DOCTYPE html><html><body><h1 id="e2e-v2">E2E_SECOND_DRAFT</h1></body></html>';

let api: APIRequestContext;
let token: string;
let pageId = 0;
let cleanupTableId = 0;
const cleanupColumnIds: number[] = [];
let draftV1Id = 0;
let draftV2Id = 0;

/** 工作台定位：AI 建议 / AI 生成 / 页面版本 */
async function openVersionsTab(page: Page): Promise<void> {
  await page.goto('/DataStudio/Ai');
  await expect(page.locator('.ds-workspace')).toBeVisible({ timeout: 30000 });
  await page.locator('.ds-tabs .el-tabs__item', { hasText: '页面版本' }).click();
  await expect(page.locator('.ds-version-panel')).toBeVisible({ timeout: 30000 });
}

/** 选择本次创建的自定义页面（若下拉有多个/默认未选中），并等版本列表加载 */
async function selectVersionPage(page: Page): Promise<void> {
  const select = page.locator('.ds-version-panel .el-select').first();
  await expect(select).toBeVisible({ timeout: 20000 });
  // 打开下拉后等目标选项渲染（页面列表接口返回后选项自动出现），显式选一次避免并行用例干扰
  await select.click();
  const option = page.locator('.el-select-dropdown__item:visible', { hasText: pageCode }).first();
  await expect(option).toBeVisible({ timeout: 20000 });
  await option.click();
  await expect(select).toContainText(pageCode, { timeout: 10000 });
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);

  const databases = await apiData<Array<{ id: number; name: string }>>(api, token, 'get', '/api/DataStudio/StudioDatabase?pageSize=100');
  const cubeDb = (databases ?? []).find((db) => db.name === 'Cube');
  expect(cubeDb, '应存在 Cube 连接').toBeTruthy();

  // 辅助清理资源：映射 StudioPageVersion 物理表，用标准 Data API 删除孤立版本
  const helper = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cubeDb!.id,
    Name: cleanupResource,
    DisplayName: `E2E版本清理_${stamp}`,
    TableName: 'StudioPageVersion',
    Enable: true,
    Sort: 0,
  });
  cleanupTableId = helper.id;
  const helperColumns: ColumnSeed[] = [
    { TableId: cleanupTableId, Name: 'Id', DisplayName: '编号', DataType: 'Int32', PrimaryKey: true, ShowInList: true, Enable: true, Sort: 1 },
    { TableId: cleanupTableId, Name: 'PageId', DisplayName: '页面', DataType: 'Int32', ShowInList: true, ShowInSearch: true, Enable: true, Sort: 2 },
    { TableId: cleanupTableId, Name: 'Version', DisplayName: '版本', DataType: 'Int32', ShowInList: true, Enable: true, Sort: 3 },
  ];
  for (const col of helperColumns) cleanupColumnIds.push(await createColumn(api, token, col));

  // 自定义页面 + 后端版本接口创建草稿 v1
  const page = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: pageCode,
    Name: pageDisplay,
    DisplayName: pageDisplay,
    Kind: 'custom',
    Enable: true,
    Sort: 0,
  });
  pageId = page.id;
  expect(pageId).toBeTruthy();

  const draft = await apiData<{ id: number; version: number; status: string }>(
    api,
    token,
    'post',
    `/api/DataStudio/Html/${pageCode}/versions`,
    { Content: htmlV1, ActionAllowList: [], Remark: 'E2E v1 草稿' },
  );
  draftV1Id = draft.id;
  expect(draft.version, '首个草稿版本号应为 1').toBe(1);
  expect(draft.status).toBe('Draft');
});

test.afterAll(async () => {
  // 先删本页所有版本行（含 UI 创建的 v2），再删页面，最后删辅助资源
  try {
    const rows = await apiData<Array<Record<string, unknown>>>(
      api,
      token,
      'get',
      `/api/DataStudio/Data/${cleanupResource}?PageId=${pageId}&pageSize=100`,
    );
    for (const row of rows ?? []) {
      const id = row.Id ?? row.id;
      if (id !== undefined && id !== null) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${cleanupResource}/${id}`);
    }
  } catch {
    // 清理失败不掩盖断言失败；残留见报告
  }
  if (draftV1Id) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${cleanupResource}/${draftV1Id}`);
  if (draftV2Id) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${cleanupResource}/${draftV2Id}`);
  if (pageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
  await cleanupTable(api, token, cleanupTableId, cleanupColumnIds);
  await api?.dispose();
});

test('工作台页面版本：审批草稿、发布，/p/{code} 沙箱运行；新建草稿并驳回', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));

  // 1) 工作台「页面版本」看到后端接口创建的 v1 草稿
  await openVersionsTab(page);
  await selectVersionPage(page);
  const rows = page.locator('.ds-version-panel tbody tr');
  const draftRow = rows.filter({ hasText: '草稿' }).filter({ hasText: /v1\b/ }).first();
  await expect(draftRow).toBeVisible({ timeout: 30000 });
  await expect(draftRow).toContainText('E2E v1 草稿');
  await expect(draftRow.getByRole('button', { name: '审批', exact: true })).toBeVisible();
  await expect(draftRow.getByRole('button', { name: '驳回', exact: true })).toBeVisible();

  // 2) 审批通过：弹窗输入备注 → 接口 approve → 状态变为已审批
  await draftRow.getByRole('button', { name: '审批', exact: true }).click();
  const approveBox = page.locator('.el-message-box:visible');
  await expect(approveBox).toBeVisible({ timeout: 10000 });
  const approveInput = approveBox.locator('textarea').first();
  if (await approveInput.isVisible().catch(() => false)) await approveInput.fill('E2E 审批通过');
  const approveResponsePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/versions/1/approve`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await approveBox.locator('.el-message-box__btns .el-button--primary').click();
  const approveResponse = await approveResponsePromise;
  expect(approveResponse.ok(), '审批接口应成功').toBeTruthy();
  expect((await approveResponse.json())?.data?.status).toBe('Approved');

  const approvedRow = rows.filter({ hasText: '已审批' }).filter({ hasText: /v1\b/ }).first();
  await expect(approvedRow).toBeVisible({ timeout: 30000 });
  await expect(approvedRow.getByRole('button', { name: '发布', exact: true })).toBeVisible();

  // 3) 发布：确认弹窗 → 接口 publish → 列表显示已发布
  await approvedRow.getByRole('button', { name: '发布', exact: true }).click();
  const publishBox = page.locator('.el-message-box:visible');
  await expect(publishBox).toBeVisible({ timeout: 10000 });
  const publishResponsePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/publish`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await publishBox.locator('.el-message-box__btns .el-button--primary').click();
  const publishResponse = await publishResponsePromise;
  expect(publishResponse.ok(), '发布接口应成功').toBeTruthy();
  await expect(page.locator('.ds-version-panel .el-tag', { hasText: '已发布版本：1' })).toBeVisible({ timeout: 30000 });
  await expect(rows.filter({ hasText: /v1\b/ }).filter({ hasText: '已发布' }).first()).toBeVisible({ timeout: 30000 });

  // 4) 运行时接口只返回已发布的 v1 内容
  const runtime = await apiData<{ code: string; version: number; content: string; actionAllowList: string[] }>(
    api,
    token,
    'get',
    `/api/DataStudio/Html/${pageCode}/runtime`,
  );
  expect(runtime.version).toBe(1);
  expect(runtime.content).toContain('E2E_SANDBOX_OK');
  expect(runtime.actionAllowList).toEqual([]);

  // 5) 独立路由 /p/{code}：iframe 可见、sandbox 仅 allow-scripts、内部文本与脚本结果可见
  await page.goto(`/p/${pageCode}`);
  const standaloneFrame = page.locator('.ds-html-host--standalone iframe.ds-html-frame');
  await expect(standaloneFrame).toBeVisible({ timeout: 30000 });
  const sandbox = await standaloneFrame.getAttribute('sandbox');
  expect(sandbox, 'iframe sandbox 必须包含 allow-scripts').toContain('allow-scripts');
  expect(sandbox, '沙箱不得开放同源（allow-same-origin）').not.toContain('allow-same-origin');
  const frame = page.frameLocator('.ds-html-host--standalone iframe.ds-html-frame');
  await expect(frame.locator('#e2e-title')).toHaveText('E2E_SANDBOX_OK', { timeout: 20000 });
  await expect(frame.locator('#e2e-js')).toHaveText('E2E_JS_RAN', { timeout: 20000 });
  // 页面外壳不应以纯文本形式直接展示 HTML 源码
  await expect(page.locator('body')).not.toContainText('<h1 id="e2e-title">');

  // 6) 后台壳层内的 /DataStudio/Page/{code} 同样运行自定义页
  await page.goto(`/DataStudio/Page/${pageCode}`);
  const hostedFrame = page.locator('.ds-html-host:not(.ds-html-host--standalone) iframe.ds-html-frame');
  await expect(hostedFrame).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-html-header h2')).toHaveText(pageDisplay, { timeout: 20000 });
  await expect(page.locator('.ds-html-subtitle')).toContainText('v1');
  const hosted = page.frameLocator('.ds-html-host:not(.ds-html-host--standalone) iframe.ds-html-frame');
  await expect(hosted.locator('#e2e-title')).toHaveText('E2E_SANDBOX_OK', { timeout: 20000 });
  await expect(hosted.locator('#e2e-js')).toHaveText('E2E_JS_RAN', { timeout: 20000 });

  // 7) 回工作台，通过 UI 新建草稿 v2 并驳回
  await openVersionsTab(page);
  await selectVersionPage(page);
  await expect(page.locator('.ds-version-panel tbody tr').filter({ hasText: /v1\b/ }).first()).toBeVisible({ timeout: 30000 });

  await page.getByRole('button', { name: '新建草稿', exact: true }).click();
  const draftDialog = page.locator('.el-dialog:visible');
  await expect(draftDialog).toContainText('新建 HTML 草稿版本', { timeout: 10000 });
  const htmlInput = draftDialog.locator('textarea').first();
  await htmlInput.fill(htmlV2);
  const remarkInput = draftDialog.locator('input[placeholder="版本说明"]');
  if (await remarkInput.count()) await remarkInput.fill('E2E v2 草稿');
  const createDraftResponsePromise = page.waitForResponse(
    (r) => r.url().endsWith(`/api/DataStudio/Html/${pageCode}/versions`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await draftDialog.getByRole('button', { name: '保存草稿', exact: true }).click();
  const createDraftResponse = await createDraftResponsePromise;
  expect(createDraftResponse.ok(), '创建草稿接口应成功').toBeTruthy();
  const createdBody = await createDraftResponse.json();
  draftV2Id = createdBody?.data?.id;
  expect(createdBody?.data?.version, 'UI 新建草稿版本号应为 2').toBe(2);
  await expect(draftDialog).toBeHidden({ timeout: 20000 });

  const v2Row = page.locator('.ds-version-panel tbody tr').filter({ hasText: /v2\b/ }).filter({ hasText: '草稿' }).first();
  await expect(v2Row).toBeVisible({ timeout: 30000 });
  await v2Row.getByRole('button', { name: '驳回', exact: true }).click();
  const rejectBox = page.locator('.el-message-box:visible');
  await expect(rejectBox).toBeVisible({ timeout: 10000 });
  const rejectInput = rejectBox.locator('textarea').first();
  if (await rejectInput.isVisible().catch(() => false)) await rejectInput.fill('E2E 驳回原因');
  const rejectResponsePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/versions/2/reject`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await rejectBox.locator('.el-message-box__btns .el-button--primary').click();
  const rejectResponse = await rejectResponsePromise;
  expect(rejectResponse.ok(), '驳回接口应成功').toBeTruthy();
  await expect(page.locator('.ds-version-panel tbody tr').filter({ hasText: /v2\b/ }).filter({ hasText: '已驳回' }).first()).toBeVisible({
    timeout: 30000,
  });
  // 驳回的 v2 不会出现在运行时（仍是 v1）
  const runtimeAfter = await apiData<{ version: number }>(api, token, 'get', `/api/DataStudio/Html/${pageCode}/runtime`);
  expect(runtimeAfter.version).toBe(1);

  // 版本审批/发布后及整个工作台操作过程中不应有未捕获异常
  expect(pageErrors, `页面不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
});

test('接口版本链路：未审批的草稿不能发布（服务端护栏）', async () => {
  // 直接通过后端接口再建一个临时草稿，校验 Draft 不能被发布，然后通过页面删除前确认服务端返回 409
  const draft = await apiData<{ version: number }>(api, token, 'post', `/api/DataStudio/Html/${pageCode}/versions`, {
    Content: htmlV2,
    ActionAllowList: [],
    Remark: 'E2E 未审批草稿',
  });
  expect(draft.version).toBeGreaterThanOrEqual(3);
  const result = await (async () => {
    const res = await api.fetch(`/api/DataStudio/Html/${pageCode}/publish`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      data: { Version: draft.version },
    });
    return { status: res.status(), body: await res.json() };
  })();
  // 业务异常可能以 HTTP 200 + code 非 0 返回，也可能直接 409；两种都必须拒绝发布且不改变已发布版本
  expect(result.status === 409 || (result.body as { code?: number })?.code !== 0, `未审批草稿不应允许发布: ${JSON.stringify(result).slice(0, 300)}`).toBeTruthy();
  const runtime = await apiData<{ version: number }>(api, token, 'get', `/api/DataStudio/Html/${pageCode}/runtime`);
  expect(runtime.version, '发布被拒后线上版本仍为 v1').toBe(1);
  // 清理该草稿行（避免 afterAll 因版本号>2 漏删）：通过辅助资源按 PageId 统一清理即可，此处不单独删除
});
