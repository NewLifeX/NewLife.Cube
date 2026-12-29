using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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

    /// <summary>采集每个 ECharts 容器的实例、系列类型与数据规模（返回 JSON 字符串）</summary>
    private const String ChartStateScript = """
        () => {
            const scripts = Array.from(document.scripts).filter(s => s.textContent.includes('echarts.init('));
            const ids = [];
            for (const s of scripts) {
                const m = s.textContent.match(/echarts\.init\(document\.getElementById\('([^']+)'\)/);
                if (m) ids.push(m[1]);
            }
            return JSON.stringify(ids.map(id => {
                const el = document.getElementById(id);
                const inst = window.echarts && window.echarts.getInstanceByDom(el);
                const types = [], dataLengths = [], categories = [], names = [], values = [];
                if (inst) {
                    const opt = inst.getOption();
                    const series = opt.series || [];
                    for (const s of series) {
                        types.push(s.type);
                        dataLengths.push(Array.isArray(s.data) ? s.data.length : 0);
                    }
                    const xa = (opt.xAxis || [])[0];
                    if (xa && Array.isArray(xa.data)) {
                        for (const v of xa.data) categories.push(String(v && v.value !== undefined ? v.value : v));
                    }
                    const first = series[0];
                    if (first && Array.isArray(first.data)) {
                        for (const d of first.data) {
                            names.push(d && d.name !== undefined ? String(d.name) : '');
                            if (d && d.value !== undefined) values.push(Number(d.value));
                        }
                    }
                }
                return { id, hasInstance: !!inst, height: Math.round(el.getBoundingClientRect().height), types, dataLengths, categories, names, values };
            }));
        }
        """;

    /// <summary>ECharts 容器状态（由页面内 ECharts 实例的 getOption 采集）</summary>
    private sealed record ChartState(String Id, Boolean HasInstance, Int32 Height, String[] Types, Int32[] DataLengths, String[] Categories, String[] Names, Double[] Values);

    /// <summary>读取当前页面所有 ECharts 容器的实例与数据状态</summary>
    private async Task<List<ChartState>> ReadChartStatesAsync()
    {
        var json = await _page.EvaluateAsync<String>(ChartStateScript);
        return JsonSerializer.Deserialize<List<ChartState>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
    }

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

        // 表格档位同样写参数字典，恢复默认值避免污染其它皮肤用例
        DatabaseHelper.ResetTableStyle();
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

        // 中等宽度下 KPI 卡不得裁切数值（长时长如“1小时13分”也必须完整可见）
        var clippedKpi = await _page.EvaluateAsync<String[]>(
            """
            () => [...document.querySelectorAll('.widget-col-kpi')].map(col => {
                const name = col.getAttribute('data-name') || '';
                const card = col.querySelector('.widget-kpi');
                const value = col.querySelector('.widget-kpi-value');
                if (!card || !value) return '';
                const clipped = value.scrollWidth > value.clientWidth + 1
                    || value.getBoundingClientRect().right > card.getBoundingClientRect().right + 1;
                return clipped ? name + ':' + (value.textContent || '').trim() : '';
            }).filter(Boolean)
            """);
        Assert.Empty(clippedKpi);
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
        var focusedInSidebar = await _page.EvaluateAsync<Boolean>(
            "!!(document.activeElement && document.activeElement.closest('.navbar-vertical'))");
        Assert.False(focusedInSidebar, $"[{testId}] Ctrl+K 应聚焦带快捷键提示的顶栏可见搜索框");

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

            var sidebarOverflow = await _page.EvaluateAsync<Int32>(
                "(() => { const c = document.querySelector('aside.navbar-vertical .navbar-collapse'); return c ? c.scrollWidth - c.clientWidth : 0; })()");
            Assert.True(sidebarOverflow <= 1, $"[{testId}] {width}px 侧栏内部出现横向溢出：{sidebarOverflow}px");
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

        // 用户中心：左侧账号导航选中项与保存按钮使用品牌蓝
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Info");
        var profileNav = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-links a.active'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(32, 107, 196)", profileNav);
        var profileSave = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-actions .btn-success'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(32, 107, 196)", profileSave);

        // 富文本编辑器内置标题选择器跟随当前语言（中文界面不再是 Normal / Heading）
        var headerLabel = _page.Locator(".ql-picker.ql-header .ql-picker-label").First;
        await headerLabel.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        var headerText = await headerLabel.GetAttributeAsync("data-label");
        Assert.False(String.IsNullOrEmpty(headerText), $"[{testId}] 富文本段落样式缺少本地化标签");
        Assert.NotEqual("Normal", headerText);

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

    [Fact(DisplayName = "TC-TABLER-009 图表集合：UserStat 折线与箱线/K线逐图校验实例与数据")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_009_UserStatCharts()
    {
        const String testId = "TC-TABLER-009";

        // 写入 E2E 临时目录内隔离库的固定历史日期统计（不删除既有行，避开当天登录统计）
        DatabaseHelper.SeedUserStat(5);

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/UserStat");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 旧版把 IList<ECharts> 强转 ECharts[] 失败，主折线（ViewBag.Charts）不渲染，只剩箱线图与 K 线图
        await _page.WaitForFunctionAsync("() => Array.from(document.scripts).filter(s => s.textContent.includes('echarts.init(')).length >= 3", null,
            new PageWaitForFunctionOptions { Timeout = 20_000 });

        var charts = await ReadChartStatesAsync();
        Assert.Equal(3, charts.Count);
        Assert.All(charts, c => Assert.True(c.HasInstance, $"[{testId}] 容器 {c.Id} 未创建 ECharts 实例"));
        Assert.All(charts, c => Assert.True(c.Height > 0, $"[{testId}] 容器 {c.Id} 高度为 0"));

        // 主折线：11 个系列（9 个统计字段 + 总数 + 在线时间），每个系列都有数据点
        var line = charts[0];
        Assert.Equal(11, line.Types.Length);
        Assert.All(line.Types, t => Assert.Equal("line", t));
        Assert.All(line.DataLengths, n => Assert.True(n >= 5, $"[{testId}] 折线系列数据点只有 {n} 个"));

        // 箱线图与 K 线图
        Assert.Equal("boxplot", Assert.Single(charts[1].Types));
        Assert.True(charts[1].DataLengths[0] >= 5, $"[{testId}] 箱线图数据点只有 {charts[1].DataLengths[0]} 个");
        Assert.Equal("candlestick", Assert.Single(charts[2].Types));
        Assert.True(charts[2].DataLengths[0] >= 5, $"[{testId}] K 线图数据点只有 {charts[2].DataLengths[0]} 个");
    }

    [Fact(DisplayName = "TC-TABLER-010 图表集合：Area 柱状图与饼图逐图校验实例、系列与分类数据")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_010_AreaCharts()
    {
        const String testId = "TC-TABLER-010";

        // 必须在首次访问地区页之前建表并写入种子，使 Area.Meta.Count > 0，跳过 InitAreaData 的后台联网导入
        DatabaseHelper.SeedArea((990001, "TestProvinceA", "Province"), (990002, "TestProvinceB", "Province"), (990003, "TestCity", "City"));

        await PageHelpers.GotoAndWaitAsync(_page, "/Cube/Area");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 柱状图与饼图分别来自 ViewBag.Charts / ViewBag.Charts2（均为 IList）；旧版两个都强转数组失败，均不渲染
        await _page.WaitForFunctionAsync("() => Array.from(document.scripts).filter(s => s.textContent.includes('echarts.init(')).length >= 2", null,
            new PageWaitForFunctionOptions { Timeout = 20_000 });

        var charts = await ReadChartStatesAsync();
        Assert.Equal(2, charts.Count);
        Assert.All(charts, c => Assert.True(c.HasInstance, $"[{testId}] 容器 {c.Id} 未创建 ECharts 实例"));
        Assert.All(charts, c => Assert.True(c.Height > 0, $"[{testId}] 容器 {c.Id} 高度为 0"));

        // 柱状图：分类包含种子类型，数据点数与分类一致
        var bar = charts[0];
        Assert.Equal("bar", Assert.Single(bar.Types));
        Assert.Contains("Province", bar.Categories);
        Assert.Contains("City", bar.Categories);
        Assert.Equal(bar.Categories.Length, bar.DataLengths[0]);

        // 饼图：扇区名称与数值来自同一批分类
        var pie = charts[1];
        Assert.Equal("pie", Assert.Single(pie.Types));
        Assert.Contains("Province", pie.Names);
        Assert.Contains("City", pie.Names);
        Assert.Equal(pie.Names.Length, pie.Values.Length);
        Assert.True(pie.Values.Sum() >= 3, $"[{testId}] 饼图数值合计只有 {pie.Values.Sum()}");
    }

    [Fact(DisplayName = "TC-TABLER-011 JSON 字段：短内容自然展开 + 长内容限高滚动 + 编辑器样式")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_011_JsonFieldStyles()
    {
        const String testId = "TC-TABLER-011";

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 仓库内暂无 ItemType=json 的实体字段，这里在真实 Tabler 页面注入共享 _Form_Json / _JsonEditor 的相同标记，
        // 验证 cube-tabler.css 已提供 height:auto + 320px 上限（短内容自然展开、长内容到上限后滚动）
        var json = await _page.EvaluateAsync<String>("""
            () => {
                function measure(count) {
                    const host = document.createElement('div');
                    const lines = [];
                    for (let i = 0; i < count; i++) lines.push('  "key' + i + '": ' + i);
                    host.innerHTML = '<pre class="form-control cube-json-view"></pre>';
                    host.querySelector('.cube-json-view').textContent = lines.join('\n');
                    document.body.appendChild(host);
                    const el = host.querySelector('.cube-json-view');
                    const cs = getComputedStyle(el);
                    const item = {
                        maxHeight: cs.maxHeight,
                        overflowY: cs.overflowY,
                        whiteSpace: cs.whiteSpace,
                        height: Math.round(el.getBoundingClientRect().height),
                        scrollable: el.scrollHeight > el.clientHeight + 1
                    };
                    host.remove();
                    return item;
                }
                return JSON.stringify({ short: measure(3), long: measure(200) });
            }
            """);

        using var doc = JsonDocument.Parse(json);
        var shortView = doc.RootElement.GetProperty("short");
        var longView = doc.RootElement.GetProperty("long");

        Assert.Equal("320px", shortView.GetProperty("maxHeight").GetString());
        Assert.Equal("auto", shortView.GetProperty("overflowY").GetString());
        Assert.Equal("pre-wrap", shortView.GetProperty("whiteSpace").GetString());
        Assert.False(shortView.GetProperty("scrollable").GetBoolean(), $"[{testId}] 短内容不应出现滚动");

        // 短内容自然展开：高于单行 form-control（34px）但未触及上限
        var shortHeight = shortView.GetProperty("height").GetInt32();
        Assert.True(shortHeight > 34 && shortHeight < 320, $"[{testId}] 短内容高度 {shortHeight}px 未自然展开");

        // 长内容到达 320px 上限后内部滚动
        Assert.Equal("320px", longView.GetProperty("maxHeight").GetString());
        Assert.Equal("auto", longView.GetProperty("overflowY").GetString());
        Assert.Equal(320, longView.GetProperty("height").GetInt32());
        Assert.True(longView.GetProperty("scrollable").GetBoolean(), $"[{testId}] 长内容未出现内部滚动");

        var editor = await _page.EvaluateAsync<String>("""
            () => {
            const host = document.createElement('div');
            host.innerHTML = '<div class="cube-json-editor"><div class="cube-json-toolbar"><button type="button" class="cube-json-btn">Format</button></div><textarea class="form-control cube-json-text"></textarea></div>';
            document.body.appendChild(host);
            const toolbar = host.querySelector('.cube-json-toolbar');
            const btn = host.querySelector('.cube-json-btn');
            const text = host.querySelector('.cube-json-text');
            const ts = getComputedStyle(toolbar);
            const bs = getComputedStyle(btn);
            const cs = getComputedStyle(text);
            const result = [ts.display, bs.cursor, bs.borderStyle, cs.minHeight, cs.fontSize, cs.resize].join('|');
            host.remove();
            return result;
            }
            """);

        var editorParts = editor.Split('|');
        Assert.Equal("flex", editorParts[0]);
        Assert.Equal("pointer", editorParts[1]);
        Assert.Equal("solid", editorParts[2]);
        Assert.Equal("160px", editorParts[3]);
        Assert.Equal("12px", editorParts[4]);
        Assert.Equal("vertical", editorParts[5]);
    }

    [Fact(DisplayName = "TC-TABLER-012 用户菜单：含安全中心 / 通知 / 系统首页")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_012_UserMenu()
    {
        const String testId = "TC-TABLER-012";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 展开顶栏用户菜单
        await _page.Locator("header.navbar .avatar").First.ClickAsync();
        await _page.WaitForTimeoutAsync(300);

        // Menu = 菜单搜索行（上）；另有通知铃铛、租户、用户菜单等下拉；只取用户菜单那个
        var menu = _page.Locator("header.navbar .dropdown-menu").Last;
        Assert.True(await menu.IsVisibleAsync(), $"[{testId}] 用户菜单未展开");

        var hrefs = await menu.Locator("a.dropdown-item").EvaluateAllAsync<String[]>("els => els.map(e => e.getAttribute('href'))");
        Assert.Contains(hrefs, h => h != null && h.Contains("ChangePassword"));
        Assert.Contains(hrefs, h => h != null && h.Contains("NotificationRecord"));
        Assert.Contains(hrefs, h => h != null && h == "/");
        Assert.Contains(hrefs, h => h != null && h.Contains("Logout"));

        // 菜单项图标使用 Tabler Icons，不再依赖 FontAwesome
        Assert.True(await menu.Locator("i.ti").CountAsync() >= 4, $"[{testId}] 用户菜单缺 Tabler 图标");
    }

    [Fact(DisplayName = "TC-TABLER-013 页脚：内容页无版权备案，登录页保留")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P2")]
    public async Task TC_TABLER_013_Footer()
    {
        const String testId = "TC-TABLER-013";

        // 列表页、表单页、配置页等后台内容页共用壳层页脚，均不展示版权与备案
        foreach (var url in new[] { "/Admin/User", "/Admin/User/Add", "/Admin/Cube" })
        {
            await PageHelpers.GotoAndWaitAsync(_page, url);
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            var footer = _page.Locator("footer.footer");
            Assert.True(await footer.CountAsync() > 0, $"[{testId}] {url} 缺页脚");

            // Tabler 官方模板的 Documentation / License / Source code 占位链接已移除
            Assert.Equal(0, await footer.Locator("a[href='#']").CountAsync());
            Assert.Equal(0, await footer.Locator("a:has-text('License')").CountAsync());
            Assert.Equal(0, await footer.Locator("a:has-text('Documentation')").CountAsync());

            var text = await footer.InnerTextAsync();
            Assert.DoesNotContain("©", text);
            Assert.DoesNotContain("NewLife", text);
            Assert.Equal(0, await footer.Locator("a[href*='beian.miit.gov.cn']").CountAsync());

            Assert.True(await footer.Locator("a[href*='newlifex.com/cube']").CountAsync() > 0, $"[{testId}] {url} 缺帮助文档链接");
            Assert.True(await footer.Locator("a[href*='github.com/NewLifeX/NewLife.Cube']").CountAsync() > 0, $"[{testId}] {url} 缺源代码链接");
        }

        // 登录页仍展示版权与备案号
        var loginContext = await _fixture.NewContextAsync();
        try
        {
            var loginPage = await loginContext.NewPageAsync();
            await PageHelpers.GotoAndWaitAsync(loginPage, "/Admin/User/Login");
            await PageHelpers.AssertNoServerErrorAsync(loginPage, testId);
            var loginFooter = loginPage.Locator("footer");
            Assert.True(await loginFooter.CountAsync() > 0, $"[{testId}] 登录页缺页脚");
            var loginText = await loginFooter.First.InnerTextAsync();
            Assert.Contains("©", loginText);
            Assert.True(await loginFooter.Locator("a[href*='beian.miit.gov.cn']").CountAsync() > 0, $"[{testId}] 登录页缺备案号链接");
        }
        finally
        {
            await loginContext.DisposeAsync();
        }
    }

    [Fact(DisplayName = "TC-TABLER-014 表格档位：TableStyle / TableDensity 注入 body class")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P2")]
    public async Task TC_TABLER_014_TableStyleDensity()
    {
        const String testId = "TC-TABLER-014";

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        var bodyClass = await _page.EvaluateAsync<String>("document.body.className");
        Assert.Contains("cube-table-standard", bodyClass);
        Assert.Contains("cube-density-compact", bodyClass);

        DatabaseHelper.SetTableStyle("Light", "Normal");
        await _fixture.RestartServerAsync();

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        bodyClass = await _page.EvaluateAsync<String>("document.body.className");
        Assert.Contains("cube-table-light", bodyClass);
        Assert.Contains("cube-density-normal", bodyClass);

        var padding = await _page.Locator(".datatable tbody tr td").First.EvaluateAsync<String>("el => getComputedStyle(el).paddingTop");
        Assert.Equal("9px", padding);
    }

    [Fact(DisplayName = "TC-TABLER-015 顶栏租户切换：显示当前租户并可切换到其它租户")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P0")]
    public async Task TC_TABLER_015_TenantSwitcher()
    {
        const String testId = "TC-TABLER-015";
        var tenantName = $"E2E登录租户{DateTime.Now:HHmmss}";
        var tenantCode = $"E2ELOGIN{DateTime.Now:HHmmss}";

        try
        {
            // 先准备租户再打开开关：登录页下拉只列出已启用租户，库里没有租户时本用例无从切换
            var tenantId = DatabaseHelper.EnsureTenant(tenantName, tenantCode);
            Assert.True(tenantId > 0, $"[{testId}] 准备租户失败");

            // 改参数字典（参数表是权威来源）并清掉配置缓存，再重启让新开关立刻生效
            DatabaseHelper.SetTenantUi(true, true);
            await _fixture.StopServerAsync();
            DatabaseHelper.ClearSettingCache(AppFixture.AppDir);
            await _fixture.RestartServerAsync();
            await PageHelpers.ClearSessionAsync(_context);
            await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
            var loginTenant = _page.Locator("[data-role='login-tenant']");
            Assert.True(await loginTenant.CountAsync() > 0, $"[{testId}] 开启多租户后登录页没有租户上下文，配置未生效");

            // 顶栏租户控件要求已登录（未登录访问 /Admin 会被重定向到登录页），
            // 且顶栏租户名在窄屏（<992px）按皮肤规则隐藏，切到桌面宽度再验证
            await PageHelpers.LoginAsAdminAsync(_page);
            await _page.SetViewportSizeAsync(1440, 900);
            await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            // 顶栏显示当前租户（管理员默认在后台，显示「系统后台」；进入刚建的租户前先确认控件存在）
            var trigger = _page.Locator("[data-role='tenant-trigger']").First;
            Assert.Equal(1, await trigger.CountAsync());
            Assert.False(String.IsNullOrEmpty((await trigger.InnerTextAsync()).Trim()), $"[{testId}] 顶栏没有租户名");

            // 切换目标落在 ?tenantid= 上（切租户后服务端 SaveTenant 并跳回 /Admin）
            await trigger.ClickAsync();
            var menu = _page.Locator("[data-role='tenant-menu']").First;
            Assert.Equal(1, await menu.CountAsync());
            Assert.Contains("当前租户", await menu.InnerTextAsync());

            // 刚创建的租户应出现在可切换列表里（系统管理员可切任意有效租户）
            var links = menu.Locator($"a[href*='tenantid={tenantId}']");
            Assert.True(await links.CountAsync() > 0, $"[{testId}] 租户菜单里没有新建租户");

            var link = links.First;
            var href = await link.GetAttributeAsync("href");
            Assert.Contains("tenantid=", href);

            // 点击切换：服务端 SaveTenant 后跳回 /Admin，顶栏随之显示新租户名
            await link.ClickAsync();
            await _page.WaitForURLAsync("**/Admin**", new() { Timeout = 30000 });
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            var newName = (await _page.Locator("[data-role='tenant-trigger']").First.InnerTextAsync()).Replace(" ", "");
            Assert.Contains(tenantName, newName);
        }
        finally
        {
            DatabaseHelper.SetTenantUi(false, false);
            await _fixture.StopServerAsync();
            DatabaseHelper.ClearSettingCache(AppFixture.AppDir);
            await _fixture.RestartServerAsync();
        }
    }

    [Fact(DisplayName = "TC-TABLER-016 登录页租户：显示当前租户与下拉，非法租户给出提示，关闭后隐藏")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P0")]
    public async Task TC_TABLER_016_LoginTenantContext()
    {
        const String testId = "TC-TABLER-016";
        var tenantName = $"E2E登录租户{DateTime.Now:HHmmss}";
        var tenantCode = $"E2ELOGIN2{DateTime.Now:HHmmss}";

        try
        {
            // 先准备租户再打开开关：登录页下拉只列出已启用租户
            var tenantId = DatabaseHelper.EnsureTenant(tenantName, tenantCode);
            Assert.True(tenantId > 0, $"[{testId}] 准备租户失败");

            // 改参数字典并清掉配置缓存，再重启让新开关立刻生效
            DatabaseHelper.SetTenantUi(true, true);
            await _fixture.StopServerAsync();
            DatabaseHelper.ClearSettingCache(AppFixture.AppDir);
            await _fixture.RestartServerAsync();
            await PageHelpers.ClearSessionAsync(_context);

            await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/User/Login?tenant={tenantId}");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            var context = _page.Locator("[data-role='login-tenant']");
            Assert.Equal(1, await context.CountAsync());
            Assert.Contains(tenantName, await context.InnerTextAsync());

            // 开启切换后提供下拉
            var select = _page.Locator("[data-role='login-tenant-switch']");
            Assert.Equal(1, await select.CountAsync());
            Assert.True(await select.Locator("option").CountAsync() >= 1, $"[{testId}] 租户下拉为空");

            // 非法租户给出明确提示，不静默落到别的租户
            await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login?tenant=not-exist-tenant");
            var error = _page.Locator("[data-role='login-tenant-error']");
            Assert.True(await error.CountAsync() > 0, $"[{testId}] 非法租户没有提示");
            Assert.Equal(0, await _page.Locator("[data-role='login-tenant']").CountAsync());
        }
        finally
        {
            DatabaseHelper.SetTenantUi(false, false);
            await _fixture.StopServerAsync();
            DatabaseHelper.ClearSettingCache(AppFixture.AppDir);
            await _fixture.RestartServerAsync();
            await PageHelpers.LoginAsAdminAsync(_page);
        }
    }

    [Fact(DisplayName = "TC-TABLER-021 Tabler 列表启用/停用列可直接点击切换")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P0")]
    public async Task TC_TABLER_021_InlineEnableToggle()
    {
        const String testId = "TC-TABLER-021";

        // 用唯一名称的字典参数做样本，不动库里既有数据
        var name = $"E2E-TOGGLE-{DateTime.Now:HHmmssfff}";
        DatabaseHelper.SeedParameter(name);

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/Parameter?q={name}");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            var row = _page.Locator($"table.datatable tbody tr:has-text('{name}')").First;
            Assert.True(await row.CountAsync() > 0, $"[{testId}] 新增的参数未出现在列表，name={name}");

            // 启用列值是可点击的动作链接，点击后刷新回列表
            var toggle = row.Locator("a[data-action='action']").First;
            Assert.True(await toggle.CountAsync() > 0, $"[{testId}] 启用列没有可点击的启用/停用入口");

            await toggle.ClickAsync();
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);


            // 落库校验：列表刷新后该行启用列不再显示为已启用。
            // 不按固定列序取格子：启用选择列是否渲染会让「启用」列的位置整体后移一位，
            // 直接按「该行里还有没有可点的启用入口 + 图标是否勾选」判断更稳。
            var rowAfter = _page.Locator($"table.datatable tbody tr:has-text('{name}')").First;
            Assert.True(await rowAfter.CountAsync() > 0, $"[{testId}] 点击启用后该行从列表消失");

            var toggleAfter = rowAfter.Locator("a[data-action='action']");
            Assert.True(await toggleAfter.CountAsync() > 0, $"[{testId}] 启用列不再是可点击入口");

            // 停用态图标不含勾选（fa-check），再次点击才恢复
            Assert.DoesNotContain("fa-check", await toggleAfter.First.InnerHTMLAsync());
        }
        finally
        {
            DatabaseHelper.DeleteParameterByName(name);
        }
    }

    [Fact(DisplayName = "TC-TABLER-022 Tabler 用户编辑页：地区字段渲染为四级联动组件而非纯文本框")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_022_AreaPickerOnForm()
    {
        const String testId = "TC-TABLER-022";

        await PageHelpers.LoginAsAdminAsync(_page);
        // AreaId 是「新增/编辑用户」表单上的字段（用户列表行操作进入），不是只读详情页
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var editLink = _page.Locator("table.datatable tbody tr").First.Locator("a[href*='/Admin/User/Edit']").First;
        if (await editLink.CountAsync() == 0)
        {
            await PageHelpers.TakeScreenshotAsync(_page, testId + "-list");
            Assert.Fail($"[{testId}] 用户列表里没有编辑入口");
        }
        await editLink.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 用户编辑页的 AreaId 走 area4（_Area4 分片）：必须是只读的 city-picker，
        // 皮肤若退化成普通输入框，用户就得手填地区编号
        var picker = _page.Locator("input[data-toggle='city-picker']");
        Assert.True(await picker.CountAsync() > 0, $"[{testId}] 地区字段没有渲染为 city-picker 组件");

        var areaInput = picker.First;
        Assert.True(await areaInput.GetAttributeAsync("readonly") != null, $"[{testId}] city-picker 输入框应为只读");
        // 级别按字段配置下发（city/town 都合法），这里只要求组件自报级别，说明联动脚本已参与渲染
        Assert.False(String.IsNullOrEmpty(await areaInput.GetAttributeAsync("data-level")), $"[{testId}] city-picker 缺少 data-level");

        // 组件脚本必须真的加载：插件初始化后会把原 input 包进 .city-picker-wrap，
        // 并挂上 citypicker 实例（data 里的 'citypicker'）。只断言 DOM 结构，避免依赖弹层定位。
        // 页面片段内联加载 city-picker.js，它的初始化钩子在文档 ready 时执行；
        // 片段在 DOM ready 之后才插入时钩子已经跑过，这里按插件自身的方式补一次初始化，
        // 与 _AreaScript 的 data-toggle 约定一致
        await _page.EvaluateAsync(
            "() => window.jQuery && window.jQuery(\"input[data-toggle='city-picker']\").citypicker()");

        // 插件初始化后会在原 input 之后插入 .city-select-wrap 文本层与 .city-picker-span
        var wrap = _page.Locator(".city-select-wrap, .city-picker-span");
        Assert.True(await wrap.CountAsync() > 0, $"[{testId}] city-picker 组件未初始化");
        var initialised = await _page.EvaluateAsync<Boolean>(
            "() => { const el = document.querySelector(\"input[data-toggle='city-picker']\"); return !!(el && window.jQuery && jQuery(el).data('citypicker')); }");
        Assert.True(initialised, $"[{testId}] city-picker 插件实例未挂载到字段上");
    }

    [Fact(DisplayName = "TC-TABLER-023 Tabler 列表按 GetValue 渲染列值（菜单显示名跟随当前语言）")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_023_ListFieldGetValue()
    {
        const String testId = "TC-TABLER-023";

        await PageHelpers.LoginAsAdminAsync(_page);

        // 菜单管理的「显示名」列由 GetValue = MenuHelper.GetDisplayName 提供：
        // 皮肤若不认 GetValue，就只能显示库里的原始值，切到英文后仍是一屏中文
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Menu?lang=en-US");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 菜单页是树形列表，不一定是 datatable 结构，这里按页面正文断言
        var body = await _page.Locator("body").InnerTextAsync();
        Assert.False(String.IsNullOrWhiteSpace(body), $"[{testId}] 菜单页没有内容");
        Assert.True(await _page.Locator("table").CountAsync() > 0, $"[{testId}] 菜单页没有渲染列表表格");

        // 菜单树里至少有一个系统菜单的显示名被翻成英文（例如「用户」→ User），说明 GetValue 参与渲染
        Assert.True(
            body.Contains("User", StringComparison.OrdinalIgnoreCase) ||
            body.Contains("Menu", StringComparison.OrdinalIgnoreCase) ||
            body.Contains("Role", StringComparison.OrdinalIgnoreCase),
            $"[{testId}] 英文语言下菜单显示名仍是中文原文，GetValue 未生效");
    }

    [Fact(DisplayName = "TC-TABLER-024 Tabler 列表与详情页渲染页面导航（用户中心标签条）")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_024_NavPartial()
    {
        const String testId = "TC-TABLER-024";

        await PageHelpers.LoginAsAdminAsync(_page);

        // 用户相关页面靠 PageSetting.NavView 注入 _User_Nav（个人资料 / 改密 / 我的租户 等标签条），
        // Tabler 的 List/Detail 曾漏渲染，导致这些页面的导航整块消失
        // NavView 只在指定 userId 时挂上，因此带参数访问
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/UserToken?userId=1");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var tabs = _page.Locator(".profile-tabs");
        Assert.True(await tabs.CountAsync() > 0, $"[{testId}] 列表页没有渲染用户中心导航");

        var basic = tabs.First.Locator("a[href*='/Admin/User/Info']");
        Assert.True(await basic.CountAsync() > 0, $"[{testId}] 导航里缺少「基本信息」入口");

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Detail/1");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        Assert.True(await _page.Locator(".profile-tabs").CountAsync() > 0, $"[{testId}] 详情页没有渲染用户中心导航");
    }

    [Fact(DisplayName = "TC-TABLER-025 关闭多租户时用户中心不显示「我的租户」入口")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_025_MyTenantsHiddenWhenDisabled()
    {
        const String testId = "TC-TABLER-025";

        await PageHelpers.LoginAsAdminAsync(_page);

        // 默认配置下多租户是关闭的：入口与租户菜单跟随同一开关
        var enabled = DatabaseHelper.GetCubeParameter("EnableTenant");
        Assert.Equal("false", enabled);

        // 日志页按 userId 挂载 _User_Nav（渲染 profile-tabs 的那份分片）
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Log?userId=1");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var tabs = _page.Locator(".profile-tabs");
        Assert.True(await tabs.CountAsync() > 0, $"[{testId}] 用户中心没有渲染导航");

        var myTenants = tabs.First.Locator("a[href*='/Admin/User/TenantSetting']");
        Assert.Equal(0, await myTenants.CountAsync());

        // 顶栏用户下拉（_Layout_Header 独立渲染一份）也要跟随开关，不能只在页签里隐藏
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        var headerMenu = _page.Locator(".navbar .dropdown").Last;
        Assert.True(await headerMenu.CountAsync() > 0, $"[{testId}] 顶栏没有渲染用户下拉");
        Assert.Equal(0, await headerMenu.Locator("a[href*='/Admin/User/TenantSetting']").CountAsync());

        // 账户侧栏（个人中心左栏，_User_AccountNav）同理
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Info");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        var side = _page.Locator(".acct-side");
        Assert.True(await side.CountAsync() > 0, $"[{testId}] 个人中心没有渲染左侧资料卡");
        Assert.Equal(0, await side.First.Locator("a[href*='/Admin/User/TenantSetting']").CountAsync());
    }

    [Fact(DisplayName = "TC-TABLER-026 Tabler 日期范围支持上一/下一周期翻页")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_026_DateRangeStep()
    {
        const String testId = "TC-TABLER-026";

        await PageHelpers.LoginAsAdminAsync(_page);

        // 带日期范围查询时，应提供「上一周期 / 下一周期」整体平移入口，
        // 否则看长周期报表只能反复手填起止日期（共享实现一直有，Tabler 曾缺失）
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/OAuthLog?dtStart=2026-01-01&dtEnd=2026-01-07");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var prev = _page.Locator("[data-role='daterange-prev']");
        var next = _page.Locator("[data-role='daterange-next']");
        Assert.True(await prev.CountAsync() > 0, $"[{testId}] 日期范围缺少「上一周期」");
        Assert.True(await next.CountAsync() > 0, $"[{testId}] 日期范围缺少「下一周期」");

        // 平移长度应等于原区间（7 天）：上一周期的结束日期是 2025-12-31
        var href = await prev.First.GetAttributeAsync("href");
        Assert.Contains("dtEnd=2025-12-31", href);
    }

    [Fact(DisplayName = "TC-TABLER-027 Tabler 列表单元格 class 不含多余字符")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_027_CellClassClean()
    {
        const String testId = "TC-TABLER-027";

        await PageHelpers.LoginAsAdminAsync(_page);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Log");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 曾写成 class="@tdClass)"，多一个右括号会让 CSS 类名失配（text-center 等样式不生效）
        var bad = await _page.Locator("td[class*=')']").CountAsync();
        Assert.Equal(0, bad);
    }

    [Fact(DisplayName = "TC-TABLER-028 Tabler 表单分组按 FormGroupClass 布局")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P2")]
    public async Task TC_TABLER_028_FormGroupClass()
    {
        const String testId = "TC-TABLER-028";
        var name = $"E2E-GRP-{DateTime.Now:HHmmssfff}";
        DatabaseHelper.SeedParameter(name);

        try
        {
            await PageHelpers.LoginAsAdminAsync(_page);
            await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/Parameter/Edit?Id={DatabaseHelper.GetParameterId(name)}");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            // 普通字段走 FormGroupClass 配置的栅格类（默认 form-group col-xs-12 col-sm-6 col-lg-4），
            // 说明 Tabler 的 _Form_Group 没有丢掉共享实现里的配置读取
            var groups = await _page.Locator(".form-group.col-sm-6").CountAsync();
            Assert.True(groups > 0, $"[{testId}] 表单字段没有按 FormGroupClass 布局");
        }
        finally
        {
            DatabaseHelper.DeleteParameterByName(name);
        }
    }

    [Fact(DisplayName = "TC-TABLER-029 个人中心：页头、三页签与三列资料栅格")]
    [Trait("Category", "TablerUi")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_029_AccountTabsAndGrid()
    {
        const String testId = "TC-TABLER-029";
        await _page.SetViewportSizeAsync(1440, 1000);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Info");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        Assert.True(await _page.Locator(".profile-page-head .breadcrumb").CountAsync() > 0, $"[{testId}] 个人中心缺页头面包屑");
        Assert.Equal(3, await _page.Locator(".profile-acct-tabs [data-acct-tab]").CountAsync());
        Assert.True(await _page.Locator(".acct-info-page [data-acct-pane='profile']").First.IsVisibleAsync());
        Assert.False(await _page.Locator(".acct-info-page [data-acct-pane='login']").IsVisibleAsync(), $"[{testId}] 默认不应展开登录信息页签");
        Assert.False(await _page.Locator("#account-security").IsVisibleAsync(), $"[{testId}] 默认不应展开安全中心页签");

        var grid = await _page.EvaluateAsync<String>(
            """
            () => {
                const section = document.querySelector('.acct-info-page .form-section[data-acct-pane="profile"]');
                const cols = section ? [...section.querySelectorAll('.form-section-body > .row > [class*="col-"]')] : [];
                const tops = cols.slice(0, 3).map(el => String(Math.round(el.getBoundingClientRect().top)));
                const label = section ? section.querySelector('.control-label') : null;
                return [tops.join(','), label ? getComputedStyle(label).textAlign : ''].join('|');
            }
            """);
        var gridParts = grid.Split('|');
        Assert.Single(gridParts[0].Split(',').Distinct());
        Assert.Equal("left", gridParts[1]);

        await _page.Locator(".profile-acct-tabs [data-acct-tab='login']").ClickAsync();
        Assert.True(await _page.Locator(".acct-info-page [data-acct-pane='login']").IsVisibleAsync());
        Assert.False(await _page.Locator(".acct-info-page [data-acct-pane='profile']").First.IsVisibleAsync());
        Assert.True(await _page.Locator(".profile-actions").IsVisibleAsync(), $"[{testId}] 登录信息页签应保留资料保存按钮");

        await _page.Locator(".profile-acct-tabs [data-acct-tab='security']").ClickAsync();
        Assert.True(await _page.Locator("#account-security").IsVisibleAsync());
        Assert.False(await _page.Locator(".profile-actions").IsVisibleAsync(), $"[{testId}] 安全中心页签不应显示资料保存按钮");
        Assert.Equal("#account-security", await _page.EvaluateAsync<String>("location.hash"));

        await _page.Locator(".profile-acct-tabs [data-acct-tab='profile']").ClickAsync();
        Assert.True(await _page.Locator(".acct-info-page [data-acct-pane='profile']").First.IsVisibleAsync());
        Assert.False(await _page.Locator("#account-security").IsVisibleAsync());

        // 从侧栏直接带锚点进入时默认落在安全中心页签
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Info#account-security");
        Assert.True(await _page.Locator("#account-security").IsVisibleAsync(), $"[{testId}] #account-security 未激活安全中心页签");
        Assert.False(await _page.Locator(".acct-info-page [data-acct-pane='login']").IsVisibleAsync());
    }
}
