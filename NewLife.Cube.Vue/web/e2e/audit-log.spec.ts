import { test, expect } from '@playwright/test';

/**
 * 审计日志专用工作区 E2E：
 * - 概览收起后整块隐藏，只在账本工具栏保留展开按钮；
 * - 真实筛选会同步到地址栏，并驱动列表、结果徽章与详情；
 * - 类别/操作深链自动展开“更多条件”，收起后显示隐藏条件数量；
 * - 原始记录以只读文本展开，不因展开动作丢失选中记录；
 * - userId 深链保留用户范围；窄屏下从账本进入详情抽屉并可关闭。
 */
test.describe('审计日志工作台', () => {
  test('失败筛选、重置与原始记录展开', async ({ page }) => {
    await page.goto('/Admin/Log');
    await expect(page.getByTestId('audit-log-page')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.audit-row').first()).toBeVisible({ timeout: 20000 });
    await expect(page.getByTestId('audit-stat-total')).toBeVisible({ timeout: 20000 });

    const ledgerToolbar = page.locator('.audit-ledger__head');
    await expect(ledgerToolbar.getByTestId('audit-readonly')).toBeVisible();
    await expect(ledgerToolbar.getByTestId('audit-refresh')).toBeVisible();
    await expect(page.getByTestId('audit-total')).toContainText(/共\s*\d[\d,]*\s*条/);

    const overviewToggle = page.getByTestId('audit-overview-toggle');
    await expect(overviewToggle).toHaveCount(1);
    await expect(overviewToggle).toHaveAttribute('aria-expanded', 'true');
    await overviewToggle.click();
    await expect(page.getByTestId('audit-log-page')).toHaveClass(/is-overview-collapsed/);
    await expect(page.getByTestId('audit-overview')).toBeHidden();
    await expect(page.getByTestId('audit-overview-summary')).toHaveCount(0);
    await expect(page.getByTestId('audit-overview-toggle')).toHaveCount(1);
    await expect(page.getByTestId('audit-overview-toggle')).toHaveAttribute(
      'aria-expanded',
      'false',
    );
    await expect(page.getByTestId('audit-overview-toggle')).toBeFocused();
    await page.getByTestId('audit-overview-toggle').click();
    await expect(page.getByTestId('audit-stat-total')).toBeVisible();
    await expect(page.getByTestId('audit-overview-toggle')).toHaveCount(1);
    await expect(page.getByTestId('audit-overview-toggle')).toHaveAttribute(
      'aria-expanded',
      'true',
    );
    await expect(page.getByTestId('audit-overview-toggle')).toBeFocused();

    await expect(page.getByTestId('audit-category')).toBeHidden();
    await expect(page.getByTestId('audit-action')).toBeHidden();
    await page.getByTestId('audit-more-filters').click();
    await expect(page.getByTestId('audit-category')).toBeVisible();
    await expect(page.getByTestId('audit-action')).toBeVisible();
    await expect(page.getByTestId('audit-collapse-filters')).toBeVisible();
    await page.getByTestId('audit-collapse-filters').click();
    await expect(page.getByTestId('audit-category')).toBeHidden();
    await expect(page.getByTestId('audit-more-filters')).toBeVisible();

    const failedResponse = page.waitForResponse(
      (response) =>
        /\/api\/Admin\/Log\?/.test(response.url()) && response.url().includes('success=false'),
    );
    await page.locator('.audit-outcome__btn', { hasText: '失败' }).click();
    await failedResponse;

    await expect(page).toHaveURL(/[?&]success=false(?:&|$)/);
    await expect(page.locator('.audit-row.is-failed').first()).toBeVisible({ timeout: 15000 });
    await expect(page.locator('.audit-row:not(.is-failed)')).toHaveCount(0);
    await expect(page.locator('.audit-detail__badge')).toHaveText('操作失败');

    await page.getByTestId('audit-reset').click();
    await expect(page).not.toHaveURL(/success=/);
    await expect(page.locator('.audit-row').first()).toBeVisible({ timeout: 15000 });

    const detail = page.getByTestId('audit-detail');
    await expect(detail).toBeVisible();
    const raw = detail.locator('.raw-record');
    await expect(raw).not.toHaveAttribute('open', '');
    await raw.locator('summary').click();
    await expect(raw).toHaveAttribute('open', '');
    await expect(raw.locator('.raw-record__body, .raw-record__empty').first()).toBeVisible();
    await expect(page.locator('.audit-row.is-active')).toHaveCount(1);
  });

  test('类别与操作深链自动展开更多条件，收起后显示隐藏条件数量', async ({ page }) => {
    await page.goto(
      `/Admin/Log?category=${encodeURIComponent('访问')}&action=${encodeURIComponent('拒绝')}`,
    );
    await expect(page.getByTestId('audit-log-page')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.audit-row').first()).toBeVisible({ timeout: 20000 });
    await expect(page.getByTestId('audit-category')).toBeVisible();
    await expect(page.getByTestId('audit-action')).toBeVisible();
    await expect(page.getByTestId('audit-collapse-filters')).toBeVisible();
    await expect(page.getByTestId('audit-more-filters')).toHaveCount(0);

    await page.getByTestId('audit-collapse-filters').click();
    await expect(page.getByTestId('audit-category')).toBeHidden();
    await expect(page.getByTestId('audit-action')).toBeHidden();
    await expect(page.getByTestId('audit-more-filters')).toBeVisible();
    await expect(page.getByTestId('audit-more-count')).toHaveText('2');
    await expect(page).toHaveURL(/category=/);

    await page.getByTestId('audit-more-filters').click();
    await expect(page.getByTestId('audit-category')).toBeVisible();
    await page.getByTestId('audit-reset').click();
    await expect(page).not.toHaveURL(/category=/);
    await expect(page).not.toHaveURL(/action=/);
  });

  test('userId 深链与窄屏详情抽屉', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/Admin/Log?userId=1');

    await expect(page.getByTestId('audit-log-page')).toBeVisible({ timeout: 20000 });
    await expect(page.locator('.audit-filters__scope-chip')).toContainText('#1');
    await expect(page.getByTestId('audit-category')).toBeHidden();
    await expect(page.getByTestId('audit-more-filters')).toBeVisible();
    await expect(page.locator('.audit-row').first()).toBeVisible({ timeout: 20000 });

    await page.locator('.audit-row').first().click();
    const drawer = page.locator('.el-drawer:has(.audit-drawer)');
    await expect(drawer).toBeVisible({ timeout: 5000 });
    await expect(drawer.locator('.audit-detail')).toBeVisible();
    await expect(drawer.locator('.audit-detail__title')).not.toBeEmpty();

    await page.keyboard.press('Escape');
    await expect(drawer).toBeHidden({ timeout: 5000 });
  });
});
