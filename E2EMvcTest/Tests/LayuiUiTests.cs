using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>layui 内置皮肤 UI/UX 自动化验证（TC-LAYUI-0xx）</summary>
/// <remarks>
/// layui 外壳用 layui 官方组件（侧栏 + 自绘多标签 + iframe 内容区），内容页复用共享视图。
/// 2026-12-04 将 layui 从 2.6.8 升级到 2.13.9（2.8 起模块内置、自定义模块需 extend 映射），
/// 本类用于守住升级后的外壳与标签页行为，避免下次升级再出现"外壳加载失败但页面不报错"。
/// 皮肤由数据库参数字典 <c>Cube.Skin</c> 决定且进程内缓存，用例开始/结束时切换皮肤并重启被测应用。
/// </remarks>
[Collection("E2E")]
public sealed class LayuiUiTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public LayuiUiTests(AppFixture fixture) => _fixture = fixture;

    /// <summary>切到 layui 皮肤（重启应用使配置生效）并登录</summary>
    public async Task InitializeAsync()
    {
        DatabaseHelper.SetSkin("layui");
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

        // 表格档位与语言开关同样写参数字典，恢复默认值避免污染其它皮肤用例
        DatabaseHelper.ResetTableStyle();
        DatabaseHelper.SetLanguageSwitch(true);
        DatabaseHelper.SetSkin("");
        await _fixture.RestartServerAsync();
    }

    [Fact(DisplayName = "TC-LAYUI-001 壳层：layui 2.13 加载 + 侧栏 + 标签条 + iframe")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P0")]
    public async Task TC_LAYUI_001_Shell()
    {
        const String testId = "TC-LAYUI-001";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 版本断言：确认使用升级后的 layui，且自定义模块 element_cube 注册成功
        var version = await _page.EvaluateAsync<String>("(window.layui && layui.v) || ''");
        Assert.StartsWith("2.1", version);
        Assert.True(await _page.EvaluateAsync<Boolean>("!!(window.layui && layui.element_cube)"), $"[{testId}] element_cube 模块未注册（layui.extend 映射失效）");

        Assert.True(await _page.IsVisibleAsync(".layui-header"), $"[{testId}] 顶栏 .layui-header 不存在");
        Assert.True(await _page.IsVisibleAsync(".layui-side"), $"[{testId}] 侧栏 .layui-side 不存在");
        Assert.True(await _page.Locator(".layui-tab-title li").CountAsync() > 0, $"[{testId}] 标签条无标签");
        Assert.True(await _page.Locator("iframe").CountAsync() > 0, $"[{testId}] 内容区 iframe 不存在");

        // 侧栏菜单项
        var navItems = await _page.Locator(".layui-side .layui-nav-item").CountAsync();
        Assert.True(navItems > 0, $"[{testId}] 侧栏无菜单项");

        // 无脚本错误（升级后模块路径解析失败会在这里暴露）
        var hasLayuiCss = await _page.EvaluateAsync<Boolean>(
            "Array.from(document.styleSheets).some(s => s.href && s.href.includes('layui.css'))");
        Assert.True(hasLayuiCss, $"[{testId}] 未加载 layui.css");
    }

    [Fact(DisplayName = "TC-LAYUI-002 多标签：点击菜单新增标签并可切换")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P0")]
    public async Task TC_LAYUI_002_Tabs()
    {
        const String testId = "TC-LAYUI-002";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var before = await _page.Locator(".layui-tab-title li").CountAsync();

        var link = _page.Locator(".layui-side .layui-nav-tree a[data-url*='/Admin/User']").First;
        Assert.True(await link.CountAsync() > 0, $"[{testId}] 侧栏缺用户管理入口");
        // 父菜单的单次点击只能切换一次，不能展开后又立即收起。
        var group = link.Locator("xpath=ancestor::li[contains(@class,'layui-nav-item')][1]");
        var toggle = group.Locator(":scope > a").First;
        if (await link.IsVisibleAsync()) await toggle.ClickAsync();
        Assert.False(await link.IsVisibleAsync());
        await toggle.ClickAsync();
        Assert.True(await link.IsVisibleAsync(), $"[{testId}] 一级菜单未展开");
        await toggle.ClickAsync();
        Assert.False(await link.IsVisibleAsync(), $"[{testId}] 一级菜单未收起");
        await toggle.ClickAsync();
        await link.ClickAsync();
        await _page.WaitForTimeoutAsync(1200);

        var after = await _page.Locator(".layui-tab-title li").CountAsync();
        Assert.True(after > before, $"[{testId}] 点击菜单未新增标签（before={before}, after={after}）");

        var active = (await _page.Locator(".layui-tab-title li.layui-this").First.InnerTextAsync()).Trim();
        Assert.Contains("用户", active);
    }

    [Fact(DisplayName = "TC-LAYUI-003 内容页：共享列表卡片与工具栏在 layui 皮肤下生效")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_003_ContentPage()
    {
        const String testId = "TC-LAYUI-003";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var bodyClass = await _page.EvaluateAsync<String>("document.body.className");
        Assert.Contains("theme-layui", bodyClass);

        Assert.True(await _page.Locator(".cube-page.cube-list-page").CountAsync() > 0, $"[{testId}] 列表页缺卡片容器");
        Assert.True(await _page.Locator(".tableTools-container a.btn-success").CountAsync() > 0, $"[{testId}] 工具栏缺添加按钮");

        // layui 主色（#16baaa）用于添加按钮，确认 layui_cube.css 覆盖生效
        var addBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container a.btn-success'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(22, 186, 170)", addBg);

        // 关键字框内嵌放大镜（padding 必须压过 .form-control 基础值）
        var keywordPad = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container input[name=q]'); return el ? getComputedStyle(el).paddingLeft : ''; })()");
        Assert.Equal("30px", keywordPad);
    }

    [Fact(DisplayName = "TC-LAYUI-004 设计稿令牌：深色侧栏 / 青绿主色 / 描边多选 / 38px 行高")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_004_DesignTokens()
    {
        const String testId = "TC-LAYUI-004";
        await _page.SetViewportSizeAsync(1440, 1000);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 外壳：深色顶栏/侧栏，品牌区带图标
        var headerBg = await _page.EvaluateAsync<String>("getComputedStyle(document.querySelector('.layui-header')).backgroundColor");
        Assert.Equal("rgb(31, 34, 41)", headerBg);
        Assert.True(await _page.Locator(".layui-header .layui-logo .layui-icon").CountAsync() > 0, $"[{testId}] 品牌区缺图标");
        var bellColor = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.layui-header .cube-notify-toggle'); return el ? getComputedStyle(el).color : 'missing'; })()");
        Assert.StartsWith("rgba(255, 255, 255", bellColor);

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 多选下拉：Bootstrap btn-primary 的实底蓝已被皮肤覆盖为白底描边
        var msBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container .multiselect.dropdown-toggle'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(255, 255, 255)", msBg);
        var msBorder = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container .multiselect.dropdown-toggle'); return el ? getComputedStyle(el).borderTopColor : ''; })()");
        Assert.Equal("rgb(213, 219, 227)", msBorder);

        // 表格：表头 12px / #f7f9fa，行高约 38px
        var headSize = await _page.Locator(".table-data-list thead th").First.EvaluateAsync<String>("el => getComputedStyle(el).fontSize");
        Assert.Equal("12px", headSize);
        var headBg = await _page.Locator(".table-data-list thead th").First.EvaluateAsync<String>("el => getComputedStyle(el).backgroundColor");
        Assert.Equal("rgb(247, 249, 250)", headBg);
        var rowHeight = await _page.Locator(".table-data-list tbody tr").First.EvaluateAsync<Double>("el => el.getBoundingClientRect().height");
        Assert.InRange(rowHeight, 34, 42);

        // 表单：三列栅格、标签在上、Tab 使用青绿下划线、开关不再常亮
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Add");
        var grid = await _page.EvaluateAsync<String>(@"() => {
            const fs = [...document.querySelectorAll('.tab-pane.active .form-group')];
            const tops = fs.slice(0, 3).map(el => Math.round(el.getBoundingClientRect().top));
            const label = document.querySelector('.tab-pane.active .control-label');
            const cs = label ? getComputedStyle(label) : null;
            return [tops.join(','), cs ? cs.display : '', cs ? cs.textAlign : ''].join('|');
        }");
        var gridParts = grid.Split('|');
        Assert.Single(gridParts[0].Split(',').Distinct());
        Assert.Equal("block", gridParts[1]);
        Assert.Equal("left", gridParts[2]);
        var nestedRatio = await _page.EvaluateAsync<Double>(
            """
            () => {
                const list = [...document.querySelectorAll('.tab-pane.active .input-group .form-group')];
                if (!list.length) return -1;
                return Math.min(...list.map(inner => {
                    const pw = inner.parentElement.getBoundingClientRect().width;
                    return pw ? inner.getBoundingClientRect().width / pw : 0;
                }));
            }
            """);
        Assert.InRange(nestedRatio, 0.98, 1.02);
        var activeTabColor = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.nav-tabs li.active a'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(22, 186, 170)", activeTabColor);
        var offSwitch = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.bootstrap-switch.bootstrap-switch-off .bootstrap-switch-handle-on'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        if (!String.IsNullOrEmpty(offSwitch)) Assert.Equal("rgb(233, 236, 239)", offSwitch);

        // 用户中心：左侧账号导航选中项与保存按钮使用青绿主色
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Info");
        var profileNav = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-links a.active'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(22, 186, 170)", profileNav);
        var profileSave = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-actions .btn-success'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(22, 186, 170)", profileSave);
    }

    [Fact(DisplayName = "TC-LAYUI-005 设置中心：分组页签 + 选中态 + 更多设置下拉")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_005_SettingsNav()
    {
        const String testId = "TC-LAYUI-005";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Cube");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var nav = _page.Locator(".layui-settings-nav");
        Assert.True(await nav.CountAsync() > 0, $"[{testId}] 设置中心缺分组页签容器");

        // 当前页「魔方设置」为选中态，其余为普通页签
        var active = nav.Locator(".cs-tab.on").First;
        Assert.True(await active.CountAsync() > 0, $"[{testId}] 设置中心无选中页签");
        Assert.Contains("魔方设置", await active.InnerTextAsync());
        Assert.True(await nav.Locator(".cs-tab.on").CountAsync() == 1, $"[{testId}] 选中页签不唯一");

        var activeColor = await active.EvaluateAsync<String>("el => getComputedStyle(el).color");
        Assert.Equal("rgb(15, 157, 144)", activeColor);

        // 更多设置下拉：默认收起，点击展开后显示短信/邮件/OAuth 三项
        var more = nav.Locator(".cs-more");
        Assert.True(await more.CountAsync() > 0, $"[{testId}] 缺更多设置下拉");
        Assert.False(await more.Locator(".cs-menu").IsVisibleAsync(), $"[{testId}] 更多设置菜单不应默认展开");
        await more.Locator("[data-cs-more]").ClickAsync();
        Assert.True(await more.Locator(".cs-menu").IsVisibleAsync(), $"[{testId}] 点击后更多设置菜单未展开");
        Assert.Equal(3, await more.Locator(".cs-menu a").CountAsync());

        // 语言参数透传：带 lang 打开时页签链接保留 lang
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Cube?lang=en-US");
        var href = await _page.Locator(".layui-settings-nav .cs-tab").First.GetAttributeAsync("href");
        Assert.Contains("lang=en-US", href);
    }

    [Fact(DisplayName = "TC-LAYUI-006 顶栏：刷新 / 全屏 / 语言切换入口")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_006_NavbarIcons()
    {
        const String testId = "TC-LAYUI-006";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 外壳页（/Admin）才有顶栏；内容页通过浏览器直接访问时为独立页面
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        Assert.True(await _page.Locator("#cubeRefresh").IsVisibleAsync(), $"[{testId}] 顶栏缺刷新入口");
        Assert.True(await _page.Locator("#cubeFullscreen").IsVisibleAsync(), $"[{testId}] 顶栏缺全屏入口");
        Assert.True(await _page.Locator(".cube-lang-item").IsVisibleAsync(), $"[{testId}] 顶栏缺语言切换入口");

        // 语言菜单展开后列出受支持语言，当前语言带选中标记
        await _page.Locator(".cube-lang-item > a").First.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
        Assert.True(await _page.Locator(".cube-lang-item .layui-nav-child").IsVisibleAsync(), $"[{testId}] 语言下拉未展开");
        Assert.True(await _page.Locator(".cube-lang-active").CountAsync() >= 1, $"[{testId}] 语言下拉缺当前语言选中态");
    }

    [Fact(DisplayName = "TC-LAYUI-007 表格档位：TableStyle / TableDensity 注入 body class 并在网格档显现竖线")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P2")]
    public async Task TC_LAYUI_007_TableStyleDensity()
    {
        const String testId = "TC-LAYUI-007";

        // 默认档位：标准 + 紧凑
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        var bodyClass = await _page.EvaluateAsync<String>("document.body.className");
        Assert.Contains("cube-table-standard", bodyClass);
        Assert.Contains("cube-density-compact", bodyClass);

        // 切换到网格档 + 适中行高，重启后生效
        DatabaseHelper.SetTableStyle("Grid", "Normal");
        await _fixture.RestartServerAsync();

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        bodyClass = await _page.EvaluateAsync<String>("document.body.className");
        Assert.Contains("cube-table-grid", bodyClass);
        Assert.Contains("cube-density-normal", bodyClass);

        var borderRight = await _page.Locator(".table-data-list tbody td").First.EvaluateAsync<String>("el => getComputedStyle(el).borderRightWidth");
        Assert.Equal("1px", borderRight);
        var padding = await _page.Locator(".table-data-list tbody td").First.EvaluateAsync<String>("el => getComputedStyle(el).paddingTop");
        Assert.Equal("9px", padding);
    }

    [Fact(DisplayName = "TC-LAYUI-011 layui 列表启用/停用列可直接点击切换")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P0")]
    public async Task TC_LAYUI_011_InlineEnableToggle()
    {
        const String testId = "TC-LAYUI-011";

        // 用唯一名称的字典参数做样本，不动库里既有数据
        var name = $"E2E-TOGGLE-{DateTime.Now:HHmmssfff}";
        DatabaseHelper.SeedParameter(name);

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/Parameter?q={name}");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            var row = _page.Locator($"table.table-data-list tbody tr:has-text('{name}')").First;
            Assert.True(await row.CountAsync() > 0, $"[{testId}] 新增的参数未出现在列表，name={name}");

            // 启用列值是可点击的动作链接，点击后刷新回列表
            var toggle = row.Locator("a[data-action='action']").First;
            Assert.True(await toggle.CountAsync() > 0, $"[{testId}] 启用列没有可点击的启用/停用入口");

            await toggle.ClickAsync();
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // 落库校验：列表刷新后该行启用列不再显示为已启用。
            // 不按固定列序取格子（启用选择列会让列位置整体后移），在行内定位可点击的启用入口更稳
            var rowAfter = _page.Locator($"table.table-data-list tbody tr:has-text('{name}')").First;
            Assert.True(await rowAfter.CountAsync() > 0, $"[{testId}] 点击启用后该行从列表消失");

            var toggleAfter = rowAfter.Locator("a[data-action='action']");
            Assert.True(await toggleAfter.CountAsync() > 0, $"[{testId}] 启用列不再是可点击入口");
            Assert.DoesNotContain("fa-check", await toggleAfter.First.InnerHTMLAsync());
        }
        finally
        {
            DatabaseHelper.DeleteParameterByName(name);
        }
    }

    [Fact(DisplayName = "TC-LAYUI-012 layui 顶栏租户菜单沿用 dl/dd 骨架并跟随多租户开关")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_012_TenantMenu()
    {
        const String testId = "TC-LAYUI-012";

        // layui 的租户菜单是自研 dl/dd 结构（共享分片用的是 Bootstrap ul/li），
        // 这里确认它同样渲染出入口，且没有任何可切换租户时不会只剩一行「当前租户」
        DatabaseHelper.EnsureTenant($"E2E-LAYUI-{DateTime.Now:HHmmss}", $"E2ELAYUI{DateTime.Now:HHmmss}");
        DatabaseHelper.SetSkin("layui");
        DatabaseHelper.SetTenantUi(true, true);
        await _fixture.StopServerAsync();
        DatabaseHelper.SyncTenantSettingFile(null, true, true);
        await _fixture.RestartServerAsync();

        await PageHelpers.LoginAsAdminAsync(_page);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var trigger = _page.Locator("[data-role='tenant-trigger']");
        Assert.True(await trigger.CountAsync() > 0, $"[{testId}] layui 顶栏没有租户切换入口");

        // 系统管理员始终有「系统管理后台」一项，因此下拉应当渲染
        await trigger.First.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
        var menu = _page.Locator("dl.cube-tenant-menu");
        Assert.True(await menu.CountAsync() > 0, $"[{testId}] layui 租户下拉没有渲染");

        // 复位皮肤与开关，避免影响同批次其它用例
        await _fixture.StopServerAsync();
        DatabaseHelper.SetTenantUi(false, false);
        DatabaseHelper.SyncTenantSettingFile(null, false, false);
        DatabaseHelper.SetSkin("");
        await _fixture.RestartServerAsync();
    }

    [Fact(DisplayName = "TC-LAYUI-015 窄屏顶栏：菜单按钮可见可点、品牌不被遮挡、搜索框在桌面端显示")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P0")]
    public async Task TC_LAYUI_015_MobileNavbarLayout()
    {
        const String testId = "TC-LAYUI-015";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 覆盖手机、横屏/平板和紧邻桌面断点的宽度；CSS 外框断点为 992px
        foreach (var width in new[] { 320, 390, 595, 667, 768, 900, 991 })
        {
            await _page.SetViewportSizeAsync(width, 800);
            await _page.WaitForTimeoutAsync(150);

            var problems = await _page.EvaluateAsync<String[]>(
                """
                () => {
                    const problems = [];
                    const box = el => {
                        const r = el.getBoundingClientRect();
                        return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, width: r.width, height: r.height };
                    };
                    const visible = el => {
                        if (!el) return false;
                        const s = getComputedStyle(el);
                        return s.display !== 'none' && s.visibility !== 'hidden';
                    };

                    const menu = document.querySelector('.layui-header .cube-mobile-menu-toggle');
                    const left = document.querySelector('.layui-header .layui-layout-left');
                    const brand = document.querySelector('.layui-header .logo-mobile');
                    const right = document.querySelector('.layui-header .layui-layout-right');
                    const search = document.querySelector('.layui-header .cube-menu-search-item');
                    if (!menu || !left || !brand || !right || !search) return ['外壳顶栏结构不完整'];

                    const m = box(menu);
                    const l = box(left);
                    const b = box(brand);
                    const r = box(right);
                    const s = box(search);
                    if (!visible(menu) || m.width < 44 || m.height < 44)
                        problems.push(`菜单按钮应可见且至少 44×44，实际 ${m.width}×${m.height}`);
                    else {
                        const hit = document.elementFromPoint(m.left + m.width / 2, m.top + m.height / 2);
                        if (!hit || !menu.contains(hit))
                            problems.push(`菜单按钮中心被 ${hit ? hit.tagName + '.' + hit.className : '空'} 占用`);
                    }

                    if (!visible(brand) || b.width <= 0)
                        problems.push('移动端品牌区不可见');
                    else if (b.left < l.right - 1 || b.right > r.left + 1)
                        problems.push(`品牌区与两侧导航重叠：brand=${b.left.toFixed(1)}..${b.right.toFixed(1)}，left=${l.right.toFixed(1)}，right=${r.left.toFixed(1)}`);

                    if (r.left < -1 || r.right > innerWidth + 1) problems.push('右侧导航超出视口');
                    if (visible(search) || s.width > 0) problems.push('窄屏仍显示菜单搜索框');
                    if (document.documentElement.scrollWidth > innerWidth) problems.push('窄屏顶栏产生横向溢出');

                    const lowPriority = Array.from(right.querySelectorAll(':scope > .cube-icon-item, :scope > .cube-lang-item')).filter(visible);
                    if (lowPriority.length)
                        problems.push(`窄屏仍显示低优先级入口：${lowPriority.map(x => x.className).join('、')}`);

                    return problems;
                }
                """);
            Assert.True(problems.Length == 0, $"[{testId}] {width}px 顶栏布局异常：{String.Join("；", problems)}");

            // 每个断点都实际点开并关闭侧栏，保证不是只“看得见”按钮而是真能点中
            await _page.Locator(".layui-header .cube-mobile-menu-toggle").ClickAsync();
            await _page.WaitForFunctionAsync("() => !document.querySelector('.layui-layout').classList.contains('cube-layout-admin')");
            Assert.True(await _page.EvaluateAsync<Boolean>(
                "() => { const el = document.querySelector('.layui-index-shade'); return !!el && el.classList.contains('layui-layer-shade') && getComputedStyle(el).display !== 'none'; }"),
                $"[{testId}] {width}px 点击菜单后未显示侧栏遮罩");

            // 点击遮罩右侧空白处关闭侧栏（窄屏下遮罩中心可能被滑出的侧栏盖住）
            await _page.Mouse.ClickAsync(width - 20, 200);
            await _page.WaitForFunctionAsync("() => document.querySelector('.layui-layout').classList.contains('cube-layout-admin')");
        }

        // 桌面端保持原布局：移动菜单按钮隐藏，搜索框与完整工具入口显示且不重叠
        await _page.SetViewportSizeAsync(1280, 800);
        await _page.WaitForTimeoutAsync(150);
        var desktopProblems = await _page.EvaluateAsync<String[]>(
            """
            () => {
                const problems = [];
                const box = el => {
                    const r = el.getBoundingClientRect();
                    return { left: r.left, right: r.right, width: r.width, height: r.height };
                };
                const visible = el => {
                    if (!el) return false;
                    const s = getComputedStyle(el);
                    return s.display !== 'none' && s.visibility !== 'hidden';
                };

                const menu = document.querySelector('.layui-header .cube-mobile-menu-toggle');
                const brand = document.querySelector('.layui-header .logo-pc');
                const right = document.querySelector('.layui-header .layui-layout-right');
                const search = document.querySelector('.layui-header .cube-menu-search-item');
                if (!menu || !brand || !right || !search) return ['桌面端顶栏结构不完整'];
                if (visible(menu)) problems.push('桌面端仍显示移动菜单按钮');
                if (!visible(search) || box(search).width <= 0) problems.push('桌面端菜单搜索框不可见');
                if (!visible(brand)) problems.push('桌面端品牌区不可见');
                else if (box(brand).right > box(right).left + 1) problems.push('桌面端品牌区与右侧导航重叠');
                if (box(right).right > innerWidth + 1) problems.push('桌面端右侧导航超出视口');
                for (const selector of ['#cubeRefresh', '#cubeFullscreen', '.cube-lang-item']) {
                    if (!visible(document.querySelector(selector))) problems.push(`桌面端缺少入口：${selector}`);
                }
                if (document.documentElement.scrollWidth > innerWidth) problems.push('桌面端顶栏产生横向溢出');
                return problems;
            }
            """);
        Assert.True(desktopProblems.Length == 0, $"[{testId}] 1280px 桌面端顶栏异常：{String.Join("；", desktopProblems)}");
    }

    [Fact(DisplayName = "TC-LAYUI-016 内容页不显示页脚，登录页保留版权页脚")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_016_Footer()
    {
        const String testId = "TC-LAYUI-016";

        // 普通列表页、表单页不再渲染布局页脚（版权 + 友情链接）
        foreach (var path in new[] { "/Admin/User", "/Admin/User/Add" })
        {
            await PageHelpers.GotoAndWaitAsync(_page, path);
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            Assert.Equal(0, await _page.Locator(".container.footer").CountAsync());
            Assert.Equal(0, await _page.GetByText("友情链接").CountAsync());
            Assert.Equal(0, await _page.GetByText("Friendly links").CountAsync());
        }

        // 登录页仍显示 _Footer 的版权信息（匿名上下文，避免已登录会话跳转）
        var context = await _fixture.NewContextAsync();
        try
        {
            var page = await context.NewPageAsync();
            await page.GotoAsync(AppFixture.BaseUrl + "/Admin/User/Login");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var footer = page.Locator("footer");
            Assert.True(await footer.CountAsync() > 0, $"[{testId}] 登录页缺少版权页脚");
            var footerText = await footer.First.InnerTextAsync();
            Assert.Contains("2002", footerText);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact(DisplayName = "TC-LAYUI-017 设置页：每个复选框和下拉框只保留一套 Layui 控件")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_017_SettingsControls()
    {
        const String testId = "TC-LAYUI-017";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Cube");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var form = _page.Locator("#cube_panel form.layui-form");
        Assert.True(await form.CountAsync() == 1, $"[{testId}] 未找到唯一的设置表单");
        Assert.True(await form.Locator("input[type=checkbox]").CountAsync() > 0, $"[{testId}] 设置表单缺少复选框");
        Assert.True(await form.Locator("select").CountAsync() > 0, $"[{testId}] 设置表单缺少下拉框");

        var problems = await form.EvaluateAsync<String[]>("""
            form => {
                const visible = el => {
                    const rect = el.getBoundingClientRect();
                    const style = getComputedStyle(el);
                    return rect.width > 0 && rect.height > 0 && style.display !== 'none' && style.visibility !== 'hidden';
                };
                const problems = [];
                for (const control of form.querySelectorAll('input[type=checkbox], select')) {
                    const row = control.closest('.layui-form-item');
                    if (!row) continue;
                    const label = row.querySelector('.layui-form-label');
                    const name = control.getAttribute('name') || control.id || '';
                    const title = label ? label.textContent.trim() : name;
                    if (control.matches('input[type=checkbox]')) {
                        const widgets = [...row.querySelectorAll('input[type=checkbox], .bootstrap-switch, .layui-form-switch, .layui-form-checkbox')].filter(visible);
                        if (widgets.length !== 1) problems.push(`${title}(${name}) 可见开关 ${widgets.length} 个`);
                        if (row.querySelectorAll('.bootstrap-switch').length !== 0) problems.push(`${title}(${name}) 仍初始化了 Bootstrap 开关`);
                    } else {
                        const widgets = [...row.querySelectorAll('select, .multiselect.dropdown-toggle, .layui-form-select')].filter(visible);
                        if (widgets.length !== 1) problems.push(`${title}(${name}) 可见下拉框 ${widgets.length} 个`);
                        if (row.querySelectorAll('.multiselect.dropdown-toggle').length !== 0) problems.push(`${title}(${name}) 仍初始化了 Bootstrap 多选下拉`);
                    }
                }
                return problems;
            }
            """);
        Assert.True(problems.Length == 0, $"[{testId}] 设置页控件重复：{String.Join("；", problems)}");

        // 开关和下拉框的点击都由 Layui 接管，并正确回写原生表单控件
        var debugInput = form.Locator("input[type=checkbox][name=Debug]");
        var debugRow = debugInput.Locator("xpath=ancestor::div[contains(concat(' ', normalize-space(@class), ' '), ' layui-form-item ')][1]");
        var debugSwitch = debugRow.Locator(".layui-form-switch");
        Assert.Equal(1, await debugSwitch.CountAsync());
        var checkedBefore = await debugInput.IsCheckedAsync();
        await debugSwitch.ClickAsync();
        Assert.NotEqual(checkedBefore, await debugInput.IsCheckedAsync());
        await debugSwitch.ClickAsync();
        Assert.Equal(checkedBefore, await debugInput.IsCheckedAsync());

        var tableStyle = form.Locator("select[name=TableStyle]");
        var tableStyleRow = tableStyle.Locator("xpath=ancestor::div[contains(concat(' ', normalize-space(@class), ' '), ' layui-form-item ')][1]");
        var tableStyleWidget = tableStyleRow.Locator(".layui-form-select");
        Assert.Equal(1, await tableStyleWidget.CountAsync());
        var original = await tableStyle.InputValueAsync();
        var optionValues = await tableStyle.Locator("option").EvaluateAllAsync<String[]>("options => options.map(option => option.value)");
        var target = optionValues.First(value => !String.Equals(value, original, StringComparison.Ordinal));
        await tableStyleWidget.Locator(".layui-select-title").ClickAsync();
        await tableStyleWidget.Locator($"dd[lay-value='{target}']").ClickAsync();
        Assert.Equal(target, await tableStyle.InputValueAsync());
        await tableStyleWidget.Locator(".layui-select-title").ClickAsync();
        await tableStyleWidget.Locator($"dd[lay-value='{original}']").ClickAsync();
        Assert.Equal(original, await tableStyle.InputValueAsync());
    }

    [Fact(DisplayName = "TC-LAYUI-018 侧栏菜单：选中项与普通项文字保持足够对比度")]
    [Trait("Category", "LayuiUi")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_018_SidebarContrast()
    {
        const String testId = "TC-LAYUI-018";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 打开设置中心，复现选中子菜单的高亮状态
        var target = _page.Locator(".layui-side .layui-nav-tree a[data-url='/Admin/Cube']").First;
        Assert.True(await target.CountAsync() > 0, $"[{testId}] 侧栏缺少设置中心入口");
        await target.ClickAsync();
        await _page.WaitForSelectorAsync(".layui-side .layui-nav-tree dd.layui-this");
        var activeText = (await _page.Locator(".layui-side .layui-nav-tree dd.layui-this > a").First.InnerTextAsync()).Trim();
        Assert.Equal("设置中心", activeText);

        // 按实际叠加后的底色计算对比度，防止父级实心底色盖住内层高亮、文字与底色同色
        var problems = await _page.EvaluateAsync<String[]>(
            """
            () => {
                const problems = [];
                const menu = document.querySelector('.layui-side .layui-nav-tree');
                const visible = el => {
                    if (!el) return false;
                    const rect = el.getBoundingClientRect();
                    const style = getComputedStyle(el);
                    return rect.width > 0 && rect.height > 0 && style.display !== 'none' && style.visibility !== 'hidden';
                };
                const parse = value => {
                    const match = value && value.match(/rgba?\(([^)]+)\)/);
                    if (!match) return null;
                    const parts = match[1].split(/[,\s/]+/).filter(Boolean).map(Number);
                    return { r: parts[0], g: parts[1], b: parts[2], a: parts.length > 3 ? parts[3] : 1 };
                };
                const blend = (top, bottom) => {
                    const alpha = top.a + bottom.a * (1 - top.a);
                    if (alpha === 0) return { r: 0, g: 0, b: 0, a: 0 };
                    return {
                        r: (top.r * top.a + bottom.r * bottom.a * (1 - top.a)) / alpha,
                        g: (top.g * top.a + bottom.g * bottom.a * (1 - top.a)) / alpha,
                        b: (top.b * top.a + bottom.b * bottom.a * (1 - top.a)) / alpha,
                        a: alpha,
                    };
                };
                const effectiveBackground = el => {
                    const layers = [];
                    for (let node = el; node; node = node.parentElement) {
                        const color = parse(getComputedStyle(node).backgroundColor);
                        if (color && color.a > 0) layers.push(color);
                    }
                    let result = { r: 255, g: 255, b: 255, a: 1 };
                    for (let index = layers.length - 1; index >= 0; index--) result = blend(layers[index], result);
                    return result;
                };
                const luminance = color => {
                    const linear = value => {
                        const v = value / 255;
                        return v <= .04045 ? v / 12.92 : Math.pow((v + .055) / 1.055, 2.4);
                    };
                    return .2126 * linear(color.r) + .7152 * linear(color.g) + .0722 * linear(color.b);
                };
                const contrast = (foreground, background) => {
                    const top = foreground.a < 1 ? blend(foreground, background) : foreground;
                    const first = luminance(top);
                    const second = luminance(background);
                    return (Math.max(first, second) + .05) / (Math.min(first, second) + .05);
                };

                for (const a of menu.querySelectorAll('a')) {
                    if (!visible(a)) continue;
                    const name = (a.textContent || '').trim() || a.getAttribute('data-url') || a.className;
                    const background = effectiveBackground(a);
                    const textColor = parse(getComputedStyle(a).color);
                    const textRatio = contrast(textColor, background);
                    if (textRatio < 7) problems.push(`文字「${name}」对比度 ${textRatio.toFixed(2)}，低于 7`);
                    for (const icon of a.querySelectorAll('.fa')) {
                        if (!visible(icon)) continue;
                        const iconRatio = contrast(parse(getComputedStyle(icon).color), effectiveBackground(icon));
                        if (iconRatio < 4.5) problems.push(`图标「${name}」对比度 ${iconRatio.toFixed(2)}，低于 4.5`);
                    }
                }
                return problems;
            }
            """);
        Assert.True(problems.Length == 0, $"[{testId}] 侧栏对比度不足：{String.Join("；", problems)}");
    }
}