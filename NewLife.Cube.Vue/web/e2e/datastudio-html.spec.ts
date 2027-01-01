/**
 * 数据工坊 E2E：自定义 HTML 页面版本审批、发布、回滚、驳回、下线与沙箱运行。
 *
 * 覆盖：
 * - AI 工作台「HTML 版本」页签：审批通过 → 发布此版本 → 新建草稿 → 驳回（原因必填）→
 *   第三方已审批版本发布后回滚到旧版本 → 下线页面 → 重新上线；
 * - /p/{code} 独立沙箱与 /DataStudio/Page/{code} 后台壳层沙箱：iframe sandbox=allow-scripts
 *   （且不含 allow-same-origin），静态文本与内联脚本结果可见；
 * - 未审批草稿不能发布（服务端护栏），当前生效版本不变。
 */
import { test, expect, type APIRequestContext, type Locator, type Page } from '@playwright/test';
import { adminToken, apiData, createApiContext } from './datastudio-helpers';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const pageCode = `e2e_custom_${stamp}`;
const pageDisplay = `E2E自定义页_${stamp}`;
const htmlV1 = [
  '<!DOCTYPE html>',
  '<html><head><meta charset="utf-8"><title>E2E v1</title></head>',
  '<body><h1 id="e2e-title">E2E_SANDBOX_OK</h1><p id="e2e-js">E2E_JS_PENDING</p>',
  "<script>document.getElementById('e2e-js').textContent = 'E2E_JS_RAN';</script>",
  '</body></html>',
].join('\n');
const htmlV2 = '<!DOCTYPE html><html><body><h1 id="e2e-v2">E2E_SECOND_DRAFT</h1></body></html>';
const htmlV3 = '<!DOCTYPE html><html><body><h1 id="e2e-v3">E2E_THIRD_PUBLISHED</h1></body></html>';

let api: APIRequestContext;
let token: string;
let pageId = 0;
let v2Id = 0;

function versionRow(page: Page, version: number): Locator {
  return page
    .locator('.ds-ai-version-table-card tbody tr')
    .filter({ has: page.locator('.ds-ai-version-version', { hasText: new RegExp(`^v${version}$`) }) })
    .first();
}

function messageBox(page: Page): Locator {
  return page.locator('.el-message-box:visible').last();
}

/** 打开 AI 工作台 HTML 版本页签并显式选择本次创建的自定义页面 */
async function openVersionsForPage(page: Page): Promise<void> {
  await page.goto('/DataStudio/Ai?tab=versions');
  await expect(page.locator('.ds-page-title')).toHaveText('AI 工作台', { timeout: 30000 });
  await expect(page.locator('.ds-version-panel')).toBeVisible({ timeout: 30000 });
  const select = page.locator('.ds-ai-version-toolbar .el-select').first();
  await expect(select).toBeVisible({ timeout: 20000 });
  await select.click();
  const option = page.locator('.el-select-dropdown__item:visible', { hasText: pageCode }).first();
  await expect(option).toBeVisible({ timeout: 20000 });
  await option.click();
  // 选中后下拉显示「显示名（编码）」，以编码确认页面已切换；随后由调用方等待目标版本行出现
  await expect(select).toContainText(pageCode, { timeout: 10000 });
}

async function runtimeVersion(): Promise<number> {
  const runtime = await apiData<{ version: number; content: string }>(
    api,
    token,
    'get',
    `/api/DataStudio/Html/${pageCode}/runtime`,
  );
  return runtime.version;
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);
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
  expect(draft.version).toBe(1);
  expect(draft.status).toBe('Draft');
});

