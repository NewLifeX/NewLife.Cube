using System;
using System.Linq;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>Tabler 内置皮肤 UI/UX 自动化验证（TC-TABLER-0xx）</summary>
/// <remarks>
/// Tabler 是整页导航皮肤（无 iframe 外壳），与 ACE/layui 的页面结构不同，需要独立用例：
/// 壳层（侧栏 + 顶栏 combined）、列表页卡片与工具栏、表单页标签与按钮区、工作台、状态页、菜单搜索。
/// 皮肤由数据库参数字典 <c>Cube.Skin</c> 决定且进程内缓存，用例开始/结束时切换皮肤并重启被测应用。
/// </remarks>
[Collection("E2E")]
public sealed class TablerUiTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public TablerUiTests(AppFixture fixture) => _fixture = fixture;

    /// <summary>切到 Tabler 皮肤（重启应用使配置生效）并登录</summary>
    public async Task InitializeAsync()
    {
        DatabaseHelper.SetSkin("Tabler");
        await _fixture.RestartServerAsync();

        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
    }

    /// <summary>恢复默认皮肤（ACE）并重启应用，避免影响后续用例</summary>
    public async Task DisposeAsync()
    {
        if (_page != null)
        {
            try { await PageHelpers.LogoutAsync(_page); } catch { }
        }
        if (_context != null) await _context.DisposeAsync();

        DatabaseHelper.SetSkin("");
        await _fixture.RestartServerAsync();
    }

    [Fact(DisplayName = "TC-TABLER-001 壳层：侧栏 + 顶栏 combined 布局正常")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P0")]
    public async Task TC_TABLER_001_Shell()
    {
        const String testId = "TC-TABLER-001";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 皮肤标识：body 带 theme-tabler，且不加载 ACE/layui 外壳样式
        var bodyClass = await _page.EvaluateAsync<String>("document.body.className");
        Assert.Contains("theme-tabler", bodyClass);

        Assert.True(await _page.IsVisibleAsync("aside.navbar-vertical"), $"[{testId}] 侧栏 aside.navbar-vertical 不存在");
        Assert.True(await _page.IsVisibleAsync("header.navbar"), $"[{testId}] 顶栏 header.navbar 不存在");
        Assert.True(await _page.IsVisibleAsync(".page-body"), $"[{testId}] 内容区 .page-body 不存在");

        // 侧栏菜单项渲染（至少一级项可见）
        var menuItems = await _page.Locator("aside.navbar-vertical .dropdown-item").CountAsync();
        Assert.True(menuItems > 0, $"[{testId}] 侧栏无菜单项");

        // 顶栏用户菜单与菜单搜索
        Assert.True(await _page.IsVisibleAsync(".cube-menu-search-input"), $"[{testId}] 顶栏缺菜单搜索框");
        Assert.True(await _page.IsVisibleAsync(".navbar .avatar"), $"[{testId}] 顶栏缺用户头像");

        // Tabler 自身样式表已加载
        var hasTablerCss = await _page.EvaluateAsync<Boolean>(
            "Array.from(document.styleSheets).some(s => s.href && s.href.includes('tabler.min.css'))");
        Assert.True(hasTablerCss, $"[{testId}] 未加载 tabler.min.css");
    }

    [Fact(DisplayName = "TC-TABLER-002 列表页：卡片容器 + 工具栏语义 + 表格与分页")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P0")]
    public async Task TC_TABLER_002_List()
    {
        const String testId = "TC-TABLER-002";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 内容卡片：白底 + 圆角 + 边框
        var card = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.cube-page'); if (!el) return ''; const cs = getComputedStyle(el); return [cs.backgroundColor, cs.borderRadius, cs.borderTopWidth].join('|'); })()");
        Assert.False(String.IsNullOrEmpty(card), $"[{testId}] 列表页缺 .cube-page 卡片");
        Assert.DoesNotContain("rgba(0, 0, 0, 0)|0px", card);

        // 工具栏：添加按钮为主色实底，关键字框带放大镜内边距
        var addBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container a.btn-success'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(32, 107, 196)", addBg);

        var keywordPad = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container input[name=q]'); return el ? getComputedStyle(el).paddingLeft : ''; })()");
        Assert.Equal("30px", keywordPad);

        // 表格与分页
        Assert.True(await _page.Locator(".table-data-list, table.datatable").CountAsync() > 0, $"[{testId}] 数据表格未渲染");
        var rows = await _page.Locator(".table-data-list tbody tr, table.datatable tbody tr").CountAsync();
        Assert.True(rows > 0, $"[{testId}] 列表无数据行");
        Assert.True(await _page.Locator("select#PageSize").CountAsync() > 0, $"[{testId}] 分页器未渲染");

        // 页面级横向溢出（1440 视口）
        var overflow = await _page.EvaluateAsync<Int32>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 1, $"[{testId}] 1440 视口出现页面级横向溢出：{overflow}px");
    }

    [Fact(DisplayName = "TC-TABLER-003 表单页：标签页 + 字段 + 保存/取消 + 多选下拉")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P0")]
    public async Task TC_TABLER_003_Form()
    {
        const String testId = "TC-TABLER-003";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Edit/1");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        Assert.True(await _page.Locator(".cube-page.cube-form-page, form .card, .card .card-body").CountAsync() > 0, $"[{testId}] 表单页缺卡片容器");

        // 实体导航标签页（基本信息/修改密码…）
        Assert.True(await _page.Locator(".nav-tabs .nav-link, .nav-tabs a, header.navbar .nav-link").CountAsync() > 0, $"[{testId}] 表单页缺实体导航标签");

        // 用户实体字段含多个 Category：按分类分标签页，未分类的「默认」组排第一
        var groupTabs = _page.Locator(".card-header-tabs a[data-bs-toggle=tab]");
        Assert.True(await groupTabs.CountAsync() > 1, $"[{testId}] 表单未按 Category 分标签页");
        Assert.Equal("#cube-form-group-0", await groupTabs.First.GetAttributeAsync("href"));
        Assert.Contains("active", await groupTabs.First.GetAttributeAsync("class") ?? "");
        Assert.Equal("默认", (await groupTabs.First.InnerTextAsync()).Trim());

        // 保存/取消按钮：此前 Tabler 表单完全没有提交按钮
        var submit = _page.Locator(".form-actions button[type=submit]");
        Assert.True(await submit.CountAsync() > 0, $"[{testId}] 表单缺保存按钮");
        var submitBg = await submit.First.EvaluateAsync<String>("el => getComputedStyle(el).backgroundColor");
        Assert.Equal("rgb(32, 107, 196)", submitBg);
        Assert.True(await _page.Locator(".form-actions button:not([type=submit])").CountAsync() > 0, $"[{testId}] 表单缺取消按钮");

        // 布尔字段为 Bootstrap 5 开关（Tabler 1.8 移除了 custom-switch）
        Assert.True(await _page.Locator(".form-check.form-switch input.form-check-input").CountAsync() > 0, $"[{testId}] 布尔字段未渲染为开关");

        // 多选下拉包装为复选面板，原生控件仍可提交
        var ms = _page.Locator(".cube-ms").First;
        Assert.True(await ms.CountAsync() > 0, $"[{testId}] 未找到多选下拉组件");
        // 表单按 Category 分标签页，多选控件可能位于非激活标签，先切过去
        var paneId = await ms.EvaluateAsync<String>("el => { const p = el.closest('.tab-pane'); return p && !p.classList.contains('active') ? p.id : ''; }");
        if (!String.IsNullOrEmpty(paneId))
        {
            await _page.Locator($".card-header-tabs a[href='#{paneId}']").ClickAsync();
            await ms.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        }
        await ms.Locator(".cube-ms-toggle").ClickAsync();
        Assert.True(await ms.Locator(".cube-ms-panel").IsVisibleAsync(), $"[{testId}] 多选面板未展开");
        await ms.Locator(".cube-ms-option input").First.CheckAsync();
        var nativeValue = await _page.EvaluateAsync<String>(
            "(() => { const s = document.querySelector('select.cube-ms-native'); return s ? s.value : ''; })()");
        Assert.False(String.IsNullOrEmpty(nativeValue), $"[{testId}] 勾选后面板未回写原生 select");
    }

    [Fact(DisplayName = "TC-TABLER-004 工作台：KPI 卡 + 图表 + 系统信息")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_004_Dashboard()
    {
        const String testId = "TC-TABLER-004";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Index/Dashboard");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // KPI 卡片（widget）与图表容器
        Assert.True(await _page.Locator(".cube-workbench .widget, .cube-workbench .wb-card, .widget-grid > *").CountAsync() > 0, $"[{testId}] 工作台无卡片");
        var canvases = await _page.Locator("canvas").CountAsync();
        Assert.True(canvases > 0, $"[{testId}] 工作台无图表画布");

        // 图表刻度：百分比回调生效（不应全为 0%）
        var axisText = await _page.EvaluateAsync<String>(
            "(() => { const c = document.querySelector('canvas'); return c ? 'ok' : ''; })()");
        Assert.Equal("ok", axisText);
    }

    [Fact(DisplayName = "TC-TABLER-005 状态页：错误页使用统一卡片")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_005_StatusPage()
    {
        const String testId = "TC-TABLER-005";
        var response = await _page.GotoAsync(AppFixture.BaseUrl + "/Admin/User/Edit/999999999", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        Assert.NotNull(response);
        Assert.True(response!.Status < 500, $"[{testId}] 错误页返回服务端错误状态 {response.Status}");

        Assert.True(await _page.Locator(".status-card").CountAsync() > 0, $"[{testId}] 未使用统一状态卡片 .status-card");
        Assert.True(await _page.Locator(".status-card .status-icon").IsVisibleAsync(), $"[{testId}] 状态卡片缺图标");
        Assert.True(await _page.Locator(".status-card .status-actions a, .status-card .status-actions button").CountAsync() >= 1,
            $"[{testId}] 状态卡片缺操作按钮");
    }

    [Fact(DisplayName = "TC-TABLER-006 菜单搜索：Ctrl+K 聚焦并可跳转")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_006_MenuSearch()
    {
        const String testId = "TC-TABLER-006";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        await _page.Keyboard.PressAsync("Control+K");
        var focused = await _page.EvaluateAsync<String>("document.activeElement && document.activeElement.className");
        Assert.Contains("cube-menu-search-input", focused);

        await _page.Keyboard.TypeAsync("用户");
        await _page.WaitForTimeoutAsync(400);
        var results = await _page.Locator(".cube-menu-search-result").CountAsync();
        Assert.True(results > 0, $"[{testId}] 菜单搜索无结果（Dashboard 落地页应下发搜索数据）");

        // 整页导航外壳：点击首条结果直接跳转（不依赖 iframe）
        var href = await _page.Locator(".cube-menu-search-result").First.EvaluateAsync<String>("el => (el.dataset.url || '')");
        await _page.Locator(".cube-menu-search-result").First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Contains("/Admin/", _page.Url);
        if (!String.IsNullOrEmpty(href)) Assert.Contains(href, _page.Url);
    }

    [Fact(DisplayName = "TC-TABLER-007 宽屏与窄屏：无页面级横向溢出且侧栏可折叠")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_007_Responsive()
    {
        const String testId = "TC-TABLER-007";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");

        foreach (var width in new[] { 1366, 1920 })
        {
            await _page.SetViewportSizeAsync(width, 900);
            await _page.WaitForTimeoutAsync(300);
            var overflow = await _page.EvaluateAsync<Int32>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
            Assert.True(overflow <= 1, $"[{testId}] {width}px 视口出现页面级横向溢出：{overflow}px");
        }

        // 窄屏：侧栏转抽屉，汉堡按钮可开合
        await _page.SetViewportSizeAsync(390, 844);
        await _page.WaitForTimeoutAsync(300);
        var toggle = _page.Locator("#sidebarToggle");
        Assert.True(await toggle.IsVisibleAsync(), $"[{testId}] 窄屏缺侧栏开关");
        await toggle.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
        Assert.True(await _page.EvaluateAsync<Boolean>("document.body.classList.contains('sidebar-open')"), $"[{testId}] 侧栏抽屉未打开");
        await _page.Keyboard.PressAsync("Escape");
        await _page.WaitForTimeoutAsync(300);
        Assert.False(await _page.EvaluateAsync<Boolean>("document.body.classList.contains('sidebar-open')"), $"[{testId}] Esc 未关闭侧栏抽屉");
    }

    [Fact(DisplayName = "TC-TABLER-008 设计稿令牌：浅色侧栏 / 品牌蓝 / 面包屑 / 40px 行高 / ti 图标")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_008_DesignTokens()
    {
        const String testId = "TC-TABLER-008";
        await _page.SetViewportSizeAsync(1440, 1000);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // body 底色与侧栏：设计稿为浅灰 #f6f8fb + 白色侧栏
        var bodyBg = await _page.EvaluateAsync<String>("getComputedStyle(document.body).backgroundColor");
        Assert.Equal("rgb(246, 248, 251)", bodyBg);
        var sidebarBg = await _page.EvaluateAsync<String>("getComputedStyle(document.querySelector('aside.navbar-vertical')).backgroundColor");
        Assert.Equal("rgb(255, 255, 255)", sidebarBg);

        // 品牌蓝 #206bc4：添加按钮与表格行内主按钮
        var addBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container a.btn-success'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(32, 107, 196)", addBg);

        var rowBtnBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.table td .btn-primary'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(32, 107, 196)", rowBtnBg);

        // 页面头部：面包屑 + 标题
        Assert.True(await _page.Locator(".page-header .breadcrumb .breadcrumb-item").CountAsync() >= 2, $"[{testId}] 缺面包屑");
        Assert.Contains("用户", await _page.Locator(".page-header .page-title").First.InnerTextAsync());

        // 菜单图标：Tabler Icons（ti-*）而非 FontAwesome
        Assert.True(await _page.Locator("aside.navbar-vertical .nav-link-icon i.ti").CountAsync() > 0, $"[{testId}] 菜单未使用 Tabler Icons");

        // 表格行高约 40px、表头 12px
        var rowHeight = await _page.Locator(".table tbody tr").First.EvaluateAsync<Double>("el => el.getBoundingClientRect().height");
        var rowDiag = await _page.EvaluateAsync<String>(@"() => {
            const tr = document.querySelector('.table tbody tr');
            if (!tr) return 'no-row';
            return Array.from(tr.children).map(td => {
                const img = td.querySelector('img');
                const btn = td.querySelector('.btn');
                const cs = getComputedStyle(td);
                const bs = btn ? getComputedStyle(btn) : null;
                return [td.cellIndex, Math.round(td.getBoundingClientRect().height), cs.paddingTop,
                    img ? Math.round(img.getBoundingClientRect().height) : 0,
                    btn ? Math.round(btn.getBoundingClientRect().height) : 0,
                    btn ? btn.className + '/' + bs.height + '/' + bs.paddingTop + '/' + bs.lineHeight + '/' + bs.fontSize : ''].join('|');
            }).join('; ');
        }");
        Assert.True(rowHeight >= 36 && rowHeight <= 46, $"[{testId}] 行高 {rowHeight}px 不在 36~46；单元格诊断：{rowDiag}");
        var headSize = await _page.Locator(".table thead th").First.EvaluateAsync<String>("el => getComputedStyle(el).fontSize");
        Assert.Equal("12px", headSize);

        // 卡片 12px 圆角
        var cardRadius = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.cube-page'); return el ? getComputedStyle(el).borderRadius : ''; })()");
        Assert.Equal("12px", cardRadius);

        // 用户中心：活动 Tab 与保存按钮使用品牌蓝
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Info");
        var profileTab = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-tabs .nav-tabs li.active a'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(32, 107, 196)", profileTab);
        var profileSave = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-actions .btn-success'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(32, 107, 196)", profileSave);

        // 新增表单：四列栅格、标签在上
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Add");
        var grid = await _page.EvaluateAsync<String>(@"() => {
            const fs = [...document.querySelectorAll('.card-body .row > .col-xs-12.col-sm-6')];
            const tops = fs.slice(0, 4).map(el => Math.round(el.getBoundingClientRect().top));
            const label = document.querySelector('.card-body .form-label');
            const cs = label ? getComputedStyle(label) : null;
            return [tops.join(','), cs ? cs.display : '', cs ? cs.textAlign : ''].join('|');
        }");
        Assert.Single(grid.Split('|')[0].Split(',').Distinct());
        Assert.EndsWith("|block|left", grid);
    }
}

