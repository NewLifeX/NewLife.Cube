/**
 * 全局界面能力 E2E：深浅色、主题、布局、全局菜单搜索。
 *
 * 每项都验证「操作生效 → 刷新仍保持」，测试结束恢复现场，避免污染后续用例。
 *
 * 运行：pnpm test:e2e --grep "全局界面能力"
 */
import { test, expect } from '@playwright/test';

test.describe('全局界面能力', () => {
  test('深浅色模式切换后刷新仍保持', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('.tn-acts')).toBeVisible({ timeout: 20000 });

    const readMode = () =>
      page.evaluate(() => ({
        dark: document.documentElement.classList.contains('dark'),
        stored: localStorage.getItem('cube-mode'),
      }));

    const before = await readMode();
    const expected = before.stored === 'dark' ? 'light' : 'dark';

    const modeButton = page.locator('.tn-acts .action-btn').nth(1);
    await modeButton.click();
    await expect.poll(async () => (await readMode()).stored, { timeout: 10000 }).toBe(expected);
    expect((await readMode()).dark).toBe(expected === 'dark');

    await page.reload();
    await expect.poll(async () => (await readMode()).stored, { timeout: 15000 }).toBe(expected);

    // 恢复现场
    await page.evaluate((mode) => localStorage.setItem('cube-mode', mode), before.stored ?? 'dark');
  });

  test('主题切换后刷新仍保持', async ({ page }) => {
    await page.goto('/');
    const trigger = page.locator('.tn-acts .sw-drop .sw-trigger').first();
    await expect(trigger).toBeVisible({ timeout: 20000 });

    const original = await page.evaluate(() => localStorage.getItem('cube-theme'));
    await trigger.click();

    const items = page.locator('.tn-acts .sw-drop').first().locator('.sw-item');
    await expect(items.first()).toBeVisible({ timeout: 10000 });
    const count = await items.count();
    test.skip(count < 2, '当前只注册了一个主题');

    const currentIndex = await items.evaluateAll((list) => list.findIndex((el) => el.classList.contains('active')));
    const beforeTheme = await page.evaluate(() => document.documentElement.getAttribute('data-theme'));
    await items.nth(currentIndex === 0 ? 1 : 0).click();

    await expect
      .poll(async () => page.evaluate(() => document.documentElement.getAttribute('data-theme')), { timeout: 10000 })
      .not.toBe(beforeTheme);

    const switched = await page.evaluate(() => localStorage.getItem('cube-theme'));
    await page.reload();
    await expect
      .poll(async () => page.evaluate(() => localStorage.getItem('cube-theme')), { timeout: 15000 })
      .toBe(switched);

    if (original) await page.evaluate((theme) => localStorage.setItem('cube-theme', theme), original);
  });

  test('布局切换后刷新仍保持', async ({ page }) => {
    await page.goto('/');
    const trigger = page.locator('.tn-acts .sw-drop .sw-trigger').nth(1);
    await expect(trigger).toBeVisible({ timeout: 20000 });

    const original = await page.evaluate(() => localStorage.getItem('cube-layout'));
    await trigger.click();

    const items = page.locator('.tn-acts .sw-drop').nth(1).locator('.sw-item');
    await expect(items.first()).toBeVisible({ timeout: 10000 });
    const count = await items.count();
    test.skip(count < 2, '当前只注册了一个布局');

    const currentIndex = await items.evaluateAll((list) => list.findIndex((el) => el.classList.contains('active')));
    await items.nth(currentIndex === 0 ? 1 : 0).click();

    await expect
      .poll(async () => page.evaluate(() => localStorage.getItem('cube-layout')), { timeout: 10000 })
      .not.toBe(original);

    const switched = await page.evaluate(() => localStorage.getItem('cube-layout'));
    await page.reload();
    await expect
      .poll(async () => page.evaluate(() => localStorage.getItem('cube-layout')), { timeout: 15000 })
      .toBe(switched);

    if (original) await page.evaluate((layout) => localStorage.setItem('cube-layout', layout), original);
  });

  test('全局搜索按路径定位菜单并跳转', async ({ page }) => {
    await page.goto('/');
    const search = page.locator('.tn-acts .action-btn').first();
    await expect(search).toBeVisible({ timeout: 20000 });
    test.skip((await page.locator('.tn-acts .action-btn').count()) < 1, '菜单搜索未启用');

    /** 结果行展示的是「分组 › 菜单名」面包屑，用末段精确匹配，避免命中 User link/token 等同名前缀项 */
    const openAndPick = async (keyword: string, leafName: string, expectedPath: string) => {
      await search.click();
      const dialog = page.locator('.menu-search-dialog');
      await expect(dialog).toBeVisible({ timeout: 15000 });
      await dialog.locator('.ms-input').fill(keyword);

      const target = dialog
        .locator('.ms-item')
        .filter({ has: page.locator('.ms-item-path', { hasText: new RegExp(`${leafName}$`) }) })
        .first();
      await expect(target).toBeVisible({ timeout: 15000 });
      await target.click();
      await expect(page).toHaveURL(new RegExp(`${expectedPath}$`), { timeout: 20000 });
    };

    await openAndPick('User', 'User', '/Admin/User');
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 20000 });

    // 同一会话内再跳一次，验证重复打开搜索与 SPA 内二次导航
    await openAndPick('Role', 'Role', '/Admin/Role');
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 20000 });
  });
});
