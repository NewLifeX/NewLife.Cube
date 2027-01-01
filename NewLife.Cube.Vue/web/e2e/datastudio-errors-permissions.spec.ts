/**
 * 数据工坊 E2E：空状态、错误状态与无权限用户。
 *
 * 覆盖：
 * - 数据表/页面/连接列表的搜索空状态（不白屏、有可读文案）；
 * - 不存在的数据页 /DataStudio/Data/E2E_NotExist_* 展示后端错误且页面外壳可用；
 * - 注册的无角色普通用户：智页管理/工作台/AI/标准数据页接口 403、菜单树无 DataStudio、不泄露任何 E2E 数据；
 * - 普通用户登录后在界面直达新视图：侧栏无数据工坊、各页面显示错误/空状态且不出现 E2E 数据行。
 */
import { test, expect, request as playwrightRequest, type APIRequestContext } from '@playwright/test';
import {
  adminToken,
  apiBase,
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
const tableName = `E2E_Perm_${stamp}`;
const tableDisplay = `E2E权限表_${stamp}`;
const setupPageCode = `e2e_errpage_${stamp}`;
const secretRemark = `E2E_PRIV_${stamp}`;
const guestName = `E2E_Guest_${stamp}`;
const guestPassword = 'Passw0rd!';
const baseURL = process.env.PLAYWRIGHT_BASE_URL || 'http://localhost:5187';

let api: APIRequestContext;
let token: string;
let guestToken = '';
let tableId = 0;
let setupPageId = 0;
const columnIds: number[] = [];
let rowId: string | number | undefined;

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);

  // 注册无角色普通用户（多租户宿主开启 DenyWithEmpty，注册需带默认租户头）
  const anon = await playwrightRequest.newContext({
    baseURL: apiBase,
    ignoreHTTPSErrors: true,
    extraHTTPHeaders: { 'X-Tenant': 'Default' },
    storageState: { cookies: [], origins: [] },
  });
  try {
    const registered = await anon.post('/Auth/Register', {
      data: { username: guestName, password: guestPassword, confirmPassword: guestPassword },
    });
    const body = await registered.json();
    expect(body.code, JSON.stringify(body).slice(0, 300)).toBe(0);
    guestToken = body.data?.accessToken || body.data?.access_token || body.data?.Token;
    expect(guestToken, '注册后应返回普通用户访问令牌').toBeTruthy();
  } finally {
    await anon.dispose();
  }

  const databases = await apiData<Array<{ id: number; name: string }>>(api, token, 'get', '/api/DataStudio/StudioDatabase?pageSize=100');
  const cube = (databases ?? []).find((db) => db.name === 'Cube');
  expect(cube, '应存在 Cube 连接').toBeTruthy();

  const table = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cube!.id,
    Name: tableName,
    DisplayName: tableDisplay,
    TableName: 'OAuthLog',
    Enable: true,
    Sort: 0,
  });
  tableId = table.id;
  const columns: ColumnSeed[] = [
    { TableId: tableId, Name: 'Id', DisplayName: '编号', DataType: 'Int64', PrimaryKey: true, ShowInList: true, Enable: true, Sort: 1 },
    { TableId: tableId, Name: 'Provider', DisplayName: '提供商', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, ShowInSearch: true, Enable: true, Sort: 2 },
    { TableId: tableId, Name: 'Action', DisplayName: '操作', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, Enable: true, Sort: 3 },
    { TableId: tableId, Name: 'Remark', DisplayName: '备注', DataType: 'String', Length: 500, ShowInList: true, ShowInAddForm: true, ShowInSearch: true, Enable: true, Sort: 4 },
  ];
  for (const col of columns) columnIds.push(await createColumn(api, token, col));

  // 页面列表的空状态用例需要至少有一个页面（全新库没有 demo 页面）；这里自建一个 E2E 查询页
  const setupPage = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
    Code: setupPageCode,
    Name: `E2E空状态页_${stamp}`,
    DisplayName: `E2E空状态页_${stamp}`,
    Kind: 'query',
    Enable: true,
    Sort: 0,
  });
  setupPageId = setupPage.id;
  expect(setupPageId).toBeTruthy();

  const inserted = await apiData<Record<string, unknown>>(api, token, 'post', `/api/DataStudio/Data/${tableName}`, {
    Provider: 'E2EProvider',
    Action: 'E2E_Priv',
    Remark: secretRemark,
  });
  rowId = inserted?.Id as string | number;
  expect(rowId, '应种入一条带 E2E 敏感 Remark 的行').toBeTruthy();
});

