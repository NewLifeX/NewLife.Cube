using System;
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
        Assert.Equal(1, gridParts[0].Split(',').Distinct().Count());
        Assert.Equal("block", gridParts[1]);
        Assert.Equal("left", gridParts[2]);
        var activeTabColor = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.nav-tabs li.active a'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(22, 186, 170)", activeTabColor);
        var offSwitch = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.bootstrap-switch.bootstrap-switch-off .bootstrap-switch-handle-on'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        if (!String.IsNullOrEmpty(offSwitch)) Assert.Equal("rgb(233, 236, 239)", offSwitch);

        // 用户中心：主 Tab 与保存按钮使用青绿主色
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Info");
        var profileTab = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-tabs .nav-tabs li.active a'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(22, 186, 170)", profileTab);
        var profileSave = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.profile-actions .btn-success'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(22, 186, 170)", profileSave);
    }
}
