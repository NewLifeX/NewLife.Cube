/**
 * 数据工坊 E2E：侧栏菜单与页面加载。
 *
 * 覆盖：
 * - 「数据工坊」下只暴露 数据工坊工作台/数据页面/数据查询/数据表/数据连接 5 个固定入口，数据列不再单独占菜单；
 * - 数据连接、数据表、数据查询、数据页面、数据列（直达）、数据工坊工作台逐页加载，无 pageerror、无 4xx/5xx 接口。
 *
 * 运行：PLAYWRIGHT_BASE_URL=http://localhost:5187 PLAYWRIGHT_API_URL=http://localhost:7199 pnpm exec playwright test e2e/datastudio-navigation.spec.ts --timeout=180000 --global-timeout=180000
 */
import { test, expect } from '@playwright/test';

// 数据工坊为中文界面，固定语言避免 en-US 下后端菜单词表把部分菜单名翻译成英文（如 StudioTable -> Table）
test.use({ locale: 'zh-CN' });

/** 当前应用壳层（VueLayout）侧栏的分组与子菜单文本 */
function sidebarGroup(page: import('@playwright/test').Page, title: string) {
  return page
    .locator('.vue-sidebar .vue-nav-group')
    .filter({ has: page.locator('.vue-group-head', { hasText: title }) })
    .first();
}

test.describe('数据工坊 - 菜单与页面加载', () => {
  test('侧栏「数据工坊」固定 5 项入口且不显示数据列', async ({ page }) => {
    await page.goto('/Admin/Index');
    await expect(page.locator('.vue-sidebar')).toBeVisible({ timeout: 20000 });

    const group = sidebarGroup(page, '数据工坊');
    await expect(group).toBeVisible({ timeout: 20000 });

    // 若分组未展开，点击展开；已展开则保持
    const head = group.locator(':scope > .vue-group-head');
    if ((await head.getAttribute('aria-expanded')) !== 'true') {
      await head.click();
    }
    const childTitles = group.locator(':scope > .vue-subnav > .vue-nav-item > .vue-nav-text');
    await expect(childTitles.first()).toBeVisible({ timeout: 10000 });

    // 页面上可能并行存在其它 E2E 用例动态创建的资源菜单（显示名都以 E2E 开头），排除后再做精确基线断言
    const titles = (await childTitles.allInnerTexts()).map((text) => text.trim()).filter(Boolean);
    const baseline = titles.filter((title) => !title.startsWith('E2E')).sort();
    expect(baseline).toEqual(['数据查询', '数据表', '数据连接', '数据页面', '数据工坊工作台'].sort());
    expect(titles).not.toContain('数据列');
    // 固定 5 项必须都在
    for (const name of ['数据工坊工作台', '数据页面', '数据查询', '数据表', '数据连接']) {
      expect(titles).toContain(name);
    }
    // 整棵侧栏都不应出现「数据列」
    const allTitles = (await page.locator('.vue-sidebar .vue-nav-text').allInnerTexts()).map((text) => text.trim());
    expect(allTitles).not.toContain('数据列');
  });

  test('数据连接、数据表、数据查询、数据页面、数据列直达与工作台均可加载且无接口错误', async ({ page }) => {
    const pageErrors: string[] = [];
    const badResponses: string[] = [];
    page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));
    page.on('response', (response) => {
      const url = response.url();
      const isBackend = url.includes('/api/') || url.includes('/Cube/');
      if (isBackend && response.status() >= 400) {
        badResponses.push(`${response.status()} ${response.request().method()} ${url}`);
      }
    });

    const routes = [
      { path: '/DataStudio/StudioDatabase', key: '.cube-table' },
      { path: '/DataStudio/StudioTable', key: '.cube-table' },
      { path: '/DataStudio/StudioQuery', key: '.cube-table' },
      { path: '/DataStudio/StudioPage', key: '.cube-table' },
      { path: '/DataStudio/StudioColumn', key: '.cube-table' },
      { path: '/DataStudio/Ai', key: '.ds-workspace' },
    ];

    for (const route of routes) {
      await test.step(route.path, async () => {
        pageErrors.length = 0;
        badResponses.length = 0;
        await page.goto(route.path);
        await expect(page.locator(route.key), `${route.path} 关键元素应可见`).toBeVisible({ timeout: 30000 });
        if (route.path === '/DataStudio/Ai') {
          // 工作台三页签：AI 建议 / AI 生成 / 页面版本
          const tabs = page.locator('.ds-workspace .el-tabs__item');
          await expect(tabs.first()).toBeVisible({ timeout: 15000 });
          expect(await tabs.count()).toBe(3);
        }
        // 等页面首屏请求全部结束后再判定无 4xx/5xx，避免把未完成的请求误判为通过
        await page.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => undefined);
        expect(badResponses, `${route.path} 不应出现 4xx/5xx 后端请求:\n${badResponses.join('\n')}`).toEqual([]);
        expect(pageErrors, `${route.path} 不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
      });
    }
  });
});