test.afterAll(async () => {
  if (rowId) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${tableName}/${rowId}`);
  await cleanupTable(api, token, tableId, columnIds);
  if (setupPageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${setupPageId}`);
  try {
    const users = await apiData<Array<{ id: number; name: string }>>(
      api,
      token,
      'get',
      `/api/Admin/User?q=${encodeURIComponent(guestName)}&pageSize=10`,
    );
    const guest = (users ?? []).find((u) => u.name === guestName);
    if (guest?.id) await tryApi(api, token, 'delete', `/api/Admin/User?ids=${guest.id}`);
  } catch {
    // 清理失败不掩盖断言
  }
  await api?.dispose();
});

test('列表搜索空状态正常；不存在的数据页显示错误提示且不白屏', async ({ page }) => {
  const noMatch = `E2E_NoMatch_${stamp}`;

  // 1) 数据表：无匹配关键字 → 空状态文案
  await page.goto('/DataStudio/StudioTable');
  await expect(page.locator('.ds-page')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-table')).toBeVisible({ timeout: 30000 });
  await page.locator('.ds-filter-search input').first().fill(noMatch);
  const tableEmpty = page.locator('.ds-table-card .el-empty');
  await expect(tableEmpty).toBeVisible({ timeout: 20000 });
  await expect(tableEmpty).toContainText('没有找到匹配的数据表');
  await expect(page.locator('.ds-table tbody tr')).toHaveCount(0);

  // 2) 页面：无匹配关键字 → 空状态文案
  await page.goto('/DataStudio/StudioPage');
  await expect(page.locator('.query-page-item').first()).toBeVisible({ timeout: 30000 });
  await page.locator('.query-list-search input').first().fill(noMatch);
  const pageEmpty = page.locator('.query-list-card .el-empty');
  await expect(pageEmpty).toBeVisible({ timeout: 20000 });
  await expect(pageEmpty).toContainText('没有符合条件的页面');
  await expect(page.locator('.query-page-item')).toHaveCount(0);

  // 3) 数据连接：无匹配关键字 → 空状态文案
  await page.goto('/DataStudio/StudioDatabase');
  await expect(page.locator('.ds-conn-card').first()).toBeVisible({ timeout: 30000 });
  await page.locator('.ds-conn-search input').first().fill(noMatch);
  const connEmpty = page.locator('.ds-page .el-empty').filter({ hasText: '连接' }).first();
  await expect(connEmpty).toBeVisible({ timeout: 20000 });
  await expect(connEmpty).toContainText('这个分类下还没有连接');
  await expect(page.locator('.ds-conn-card')).toHaveCount(0);

  // 4) 不存在的数据页：/meta 返回业务码 404，表格区域就地展示错误，页面外壳仍可用
  const missing = `E2E_NotExist_${stamp}`;
  const metaResponsePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/Data/${missing}/meta`) && r.request().method() === 'GET',
    { timeout: 30000 },
  );
  await page.goto(`/DataStudio/Data/${missing}`);
  const metaResponse = await metaResponsePromise;
  const metaBody = await metaResponse.json();
  expect(metaBody.code, '不存在的数据表应返回业务错误').toBe(404);
  expect(String(metaBody.message)).toContain('was not found');

  await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
  const errorText = page.locator('.ctg .ctg-empty').first();
  await expect(errorText).toBeVisible({ timeout: 20000 });
  expect((await errorText.innerText()).trim().length).toBeGreaterThan(0);
  await expect(page.locator('.vue-sidebar')).toBeVisible();
});

test('普通用户：数据工坊接口 403、菜单树无数据工坊、不泄露数据', async () => {
  // 关键：独立且清空 storageState 的 APIRequestContext，避免继承项目管理员 Cookie
  const guestApi = await playwrightRequest.newContext({
    baseURL: apiBase,
    ignoreHTTPSErrors: true,
    storageState: { cookies: [], origins: [] },
  });
  try {
    const denied = (result: { status: number; body: { code?: number } }, path: string): void => {
      const ok = result.status === 403 || result.body.code === 403;
      expect(ok, `${path} 应返回 403（HTTP ${result.status}，业务码 ${result.body.code}）`).toBeTruthy();
    };

    // 实体管理接口（列表 + 详情）：403
    for (const path of [
      '/api/DataStudio/StudioTable',
      '/api/DataStudio/StudioColumn',
      '/api/DataStudio/StudioQuery',
      '/api/DataStudio/StudioPage',
      '/api/DataStudio/StudioDatabase',
      `/api/DataStudio/StudioTable/${tableId}`,
      `/api/DataStudio/StudioDatabase/${tableId}`,
    ]) {
      const result = await rawApi(guestApi, guestToken, 'get', path);
      denied(result, path);
      const text = JSON.stringify(result.body);
      expect(text).not.toContain(secretRemark);
      expect(text).not.toContain('E2EProvider');
    }

    // 工作台、AI 工作台
    for (const path of [
      '/api/DataStudio/Workbench/overview',
      '/api/DataStudio/Ai?pageIndex=1&pageSize=20',
      '/api/DataStudio/Ai/quota',
    ]) {
      const result = await rawApi(guestApi, guestToken, 'get', path);
      denied(result, path);
      const text = JSON.stringify(result.body);
      expect(text).not.toContain(secretRemark);
      expect((result.body as { data?: unknown }).data ?? null).toBeNull();
    }

    // 标准数据页接口：列表 / meta / 详情全部 403，响应不带业务数据、不含 E2E 行内容
    for (const path of [
      `/api/DataStudio/Data/${tableName}`,
      `/api/DataStudio/Data/${tableName}/meta`,
      `/api/DataStudio/Data/${tableName}/${rowId}`,
    ]) {
      const result = await rawApi(guestApi, guestToken, 'get', path);
      denied(result, path);
      const text = JSON.stringify(result.body);
      expect(text, `${path} 不得泄露 E2E 数据行`).not.toContain(secretRemark);
      expect(text).not.toContain('E2EProvider');
      expect((result.body as { data?: unknown }).data ?? null, '拒绝响应不应携带业务数据').toBeNull();
    }

    // 写入同样被拒绝且未落库
    const writeAttempt = await rawApi(guestApi, guestToken, 'post', `/api/DataStudio/Data/${tableName}`, {
      Provider: 'E2EProvider',
      Action: 'E2E_Forbidden',
      Remark: `E2E_FORBIDDEN_${stamp}`,
    });
    denied(writeAttempt, 'POST Data');
    const check = await apiData<Array<Record<string, unknown>>>(
      api,
      token,
      'get',
      `/api/DataStudio/Data/${tableName}?q=${encodeURIComponent(`E2E_FORBIDDEN_${stamp}`)}&pageSize=20`,
    );
    expect((check ?? []).length, '普通用户写入尝试不应落库').toBe(0);

    // 菜单树：普通用户（无角色）没有任何菜单，不含 DataStudio/数据工坊
    const menu = await rawApi(guestApi, guestToken, 'get', '/Cube/MenuTree');
    expect(menu.status).toBe(200);
    expect(menu.body.code).toBe(0);
    const menuText = JSON.stringify(menu.body.data ?? []);
    expect(menuText).not.toContain('/DataStudio');
    expect(menuText).not.toContain('数据工坊');
    expect(menuText).not.toContain('AI 建议');
    const roots = Array.isArray(menu.body.data) ? (menu.body.data as unknown[]) : [];
    expect(roots.length, '普通用户（无角色）不应拿到任何菜单').toBe(0);
  } finally {
    await guestApi.dispose();
  }
});

test('普通用户 UI：侧栏无数据工坊，直达工作台/数据表/查询/连接/AI/数据页均不泄露且不白屏', async ({ browser }) => {
  const context = await browser.newContext({
    baseURL,
    locale: 'zh-CN',
    ignoreHTTPSErrors: true,
    storageState: { cookies: [], origins: [] },
  });
  const page = await context.newPage();
  const pageErrors: string[] = [];
  page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));

  try {
    // 真实 UI 登录普通用户
    await page.goto('/login');
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 20000 });
    await page.locator('[data-cy="username"]').fill(guestName);
    await page.locator('[data-cy="password"]').fill(guestPassword);
    const loginPromise = page.waitForResponse((r) => r.url().endsWith('/Auth/Login') && r.request().method() === 'POST', {
      timeout: 30000,
    });
    await page.locator('.login-btn').click();
    const loginResponse = await loginPromise;
    const loginBody = await loginResponse.json();
    expect(loginBody.code, `普通用户 UI 登录失败: ${JSON.stringify(loginBody).slice(0, 300)}`).toBe(0);
    expect(loginBody.data?.captchaRequired, '普通用户 UI 登录不应触发验证码').toBeFalsy();
    await page.waitForURL((url) => url.pathname !== '/login' && url.pathname !== '/loading', { timeout: 30000 });
    await expect(page.locator('.vue-sidebar')).toBeVisible({ timeout: 30000 });

    // 侧栏没有数据工坊及任何子项
    const navTexts = (await page.locator('.vue-sidebar .vue-nav-text').allInnerTexts()).map((t) => t.trim());
    for (const item of ['数据工坊', '工作台', '数据表', '数据连接', '查询与看板', 'AI 建议', '数据列', '数据查询']) {
      expect(navTexts, `普通用户侧栏不应出现「${item}」`).not.toContain(item);
    }

    // 工作台：概览接口 403 → 错误卡片，不出现统计卡与数据内容
    await page.goto('/DataStudio/Workbench');
    await expect(page.locator('.ds-page-title')).toHaveText('工作台', { timeout: 30000 });
    await expect(page.locator('.wb-error')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.ds-stat-card')).toHaveCount(0);
    let body = await page.locator('body').innerText();
    expect(body).not.toContain(secretRemark);
    expect(body).not.toContain('E2EProvider');

    // 数据表：加载失败提示，无数据行
    await page.goto('/DataStudio/StudioTable');
    await expect(page.locator('.ds-page')).toBeVisible({ timeout: 30000 });
    await expect(page.locator('.ds-load-error')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.ds-table')).toHaveCount(0);
    await expect(page.locator('.ds-table-card .el-alert')).toBeVisible();

    // 查询与看板：错误提示，无页面列表
    await page.goto('/DataStudio/StudioPage');
    await expect(page.locator('.ds-page')).toBeVisible({ timeout: 30000 });
    await expect(page.locator('.query-error')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.query-page-item')).toHaveCount(0);
    await expect(page.locator('.query-error .el-alert')).toBeVisible();

    // 数据连接：错误 alert，无连接卡片
    await page.goto('/DataStudio/StudioDatabase');
    await expect(page.locator('.ds-page')).toBeVisible({ timeout: 30000 });
    await expect(page.locator('.ds-conn-card')).toHaveCount(0);
    await expect(page.locator('.ds-page .el-alert').first()).toBeVisible({ timeout: 20000 });
    body = await page.locator('body').innerText();
    expect(body).not.toContain('Cube.db');

    // AI 工作台：外壳可见、无建议数据；加载错误在列表内提示
    await page.goto('/DataStudio/Ai');
    await expect(page.locator('.ds-page-title')).toHaveText('AI 工作台', { timeout: 30000 });
    await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.ds-ai-list-alert')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.ds-ai-suggest-item')).toHaveCount(0);
    await expect(page.locator('.ds-ai-detail')).toHaveCount(0);
    const aiPanelText = await page.locator('.ds-ai-panel').innerText();
    // 错误文案会含游客用户名（E2E_Guest_* 是账号名，不是业务数据），这里断言不含任何业务数据值
    expect(aiPanelText).not.toContain(secretRemark);
    expect(aiPanelText).not.toContain('E2EProvider');
    expect(aiPanelText).not.toContain('E2E_SANDBOX_OK');

    // 标准数据页：/meta 403 → 表格区域显示错误，无 E2E 数据行
    await page.goto(`/DataStudio/Data/${tableName}`);
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
    const dataError = page.locator('.ctg .ctg-empty').first();
    await expect(dataError).toBeVisible({ timeout: 20000 });
    expect((await dataError.innerText()).trim().length).toBeGreaterThan(0);
    expect(await page.locator('.ctg tbody tr').count()).toBe(0);
    body = await page.locator('body').innerText();
    expect(body, '普通用户不得看到 E2E 数据行').not.toContain(secretRemark);
    expect(body).not.toContain('E2EProvider');

    expect(pageErrors, `普通用户页面不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
  } finally {
    await context.close();
  }
});
