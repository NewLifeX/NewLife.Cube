/**
 * 数据工坊 E2E：侧栏导航、5 个页面加载与工作台概览。
 *
 * 覆盖：
 * - 侧栏「数据工坊」恰好 5 个固定项：工作台 / 数据表 / 数据连接 / 查询与看板 / AI 建议；
 *   不出现数据列、数据查询以及隐藏的数据表/页面资源菜单；
 * - 5 个路由逐个加载：`.ds-page` 与标题可见，无 pageerror、无 HTTP 4xx/5xx API 请求；
 * - 工作台统计卡与待办来自 /api/DataStudio/Workbench/overview 的真实响应（用页面同一次响应做断言）；
 *   待办数据由用例通过接口自建（E2E_ 前缀页面 + 停用查询），不依赖任何 demo_ 种子数据，结束即清理。
 */
import { test, expect } from '@playwright/test';
import { adminToken, apiData, createApiContext, pollUntil, rawApi, tryApi } from './datastudio-helpers';

// 数据工坊为中文界面；固定语言避免 en-US 下菜单词表把个别菜单翻译成英文
test.use({ locale: 'zh-CN' });

interface Overview {
  databaseCount?: number;
  manualDatabaseCount?: number;
  tableCount?: number;
  enabledTableCount?: number;
  pageCount?: number;
  queryPageCount?: number;
  dashboardPageCount?: number;
  customPageCount?: number;
  pendingSuggestionCount?: number;
  pendingMetadataCount?: number;
  pendingSqlCount?: number;
  pendingHtmlCount?: number;
  pendingDdlCount?: number;
  databases?: Array<{ enable?: boolean; isManual?: boolean }>;
  tables?: Array<{ enable?: boolean; columnCount?: number; enabledColumnCount?: number }>;
  pages?: Array<{ code?: string; enable?: boolean; kind?: string }>;
  pendingSuggestions?: Array<{ kind?: string; status?: string }>;
  disabledQueries?: Array<{ pageCode?: string; pageDisplayName?: string; name?: string; displayName?: string }>;
  pendingVersions?: Array<{ id?: number }>;
}

function sidebarGroup(page: import('@playwright/test').Page, title: string) {
  return page
    .locator('.vue-sidebar .vue-nav-group')
    .filter({ has: page.locator('.vue-group-head', { hasText: title }) })
    .first();
}

