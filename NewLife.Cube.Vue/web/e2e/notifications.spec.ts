import { test, expect } from '@playwright/test';

/**
 * 消息通知前端冒烟：导航栏铃铛可见，消息中心路由可加载。
 * 已读/处理等交互依赖真实通知数据，由接口层单元测试覆盖。
 */
test.describe('消息通知', () => {
  test('实时通知流走服务路由（不带 /api）且连接成功', async ({ page }) => {
    // 回归：EventSource 不走请求拦截器，曾把 /Notify/Stream 拼成 /api/Notify/Stream 而 404，
    // 实时推送永远连不上，只能退化为轮询
    // 用 pathname 精确匹配，避免把签发票据的 /Notify/StreamTicket 当成长连接
    const isStream = (url: string) => new URL(url).pathname.endsWith('/Notify/Stream');
    const requestPromise = page.waitForRequest((request) => isStream(request.url()), { timeout: 30000 });
    const responsePromise = page.waitForResponse((item) => isStream(item.url()), { timeout: 30000 });

    await page.goto('/');
    const streamRequest = await requestPromise;
    const response = await responsePromise;

    expect(new URL(streamRequest.url()).pathname).toBe('/Notify/Stream');
    expect(response.status()).toBe(200);
  });

  test('导航栏铃铛与消息中心页面可加载', async ({ page }) => {
    await page.goto('/');

    const bell = page.locator('.notify-badge button').first();
    await expect(bell).toBeVisible();

    await page.goto('/notifications');
    // 首次访问需要 Vite 冷编译页面 chunk，10 个并行 worker 下会比常规路由慢
    await expect(page.locator('.notification-page')).toBeVisible({ timeout: 30000 });
    await expect(page.locator('.notification-page h2')).toBeVisible({ timeout: 30000 });
  });
});
