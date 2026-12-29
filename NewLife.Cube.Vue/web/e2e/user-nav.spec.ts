import { test, expect, type Page } from '@playwright/test';

/**
 * 用户导航（User_Nav）E2E：
 * - 本人账户区可在资料 / 安全中心之间切换，多租户关闭时不出现租户入口；
 * - 管理员查看指定用户时，在六类信息页之间切换且目标编号保持；
 * - 非管理员携带他人 userId 时不出现目标导航；
 * - 窄屏横向滚动不造成页面级横向溢出，键盘可操作。
 *
 * 管理员上下文用例使用拥有系统角色的真实演示账号；非管理员用例只在浏览器侧把
 * `/Auth/Info` 的 `isSystemAdmin` 改为 false，验证不会因查询参数越权展示他人导航。
 */

async function withSystemAdmin(page: Page, enabled = true): Promise<void> {
  await page.route('**/Auth/Info', async (route) => {
    if (route.request().method() !== 'GET') return route.continue();
    const response = await route.fetch();
    const json = await response.json();
    if (json?.data && typeof json.data === 'object') json.data.isSystemAdmin = enabled;
    await route.fulfill({ response, json });
  });
}

test.describe('用户导航 User_Nav', () => {
  test('本人账户：资料与安全中心往返切换并标出当前项', async ({ page }) => {
    await page.goto('/profile');
    const nav = page.locator('[data-testid="user-nav"]');
    await expect(nav).toBeVisible({ timeout: 20000 });
    await expect(nav).toHaveAttribute('data-user-nav-kind', 'account');
    await expect(page.locator('[data-user-nav-key="profile"]')).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('[data-user-nav-key="tenants"]')).toHaveCount(0);

    await page.locator('[data-user-nav-key="security"]').click();
    await expect(page).toHaveURL(/\/profile\/security$/);
    await expect(page.locator('[data-user-nav-key="security"]')).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('[data-testid="user-nav"]')).toHaveAttribute('data-user-nav-kind', 'account');

    await page.locator('[data-user-nav-key="profile"]').click();
    await expect(page).toHaveURL(/\/profile$/);
    await expect(page.locator('[data-user-nav-key="profile"]')).toHaveAttribute('aria-current', 'page');
  });

  test('管理员查看用户：资料 → 令牌 → 操作日志 → OAuth → 关联账号 → 资料', async ({ page }) => {
    await page.goto('/Admin/User');
    const userLink = page.locator('a[href="/Admin/User/Detail?Id=1"]').first();
    await expect(userLink).toBeVisible({ timeout: 20000 });
    await userLink.click();
    await expect(page).toHaveURL(/\/Admin\/User\/Detail\?Id=1$/);

    const nav = page.locator('[data-testid="user-nav"]');
    await expect(nav).toBeVisible({ timeout: 20000 });
    await expect(nav).toHaveAttribute('data-user-nav-kind', 'user');
    await expect(nav).toHaveAttribute('data-target-id', '1');
    await expect(page.locator('[data-testid="user-nav-target-name"]')).toHaveText('管理员');
    await expect(page.locator('[data-user-nav-key="basic"]')).toHaveAttribute('aria-current', 'page');
    await expect(page.getByTestId('user-detail-basic')).toContainText('admin');
    await expect(page.locator('[data-user-detail-tab]')).toHaveCount(0);
    await expect(page.locator('[data-testid="user-detail-basic"] [role="tablist"]')).toHaveCount(0);

    const steps: Array<[string, string]> = [
      ['tokens', '/Admin/UserToken?userId=1'],
      ['sessions', '/Admin/UserOnline?userId=1'],
      ['logs', '/Admin/Log?userId=1'],
      ['oauth', '/Admin/OAuthLog?userId=1'],
      ['binds', '/Admin/UserConnect?userId=1'],
      ['basic', '/Admin/User/Detail?Id=1'],
    ];

    for (const [key, url] of steps) {
      await page.locator(`[data-user-nav-key="${key}"]`).click();
      await expect(page).toHaveURL(new RegExp(`${url.replace(/[?]/g, '\\?')}$`));
      await expect(page.locator(`[data-user-nav-key="${key}"]`)).toHaveAttribute('aria-current', 'page');
      await expect(page.locator('[data-testid="user-nav"]')).toHaveAttribute('data-target-id', '1');
    }

    await expect(page.locator('[data-user-nav-key="notices"]')).toHaveAttribute(
      'href',
      '/Admin/NotificationRecord?channel=InApp&userId=1',
    );
    await expect(page.locator('[data-user-nav-key="sessions"]')).toHaveAttribute(
      'href',
      '/Admin/UserOnline?userId=1',
    );
  });

  test('管理员目标上下文刷新后仍保留，并保持用户列表返回入口', async ({ page }) => {
    await page.goto('/Admin/UserToken?userId=1');
    const nav = page.locator('[data-testid="user-nav"]');
    await expect(nav).toBeVisible({ timeout: 20000 });
    await expect(page.locator('[data-user-nav-key="tokens"]')).toHaveAttribute('aria-current', 'page');
    await page.reload();
    await expect(nav).toBeVisible({ timeout: 20000 });
    await expect(nav).toHaveAttribute('data-target-id', '1');
    await expect(page.locator('[data-user-nav-key="tokens"]')).toHaveAttribute('aria-current', 'page');

    await page.getByTestId('user-nav-back').click();
    await expect(page).toHaveURL(/\/Admin\/User$/);
    await expect(page.locator('[data-testid="user-nav"]')).toHaveCount(0);
  });

  test('非管理员带他人 userId 不显示目标导航', async ({ page }) => {
    await withSystemAdmin(page, false);
    let fetchedOther = false;
    page.on('request', (request) => {
      if (/\/api\/Admin\/User\/2(?:\?|$)/i.test(request.url())) fetchedOther = true;
    });
    await page.goto('/Admin/UserToken?userId=2');
    await page.waitForLoadState('networkidle').catch(() => {});
    await expect(page.locator('[data-testid="user-nav"]')).toHaveCount(0);
    expect(fetchedOther).toBe(false);
  });

  test('手机宽度：目标导航横向滚动，页面不产生横向溢出，键盘可切换', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/Admin/UserToken?userId=1');
    const nav = page.locator('[data-testid="user-nav"]');
    await expect(nav).toBeVisible({ timeout: 20000 });

    const metrics = await page.evaluate(() => {
      const root = document.documentElement;
      const scroller = document.querySelector('[data-testid="user-nav"] .user-nav-scroll') as HTMLElement | null;
      return {
        pageOverflow: root.scrollWidth - window.innerWidth,
        scrollerClient: scroller?.clientWidth ?? 0,
        scrollerScroll: scroller?.scrollWidth ?? 0,
      };
    });
    expect(metrics.pageOverflow).toBeLessThanOrEqual(1);
    expect(metrics.scrollerScroll).toBeGreaterThan(metrics.scrollerClient);

    const logs = page.locator('[data-user-nav-key="logs"]');
    await logs.focus();
    await page.keyboard.press('Enter');
    await expect(page).toHaveURL(/\/Admin\/Log\?userId=1$/);
    await expect(page.locator('[data-user-nav-key="logs"]')).toHaveAttribute('aria-current', 'page');
  });
});