test.afterAll(async () => {
  if (pageId) {
    // 页面删除会级联清理查询与 HTML 版本（metadata 用例另做专项验证）
    await apiData(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`).catch(() => undefined);
  }
  await api?.dispose();
});

test('HTML 版本：审批/发布/新建草稿/驳回必填/回滚/下线/重新上线，/p 与后台壳层沙箱', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));

  // 1) 工作台 HTML 版本页签：v1 草稿 → 审批通过
  await openVersionsForPage(page);
  const v1 = versionRow(page, 1);
  await expect(v1).toBeVisible({ timeout: 30000 });
  await expect(v1).toContainText('草稿 · 待审批');
  await expect(v1).toContainText('E2E v1 草稿');
  await expect(v1.getByRole('button', { name: '审批通过', exact: true })).toBeVisible();
  await expect(v1.getByRole('button', { name: '驳回', exact: true })).toBeVisible();
  await expect(v1.getByRole('button', { name: '查看', exact: true })).toBeVisible();

  await v1.getByRole('button', { name: '审批通过', exact: true }).click();
  const approveBox = messageBox(page);
  await expect(approveBox).toBeVisible({ timeout: 10000 });
  await expect(approveBox).toContainText('审批通过版本 v1');
  const approveTextarea = approveBox.locator('textarea').first();
  if (await approveTextarea.isVisible().catch(() => false)) await approveTextarea.fill('E2E 审批通过');
  const approvePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/versions/1/approve`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await approveBox.locator('.el-message-box__btns .el-button--primary').click();
  const approveResponse = await approvePromise;
  expect(approveResponse.ok(), '审批接口应成功').toBeTruthy();
  expect((await approveResponse.json())?.data?.status).toBe('Approved');
  await expect(versionRow(page, 1)).toContainText('已审批', { timeout: 30000 });
  await expect(versionRow(page, 1).getByRole('button', { name: '发布此版本', exact: true })).toBeVisible();

  // 2) 发布 v1
  await versionRow(page, 1).getByRole('button', { name: '发布此版本', exact: true }).click();
  const publishBox = messageBox(page);
  await expect(publishBox).toBeVisible({ timeout: 10000 });
  await expect(publishBox).toContainText('发布版本 v1');
  const publishPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/publish`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await publishBox.locator('.el-message-box__btns .el-button--primary').click();
  const publishResponse = await publishPromise;
  expect(publishResponse.ok(), '发布接口应成功').toBeTruthy();
  await expect(versionRow(page, 1)).toContainText('当前发布', { timeout: 30000 });
  await expect(page.locator('.ds-ai-version-state')).toContainText('当前发布版本 v1', { timeout: 30000 });
  expect(await runtimeVersion()).toBe(1);

  // 3) /p/{code} 独立沙箱：仅 allow-scripts、静态文本与内联脚本结果可见
  await page.goto(`/p/${pageCode}`);
  const standaloneFrame = page.locator('.ds-html-host--standalone iframe.ds-html-frame');
  await expect(standaloneFrame).toBeVisible({ timeout: 30000 });
  const sandbox = await standaloneFrame.getAttribute('sandbox');
  expect(sandbox, 'iframe sandbox 必须包含 allow-scripts').toContain('allow-scripts');
  expect(sandbox, '沙箱不得开放同源（allow-same-origin）').not.toContain('allow-same-origin');
  const frame = page.frameLocator('.ds-html-host--standalone iframe.ds-html-frame');
  await expect(frame.locator('#e2e-title')).toHaveText('E2E_SANDBOX_OK', { timeout: 20000 });
  await expect(frame.locator('#e2e-js')).toHaveText('E2E_JS_RAN', { timeout: 20000 });
  await expect(page.locator('body')).not.toContainText('<h1 id="e2e-title">');

  // 4) 后台壳层内的 /DataStudio/Page/{code} 同样运行沙箱，并显示已发布版本
  await page.goto(`/DataStudio/Page/${pageCode}`);
  const hostedFrame = page.locator('.ds-html-host:not(.ds-html-host--standalone) iframe.ds-html-frame');
  await expect(hostedFrame).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-html-title h2')).toHaveText(pageDisplay, { timeout: 20000 });
  await expect(page.locator('.ds-html-subtitle')).toContainText('v1');
  const hosted = page.frameLocator('.ds-html-host:not(.ds-html-host--standalone) iframe.ds-html-frame');
  await expect(hosted.locator('#e2e-title')).toHaveText('E2E_SANDBOX_OK', { timeout: 20000 });
  await expect(hosted.locator('#e2e-js')).toHaveText('E2E_JS_RAN', { timeout: 20000 });

  // 5) 回工作台：UI 新建草稿 v2，再驳回（原因必填）
  await openVersionsForPage(page);
  await expect(versionRow(page, 1)).toBeVisible({ timeout: 30000 });
  await page.locator('.ds-ai-version-toolbar').getByRole('button', { name: '新建草稿', exact: true }).click();
  const draftDialog = page.locator('.el-dialog:visible').last();
  await expect(draftDialog).toBeVisible({ timeout: 10000 });
  await expect(draftDialog).toContainText('新建 HTML 草稿版本');
  await draftDialog.locator('textarea').first().fill(htmlV2);
  const remarkInput = draftDialog.locator('input[placeholder="版本说明"]');
  if (await remarkInput.count()) await remarkInput.fill('E2E v2 草稿');
  const createDraftPromise = page.waitForResponse(
    (r) => r.url().endsWith(`/api/DataStudio/Html/${pageCode}/versions`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await draftDialog.getByRole('button', { name: '保存草稿', exact: true }).click();
  const createDraftResponse = await createDraftPromise;
  expect(createDraftResponse.ok(), '创建草稿接口应成功').toBeTruthy();
  const createdDraft = await createDraftResponse.json();
  expect(createdDraft.data?.version, 'UI 新建草稿版本号应为 2').toBe(2);
  v2Id = createdDraft.data?.id;
  await expect(draftDialog).toBeHidden({ timeout: 20000 });

  const v2 = versionRow(page, 2);
  await expect(v2).toBeVisible({ timeout: 30000 });
  await expect(v2).toContainText('草稿 · 待审批');
  await expect(v2.getByRole('button', { name: '审批通过', exact: true })).toBeVisible();

  await v2.getByRole('button', { name: '驳回', exact: true }).click();
  const rejectBox = messageBox(page);
  await expect(rejectBox).toBeVisible({ timeout: 10000 });
  await expect(rejectBox).toContainText('驳回版本 v2');
  // 原因必填：不填写直接确认 → 校验提示，弹窗不关闭、不发送请求
  await rejectBox.locator('.el-message-box__btns .el-button--primary').click();
  await expect(rejectBox).toContainText('请填写驳回原因', { timeout: 10000 });
  await expect(rejectBox).toBeVisible();
  await rejectBox.locator('textarea').first().fill('E2E 驳回原因');
  const rejectPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/versions/2/reject`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await rejectBox.locator('.el-message-box__btns .el-button--primary').click();
  const rejectResponse = await rejectPromise;
  expect(rejectResponse.ok(), '驳回接口应成功').toBeTruthy();
  await expect(versionRow(page, 2)).toContainText('已驳回', { timeout: 30000 });
  const versionsAfterReject = await apiData<Array<{ version: number; status: string; remark?: string }>>(
    api,
    token,
    'get',
    `/api/DataStudio/Html/${pageCode}/versions`,
  );
  const rejectedV2 = versionsAfterReject.find((v) => v.version === 2)!;
  expect(rejectedV2.status).toBe('Rejected');
  expect(rejectedV2.remark).toContain('E2E 驳回原因');
  expect(await runtimeVersion(), '驳回草稿不影响已发布 v1').toBe(1);

  // 6) 通过接口发布 v3（草稿→审批→发布），验证旧版本出现「回滚到此版本」
  const v3Draft = await apiData<{ id: number; version: number }>(api, token, 'post', `/api/DataStudio/Html/${pageCode}/versions`, {
    Content: htmlV3,
    ActionAllowList: [],
    Remark: 'E2E v3 草稿',
  });
  expect(v3Draft.version).toBe(3);
  await apiData(api, token, 'post', `/api/DataStudio/Html/${pageCode}/versions/3/approve`, { Remark: 'E2E 审批 v3' });
  await apiData(api, token, 'post', `/api/DataStudio/Html/${pageCode}/publish`, { Version: 3 });
  expect(await runtimeVersion()).toBe(3);

  await openVersionsForPage(page);
  await expect(versionRow(page, 3)).toContainText('当前发布', { timeout: 30000 });
  await expect(page.locator('.ds-ai-version-state')).toContainText('当前发布版本 v3', { timeout: 20000 });
  const v1Approved = versionRow(page, 1);
  await expect(v1Approved).toContainText('已审批');
  await v1Approved.getByRole('button', { name: '回滚到此版本', exact: true }).click();
  const rollbackBox = messageBox(page);
  await expect(rollbackBox).toBeVisible({ timeout: 10000 });
  await expect(rollbackBox).toContainText('回滚到版本 v1');
  const rollbackPromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/rollback`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await rollbackBox.locator('.el-message-box__btns .el-button--primary').click();
  const rollbackResponse = await rollbackPromise;
  expect(rollbackResponse.ok(), '回滚接口应成功').toBeTruthy();
  await expect(versionRow(page, 1)).toContainText('当前发布', { timeout: 30000 });
  await expect(versionRow(page, 3).getByRole('button', { name: '发布此版本', exact: true })).toBeVisible({ timeout: 20000 });
  expect(await runtimeVersion(), '回滚后运行时回到 v1').toBe(1);

  // 7) 下线页面：前台不可访问；重新上线后恢复当前发布版本
  await page.locator('.ds-ai-version-toolbar').getByRole('button', { name: '下线页面', exact: true }).click();
  const offlineBox = messageBox(page);
  await expect(offlineBox).toBeVisible({ timeout: 10000 });
  await expect(offlineBox).toContainText('下线页面');
  const offlinePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/offline`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await offlineBox.locator('.el-message-box__btns .el-button--primary').click();
  const offlineResponse = await offlinePromise;
  expect(offlineResponse.ok(), '下线接口应成功').toBeTruthy();
  await expect(page.locator('.ds-ai-version-state')).toContainText('已下线', { timeout: 30000 });
  await expect(page.locator('.ds-ai-version-toolbar').getByRole('button', { name: '重新上线', exact: true })).toBeVisible();

  await page.goto(`/p/${pageCode}`);
  await expect(page.locator('.ds-html-host--standalone')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-html-host--standalone iframe')).toHaveCount(0);
  const offlineText = await page.locator('.ds-html-host--standalone').innerText();
  expect(offlineText.length, '下线后应显示错误或空状态提示').toBeGreaterThan(0);
  await expect(page.locator('.ds-html-host--standalone .el-alert, .ds-html-host--standalone .el-empty')).toBeVisible({ timeout: 20000 });

  await openVersionsForPage(page);
  await expect(page.locator('.ds-ai-version-state')).toContainText('已下线', { timeout: 30000 });
  await page.locator('.ds-ai-version-toolbar').getByRole('button', { name: '重新上线', exact: true }).click();
  const onlineBox = messageBox(page);
  await expect(onlineBox).toBeVisible({ timeout: 10000 });
  await expect(onlineBox).toContainText('重新上线页面');
  const onlinePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Html/${pageCode}/publish`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await onlineBox.locator('.el-message-box__btns .el-button--primary').click();
  const onlineResponse = await onlinePromise;
  expect(onlineResponse.ok(), '重新上线接口应成功').toBeTruthy();
  await expect(page.locator('.ds-ai-version-state')).toContainText('已上线', { timeout: 30000 });
  await expect(page.locator('.ds-ai-version-state')).toContainText('当前发布版本 v1', { timeout: 30000 });
  expect(await runtimeVersion(), '重新上线后仍为当前发布版本 v1').toBe(1);

  expect(pageErrors, `页面不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
});

test('接口版本链路：未审批的草稿不能发布（服务端护栏）', async () => {
  const draft = await apiData<{ version: number }>(api, token, 'post', `/api/DataStudio/Html/${pageCode}/versions`, {
    Content: htmlV2,
    ActionAllowList: [],
    Remark: 'E2E 未审批草稿',
  });
  expect(draft.version).toBeGreaterThanOrEqual(4);
  const res = await api.fetch(`/api/DataStudio/Html/${pageCode}/publish`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    data: { Version: draft.version },
  });
  const body = await res.json().catch(() => ({}));
  // 业务异常可能是 HTTP 409，也可能是 HTTP 200 信封 + 业务码非 0；两者都必须拒绝发布
  expect(
    res.status() === 409 || res.status() >= 400 || (body as { code?: number })?.code !== 0,
    `未审批草稿不应允许发布: HTTP ${res.status()} ${JSON.stringify(body).slice(0, 300)}`,
  ).toBeTruthy();
  expect(await runtimeVersion(), '发布被拒后线上版本仍为 v1').toBe(1);
});
