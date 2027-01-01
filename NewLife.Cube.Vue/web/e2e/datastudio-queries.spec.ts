/**
 * 数据工坊 E2E：查询与看板工作区。
 *
 * 覆盖：
 * - 页面列表类型筛选（全部/标准查询页/数据看板/自定义 HTML）与关键字搜索；
 * - 选中自建 E2E 看板查看查询标签、只读 SQL 代码块、字段白名单与参数声明（不依赖 demo_ 种子数据）；
 * - 自定义 HTML 页面显示已发布版本与待审批草稿数，可跳转 AI 工作台 HTML 版本页签；
 * - 复制路由写入剪贴板并提示；
 * - 通过 UI 新建 E2E 页面与默认停用查询、非法 SQL 报错（不保存）、编辑查询/页面、删除查询/页面。
 */
import { test, expect, type APIRequestContext, type Locator, type Page } from '@playwright/test';
import { adminToken, apiData, createApiContext, createColumn, rawApi, tryApi, pollUntil, type ColumnSeed } from './datastudio-helpers';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const pageCode = `e2e_q_${stamp}`;
const pageDisplay = `E2E查询看板_${stamp}`;
const summaryQueryName = `E2E_Summary_${stamp}`;
const paramQueryName = `E2E_Param_${stamp}`;
const plainPageCode = `e2e_plain_${stamp}`;
const plainPageDisplay = `E2E普通查询页_${stamp}`;
const customCode = `e2e_c_${stamp}`;
const customDisplay = `E2E自定义页_${stamp}`;
const uiPageCode = `e2e_ui_${stamp}`;
const uiPageName = `E2E_UI页_${stamp}`;
const uiQueryName = `E2E_UIQ_${stamp}`;
const badQueryName = `E2E_BadSql_${stamp}`;
const summarySql = 'SELECT Provider, COUNT(1) AS Total FROM OAuthLog GROUP BY Provider ORDER BY Total DESC';
const paramSql = 'SELECT Id, Provider, Remark FROM OAuthLog WHERE Provider = @Provider ORDER BY Id DESC';

let api: APIRequestContext;
let token: string;
let cubeId = 0;
let pageId = 0;
let plainPageId = 0;
let customPageId = 0;
let uiPageId = 0;
let uiQueryId = 0;

function dialogOn(page: Page): Locator {
  return page.locator('.el-dialog:visible').last();
}

function formItem(dialog: Locator, label: string): Locator {
  return dialog
    .locator('.el-form-item')
    .filter({ has: dialog.page().locator('.el-form-item__label', { hasText: label }) })
    .first();
}

function pageItem(page: Page, keyword: string): Locator {
  return page.locator('.query-page-item').filter({ hasText: keyword }).first();
}

