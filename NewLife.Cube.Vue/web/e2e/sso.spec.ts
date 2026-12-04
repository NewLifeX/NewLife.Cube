import { test, expect } from '@playwright/test';

/**
 * 第三方 SSO 登录回归（A-07 / A-06）
 *
 * 覆盖三条链路：
 * 1. 登录页按 /Auth/LoginConfig 展示 OAuth/SSO 入口，点击跳转 /Sso/Login/{name}；
 * 2. 后端回跳携带 #token 时自动登录并清理 URL；
 * 3. 未绑定用户回跳 /register?oauthToken= 时进入注册页并预填资料。
 */
test.describe('第三方 SSO 登录', () => {
  const apiUrl = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';

  test.use({ storageState: { cookies: [], origins: [] } });

  /** 注入 OAuth 提供商，测试不依赖后端是否配置真实 SSO（静态配置避免与页面关闭竞态） */
  async function mockOAuthProviders(page: import('@playwright/test').Page) {
    await page.route('**/Auth/LoginConfig*', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          code: 0,
          data: {
            login: { password: true, sms: false, mail: false },
            register: { enabled: true, password: true },
            oauth: [{ name: 'NewLife', logo: '/Content/images/logo/NewLife.png', nickName: '新生命用户中心' }],
          },
        }),
      });
    });
  }

  test('登录页展示 SSO 入口并跳转授权地址', async ({ page }) => {
    await mockOAuthProviders(page);
    await page.goto('/login');
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 15000 });

    const entry = page.locator('[data-cy="oauth-NewLife"]');
    await expect(entry).toBeVisible();

    // 拦截 SSO 授权地址，避免测试真正跳到第三方站点
    await page.route('**/Sso/Login/NewLife**', async (route) => {
      await route.fulfill({ status: 200, contentType: 'text/html', body: '<html><body>SSO authorize</body></html>' });
    });

    const request = page.waitForRequest((req) => req.url().includes('/Sso/Login/NewLife'));
    await entry.click();
    const req = await request;
    expect(req.url()).toContain('source=front-end');
    expect(req.url()).toContain('redirect_uri=');
  });

  test('SSO 回跳 #token 自动登录并清理 URL', async ({ page }) => {
    // 先密码登录拿真实 token，模拟后端 SSO 颁发
    const response = await page.request.post(`${apiUrl}/Auth/Login`, {
      data: { username: 'admin', password: 'admin' },
    });
    expect(response.ok()).toBeTruthy();
    const body = await response.json();
    expect(body.code, body.message).toBe(0);
    const token = body.data?.accessToken || body.data?.access_token || body.data?.Token;
    expect(token).toBeTruthy();

    // 同步后端 cookie，避免 #token 登录后菜单接口 302
    const cookies = (await page.request.storageState()).cookies;
    if (cookies.length > 0) await page.context().addCookies(cookies);

    await page.goto('/login');
    await page.evaluate(() => {
      localStorage.removeItem('token');
      localStorage.removeItem('refresh_token');
    });

    // 离开登录页后带 #token 整页加载，模拟第三方跨域回跳
    await page.goto(`/#token=${encodeURIComponent(token!)}`);
    await expect(page.locator('[data-cy="workbench"]')).toBeVisible({ timeout: 20000 });
    expect(page.url()).not.toContain('#token=');
    expect(await page.evaluate(() => localStorage.getItem('token'))).toBeTruthy();
  });

  test('未绑定 SSO 回跳注册页并预填资料', async ({ page }) => {
    await mockOAuthProviders(page);
    await page.route('**/Auth/OAuthPendingInfo*', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          code: 0,
          data: { provider: 'NewLife', username: 'sso-user', email: 'sso@example.com' },
        }),
      });
    });

    await page.goto('/register?oauthToken=e2e-oauth-token');
    await expect(page.locator('[data-cy="reg-email"]')).toHaveValue('sso@example.com', { timeout: 15000 });
    await expect(page.locator('[data-cy="reg-username"]')).toHaveValue('sso-user');
  });
});
