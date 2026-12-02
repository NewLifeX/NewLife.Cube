import { test, expect } from '@playwright/test';

const apiUrl = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';

/**
 * AI 助手悬浮球冒烟：登录后页面右下角渲染悬浮球，点击打开对话面板。
 *
 * 与 MVC E2E 同策略：后端 `AISwitch` 未开启时悬浮球按设计不渲染，此时跳过交互验证。
 */
test('AISwitch 开启时登录后显示 AI 助手悬浮球并可打开面板', async ({ page }) => {
  await page.goto('/');

  // 直接向后端确认 AI 开关，避免把「配置关闭」误判成「悬浮球丢失」
  const enabled = await page.evaluate(async (base) => {
    const token = localStorage.getItem('token') || '';
    const resp = await fetch(`${base}/Cube/GetAiConfig`, {
      headers: token ? { Authorization: `bearer ${token}` } : {},
    });
    if (!resp.ok) return false;
    const body = await resp.json();
    // 后端默认 camelCase（aiSwitch），兼容 PascalCase 输出
    const data = body?.data || {};
    return !!(data.aiSwitch ?? data.AISwitch);
  }, apiUrl);
  test.skip(!enabled, '后端 AISwitch 未开启，跳过悬浮球可见性验证');

  const fab = page.locator('.ai-fab');
  // 悬浮球依赖异步读取 /Cube/GetAiConfig，首屏多请求并发时给足等待时间
  await expect(fab).toBeVisible({ timeout: 15000 });

  await fab.click();
  await expect(page.locator('.ai-panel')).toBeVisible();
});