async function pickSelectOption(page: Page, select: Locator, optionText: string): Promise<void> {
  await select.click();
  const option = page.locator('.el-select-dropdown__item:visible', { hasText: optionText }).first();
  await expect(option).toBeVisible({ timeout: 10000 });
  await option.click();
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);
  const databases = await apiData<Array<{ id: number; name: string }>>(api, token, 'get', '/api/DataStudio/StudioDatabase?pageSize=100');
  cubeId = (databases ?? []).find((db) => db.name === 'Cube')!.id;
  expect(cubeId).toBeTruthy();

  // 看板页面 + 两条只读查询（一条汇总、一条带参数声明）
  const page = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: pageCode,
    Name: pageDisplay,
    DisplayName: pageDisplay,
    Kind: 'dashboard',
    Layout: JSON.stringify({ widgets: [{ query: summaryQueryName, type: 'table', title: 'E2E 汇总', span: 24 }] }),
    Enable: true,
    Sort: 0,
  });
  pageId = page.id;
  await apiData(api, token, 'post', '/api/DataStudio/StudioQuery', {
    PageId: pageId,
    DatabaseId: cubeId,
    Name: summaryQueryName,
    DisplayName: 'E2E 汇总查询',
    Sql: summarySql,
    Parameters: '[]',
    Fields: JSON.stringify([
      { name: 'Provider', label: '提供商', type: 'String' },
      { name: 'Total', label: '数量', type: 'Int64' },
    ]),
    Enable: true,
    Sort: 1,
  });
  await apiData(api, token, 'post', '/api/DataStudio/StudioQuery', {
    PageId: pageId,
    DatabaseId: cubeId,
    Name: paramQueryName,
    DisplayName: 'E2E 参数查询',
    Sql: paramSql,
    Parameters: JSON.stringify([{ name: 'Provider', label: '提供商筛选', type: 'String', required: false }]),
    Fields: JSON.stringify([
      { name: 'Id', label: '编号', type: 'Int64' },
      { name: 'Provider', label: '提供商', type: 'String' },
      { name: 'Remark', label: '备注', type: 'String' },
    ]),
    Enable: true,
    Sort: 2,
  });

  // 标准查询页（无查询）：用于验证类型筛选与按编码搜索
  const plain = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: plainPageCode,
    Name: plainPageDisplay,
    DisplayName: plainPageDisplay,
    Kind: 'query',
    Enable: true,
    Sort: 0,
  });
  plainPageId = plain.id;

  // 自定义 HTML 页面：发布 v1，同时留一个 v2 草稿待审批
  const custom = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: customCode,
    Name: customDisplay,
    DisplayName: customDisplay,
    Kind: 'custom',
    Enable: true,
    Sort: 0,
  });
  customPageId = custom.id;
  await apiData<{ version: number }>(api, token, 'post', `/api/DataStudio/Html/${customCode}/versions`, {
    Content: '<!DOCTYPE html><html><body><p>E2E_QUERY_VERSION_V1</p></body></html>',
    ActionAllowList: [],
    Remark: 'E2E 已发布版本',
  });
  await apiData(api, token, 'post', `/api/DataStudio/Html/${customCode}/versions/1/approve`, { Remark: 'E2E 审批' });
  await apiData(api, token, 'post', `/api/DataStudio/Html/${customCode}/publish`, { Version: 1 });
  await apiData<{ version: number }>(api, token, 'post', `/api/DataStudio/Html/${customCode}/versions`, {
    Content: '<!DOCTYPE html><html><body><p>E2E_QUERY_VERSION_DRAFT</p></body></html>',
    ActionAllowList: [],
    Remark: 'E2E 待审批草稿',
  });
});

