/**
 * 登录与接口鉴权 E2E
 *
 * 覆盖：未登录访问页面/接口、伪造令牌、错误账号登录、正确登录进入系统。
 * 失败登录用不存在的账号，避免多次运行触发 admin 账号的失败次数封禁。
 *
 * 运行：pnpm test:e2e --grep "登录与鉴权"
 */
import { test, expect } from '@playwright/test';

const apiBase = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';
const protectedApi = `${apiBase}/api/Admin/User?pageIndex=1&pageSize=1`;

// 不携带登录态：验证匿名访问与登录流程
test.use({ storageState: { cookies: [], origins: [] } });

test.describe('登录与鉴权', () => {
  test('未登录访问受保护页面跳转登录页', async ({ page }) => {
    await page.goto('/Admin/User');
    await expect(page).toHaveURL(/\/login/i, { timeout: 20000 });
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 20000 });
  });

  test('未登录访问受保护接口返回 401', async ({ request }) => {
    const response = await request.get(protectedApi, { ignoreHTTPSErrors: true });
    expect(response.status()).toBe(401);
  });

  test('伪造令牌访问受保护接口返回 401', async ({ request }) => {
    const response = await request.get(protectedApi, {
      headers: { Authorization: 'bearer forged.token.value' },
      ignoreHTTPSErrors: true,
    });
    expect(response.status()).toBe(401);
  });

  test('无管理权限的账号访问管理接口返回 403', async ({ playwright }) => {
    const name = `E2E_GUEST_${Date.now()}`;
    const password = 'Passw0rd!';

    const anonymous = await playwright.request.newContext({ ignoreHTTPSErrors: true, baseURL: apiBase });
    const adminLogin = await anonymous.post('/Auth/Login', { data: { username: 'admin', password: 'admin' } });
    expect(adminLogin.ok()).toBeTruthy();
    const adminToken = (await adminLogin.json())?.data?.access_token;
    expect(adminToken).toBeTruthy();

    const admin = await playwright.request.newContext({
      ignoreHTTPSErrors: true,
      baseURL: apiBase,
      extraHTTPHeaders: { Authorization: `bearer ${adminToken}` },
    });

    let id: unknown;
    try {
      const created = await admin.post('/api/Admin/User', {
        data: { Name: name, Password: password, RoleName: '普通用户', Enable: true, Sex: 0 },
      });
      const createdBody = await created.json();
      expect(createdBody?.code, JSON.stringify(createdBody).slice(0, 300)).toBe(0);
      id = createdBody?.data?.id;

      const guestLogin = await anonymous.post('/Auth/Login', { data: { username: name, password } });
      expect(guestLogin.ok()).toBeTruthy();
      const guestToken = (await guestLogin.json())?.data?.access_token;
      expect(guestToken).toBeTruthy();

      const denied = await anonymous.get('/api/Admin/User?pageIndex=1&pageSize=1', {
        headers: { Authorization: `bearer ${guestToken}` },
      });
      expect(denied.status()).toBe(403);
    } finally {
      if (id) await admin.delete(`/api/Admin/User?ids=${id}`);
      await admin.dispose();
      await anonymous.dispose();
    }
  });

  test('不存在的账号登录被拒绝且停留在登录页', async ({ page }) => {
    await page.goto('/login');
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 20000 });

    await page.locator('[data-cy="username"]').fill(`E2E_NO_SUCH_USER_${Date.now()}`);
    await page.locator('[data-cy="password"]').fill('WrongPass123!');
    await page.locator('.login-btn').click();

    await expect(page.locator('.el-message--error, .input-error').first()).toBeVisible({ timeout: 20000 });
    await expect(page).toHaveURL(/\/login/i);
    expect(await page.evaluate(() => localStorage.getItem('token'))).toBeFalsy();
  });

  test('正确账号密码登录后进入系统', async ({ page }) => {
    await page.goto('/login');
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 20000 });

    await page.locator('[data-cy="username"]').fill('admin');
    await page.locator('[data-cy="password"]').fill('admin');
    await page.locator('.login-btn').click();

    await expect(page).not.toHaveURL(/\/login/i, { timeout: 20000 });
    const token = await page.evaluate(() => localStorage.getItem('token'));
    expect(token).toBeTruthy();

    await page.goto('/Admin/User');
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 30000 });
  });
});
