import { test, expect, type Page } from '@playwright/test';

const apiUrl = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';

/** 直接向后端确认 AI 开关，避免把「配置关闭」误判成「悬浮球丢失」 */
async function isAiEnabled(page: Page): Promise<boolean> {
  return page.evaluate(async (base) => {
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
}

/** 打开 AI 助手面板（悬浮球依赖异步读取 GetAiConfig，首屏多请求并发时给足等待时间） */
async function openAiPanel(page: Page) {
  const fab = page.locator('.ai-fab');
  await expect(fab).toBeVisible({ timeout: 15000 });
  await fab.click();
  await expect(page.locator('.ai-panel')).toBeVisible();
}

/**
 * AI 助手悬浮球冒烟：登录后页面右下角渲染悬浮球，点击打开对话面板。
 *
 * 与 MVC E2E 同策略：后端 `AISwitch` 未开启时悬浮球按设计不渲染，此时跳过交互验证。
 */
test('AISwitch 开启时登录后显示 AI 助手悬浮球并可打开面板', async ({ page }) => {
  await page.goto('/');
  test.skip(!(await isAiEnabled(page)), '后端 AISwitch 未开启，跳过悬浮球可见性验证');

  await openAiPanel(page);
});

/**
 * 流式渲染回归：把 AiChat 换成「分两段、间隔 3 秒」的 SSE 流，
 * 断言第一段到达后已经显示、且此时还没有第二段；最后两段都在。
 *
 * 组件曾把消息对象以原始对象形式塞进响应式数组，后续 html 赋值不触发更新，
 * 表现为整条回复等流结束才一次性出现（无流式输出）。
 */
test('AI 回复按增量逐段渲染（流式输出）', async ({ page }) => {
  await page.addInitScript(() => {
    const original = window.fetch;
    window.fetch = (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
      if (!url.includes('/Ai/AiChat')) return original(input, init);

      const encoder = new TextEncoder();
      let controller: ReadableStreamDefaultController<Uint8Array>;
      const stream = new ReadableStream<Uint8Array>({
        start(c) {
          controller = c;
        },
      });
      const send = (content: string) =>
        controller.enqueue(encoder.encode(`data: ${JSON.stringify({ type: 'content_delta', content })}\n\n`));
      setTimeout(() => send('# 第一段\n\n正在分析'), 200);
      setTimeout(() => send('\n\n## 第二段\n\n分析完成'), 3000);
      setTimeout(() => controller.close(), 3400);

      return Promise.resolve(
        new Response(stream, { status: 200, headers: { 'Content-Type': 'text/event-stream' } }),
      );
    };
  });

  await page.goto('/');
  test.skip(!(await isAiEnabled(page)), '后端 AISwitch 未开启，跳过流式渲染验证');
  await openAiPanel(page);

  await page.locator('.ai-panel-footer textarea').fill('分析当前列表数据');
  await page.locator('.ai-panel-footer button.el-button--primary').click();

  const bubble = page.locator('.ai-panel .ai-msg .ai-bubble').last();
  await expect(bubble).toContainText('第一段', { timeout: 6000 });
  await expect(bubble).not.toContainText('第二段');
  await expect(bubble).toContainText('第二段', { timeout: 10000 });
});

/**
 * Markdown 渲染回归：marked v18 要求完整 Renderer 实例，局部 renderer 对象会导致
 * `this.renderer.heading/paragraph is not a function`，并把渲染异常误报成 AI 未启用。
 * 这里拦截 SSE 返回固定 Markdown，不依赖真实大模型。
 */
test('AI 回复的 Markdown 正常渲染且不再出现 renderer 报错', async ({ page }) => {
  await page.goto('/');
  test.skip(!(await isAiEnabled(page)), '后端 AISwitch 未开启，跳过 Markdown 渲染验证');

  await openAiPanel(page);

  const markdown = '# 分析结果\n\n当前共有 **2** 条记录。\n\n```js\nconsole.log(1)\n```';
  await page.route('**/Ai/AiChat', async (route) => {
    const events = [
      { type: 'content_delta', content: markdown },
      { type: 'message_done' },
    ];
    await route.fulfill({
      status: 200,
      contentType: 'text/event-stream',
      body: events.map((e) => `data: ${JSON.stringify(e)}\n\n`).join(''),
    });
  });

  await page.locator('.ai-panel-footer textarea').fill('分析当前列表数据');
  await page.locator('.ai-panel-footer button.el-button--primary').click();

  const bubble = page.locator('.ai-panel .ai-msg .ai-bubble').last();
  await expect(bubble.locator('h1')).toHaveText('分析结果');
  await expect(bubble.locator('strong')).toHaveText('2');
  await expect(bubble.locator('pre code')).toContainText('console.log(1)');
  await expect(page.locator('.ai-panel')).not.toContainText('renderer');
  await expect(page.locator('.ai-panel')).not.toContainText('请确认 AI 服务已启用');

  // 回归：消息元素不能继承根容器的 fixed 定位（曾把整条回复铺满全屏，挡住页面）
  const panelBox = await page.locator('.ai-panel').boundingBox();
  const bubbleBox = await bubble.boundingBox();
  expect(panelBox && bubbleBox).toBeTruthy();
  expect(bubbleBox!.x).toBeGreaterThanOrEqual(panelBox!.x);
  expect(bubbleBox!.width).toBeLessThanOrEqual(panelBox!.width + 1);
  expect(bubbleBox!.y).toBeGreaterThanOrEqual(panelBox!.y);
  const viewport = page.viewportSize()!;
  expect(await page.evaluate(() => document.body.scrollWidth)).toBeLessThanOrEqual(viewport.width + 1);
});