test.describe('数据工坊 - 导航与工作台', () => {
  test('侧栏「数据工坊」恰好 5 个固定入口，不出现隐藏资源菜单与数据列', async ({ page }) => {
    await page.goto('/DataStudio/Workbench');
    await expect(page.locator('.vue-sidebar')).toBeVisible({ timeout: 20000 });

    const group = sidebarGroup(page, '数据工坊');
    await expect(group).toBeVisible({ timeout: 20000 });
    const head = group.locator(':scope > .vue-group-head');
    if ((await head.getAttribute('aria-expanded')) !== 'true') await head.click();

    const childTitles = group.locator(':scope > .vue-subnav > .vue-nav-item > .vue-nav-text');
    await expect(childTitles.first()).toBeVisible({ timeout: 10000 });
    // 固定 5 项、无额外项（E2E 资源菜单只用于权限，不应出现在侧栏）
    const titles = (await childTitles.allInnerTexts()).map((text) => text.trim()).sort();
    expect(titles).toEqual(['AI 建议', '工作台', '数据连接', '数据表', '查询与看板'].sort());

    // 整棵侧栏不应出现已隐藏/取消的入口
    const allTitles = (await page.locator('.vue-sidebar .vue-nav-text').allInnerTexts()).map((text) => text.trim());
    for (const hidden of ['数据列', '数据查询', '魔方智页']) {
      expect(allTitles, `侧栏不应出现「${hidden}」`).not.toContain(hidden);
    }
    // E2E 资源只用于权限、菜单隐藏，不应出现在侧栏
    expect(allTitles.some((title) => title.startsWith('E2E'))).toBeFalsy();
  });

  test('5 个路由逐个加载：.ds-page 可见、无 pageerror、无 4xx/5xx API 请求', async ({ page }) => {
    const pageErrors: string[] = [];
    const badResponses: string[] = [];
    page.on('pageerror', (err) => pageErrors.push(String(err?.message ?? err)));
    page.on('response', (response) => {
      const url = response.url();
      if ((url.includes('/api/') || url.includes('/Cube/')) && response.status() >= 400) {
        badResponses.push(`${response.status()} ${response.request().method()} ${url}`);
      }
    });

    const routes = [
      { path: '/DataStudio/Workbench', title: '工作台' },
      { path: '/DataStudio/StudioTable', title: '数据表' },
      { path: '/DataStudio/StudioDatabase', title: '数据连接' },
      { path: '/DataStudio/StudioPage', title: '查询与看板' },
      { path: '/DataStudio/Ai', title: 'AI 工作台' },
    ];

    for (const route of routes) {
      await test.step(`${route.path} (${route.title})`, async () => {
        pageErrors.length = 0;
        badResponses.length = 0;
        await page.goto(route.path);
        await expect(page.locator('.ds-page'), `${route.path} 应渲染 .ds-page`).toBeVisible({ timeout: 30000 });
        await expect(page.locator('.ds-page-title')).toHaveText(route.title, { timeout: 20000 });
        // 页面有标题与可见主体
        await expect(page.locator('.ds-page').locator('h1.ds-page-title')).toBeVisible();
        await page.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => undefined);
        expect(badResponses, `${route.path} 不应出现 HTTP 4xx/5xx 后端响应:\n${badResponses.join('\n')}`).toEqual([]);
        expect(pageErrors, `${route.path} 不应出现未捕获异常:\n${pageErrors.join('\n')}`).toEqual([]);
      });
    }
  });

  test('工作台统计卡与待办跟随 overview 真实数据（自建 E2E 停用查询）', async ({ page }) => {
    const stamp = `${Date.now()}_${Math.random().toString(36).slice(2, 7)}`;
    const pageCode = `e2e_wb_${stamp}`;
    const pageDisplay = `E2E工作台页_${stamp}`;
    const queryName = `E2E_WbDraft_${stamp}`;
    const queryDisplay = `E2E待办查询_${stamp}`;
    const api = await createApiContext();
    const token = await adminToken(api);
    let pageId = 0;
    let queryId = 0;
    try {
      // 全新库没有 demo 数据：自己创建一个页面和一条停用查询作为工作台待办
      const connectionList = await apiData<Array<{ id: number; name: string }>>(
        api,
        token,
        'get',
        '/api/DataStudio/StudioDatabase?pageSize=100',
      );
      const database = (connectionList ?? []).find((db) => db.name === 'Cube') ?? connectionList?.[0];
      expect(database, '全新库应至少有一个启动同步的数据连接').toBeTruthy();
      const pageRow = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioPage', {
        Code: pageCode,
        Name: pageDisplay,
        DisplayName: pageDisplay,
        Kind: 'query',
        Enable: true,
        Sort: 0,
      });
      pageId = pageRow.id;
      expect(pageId).toBeTruthy();
      const queryRow = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioQuery', {
        PageId: pageId,
        DatabaseId: database!.id,
        Name: queryName,
        DisplayName: queryDisplay,
        Sql: 'SELECT 1 AS Value',
        Parameters: '[]',
        Fields: '[{"name":"Value","label":"值"}]',
        Enable: false,
        Sort: 0,
      });
      queryId = queryRow.id;
      expect(queryId).toBeTruthy();
      // 等实体缓存能看到新建的停用查询，再让页面发起它自己的 overview 请求
      await pollUntil(async () => {
        const probe = await rawApi(api, token, 'get', '/api/DataStudio/Workbench/overview');
        const data = probe.body.data as Overview | undefined;
        return data?.disabledQueries?.some((q) => q.name === queryName) ? true : undefined;
      }, 'overview.disabledQueries 应包含自建的停用查询');

      const responsePromise = page.waitForResponse(
        (r) => r.url().includes('/api/DataStudio/Workbench/overview') && r.request().method() === 'GET',
        { timeout: 30000 },
      );
      await page.goto('/DataStudio/Workbench');
      const response = await responsePromise;
    expect(response.ok(), 'overview 接口应成功').toBeTruthy();
    const body = await response.json();
    expect(body.code).toBe(0);
    const overview = body.data as Overview;

    await expect(page.locator('.wb-content')).toBeVisible({ timeout: 30000 });
    const cards = page.locator('.ds-stat-card');
    await expect(cards).toHaveCount(4);

    // 按 workbench.logic.ts 的同一口径从接口响应推导期望值
    const databases = overview.databases ?? [];
    const tables = overview.tables ?? [];
    const pages = overview.pages ?? [];
    const pending = overview.pendingSuggestions ?? [];
    const databaseCount = overview.databaseCount ?? databases.length;
    const manualDatabaseCount = Math.min(
      databaseCount,
      overview.manualDatabaseCount ?? databases.filter((d) => d.isManual === true).length,
    );
    const tableCount = overview.tableCount ?? tables.length;
    const enabledTableCount = overview.enabledTableCount ?? tables.filter((t) => t.enable === true).length;
    const totalColumns = tables.reduce((sum, t) => sum + Math.max(0, Number(t.columnCount) || 0), 0);
    const enabledColumns = tables.reduce((sum, t) => sum + Math.max(0, Number(t.enabledColumnCount) || 0), 0);
    const tableNote = totalColumns > 0 ? `字段覆盖 ${enabledColumns} / ${totalColumns}` : tableCount > 0 ? '尚未配置字段' : '';
    const pageCount = overview.pageCount ?? pages.length;
    const kindCount = (kind: string) => pages.filter((p) => (p.kind || 'query').toLowerCase() === kind).length;
    const queryPageCount = overview.queryPageCount ?? kindCount('query');
    const dashboardPageCount = overview.dashboardPageCount ?? kindCount('dashboard');
    const customPageCount = overview.customPageCount ?? kindCount('custom');
    const pendingCount = overview.pendingSuggestionCount ?? pending.length;
    const kindPending = (kind: string) => pending.filter((p) => (p.kind || '').toLowerCase() === kind).length;
    const breakdown = [
      ['元数据', overview.pendingMetadataCount ?? kindPending('metadata')],
      ['SQL', overview.pendingSqlCount ?? kindPending('sql')],
      ['HTML', overview.pendingHtmlCount ?? kindPending('html')],
      ['DDL', overview.pendingDdlCount ?? kindPending('ddl')],
    ]
      .filter(([, count]) => Number(count) > 0)
      .map(([label, count]) => `${label} ${count}`)
      .join(' · ');
    const aiDetail =
      pendingCount > 0 ? `${breakdown ? `${breakdown}；` : ''}接受前不会改动数据` : '全部处理完毕，暂无待审草稿';

    const expected = [
      {
        label: '数据连接',
        value: String(databaseCount),
        detail: `自动同步 ${Math.max(0, databaseCount - manualDatabaseCount)} · 手工连接 ${manualDatabaseCount}`,
      },
      {
        label: '数据表',
        value: String(tableCount),
        detail: `${enabledTableCount} 已启用 · ${Math.max(0, tableCount - enabledTableCount)} 已停用`,
        note: tableNote,
      },
      {
        label: '页面',
        value: String(pageCount),
        detail: `${queryPageCount} 查询页 · ${dashboardPageCount} 看板 · ${customPageCount} 自定义 HTML`,
      },
      { label: '待审 AI 建议', value: String(pendingCount), detail: aiDetail },
    ];

    for (let i = 0; i < expected.length; i++) {
      const card = cards.nth(i);
      const exp = expected[i];
      await expect(card.locator('.ds-stat-label')).toHaveText(exp.label);
      // 数值部件里带单位，用开头数字匹配
      await expect(card.locator('.ds-stat-value')).toContainText(exp.value);
      await expect(card.locator('.wb-stat-detail')).toHaveText(exp.detail);
      if (exp.note) await expect(card.locator('.wb-stat-note')).toHaveText(exp.note);
    }
    // 统计与待办是同一时刻的真实数据：自建页面/停用查询必须出现在该响应与待办列表中
    expect(pages.some((p) => p.code === pageCode), '新建 E2E 页面应出现在 overview.pages').toBeTruthy();
    const disabledQueries = overview.disabledQueries ?? [];
    const ourQuery = disabledQueries.find((q) => q.name === queryName);
    expect(ourQuery, '新建的 E2E 停用查询应出现在 overview.disabledQueries').toBeTruthy();
    expect(ourQuery!.pageCode, '停用查询应指向自建 E2E 页面').toBe(pageCode);
    const todoPanel = page.locator('.wb-todo-panel');
    await expect(todoPanel).toBeVisible();
    const queryTodo = todoPanel.locator('.wb-todo').filter({ hasText: `${disabledQueries.length} 条停用的查询草稿等待复核` }).first();
    await expect(queryTodo).toBeVisible({ timeout: 20000 });
    const ourTitle = `${ourQuery!.pageDisplayName || ourQuery!.pageCode || '未指定页面'} / ${ourQuery!.displayName || ourQuery!.name}`;
    await expect(queryTodo).toContainText(ourTitle, { timeout: 20000 });
    // 待办面板计数徽标数与渲染的待办组数一致
    const todoCount = await todoPanel.locator('.wb-todo').count();
    await expect(todoPanel.locator('.ds-card-head .ds-pill')).toHaveText(String(todoCount));
    } finally {
      // 自建自清：先删从属查询再删页面
      if (queryId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioQuery/${queryId}`);
      if (pageId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioPage/${pageId}`);
      await api.dispose();
    }
  });
});