test.afterAll(async () => {
  if (uiQueryId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${uiQueryId}`);
  if (uiPageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${uiPageId}`);
  if (pageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
  if (plainPageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${plainPageId}`);
  if (customPageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${customPageId}`);
  await api?.dispose();
});

test('列表类型筛选/搜索；查询详情（只读 SQL、参数、字段白名单）；自定义 HTML 版本条与跳转；复制路由', async ({ page }) => {
  await page.context().grantPermissions(['clipboard-read', 'clipboard-write']).catch(() => undefined);
  await page.goto('/DataStudio/StudioPage');
  await expect(page.locator('.ds-page')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.query-page-item').first()).toBeVisible({ timeout: 30000 });

  // 1) 类型筛选：数据看板
  const kindSeg = page.locator('.query-seg-item');
  await kindSeg.filter({ hasText: '数据看板' }).click();
  await expect(kindSeg.filter({ hasText: '数据看板' })).toHaveClass(/is-active/);
  await expect(pageItem(page, pageCode)).toBeVisible({ timeout: 20000 });
  await expect(pageItem(page, customCode)).toHaveCount(0);
  await expect(pageItem(page, plainPageCode)).toHaveCount(0);

  // 2) 类型筛选：自定义 HTML
  await kindSeg.filter({ hasText: '自定义 HTML' }).click();
  await expect(pageItem(page, customCode)).toBeVisible({ timeout: 20000 });
  await expect(pageItem(page, pageCode)).toHaveCount(0);
  await expect(pageItem(page, plainPageCode)).toHaveCount(0);
  await expect(page.locator('.query-page-item').filter({ hasText: '数据看板' })).toHaveCount(0);

  // 3) 回到全部并按编码搜索
  await kindSeg.filter({ hasText: /^全部/ }).click();
  const keyword = page.locator('.query-list-search input').first();
  await keyword.fill(pageCode);
  await expect(page.locator('.query-page-item')).toHaveCount(1);
  await expect(pageItem(page, pageCode)).toBeVisible();
  await keyword.fill(plainPageCode);
  await expect(page.locator('.query-page-item')).toHaveCount(1, { timeout: 20000 });
  await expect(pageItem(page, plainPageCode)).toBeVisible();
  await keyword.fill('');

  // 4) E2E 看板（自建）：查询标签、只读 SQL 代码块、字段白名单；无参数查询显示无参数提示
  await pageItem(page, pageCode).click();
  await expect(page.locator('.query-page-title')).toHaveText(pageDisplay, { timeout: 20000 });
  await expect(page.locator('.query-page-meta')).toContainText(pageCode);
  await expect(page.locator('.query-tab')).toHaveCount(2, { timeout: 20000 });
  const summaryTab = page.locator('.query-tab').filter({ hasText: summaryQueryName }).first();
  await expect(summaryTab).toBeVisible();
  await summaryTab.click();
  await expect(page.locator('.query-detail-title h3')).toHaveText('E2E 汇总查询', { timeout: 20000 });
  await expect(page.locator('.query-sql')).toContainText(summarySql);
  expect(await page.locator('.query-sql').evaluate((el) => getComputedStyle(el).userSelect || '')).not.toBe('text');
  const summaryFields = (await page.locator('.query-field-chip').allInnerTexts()).map((t) => t.replace(/\s+/g, ' ').trim());
  expect(summaryFields.some((t) => t.includes('提供商') && t.includes('Provider'))).toBeTruthy();
  expect(summaryFields.some((t) => t.includes('数量') && t.includes('Total'))).toBeTruthy();
  await expect(page.locator('.query-panel-empty').filter({ hasText: '这条查询没有参数' })).toBeVisible();

  // 5) 同一看板下另一条查询：参数声明与字段白名单
  await page.locator('.query-tab').filter({ hasText: paramQueryName }).click();
  await expect(page.locator('.query-detail-title h3')).toHaveText('E2E 参数查询', { timeout: 20000 });
  await expect(page.locator('.query-sql')).toContainText('WHERE Provider = @Provider');
  await expect(page.locator('.query-param')).toContainText('@Provider');
  await expect(page.locator('.query-param')).toContainText('提供商筛选');
  await expect(page.locator('.query-param')).toContainText('可选');
  const chips = (await page.locator('.query-field-chip').allInnerTexts()).map((t) => t.replace(/\s+/g, ' ').trim());
  expect(chips.some((t) => t.includes('编号') && t.includes('Id'))).toBeTruthy();
  expect(chips.some((t) => t.includes('备注') && t.includes('Remark'))).toBeTruthy();
  // 查询标签中的只读 SELECT 标识
  await expect(page.locator('.query-tab').filter({ hasText: paramQueryName })).toContainText('只读 SELECT');
  await expect(page.locator('.query-detail')).toContainText('只读 SELECT');

  // 6) 复制路由：提示成功并写入剪贴板
  await page.locator('.query-page-actions').getByRole('button', { name: '复制路由', exact: true }).click();
  const expectedRoute = `/DataStudio/Page/${pageCode}`;
  await expect(page.locator('.el-message--success').filter({ hasText: `已复制路由：${expectedRoute}` }).first()).toBeVisible({ timeout: 10000 });
  const clipboard = await page.evaluate(() => navigator.clipboard.readText()).catch(() => '');
  if (clipboard) expect(clipboard).toBe(expectedRoute);

  // 7) 自定义 HTML 页面：发布版本、待审批草稿数与跳转 AI 版本
  await pageItem(page, customCode).click();
  await expect(page.locator('.query-page-title')).toHaveText(customDisplay, { timeout: 20000 });
  const strip = page.locator('.query-html-strip');
  await expect(strip).toBeVisible({ timeout: 20000 });
  await expect(strip).toContainText('已发布版本 v1', { timeout: 20000 });
  await expect(strip).toContainText('待审批草稿 1 个', { timeout: 20000 });
  await expect(strip).toContainText('当前生效');
  await strip.getByRole('button', { name: '去审批', exact: true }).click();
  await expect(page).toHaveURL(/\/DataStudio\/Ai\?tab=versions/, { timeout: 20000 });
  await expect(page.locator('.ds-version-panel')).toBeVisible({ timeout: 30000 });
});

test('UI 新建页面与查询（默认停用）、非法 SQL 报错、编辑与删除 E2E 页面和查询', async ({ page }) => {
  const uiPageDisplay = `${uiPageName}_原名`;
  const uiPageDisplayEdited = `${uiPageName}_已改`;
  const uiQueryDisplay = `E2E_UI查询_${stamp}`;
  const uiQueryDisplayEdited = `E2E_UI查询_已改_${stamp}`;
  let uiPageIdLocal = 0;
  let uiQueryIdLocal = 0;

  try {
    await page.goto('/DataStudio/StudioPage');
    await expect(page.locator('.query-page-item').first()).toBeVisible({ timeout: 30000 });

    // 1) 新建页面（标准查询页）
    await page.locator('.ds-page-actions').getByRole('button', { name: '新建页面', exact: true }).click();
    let dialog = dialogOn(page);
    await expect(dialog).toBeVisible({ timeout: 10000 });
    await expect(dialog.locator('.query-dialog-title')).toHaveText('新建页面');
    await formItem(dialog, '页面编码').locator('input').fill(uiPageCode);
    await formItem(dialog, '页面名称').locator('input').fill(uiPageDisplay);
    await formItem(dialog, '显示名').locator('input').fill(uiPageDisplay);

    const pageCreatePromise = page.waitForResponse(
      (r) => r.url().endsWith('/api/DataStudio/StudioPage') && r.request().method() === 'POST',
      { timeout: 30000 },
    );
    await dialog.getByRole('button', { name: '创建页面', exact: true }).click();
    const pageCreateResponse = await pageCreatePromise;
    expect(pageCreateResponse.ok(), '新建页面接口应成功').toBeTruthy();
    const pageCreateBody = await pageCreateResponse.json();
    expect(pageCreateBody.code, JSON.stringify(pageCreateBody).slice(0, 300)).toBe(0);
    uiPageId = uiPageIdLocal = pageCreateBody.data?.id;
    expect(uiPageIdLocal).toBeTruthy();
    const pageCreatePayload = pageCreateResponse.request().postDataJSON() as Record<string, unknown>;
    expect(pageCreatePayload.kind).toBe('query');
    expect(pageCreatePayload.enable).toBe(true);
    await expect(dialog).toBeHidden({ timeout: 20000 });

    // 新页面被选中；页面列表出现
    await expect(page.locator('.query-page-title')).toHaveText(uiPageDisplay, { timeout: 20000 });
    await expect(pageItem(page, uiPageCode)).toBeVisible();
    await expect(page.locator('.query-area')).toContainText('这个页面还没有查询', { timeout: 20000 });

    // 2) 新建查询：默认停用
    await page.locator('.query-area').getByRole('button', { name: '新建查询', exact: true }).first().click();
    dialog = dialogOn(page);
    await expect(dialog).toBeVisible({ timeout: 10000 });
    await expect(dialog.locator('.query-dialog-title')).toHaveText('新建查询');
    await formItem(dialog, '查询编码').locator('input').fill(uiQueryName);
    await formItem(dialog, '显示名').locator('input').fill(uiQueryDisplay);
    await pickSelectOption(page, formItem(dialog, '所属连接').locator('.el-select').first(), 'Cube');
    await formItem(dialog, 'SQL 模板').locator('textarea').fill('SELECT Id, Provider, Remark FROM OAuthLog ORDER BY Id DESC');
    await formItem(dialog, '结果字段白名单 JSON').locator('textarea').fill(
      JSON.stringify([
        { name: 'Id', label: '编号' },
        { name: 'Provider', label: '提供商' },
        { name: 'Remark', label: '备注' },
      ]),
    );
    // 启用开关默认关闭（新查询默认停用）
    const enableSwitch = formItem(dialog, '启用').locator('.el-switch').first();
    await expect(enableSwitch).not.toHaveClass(/is-checked/);

    const queryCreatePromise = page.waitForResponse(
      (r) => r.url().endsWith('/api/DataStudio/StudioQuery') && r.request().method() === 'POST',
      { timeout: 30000 },
    );
    await dialog.getByRole('button', { name: '创建查询', exact: true }).click();
    const queryCreateResponse = await queryCreatePromise;
    expect(queryCreateResponse.ok(), '新建查询接口应成功').toBeTruthy();
    const queryCreateBody = await queryCreateResponse.json();
    expect(queryCreateBody.code, JSON.stringify(queryCreateBody).slice(0, 300)).toBe(0);
    uiQueryId = uiQueryIdLocal = queryCreateBody.data?.id;
    expect(uiQueryIdLocal).toBeTruthy();
    const queryCreatePayload = queryCreateResponse.request().postDataJSON() as Record<string, unknown>;
    expect(queryCreatePayload.enable, 'UI 新建查询必须默认停用').toBe(false);
    expect(queryCreatePayload.pageId).toBe(uiPageIdLocal);
    expect(queryCreateBody.data?.enable).toBe(false);
    await expect(dialog).toBeHidden({ timeout: 20000 });

    // 新查询标签出现且为停用状态；接口回查默认停用与 SQL 落库
    const newTab = page.locator('.query-tab').filter({ hasText: uiQueryName }).first();
    await expect(newTab).toBeVisible({ timeout: 20000 });
    await expect(newTab).toContainText('停用');
    await expect(newTab).toContainText('只读 SELECT');
    await expect(page.locator('.query-detail-title h3')).toHaveText(uiQueryDisplay, { timeout: 20000 });
    await expect(page.locator('.query-sql')).toContainText('SELECT Id, Provider, Remark FROM OAuthLog ORDER BY Id DESC');
    const savedQuery = await apiData<{ enable: boolean; sql: string; pageId: number }>(api, token, 'get', `/api/DataStudio/StudioQuery/${uiQueryIdLocal}`);
    expect(savedQuery.enable).toBe(false);
    expect(savedQuery.sql).toContain('ORDER BY Id DESC');

    // 3) 非法 SQL：接口报错，弹窗内联错误提示可见，不关闭弹窗、不保存
    await page.locator('.query-area-head').getByRole('button', { name: '新建查询', exact: true }).click();
    dialog = dialogOn(page);
    await expect(dialog).toBeVisible({ timeout: 10000 });
    await formItem(dialog, '查询编码').locator('input').fill(badQueryName);
    await formItem(dialog, '显示名').locator('input').fill('E2E 非法 SQL');
    await pickSelectOption(page, formItem(dialog, '所属连接').locator('.el-select').first(), 'Cube');
    await formItem(dialog, 'SQL 模板').locator('textarea').fill('DELETE FROM OAuthLog');
    const badPromise = page.waitForResponse(
      (r) => r.url().endsWith('/api/DataStudio/StudioQuery') && r.request().method() === 'POST',
      { timeout: 30000 },
    );
    await dialog.getByRole('button', { name: '创建查询', exact: true }).click();
    const badResponse = await badPromise;
    const badBody = await badResponse.json();
    expect(badBody.code, `非法 SQL 应被接口拒绝: ${JSON.stringify(badBody).slice(0, 300)}`).not.toBe(0);
    const inlineError = dialog.locator('.query-dialog-error');
    await expect(inlineError).toBeVisible({ timeout: 20000 });
    expect((await inlineError.innerText()).trim().length).toBeGreaterThan(0);
    await expect(dialog).toBeVisible();
    // 不保存：接口查不到该非法查询
    const badSaved = await apiData<Array<Record<string, unknown>>>(
      api,
      token,
      'get',
      `/api/DataStudio/StudioQuery?q=${encodeURIComponent(badQueryName)}&pageSize=20`,
    );
    expect((badSaved ?? []).length, '非法 SQL 查询不应落库').toBe(0);
    await dialog.getByRole('button', { name: '取消', exact: true }).click();
    await expect(dialog).toBeHidden({ timeout: 10000 });

    // 4) 编辑查询显示名
    await newTab.click();
    await page.locator('.query-detail-controls').getByRole('button', { name: '编辑', exact: true }).click();
    dialog = dialogOn(page);
    await expect(dialog).toBeVisible({ timeout: 10000 });
    await expect(dialog.locator('.query-dialog-title')).toHaveText('编辑查询');
    await formItem(dialog, '显示名').locator('input').fill(uiQueryDisplayEdited);
    const queryUpdatePromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/StudioQuery/${uiQueryIdLocal}`) && r.request().method() === 'PUT',
      { timeout: 30000 },
    );
    await dialog.getByRole('button', { name: '保存修改', exact: true }).click();
    const queryUpdateResponse = await queryUpdatePromise;
    expect(queryUpdateResponse.ok(), '编辑查询接口应成功').toBeTruthy();
    await expect(dialog).toBeHidden({ timeout: 20000 });
    await pollUntil(async () => {
      const q = await apiData<{ displayName: string }>(api, token, 'get', `/api/DataStudio/StudioQuery/${uiQueryIdLocal}`);
      return q.displayName === uiQueryDisplayEdited ? q : undefined;
    }, '查询显示名应已落库');
    await expect(page.locator('.query-detail-title h3')).toHaveText(uiQueryDisplayEdited, { timeout: 20000 });

    // 5) 删除查询（确认弹窗）
    await page.locator('.query-detail-controls').getByRole('button', { name: '删除', exact: true }).click();
    const deleteQueryBox = page.locator('.el-message-box:visible').last();
    await expect(deleteQueryBox).toBeVisible({ timeout: 10000 });
    const deleteQueryPromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/StudioQuery/${uiQueryIdLocal}`) && r.request().method() === 'DELETE',
      { timeout: 30000 },
    );
    await deleteQueryBox.locator('.el-message-box__btns .el-button--primary').click();
    const deleteQueryResponse = await deleteQueryPromise;
    expect(deleteQueryResponse.ok(), '删除查询接口应成功').toBeTruthy();
    await expect(page.locator('.query-tab').filter({ hasText: uiQueryName })).toHaveCount(0, { timeout: 20000 });
    const queryGone = await rawApi(api, token, 'get', `/api/DataStudio/StudioQuery/${uiQueryIdLocal}`);
    expect(queryGone.body.code, '删除后查询应不可再读取').not.toBe(0);
    uiQueryId = uiQueryIdLocal = 0;

    // 6) 编辑页面显示名
    await page.locator('.query-page-actions').getByRole('button', { name: '编辑', exact: true }).click();
    dialog = dialogOn(page);
    await expect(dialog).toBeVisible({ timeout: 10000 });
    await expect(dialog.locator('.query-dialog-title')).toHaveText('编辑页面');
    await expect(formItem(dialog, '页面编码').locator('input')).toHaveValue(uiPageCode);
    await formItem(dialog, '显示名').locator('input').fill(uiPageDisplayEdited);
    const pageUpdatePromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/StudioPage/${uiPageIdLocal}`) && r.request().method() === 'PUT',
      { timeout: 30000 },
    );
    await dialog.getByRole('button', { name: '保存修改', exact: true }).click();
    const pageUpdateResponse = await pageUpdatePromise;
    expect(pageUpdateResponse.ok(), '编辑页面接口应成功').toBeTruthy();
    await expect(dialog).toBeHidden({ timeout: 20000 });
    await pollUntil(async () => {
      const p = await apiData<{ displayName: string; code: string }>(api, token, 'get', `/api/DataStudio/StudioPage/${uiPageIdLocal}`);
      return p.displayName === uiPageDisplayEdited ? p : undefined;
    }, '页面显示名应已落库');
    await expect(page.locator('.query-page-title')).toHaveText(uiPageDisplayEdited, { timeout: 20000 });
    await expect(pageItem(page, uiPageCode)).toContainText(uiPageDisplayEdited);

    // 7) 删除页面（确认弹窗），列表不再显示
    await page.locator('.query-page-actions').getByRole('button', { name: '删除', exact: true }).click();
    const deletePageBox = page.locator('.el-message-box:visible').last();
    await expect(deletePageBox).toBeVisible({ timeout: 10000 });
    await expect(deletePageBox).toContainText('删除页面');
    const deletePagePromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/StudioPage/${uiPageIdLocal}`) && r.request().method() === 'DELETE',
      { timeout: 30000 },
    );
    await deletePageBox.locator('.el-message-box__btns .el-button--primary').click();
    const deletePageResponse = await deletePagePromise;
    expect(deletePageResponse.ok(), '删除页面接口应成功').toBeTruthy();
    await expect(page.locator('.query-page-item').filter({ hasText: uiPageCode })).toHaveCount(0, { timeout: 20000 });
    const pageGone = await rawApi(api, token, 'get', `/api/DataStudio/StudioPage/${uiPageIdLocal}`);
    expect(pageGone.body.code, '删除后页面应不可再读取').not.toBe(0);
    uiPageId = uiPageIdLocal = 0;
  } finally {
    if (uiQueryIdLocal) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${uiQueryIdLocal}`);
    if (uiPageIdLocal) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${uiPageIdLocal}`);
  }
});

