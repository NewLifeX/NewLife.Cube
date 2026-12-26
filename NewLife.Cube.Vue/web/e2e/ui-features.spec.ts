/**
 * 全局界面能力 E2E：深浅色、主题、外观抽屉、全局菜单搜索。
 *
 * 每项都验证「操作生效 → 刷新仍保持」，测试结束恢复现场，避免污染后续用例。
 * 新皮肤固定统一壳层，布局不再提供多套切换；外观入口改为顶栏「外观」抽屉。
 *
 * 运行：pnpm test:e2e --grep "全局界面能力"
 */
import { test, expect } from '@playwright/test';

test.describe('全局界面能力', () => {
  test('深浅色模式切换后刷新仍保持', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('[data-testid="open-appearance"]')).toBeVisible({ timeout: 20000 });

    const readMode = () =>
      page.evaluate(() => ({
        dark: document.documentElement.classList.contains('dark'),
        stored: localStorage.getItem('cube-appearance-mode'),
      }));

    const before = await readMode();
    const expected = before.stored === 'dark' ? 'light' : 'dark';

    await page.locator('[data-testid="open-appearance"]').click();
    await expect(page.locator('[data-testid="appearance-drawer"]')).toBeVisible();
    await page.locator(`[data-testid="mode-${expected}"]`).click();
    await expect.poll(async () => (await readMode()).stored, { timeout: 10000 }).toBe(expected);
    expect((await readMode()).dark).toBe(expected === 'dark');

    await page.reload();
    await expect.poll(async () => (await readMode()).stored, { timeout: 15000 }).toBe(expected);

    await page.evaluate((mode) => localStorage.setItem('cube-appearance-mode', mode ?? 'light'), before.stored);
  });

  test('主题切换后刷新仍保持', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('[data-testid="open-appearance"]')).toBeVisible({ timeout: 20000 });

    const original = await page.evaluate(() => document.documentElement.getAttribute('data-theme'));
    await page.locator('[data-testid="open-appearance"]').click();
    const drawer = page.locator('[data-testid="appearance-drawer"]');
    await expect(drawer).toBeVisible();

    const nextTheme = original === 'qingchuan' ? 'qinglan' : 'qingchuan';
    await drawer.locator(`[data-testid="theme-${nextTheme}"]`).click();
    await expect
      .poll(async () => page.evaluate(() => document.documentElement.getAttribute('data-theme')), { timeout: 10000 })
      .not.toBe(original);

    const switched = await page.evaluate(() => document.documentElement.getAttribute('data-theme'));
    await page.reload();
    await expect
      .poll(async () => page.evaluate(() => document.documentElement.getAttribute('data-theme')), { timeout: 15000 })
      .toBe(switched);

    if (original) {
      await page.evaluate((theme) => {
        localStorage.setItem('cube-appearance-family', theme);
      }, original);
    }
  });

  test('统一壳层不再提供多布局切换，外观偏好刷新后仍保持', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('.vue-layout')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.tn-acts .sw-drop')).toHaveCount(0);

    await page.locator('[data-testid="open-appearance"]').click();
    await expect(page.locator('[data-testid="appearance-drawer"]')).toBeVisible();
    await page.locator('[data-testid="density-compact"]').click();
    await expect.poll(async () => page.evaluate(() => localStorage.getItem('cube-density')), { timeout: 10000 }).toBe('compact');

    await page.reload();
    await expect.poll(async () => page.evaluate(() => document.documentElement.getAttribute('data-skin-density')), { timeout: 15000 }).toBe('compact');
    await page.evaluate(() => localStorage.setItem('cube-density', 'comfortable'));
  });

  test('全局搜索按路径定位菜单并跳转', async ({ page }) => {
    await page.goto('/');
    const search = page.locator('.vue-global-search input, .sb-input').first();
    await expect(search).toBeVisible({ timeout: 20000 });

    const openAndPick = async (keyword: string, leafName: string, expectedPath: string) => {
      await search.click();
      await search.fill(keyword);
      const target = page.locator('.sb-item').filter({ hasText: new RegExp(leafName) }).first();
      await expect(target).toBeVisible({ timeout: 15000 });
      await target.click();
      await expect(page).toHaveURL(new RegExp(`${expectedPath}$`), { timeout: 20000 });
    };

    await openAndPick('User', 'User', '/Admin/User');
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 20000 });

    await openAndPick('Role', 'Role', '/Admin/Role');
    await expect(page.locator('.role-workspace, .cube-table').first()).toBeVisible({ timeout: 20000 });
  });
});
