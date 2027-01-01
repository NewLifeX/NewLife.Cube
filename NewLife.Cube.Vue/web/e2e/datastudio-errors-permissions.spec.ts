/**
 * 数据工坊 E2E：空状态、错误状态与普通用户权限。
 *
 * 覆盖：
 * - 元数据列表搜索不存在的关键字时显示友好空状态（不是白屏）；
 * - 访问不存在的数据页 /DataStudio/Data/E2E_NotExist_* 时展示后端错误提示，页面保持可用；
 * - 用注册接口创建普通用户（无任何角色）：菜单树不含数据工坊，数据工坊管理/数据/AI 接口被 403 拒绝且不返回数据；
 * - 普通用户登录后侧栏无数据工坊入口，直达数据工坊页面显示错误且不泄露 E2E 数据。
 *
 * 清理：删除 OAuthLog 测试行、E2E 表/字段、注册的普通用户。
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
const secretRemark = `E2E_PRIV_${stamp}`;
const guestName = `E2E_Guest_${stamp}`;
const guestPassword = 'Passw0rd!';
const baseURL = process.env.PLAYWRIGHT_BASE_URL || 'http://localhost:5187';

let api: APIRequestContext;
let token: string;
let guestToken = '';
let tableId = 0;
const columnIds: number[] = [];
let rowId: string | number | undefined;

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);

  // 注册一个无任何角色的普通用户（多租户宿主开启 DenyWithEmpty，注册需带默认租户头）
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
  const cubeDb = (databases ?? []).find((db) => db.name === 'Cube');
  expect(cubeDb, '应存在 Cube 连接').toBeTruthy();

  const table = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioTable', {
    DatabaseId: cubeDb!.id,
    Name: tableName,
    DisplayName: tableDisplay,
    TableName: 'OAuthLog',
    Enable: true,
    Sort: 0,
  });
  tableId = table.id;
  const columns: ColumnSeed[] = [
    { TableId: tableId, Name: 'Id', DisplayName: '编号', DataType: 'Int64', PrimaryKey: true, ShowInList: true, Enable: true, Sort: 1 },
    { TableId: tableId, Name: 'Provider', DisplayName: '提供商', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, ShowInEditForm: true, Enable: true, Sort: 2 },
    { TableId: tableId, Name: 'Action', DisplayName: '操作', DataType: 'String', Length: 50, ShowInList: true, ShowInAddForm: true, ShowInEditForm: true, Enable: true, Sort: 3 },
    { TableId: tableId, Name: 'Remark', DisplayName: '备注', DataType: 'String', Length: 500, ShowInList: true, ShowInAddForm: true, ShowInEditForm: true, ShowInSearch: true, Enable: true, Sort: 4 },
  ];
  for (const col of columns) columnIds.push(await createColumn(api, token, col));

  const inserted = await apiData<Record<string, unknown>>(api, token, 'post', `/api/DataStudio/Data/${tableName}`, {
    Provider: 'E2EProvider',
    Action: 'E2E_Priv',
    Remark: secretRemark,
  });
  rowId = inserted?.Id as string | number;
  expect(rowId, '应通过标准数据页接口种入一条带 E2E 敏感 Remark 的行').toBeTruthy();
});

test.afterAll(async () => {
  if (rowId) await tryApi(api, token, 'delete', `/api/DataStudio/Data/${tableName}/${rowId}`);
  await cleanupTable(api, token, tableId, columnIds);
  // 删除注册的普通用户
  try {
    const users = await apiData<Array<{ id: number; name: string }>>(
      api,
      token,
      'get',
      `/api/Admin/User?q=${encodeURIComponent(guestName)}&pageSize=10`,
    );
    const guest = (users ?? []).find((u) => u.name === guestName);
    if (guest?.id) {
      await tryApi(api, token, 'delete', `/api/Admin/User?ids=${guest.id}`);
    }
  } catch {
    // 清理失败不掩盖断言
  }
  await api?.dispose();
});

test('元数据列表空状态正常；不存在的数据页显示错误提示且不白屏', async ({ page }) => {
  // 1) 空状态：搜索一个必然不存在的关键字，列表展示空状态文案
  for (const path of ['/DataStudio/StudioTable', '/DataStudio/StudioQuery', '/DataStudio/StudioPage']) {
    await test.step(`空状态 ${path}`, async () => {
      await page.goto(path);
      await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
      const search = page.locator('.cts-wrap .el-input__inner').first();
      await expect(search).toBeVisible({ timeout: 20000 });
      await search.fill(`E2E_NoSuch_${stamp}`);
      await search.press('Enter');
      const empty = page.locator('.ctg .el-table__empty-text').first();
      await expect(empty).toBeVisible({ timeout: 20000 });
      const emptyText = (await empty.innerText()).trim();
      expect(emptyText.length, '空状态应有可读文案').toBeGreaterThan(0);
      // 正常空状态不是错误提示（未发生接口失败）
      expect(emptyText, `正常空状态不应是错误信息: ${emptyText}`).not.toMatch(/not found|permission|forbidden|失败|错误/i);
    });
  }

  // 2) 不存在的数据页：/meta 返回业务码 404，界面就地在表格空状态展示错误且页面其余部分仍可用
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
  // 页面没有白屏：外壳与侧栏仍在
  await expect(page.locator('.vue-sidebar')).toBeVisible();
  await expect(page.locator('.ds-runtime, .cube-table').first()).toBeVisible();
});

test('普通用户：数据工坊管理/数据/AI 接口均被拒绝且菜单树无数据工坊入口', async () => {
  // 关键：必须使用没有管理员 Cookie 的独立 APIRequestContext。
  // Cube 部分接口优先读登录 Cookie，共享管理员上下文时即使带普通用户 Bearer 令牌也会被当成管理员。
  const guestApi = await playwrightRequest.newContext({
    baseURL: apiBase,
    ignoreHTTPSErrors: true,
    // 必须显式清空：工程级 storageState 的管理员 Cookie 会覆盖游客 Bearer 令牌
    storageState: { cookies: [], origins: [] },
  });
  try {
    // Cube 的管理接口拒绝形态：HTTP 403 或 HTTP 200 信封 + 业务码 403；语义必须都是 403
    for (const path of [
      '/api/DataStudio/StudioTable',
      '/api/DataStudio/StudioColumn',
      '/api/DataStudio/StudioQuery',
      '/api/DataStudio/StudioPage',
      '/api/DataStudio/StudioTable/1',
    ]) {
      const result = await rawApi(guestApi, guestToken, 'get', path);
      expect([200, 403], `${path} HTTP 状态应为 200(信封) 或 403`).toContain(result.status);
      expect(result.body.code, `${path} 应以业务码 403 拒绝普通用户: ${JSON.stringify(result.body).slice(0, 200)}`).toBe(403);
    }

    // 数据工坊专用接口（AI / 标准数据页）：业务码 403 + 不携带业务数据
    for (const path of [
      '/api/DataStudio/Ai?pageIndex=1&pageSize=20',
      '/api/DataStudio/Ai/quota',
      `/api/DataStudio/Data/${tableName}`,
      `/api/DataStudio/Data/${tableName}/meta`,
      `/api/DataStudio/Data/${tableName}/${rowId}`,
    ]) {
      const result = await rawApi(guestApi, guestToken, 'get', path);
      expect([200, 403], `${path} HTTP 状态`).toContain(result.status);
      expect(result.body.code, `${path} 业务码应为 403，实际: ${JSON.stringify(result.body).slice(0, 200)}`).toBe(403);
      const text = JSON.stringify(result.body);
      // 不泄露任何 E2E 数据行内容
      expect(text).not.toContain(secretRemark);
      expect(text).not.toContain('E2EProvider');
      expect((result.body as { data?: unknown }).data ?? null, '拒绝响应不应携带业务数据').toBeNull();
    }

    // 写入接口同样被拒绝（不产生数据）
    const writeAttempt = await rawApi(guestApi, guestToken, 'post', `/api/DataStudio/Data/${tableName}`, {
      Provider: 'E2EProvider',
      Action: 'E2E_Forbidden',
      Remark: `E2E_FORBIDDEN_${stamp}`,
    });
    expect([200, 403]).toContain(writeAttempt.status);
    expect(writeAttempt.body.code).toBe(403);
    // 回查确认未写入（管理员令牌）
    const check = await apiData<Array<Record<string, unknown>>>(
      api,
      token,
      'get',
      `/api/DataStudio/Data/${tableName}?q=${encodeURIComponent(`E2E_FORBIDDEN_${stamp}`)}&pageSize=20`,
    );
    expect((check ?? []).length, '普通用户写入尝试不应落库').toBe(0);

    // 菜单树：普通用户没有任何菜单，不含数据工坊与数据工坊子项
    const menu = await rawApi(guestApi, guestToken, 'get', '/Cube/MenuTree');
    expect(menu.status).toBe(200);
    expect(menu.body.code).toBe(0);
    const menuText = JSON.stringify(menu.body.data ?? []);
    expect(menuText).not.toContain('/DataStudio');
    expect(menuText).not.toContain('数据工坊');
    expect(menuText).not.toContain('数据工坊工作台');
    const roots = Array.isArray(menu.body.data) ? (menu.body.data as unknown[]) : [];
    expect(roots.length, '普通用户（无角色）不应拿到任何菜单').toBe(0);
  } finally {
    await guestApi.dispose();
  }
});

test('普通用户 UI：侧栏无数据工坊菜单，直达数据工坊页面显示错误且不泄露数据', async ({ browser }) => {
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
    const loginResponsePromise = page.waitForResponse(
      (r) => r.url().endsWith('/Auth/Login') && r.request().method() === 'POST',
      { timeout: 30000 },
    );
    await page.locator('.login-btn').click();
    const loginResponse = await loginResponsePromise;
    const loginBody = await loginResponse.json();
    expect(loginBody.code, `普通用户 UI 登录失败: ${JSON.stringify(loginBody).slice(0, 300)}`).toBe(0);
    expect(loginBody.data?.captchaRequired, '普通用户 UI 登录不应触发验证码').toBeFalsy();
    // 登录后可能先经过 /loading 再进首页，等真正离开 login/loading
    await page.waitForURL((url) => url.pathname !== '/login' && url.pathname !== '/loading', { timeout: 30000 });
    await expect(page.locator('.vue-sidebar')).toBeVisible({ timeout: 30000 });

    // 侧栏不应出现数据工坊及其 5 个入口，也不应出现数据列
    const navTexts = (await page.locator('.vue-sidebar .vue-nav-text').allInnerTexts()).map((text) => text.trim());
    expect(navTexts).not.toContain('数据工坊');
    for (const name of ['数据工坊工作台', '数据页面', '数据查询', '数据表', '数据连接', '数据列']) {
      expect(navTexts, `普通用户侧栏不应出现「${name}」`).not.toContain(name);
    }

    // 直达 AI 工作台：外壳可见但无建议数据，接口 403 以错误提示呈现
    await page.goto('/DataStudio/Ai');
    await expect(page.locator('.ds-workspace')).toBeVisible({ timeout: 30000 });
    await expect(page.locator('.ds-ai-panel')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.el-message--error, .el-notification').first()).toBeVisible({ timeout: 20000 });
    expect(await page.locator('.ds-ai-panel tbody tr').count(), '普通用户不应看到任何 AI 建议行').toBe(0);
    await expect(page.locator('.ds-ai-panel .el-table__empty-text')).toHaveText('暂无生成记录', { timeout: 20000 });
    const aiPanelText = await page.locator('.ds-ai-panel').innerText();
    expect(aiPanelText).not.toContain('E2E_');

    // 直达标准数据页：接口 403 → 表格显示错误文案；页面不得出现 E2E 数据
    await page.goto(`/DataStudio/Data/${tableName}`);
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
    const dataError = page.locator('.ctg .ctg-empty').first();
    await expect(dataError).toBeVisible({ timeout: 20000 });
    expect((await dataError.innerText()).trim().length).toBeGreaterThan(0);
    const dataBody = await page.locator('body').innerText();
    expect(dataBody, '普通用户不得看到 E2E 数据行').not.toContain(secretRemark);
    expect(dataBody).not.toContain('E2EProvider');

    // 直达数据表管理页：无菜单路由/无权限，不得露出本用例的 E2E 表数据
    await page.goto('/DataStudio/StudioTable');
    await expect(page.locator('.vue-sidebar')).toBeVisible({ timeout: 30000 });
    await page.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => undefined);
    const manageBody = await page.locator('body').innerText();
    expect(manageBody).not.toContain(tableName);
    expect(manageBody).not.toContain(secretRemark);
    expect(manageBody).not.toContain('E2EProvider');
    // 允许 404 或权限错误，但不能出现可操作的数据列表
    expect(await page.locator('.ctg tbody tr').count()).toBe(0);

    expect(pageErrors, `普通用户页面不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
  } finally {
    await context.close();
  }
});
