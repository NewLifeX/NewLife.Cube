import { test, expect } from '@playwright/test';

/**
 * 登录页语言与站点信息回归
 *
 * 历史问题：`.login-language` 与全屏 `.login-wrapper` 同层级且被后者覆盖，
 * 语言下拉点不开，表现为「登录页不支持多语言」。本用例按真实鼠标路径驱动：
 * 悬停语言切换器 → 选择 English → 断言 i18n 与本地偏好同步。
 *
 * 语言断言不依赖固定文案以外的文案；站点标题用 mock 站点名验证
 * `/Cube/Site` 的 name 能写入 document.title。
 */
test.describe('登录页语言切换', () => {
  const apiUrl = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';

  test.use({ storageState: { cookies: [], origins: [] } });

  test('语言下拉可打开并切换到 English', async ({ page }) => {
    await page.addInitScript(() => {
      if (sessionStorage.getItem('e2e-language-seeded')) return;
      sessionStorage.setItem('e2e-language-seeded', '1');
      localStorage.setItem('cube-language', 'zh-CN');
    });

    await page.goto('/login');
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 15000 });

    const trigger = page.locator('.login-language .el-dropdown-link');
    const box = await trigger.boundingBox();
    expect(box, '语言切换器应可见').not.toBeNull();

    // Element Plus 默认 hover 触发；这里用真实鼠标移动到切换器上，等价用户操作
    await page.mouse.move(box!.x + box!.width / 2, box!.y + box!.height / 2);

    const english = page.getByRole('menuitem', { name: 'English' });
    await expect(english).toBeVisible({ timeout: 5000 });
    await english.click();

    await expect(page.locator('html')).toHaveAttribute('lang', 'en-US');
    await expect(page.locator('.login-btn')).toContainText('Sign in');
    await expect.poll(() => page.evaluate(() => localStorage.getItem('cube-language'))).toBe('en-US');
  });

  test('浏览器标题跟随站点名称', async ({ page }) => {
    await page.route('**/Cube/Site*', async (route) => {
      const response = await route.fetch();
      const body = await response.json();
      body.data = { ...body.data, name: 'E2E 站点' };
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(body) });
    });

    await page.goto('/login');
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 15000 });

    await expect(page).toHaveTitle('E2E 站点');
  });

  test('站点关闭语言切换时不显示入口', async ({ page }) => {
    await page.route('**/Cube/Site*', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          code: 0,
          data: {
            name: 'E2E 站点',
            language: {
              current: 'zh-CN',
              default: 'zh-CN',
              allowSwitch: false,
              options: [{ name: 'zh-CN' }, { name: 'en-US' }],
            },
          },
        }),
      });
    });

    // 登录能力独立于站点语言；显式 mock 掉，避免本地 API 代理状态影响显隐断言
    await page.route('**/Auth/LoginConfig*', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          code: 0,
          data: {
            enableTenant: false,
            login: { password: true, sms: false, mail: false, captcha: false, sendCode: false },
            register: { enabled: false, password: false, sms: false, mail: false, captcha: false },
            oauth: [],
            security: { challengeRequired: false, mfaAvailable: false, passwordComplexity: false },
          },
        }),
      });
    });

    await page.goto('/login');
    await expect(page.locator('[data-cy="username"]')).toBeVisible({ timeout: 15000 });

    await expect(page.locator('.login-language')).toHaveCount(0);
  });

  test('英文界面下系统名、菜单与快捷入口均为英文', async ({ page }) => {
    await page.addInitScript(() => {
      localStorage.setItem('cube-language', 'en-US');
    });

    const response = await page.request.post(`${apiUrl}/Auth/Login`, {
      data: { username: 'admin', password: 'admin' },
    });
    expect(response.ok()).toBeTruthy();
    const body = await response.json();
    expect(body.code, body.message).toBe(0);

    const token = body.data?.accessToken || body.data?.access_token || body.data?.Token;
    expect(token).toBeTruthy();

    const apiCookies = (await page.request.storageState()).cookies;
    if (apiCookies.length > 0) await page.context().addCookies(apiCookies);

    await page.addInitScript((value) => {
      localStorage.setItem('token', value);
    }, token);

    await page.goto('/');
    await expect(page.locator('[data-cy="workbench"]')).toBeVisible({ timeout: 20000 });

    // 英文界面直接使用 SysConfig.Name（系统英文名），不能显示数据库里的中文显示名
    await expect(page).toHaveTitle('UserCenter');
    await expect(page.getByText('System', { exact: true }).first()).toBeVisible();
    await expect(page.getByText('用户', { exact: true })).toHaveCount(0);

    const quickLinks = page.locator('.wb-link, .wb-quick-link');
    await expect(quickLinks.first()).toBeVisible();
    await expect(quickLinks.filter({ hasText: 'User' }).first()).toBeVisible();
  });
});