test('看板运行时 /DataStudio/Page/{code}：展示 E2E 查询结果，页面定义与文本不泄露 SQL', async ({ page }) => {
  const rtTableName = `E2E_Rt_${stamp}`;
  const rtProvider = `E2E_Prov_${stamp}`;
  let rtTableId = 0;
  let rtRowId: string | number | undefined;
  try {
    const table = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
      DatabaseId: cubeId,
      Name: rtTableName,
      DisplayName: `E2E运行时表_${stamp}`,
      TableName: 'OAuthLog',
      Enable: true,
      Sort: 0,
    });
    rtTableId = table.id;
    const rtColumns: ColumnSeed[] = [
      { TableId: rtTableId, Name: 'Id', DisplayName: '编号', DataType: 'Int64', PrimaryKey: true, ShowInList: true, Enable: true, Sort: 1 },
      { TableId: rtTableId, Name: 'Provider', DisplayName: '提供商', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, ShowInSearch: true, Enable: true, Sort: 2 },
      { TableId: rtTableId, Name: 'Remark', DisplayName: '备注', DataType: 'String', Length: 500, ShowInList: true, ShowInAddForm: true, ShowInSearch: true, Enable: true, Sort: 3 },
    ];
    for (const col of rtColumns) await createColumn(api, token, col);
    const inserted = await apiData<Record<string, unknown>>(api, token, 'post', `/api/DataStudio/Data/${rtTableName}`, {
      Provider: rtProvider,
      Remark: `E2E_RT_${stamp}`,
    });
    rtRowId = inserted?.Id as string | number;
    expect(rtRowId).toBeTruthy();

    const defPromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/Page/${pageCode}`) && r.request().method() === 'GET',
      { timeout: 30000 },
    );
    await page.goto(`/DataStudio/Page/${pageCode}`);
    const defResponse = await defPromise;
    expect(defResponse.ok(), '页面定义接口应成功').toBeTruthy();
    const defText = await defResponse.text();
    // 页面定义不向前端下发 SQL 文本
    expect(defText).not.toContain('SELECT');
    expect(defText).not.toContain('"sql"');
    expect(defText).toContain(summaryQueryName);

    await expect(page.locator('.ds-runtime')).toBeVisible({ timeout: 30000 });
    await expect(page.locator('.ds-runtime-title h2')).toHaveText(pageDisplay, { timeout: 20000 });
    const widget = page.locator('.ds-widget').first();
    await expect(widget).toBeVisible({ timeout: 30000 });
    await expect(widget.locator('.ds-widget-title')).toHaveText('E2E 汇总', { timeout: 20000 });
    // 查询结果表格包含刚插入的 E2E 数据（按 Provider 分组）
    const resultRow = widget.locator('.el-table__body tr', { hasText: rtProvider }).first();
    await expect(resultRow).toBeVisible({ timeout: 30000 });
    const headers = (await widget.locator('th .cell').allInnerTexts()).map((t) => t.trim());
    expect(headers).toContain('提供商');
    expect(headers).toContain('数量');
    // 页面可见文本不含 SQL 原句或 SELECT 关键字
    const runtimeText = await page.locator('.ds-runtime').innerText();
    expect(runtimeText).not.toContain('SELECT');
    expect(runtimeText).not.toContain('FROM OAuthLog');
  } finally {
    if (rtRowId) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${rtTableName}/${rtRowId}`);
    if (rtTableId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioTable/${rtTableId}`);
  }
});
