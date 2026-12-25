import { test, expect } from '@playwright/test';

// Playwright 为每项测试创建独立的浏览器上下文，外观偏好只写入该上下文。
test.describe('Vue 全局界面能力', () => {
  test('六套主题的明暗模式保持壳层尺寸，刷新后恢复偏好', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto('/');
    await expect(page.locator('.wb-hero')).toBeVisible({ timeout: 20000 });
    await page.getByTestId('open-appearance').click();
    const root = page.locator('html');
    const geometry = () => page.evaluate(() =>
      ['.vue-sidebar', '.vue-topbar', '.vue-tabs', '.wb-hero'].map(selector => {
        const { x, y, width, height } = document.querySelector(selector)!.getBoundingClientRect();
        return [x, y, width, height];
      }),
    );
    const baseline = await geometry();
    expect(baseline[0][2]).toBe(232);
    expect(baseline[1][3]).toBe(64);
    expect(baseline[2][3]).toBe(42);
    expect(baseline[3].slice(0, 2)).toEqual([256, 123]);
    const colors = new Set<string>();
    for (const family of ['qinglan', 'qingchuan', 'songmo', 'mushan', 'xuansu', 'chapo']) {
      await page.getByTestId('theme-' + family).click();
      await expect(root).toHaveAttribute('data-theme', family);
      for (const mode of ['light', 'dark']) {
        await page.getByTestId('mode-' + mode).click();
        await expect(root).toHaveCSS('color-scheme', mode);
        colors.add(await root.evaluate(el => getComputedStyle(el).getPropertyValue('--el-color-primary')));
        expect(await geometry()).toEqual(baseline);
      }
    }
    expect(colors.size).toBe(12);
    await page.reload();
    await expect(root).toHaveAttribute('data-theme', 'chapo');
    await expect(root).toHaveCSS('color-scheme', 'dark');
    await expect(page.locator('.wb-hero')).toBeVisible();
    expect(await geometry()).toEqual(baseline);
  });

  test('紧凑密度独立持久化，恢复默认后回到舒适档', async ({ page }) => {
    await page.goto('/Admin/User');
    await page.getByTestId('open-appearance').click();
    await page.getByTestId('density-compact').click();
    await page.reload();
    await expect(page.locator('html')).toHaveAttribute('data-skin-density', 'compact');
    await page.getByTestId('open-appearance').click();
    await page.getByTestId('appearance-reset').click();
    await expect(page.locator('html')).toHaveAttribute('data-skin-density', 'comfortable');
  });

  test('直接打开业务页时固定工作台，关闭当前页返回工作台', async ({ page }) => {
    await page.goto('/Admin/User');
    const tabs = page.locator('.vue-tab');
    await expect(tabs.first()).toHaveClass(/is-home/);
    await expect(tabs.first().locator('.vue-tab-close')).toHaveCount(0);
    await page.locator('.vue-tab.is-active .vue-tab-close').click();
    await expect(page.locator('.wb-hero')).toBeVisible();
    await expect(tabs.first()).toHaveAttribute('aria-selected', 'true');
  });

  test('全局搜索按路径定位菜单并连续跳转', async ({ page }) => {
    await page.goto('/');
    const input = page.locator('.vue-global-search input');
    await expect(input).toBeVisible({ timeout: 20000 });
    for (const name of ['User', 'Role']) {
      await page.keyboard.press('Control+k');
      await expect(input).toBeFocused();
      await input.fill(name);
      await page.locator('.sb-item-path').filter({ hasText: new RegExp(name + '$', 'i') }).first().click();
      await expect(page).toHaveURL(new RegExp('/Admin/' + name + '$', 'i'));
      await expect(page.locator('.cube-table')).toBeVisible();
    }
  });
});
