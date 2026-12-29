using System;
using System.Linq;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>Session D — ACE 默认皮肤 UI/UX 界面正确性验证（TC-ACE-001 ~ TC-ACE-0xx）</summary>
/// <remarks>
/// 验证 ACE 主题各界面正确显示、无严重视觉偏差：
/// 后台框架布局、列表页（表格/操作列/分页/搜索）、表单页（新增/编辑）、首页仪表盘、皮肤资源与关键样式生效。
/// 被测应用 CubeSSO 引用 NewLife.CubeNC，默认主题 ACE（未显式配置 Theme 时回退 ACE）。
/// </remarks>
[Collection("E2E")]
public sealed class AceUiTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    public AceUiTests(AppFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
    }

    public async Task DisposeAsync()
    {
        if (_page != null)
        {
            try { await PageHelpers.LogoutAsync(_page); } catch { }
        }
        await _context.DisposeAsync();
    }

    #region D.1 后台框架布局

    [Fact(DisplayName = "TC-ACE-001 后台框架页正常加载（导航栏/侧边栏/iframe）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P0")]
    public async Task TC_ACE_001_FrameworkLayout()
    {
        const String testId = "TC-ACE-001";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 顶部导航栏
        Assert.True(await _page.IsVisibleAsync("#navbar"), $"[{testId}] 顶部导航栏 #navbar 不存在");
        // 左侧菜单
        Assert.True(await _page.IsVisibleAsync("#sidebar"), $"[{testId}] 左侧菜单 #sidebar 不存在");
        // iframe 内容区
        Assert.True(await _page.IsVisibleAsync("#main"), $"[{testId}] iframe 内容区 #main 不存在");
        // 品牌区显示系统名
        var brand = await _page.Locator("#navbar .navbar-brand").TextContentAsync();
        Assert.False(String.IsNullOrWhiteSpace(brand), $"[{testId}] 导航栏品牌区为空");
        // 侧边栏菜单项存在
        var menuCount = await _page.Locator("#sidebar .nav-list > li").CountAsync();
        Assert.True(menuCount > 0, $"[{testId}] 侧边栏无菜单项");
    }

    [Fact(DisplayName = "TC-ACE-002 ACE 主题资源加载且关键样式生效")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P0")]
    public async Task TC_ACE_002_ThemeResources()
    {
        const String testId = "TC-ACE-002";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // ace-ui.css 已加载
        var hasAceUi = await _page.Locator("link[rel=stylesheet][href*='ace-ui.css']").CountAsync();
        Assert.True(hasAceUi > 0, $"[{testId}] ACE 主题样式 ace-ui.css 未加载");

        // body 浅灰蓝背景（#f0f2f5）
        var bodyBg = await _page.EvaluateAsync<String>("getComputedStyle(document.body).backgroundColor");
        Assert.Equal("rgb(240, 242, 245)", bodyBg);

        // 内容区白卡片
        var contentBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.content-wrapper'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(255, 255, 255)", contentBg);

        // 内容卡片圆角
        var contentRadius = await _page.EvaluateAsync<Int32>(
            "(() => { const el = document.querySelector('.content-wrapper'); if (!el) return 0; return parseFloat(getComputedStyle(el).borderRadius) || 0; })()");
        Assert.True(contentRadius > 0, $"[{testId}] 内容卡片圆角为 0，卡片化样式未生效");
    }

    [Fact(DisplayName = "TC-ACE-003 框架页导航栏与侧边栏交互")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_003_NavbarSidebar()
    {
        const String testId = "TC-ACE-003";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 导航栏为 ACE 原生蓝色（#438eb9）
        var navbarBg = await _page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#navbar')).backgroundColor");
        Assert.Equal("rgb(67, 142, 185)", navbarBg);

        // 顶栏右侧改为设计稿的平铺图标：用户区透明底，不再使用 ACE 原生浅蓝色块
        var userABg = await _page.EvaluateAsync<String>(
            "getComputedStyle(document.querySelector('#navbar .ace-nav > li.cube-user-item > a')).backgroundColor");
        Assert.Equal("rgba(0, 0, 0, 0)", userABg);

        // 侧边栏为 ACE 原生浅灰（#f2f2f2）
        var sidebarBg = await _page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#sidebar')).backgroundColor");
        Assert.Equal("rgb(242, 242, 242)", sidebarBg);

        // 普通一级菜单项为 ACE 原生浅灰背景（#f8f8f8）；打开/高亮项另有底色
        var topBg = await _page.EvaluateAsync<String>(
            "(() => { const a = document.querySelector('#sidebar .nav-list > li:not(.active):not(.open) > a'); return a ? getComputedStyle(a).backgroundColor : ''; })()");
        Assert.Equal("rgb(248, 248, 248)", topBg);

        // 默认展开第一个可见的一级菜单（设计稿壳层默认展开）
        var firstGroup = _page.Locator("#sidebar .nav-list > li:has(> ul.submenu)").First;
        Assert.True(await firstGroup.CountAsync() > 0, $"[{testId}] 侧边栏没有任何含子菜单的一级菜单");
        Assert.True(await firstGroup.EvaluateAsync<Boolean>("el => el.classList.contains('open')"),
            $"[{testId}] 含子菜单的一级菜单默认未展开");
        Assert.True(await firstGroup.Locator("ul.submenu").First.IsVisibleAsync(),
            $"[{testId}] 默认展开后子菜单不可见");

        // 菜单图标必须能由 FontAwesome 渲染（菜单库可能存 Element Plus 图标名）
        var iconGlyph = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('#sidebar .nav-list > li .menu-icon'); return el ? getComputedStyle(el, ':before').content : ''; })()");
        Assert.True(!String.IsNullOrEmpty(iconGlyph) && iconGlyph != "none" && iconGlyph != "normal",
            $"[{testId}] 一级菜单图标未渲染（content={iconGlyph}），检查图标名映射");

        // 二级菜单图标显示（功能修复：ACE 原生隐藏了 submenu 图标）
        // ACE 展开态由父级 .open + 内联 display 控制，nav-show 不是稳定标记；
        // 直接找当前可见的二级菜单图标，没有可见项时再点击第一个含子菜单的一级菜单
        const String findVisibleIcon = "(() => { const el = [...document.querySelectorAll('#sidebar .submenu .menu-icon')].find(e => e.offsetParent !== null && getComputedStyle(e).display !== 'none'); return el ? getComputedStyle(el).display : ''; })()";
        var subIconDisplay = await _page.EvaluateAsync<String>(findVisibleIcon);
        if (String.IsNullOrEmpty(subIconDisplay))
        {
            var withSubIcon = _page.Locator("#sidebar .nav-list > li:has(> ul.submenu)").First;
            if (await withSubIcon.CountAsync() > 0)
            {
                await withSubIcon.Locator("a.dropdown-toggle").First.EvaluateAsync("el => el.click()");
                await _page.WaitForTimeoutAsync(300);
                subIconDisplay = await _page.EvaluateAsync<String>(findVisibleIcon);
            }
        }
        Assert.True(!String.IsNullOrEmpty(subIconDisplay) && subIconDisplay != "none",
            $"[{testId}] 二级菜单图标未显示（display={subIconDisplay}）");

        // 语言选择、全屏与铃铛为独立平铺图标项
        Assert.True(await _page.IsVisibleAsync("#navbar .cube-lang-item"), $"[{testId}] 导航栏缺少语言选择");
        Assert.True(await _page.IsVisibleAsync("#navbar #cubeRefresh"), $"[{testId}] 导航栏缺少刷新按钮");
        Assert.True(await _page.IsVisibleAsync("#navbar #cubeFullscreen"), $"[{testId}] 导航栏缺少全屏按钮");
        Assert.True(await _page.IsVisibleAsync("#navbar #notifyBellToggle"), $"[{testId}] 导航栏缺少通知铃铛");

        // 用户菜单下拉可用（点击后出现菜单项）
        var userMenu = _page.Locator("#navbar .navbar-buttons .ace-nav > li:last-child > a");
        Assert.True(await userMenu.IsVisibleAsync(), $"[{testId}] 导航栏用户菜单不存在");
        await userMenu.EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(300);
        Assert.True(await _page.IsVisibleAsync("#navbar .cube-user-item .dropdown-menu"), $"[{testId}] 用户菜单下拉未展开");

        // 下拉里的内容页链接必须真正打开目标页（多标签下 iframe 的 name 动态写入，不能只依赖 target=main）
        var securityLink = _page.Locator("#navbar .cube-user-item .dropdown-menu a[href='/Admin/User/ChangePassword']");
        Assert.True(await securityLink.CountAsync() > 0, $"[{testId}] 用户菜单缺少安全中心链接");
        await securityLink.ClickAsync();
        await _page.WaitForFunctionAsync(
            "() => { const main = document.querySelector('#main'); if (main && (main.getAttribute('src') || '').includes('ChangePassword')) return true; return [...document.querySelectorAll('.cube-tab-pane iframe')].some(f => (f.getAttribute('src') || '').includes('ChangePassword')); }",
            null,
            new PageWaitForFunctionOptions { Timeout = 10_000 });

        // 侧边栏菜单展开态：ACE 展开由父级 .open 与内联 display 控制（nav-show 不是稳定标记）；
        // 无可见子菜单时点击第一个带子菜单的一级菜单，验证交互后可展开
        const String hasVisibleSub = "(() => [...document.querySelectorAll('#sidebar .submenu')].some(e => e.offsetParent !== null && getComputedStyle(e).display !== 'none'))()";
        var hasVisible = await _page.EvaluateAsync<Boolean>(hasVisibleSub);
        if (!hasVisible)
        {
            var withSub = _page.Locator("#sidebar .nav-list > li:has(> ul.submenu)").First;
            Assert.True(await withSub.CountAsync() > 0, $"[{testId}] 侧边栏没有任何含子菜单的一级菜单");
            await withSub.Locator("a.dropdown-toggle").First.EvaluateAsync("el => el.click()");
            await _page.WaitForTimeoutAsync(300);
            hasVisible = await _page.EvaluateAsync<Boolean>(hasVisibleSub);
        }
        Assert.True(hasVisible, $"[{testId}] 侧边栏无可见子菜单");
    }

    #endregion

    #region D.2 列表页

    [Fact(DisplayName = "TC-ACE-010 列表页表格与操作列正确渲染")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P0")]
    public async Task TC_ACE_010_ListTableAndAction()
    {
        const String testId = "TC-ACE-010";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 表格存在
        Assert.True(await _page.IsVisibleAsync(".table-data-list"), $"[{testId}] 列表表格 .table-data-list 不存在");
        // 表头存在
        Assert.True(await _page.IsVisibleAsync(".table-data-list thead th"), $"[{testId}] 表头不存在");
        // 有数据行
        var rowCount = await _page.Locator(".table-data-list tbody tr").CountAsync();
        Assert.True(rowCount > 0, $"[{testId}] 用户列表无数据行");
        // 操作列按钮（编辑/删除）存在
        var opCount = await _page.Locator(".table-data-list .op-btn").CountAsync();
        Assert.True(opCount > 0, $"[{testId}] 操作列未按钮化（无 .op-btn）");
        // 编辑按钮保留 editcell（双击进入表单依赖）
        Assert.True(await _page.Locator(".op-btn.editcell").CountAsync() > 0, $"[{testId}] 编辑按钮缺少 editcell 类");
    }

    [Fact(DisplayName = "TC-ACE-011 列表页分页器与搜索区正常")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_011_ListPagerAndSearch()
    {
        const String testId = "TC-ACE-011";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 分页信息区
        Assert.True(await _page.IsVisibleAsync(".pager-info"), $"[{testId}] 分页信息区 .pager-info 不存在");
        // 分页按钮（页码/上下页）
        var pagerCount = await _page.Locator(".pager-btn").CountAsync();
        Assert.True(pagerCount > 0, $"[{testId}] 分页按钮 .pager-btn 不存在");
        // 当前页高亮（第 1 页）
        Assert.True(await _page.IsVisibleAsync(".pager-btn-current"), $"[{testId}] 当前页高亮 .pager-btn-current 不存在");
        // 跳页输入框与页大小下拉
        Assert.True(await _page.IsVisibleAsync(".pager-jump input[name=PageIndex]"), $"[{testId}] 跳页输入框不存在");
        Assert.True(await _page.IsVisibleAsync("#PageSize"), $"[{testId}] 页大小下拉不存在");
        // 搜索框与查询按钮
        Assert.True(await _page.IsVisibleAsync("input[name=q]"), $"[{testId}] 搜索框 input[name=q] 不存在");
        Assert.True(await _page.IsVisibleAsync(".input-group-btn .btn"), $"[{testId}] 查询按钮不存在");

        // 搜索交互：输入关键词后结果行变化
        var before = await _page.Locator(".table-data-list tbody tr").CountAsync();
        await _page.FillAsync("input[name=q]", "不存在关键词xyz");
        // Enter/点击在个别布局下不稳定，用 requestSubmit 确保 POST 提交
        await _page.EvaluateAsync("document.querySelector('input[name=q]')?.closest('form')?.requestSubmit()");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var after = await _page.Locator(".table-data-list tbody tr").CountAsync();
        Assert.True(after <= before, $"[{testId}] 搜索后结果行未减少（before={before}, after={after}）");
    }

    [Fact(DisplayName = "TC-ACE-012 列表页视觉无严重偏差（样式生效）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_012_ListVisualStyle()
    {
        const String testId = "TC-ACE-012";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 表格圆角 > 0
        var tableRadius = await _page.EvaluateAsync<Int32>(
            "(() => { const el = document.querySelector('.table-data-list'); return el ? parseFloat(getComputedStyle(el).borderRadius) || 0 : 0; })()");
        Assert.True(tableRadius > 0, $"[{testId}] 表格圆角为 0");
        // 表头浅蓝底（#f5f8fc）
        var theadBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.table-data-list thead th'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(245, 248, 252)", theadBg);
        // 操作按钮圆角 > 0
        var opRadius = await _page.EvaluateAsync<Int32>(
            "(() => { const el = document.querySelector('.op-btn'); return el ? parseFloat(getComputedStyle(el).borderRadius) || 0 : 0; })()");
        Assert.True(opRadius > 0, $"[{testId}] 操作按钮圆角为 0");
        // 查询按钮回归 ACE 原生 btn-purple 紫色（#9583bf）
        var searchBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.input-group-btn .btn'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(149, 133, 191)", searchBg);

        // 批量启用/禁用：白底、#d5dbe3 中性描边、深色文字（设计稿 .toolbar .tbtn），与查询按钮紫底区分
        // 默认未勾选时按钮为禁用态；先全选启用按钮，并等待过渡结束
        await _page.Locator("#chkAll").CheckAsync();
        // 背景色、边框和文字色都有过渡，等三项都到达终态再取值，避免读到过渡中的中间色
        await _page.WaitForFunctionAsync(
            "() => Array.from(document.querySelectorAll('.tableTools-container .toolbar-batch .btn')).every(el => { const s = getComputedStyle(el); return !el.disabled && s.backgroundColor === 'rgb(255, 255, 255)' && s.borderTopColor === 'rgb(213, 219, 227)' && s.color === 'rgb(58, 63, 68)'; })");
        var batchStyles = await _page.EvaluateAsync<String[]>(
            "() => Array.from(document.querySelectorAll('.tableTools-container .toolbar-batch .btn')).map(el => { const s = getComputedStyle(el); return s.backgroundColor + '|' + s.borderTopColor + '|' + s.color; })");
        Assert.Equal(2, batchStyles.Length);
        Assert.All(batchStyles, style => Assert.Equal("rgb(255, 255, 255)|rgb(213, 219, 227)|rgb(58, 63, 68)", style));

        // 批量图标：启用=check-square-o（f046），禁用=square-o（f096）
        var batchIcons = await _page.EvaluateAsync<String[]>(
            "() => Array.from(document.querySelectorAll('.tableTools-container .toolbar-batch .btn')).map(el => getComputedStyle(el, '::before').content.replace(/[\"']/g, '').codePointAt(0).toString(16))");
        Assert.Equal(new[] { "f046", "f096" }, batchIcons);

        // 自定义批量按钮使用的 Bootstrap 颜色类不应受“添加/高级”按钮样式影响
        var batchVariantsMatchBootstrap = await _page.EvaluateAsync<Boolean[]>(
            "() => ['btn-success', 'btn-info', 'btn-purple'].map(name => { const inside = document.createElement('button'); const outside = document.createElement('button'); inside.className = outside.className = 'btn btn-sm ' + name; document.querySelector('.toolbar-batch').appendChild(inside); document.body.appendChild(outside); const a = getComputedStyle(inside); const b = getComputedStyle(outside); const matches = a.backgroundColor === b.backgroundColor && a.borderColor === b.borderColor && a.color === b.color; inside.remove(); outside.remove(); return matches; })");
        Assert.All(batchVariantsMatchBootstrap, matches => Assert.True(matches));
    }

    [Fact(DisplayName = "TC-ACE-013 底部运行信息默认折叠，SQL 可展开与收起")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_013_RunInfoCollapse()
    {
        const String testId = "TC-ACE-013";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 运行信息条始终存在，摘要包含查询/耗时
        Assert.True(await _page.IsVisibleAsync(".cube-runinfo"), $"[{testId}] 运行信息条 .cube-runinfo 不存在");
        var stats = await _page.Locator(".cube-runinfo-stats").First.TextContentAsync();
        Assert.False(String.IsNullOrWhiteSpace(stats), $"[{testId}] 运行信息摘要为空");

        // 开发模式才收集SQL；非开发模式仅显示摘要，不影响折叠断言
        var details = _page.Locator("details.cube-runinfo");
        if (await details.CountAsync() == 0) return;

        // 默认折叠，且显示SQL数量角标
        Assert.False(await details.First.EvaluateAsync<Boolean>("el => el.open"), $"[{testId}] SQL 列表默认应折叠");
        var count = await _page.Locator(".cube-runinfo-count").First.TextContentAsync();
        Assert.StartsWith("SQL ", count, StringComparison.OrdinalIgnoreCase);

        // 点击摘要展开，显示SQL明细与复制按钮
        await _page.Locator(".cube-runinfo-bar").First.ClickAsync();
        Assert.True(await details.First.EvaluateAsync<Boolean>("el => el.open"), $"[{testId}] 点击摘要后 SQL 列表未展开");
        Assert.True(await _page.Locator(".cube-runinfo-item").CountAsync() > 0, $"[{testId}] 展开后无 SQL 明细");
        Assert.True(await _page.IsVisibleAsync(".cube-runinfo-copy"), $"[{testId}] 缺少复制按钮");

        // 再次点击收起
        await _page.Locator(".cube-runinfo-bar").First.ClickAsync();
        Assert.False(await details.First.EvaluateAsync<Boolean>("el => el.open"), $"[{testId}] 再次点击摘要后 SQL 列表未收起");
    }

    #endregion

    #region D.3 表单页

    [Fact(DisplayName = "TC-ACE-020 新增表单页结构完整（Tab/字段/按钮区）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P0")]
    public async Task TC_ACE_020_AddForm()
    {
        const String testId = "TC-ACE-020";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Add");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 表单容器
        Assert.True(await _page.IsVisibleAsync(".form-horizontal"), $"[{testId}] 表单容器 .form-horizontal 不存在");
        // 分组 Tab（用户表单有 默认/登录信息/扩展）
        var tabCount = await _page.Locator(".form-horizontal .nav-tabs > li").CountAsync();
        Assert.True(tabCount > 0, $"[{testId}] 表单分组 Tab 不存在");
        // 字段存在
        Assert.True(await _page.IsVisibleAsync(".form-horizontal .form-group"), $"[{testId}] 表单项 .form-group 不存在");
        // 输入控件
        Assert.True(await _page.IsVisibleAsync(".form-horizontal .form-control"), $"[{testId}] 表单输入控件不存在");
        // 按钮区（新增/取消）
        Assert.True(await _page.IsVisibleAsync(".form-actions"), $"[{testId}] 表单按钮区 .form-actions 不存在");
        var btnTexts = await _page.Locator(".form-actions .btn").AllTextContentsAsync();
        var joined = String.Join("|", btnTexts);
        Assert.True(joined.Contains("新增") || joined.Contains("保存") || joined.Contains("添加"), $"[{testId}] 保存/新增按钮缺失，实际按钮: {joined}");
        Assert.True(joined.Contains("取消"), $"[{testId}] 取消按钮缺失，实际按钮: {joined}");

        // 表单视觉：按钮圆角 > 0、输入框圆角 > 0
        var btnRadius = await _page.EvaluateAsync<Int32>(
            "(() => { const el = document.querySelector('.form-actions .btn'); return el ? parseFloat(getComputedStyle(el).borderRadius) || 0 : 0; })()");
        Assert.True(btnRadius > 0, $"[{testId}] 表单按钮圆角为 0");
        var inputRadius = await _page.EvaluateAsync<Int32>(
            "(() => { const el = document.querySelector('.form-horizontal input.form-control'); return el ? parseFloat(getComputedStyle(el).borderRadius) || 0 : 0; })()");
        Assert.True(inputRadius > 0, $"[{testId}] 表单输入框圆角为 0");
    }

    [Fact(DisplayName = "TC-ACE-021 编辑表单页值回填与 Tab 切换")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_021_EditForm()
    {
        const String testId = "TC-ACE-021";
        // 编辑 admin 用户
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Edit?id=1");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 表单加载
        Assert.True(await _page.IsVisibleAsync(".form-horizontal"), $"[{testId}] 编辑表单未加载");
        // 名称字段回填 admin
        var nameVal = await _page.InputValueAsync("input[name=Name]");
        Assert.False(String.IsNullOrWhiteSpace(nameVal), $"[{testId}] 编辑表单名称字段为空（未回填）");

        // Tab 切换：点击"登录信息"
        var loginTab = _page.Locator(".form-horizontal .nav-tabs a", new PageLocatorOptions { HasText = "登录信息" });
        if (await loginTab.CountAsync() > 0)
        {
            await loginTab.EvaluateAsync("el => el.click()");
            await _page.WaitForTimeoutAsync(300);
            // 激活态蓝色下划线
            var activeBorder = await _page.EvaluateAsync<String>(
                "(() => { const el = document.querySelector('.form-horizontal .nav-tabs > li.active > a'); return el ? getComputedStyle(el).borderBottomColor : ''; })()");
            Assert.Equal("rgb(43, 125, 188)", activeBorder);
        }

        // 按钮区（保存/取消）
        var btnTexts = await _page.Locator(".form-actions .btn").AllTextContentsAsync();
        var joined = String.Join("|", btnTexts);
        Assert.True(joined.Contains("保存"), $"[{testId}] 保存按钮缺失，实际按钮: {joined}");
    }

    #endregion

    #region D.4 首页仪表盘

    [Fact(DisplayName = "TC-ACE-030 首页服务器信息页卡片化显示")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_030_IndexMain()
    {
        const String testId = "TC-ACE-030";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Index/Main");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 服务器信息表格存在
        var tableCount = await _page.Locator(".table-data-list").CountAsync();
        Assert.True(tableCount >= 2, $"[{testId}] 服务器信息页表格数量异常: {tableCount}");
        // 名称列存在
        Assert.True(await _page.IsVisibleAsync(".table-data-list td.name"), $"[{testId}] 服务器信息名称列 td.name 不存在");
        // 名称列右对齐（卡片样式生效）
        var nameAlign = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.table-data-list td.name'); return el ? getComputedStyle(el).textAlign : ''; })()");
        Assert.Equal("right", nameAlign);
        // 服务器信息页的 AI 诊断按钮已在 f5194956 按需求移除，不再作为本用例的断言
    }

    [Fact(DisplayName = "TC-ACE-032 服务器信息页程序集标题与描述按请求语言翻译")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_032_AssemblyMetadataLocalized()
    {
        const String testId = "TC-ACE-032";

        // 中文界面：标题与描述取词表译文，而非编译期英文特性值
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Index/Main?lang=zh-CN");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 页面上方是服务器信息表，下方才是程序集信息表
        var asmTable = _page.Locator(".table-data-list").Last;

        var coreRow = asmTable.Locator("tr:has-text('NewLife.Core')").First;
        Assert.True(await coreRow.CountAsync() > 0, $"[{testId}] 程序集表中找不到 NewLife.Core 行");

        var coreTitle = (await coreRow.Locator("td").Nth(1).TextContentAsync())?.Trim();
        Assert.Equal("NewLife核心组件库", coreTitle);

        var coreDesc = (await coreRow.Locator("td").Nth(5).TextContentAsync())?.Trim();
        Assert.Contains("核心组件库", coreDesc);

        // Cube 自身程序集：标题译文来自魔方词表
        var cubeRow = asmTable.Locator("tr:has-text('NewLife.Cube')").First;
        var cubeTitle = (await cubeRow.Locator("td").Nth(1).TextContentAsync())?.Trim();
        Assert.Contains("魔方", cubeTitle);

        // 英文界面：无词条时回退英文源文
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Index/Main?lang=en-US");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var enRow = _page.Locator(".table-data-list").Last.Locator("tr:has-text('NewLife.Core')").First;
        var enTitle = (await enRow.Locator("td").Nth(1).TextContentAsync())?.Trim();
        Assert.Equal("NewLife Core Library", enTitle);
    }

    #endregion

    #region D.5 表单视觉偏差（编辑页）

    [Fact(DisplayName = "TC-ACE-031 表单页视觉无严重偏差（Tab/输入框样式）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P2")]
    public async Task TC_ACE_031_FormVisualStyle()
    {
        const String testId = "TC-ACE-031";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Add");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 字段 label 高对比色（#262a2e）+ 加粗
        var labelColor = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.form-horizontal .control-label'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(38, 42, 46)", labelColor);
        var labelWeight = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.form-horizontal .control-label'); return el ? getComputedStyle(el).fontWeight : ''; })()");
        Assert.Equal("600", labelWeight);
        // Tab 激活蓝色（默认第一个激活）
        var tabColor = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.form-horizontal .nav-tabs > li.active > a'); return el ? getComputedStyle(el).color : ''; })()");
        Assert.Equal("rgb(43, 125, 188)", tabColor);
        // 按钮区浅灰底 + 底部圆角
        var faBg = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.form-actions'); return el ? getComputedStyle(el).backgroundColor : ''; })()");
        Assert.Equal("rgb(250, 251, 252)", faBg);
    }

    #endregion

    #region D.6 列表页优化回归（菜单按钮化/表格细线/工具栏统一）

    [Fact(DisplayName = "TC-ACE-040 菜单树形表操作按钮按钮化样式生效")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_040_MenuOpBtnStyled()
    {
        const String testId = "TC-ACE-040";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Menu");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 树形表（无 table-data-list 类）操作按钮存在且已按钮化：op-btn 样式不限定 table-data-list
        var opCount = await _page.Locator(".op-btn").CountAsync();
        Assert.True(opCount > 0, $"[{testId}] 菜单页无 .op-btn 操作按钮");
        var display = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.op-btn'); return el ? getComputedStyle(el).display : ''; })()");
        Assert.Equal("inline-flex", display);
        var radius = await _page.EvaluateAsync<Int32>(
            "(() => { const el = document.querySelector('.op-btn'); return el ? parseFloat(getComputedStyle(el).borderRadius) || 0 : 0; })()");
        Assert.True(radius > 0, $"[{testId}] 菜单页操作按钮圆角为 0（op-btn 样式未生效）");
        // 操作按钮有内边距（按钮化而非纯文字链接）
        var pad = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.op-btn'); return el ? getComputedStyle(el).paddingTop : ''; })()");
        Assert.True(pad != "0px", $"[{testId}] 菜单页操作按钮无内边距（未按钮化）");
    }

    [Fact(DisplayName = "TC-ACE-041 数据列表表格细分割线（标准档：单线行分隔，无竖线）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_041_TableThinDividers()
    {
        const String testId = "TC-ACE-041";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 默认配置（TableStyle=Standard、TableDensity=Compact）：body 注入对应 class
        var bodyClass = await _page.EvaluateAsync<String>("document.body.className");
        Assert.Contains("cube-table-standard", bodyClass);
        Assert.Contains("cube-density-compact", bodyClass);

        // tbody 单元格：上/左/右边框均为 none（标准档无竖线，消除 separate 模式双重分割线）；
        // 行线为底部 1px 单线（颜色 #e5e9ee），末行无下边线（外框即下边界）。
        // 注意：测试库数据行数可能仅一行（新库仅 admin），行线断言按行数自适应
        var cellStyle = await _page.EvaluateAsync<String>(
            """
            () => {
                const rows = document.querySelectorAll('.table-data-list tbody tr');
                if (!rows.length) return '';
                const cs = getComputedStyle;
                const first = rows[0].querySelector('td');
                const last = rows[rows.length - 1].querySelector('td');
                const tbl = document.querySelector('.table-data-list');
                const th = document.querySelector('.table-data-list thead th');
                return JSON.stringify({
                    rowCount: rows.length,
                    top: cs(first).borderTopWidth,
                    left: cs(first).borderLeftWidth,
                    right: cs(first).borderRightWidth,
                    firstBottom: cs(first).borderBottomWidth,
                    lastBottom: cs(last).borderBottomWidth,
                    lineVar: cs(tbl).getPropertyValue('--tbl-line').trim(),
                    headBottom: cs(th).borderBottomWidth,
                    headColor: cs(th).borderBottomColor,
                });
            }
            """);
        var json = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(cellStyle);
        Assert.Equal("0px", json.GetProperty("top").GetString());
        Assert.Equal("0px", json.GetProperty("left").GetString());
        Assert.Equal("0px", json.GetProperty("right").GetString());
        Assert.Equal("0px", json.GetProperty("lastBottom").GetString());
        if (json.GetProperty("rowCount").GetInt32() > 1)
            Assert.Equal("1px", json.GetProperty("firstBottom").GetString());
        Assert.Equal("#e5e9ee", json.GetProperty("lineVar").GetString());

        // 表头底线 1px、用略深的 --tbl-head-line（#e0e5ea = rgb(224,229,234)），与行线区分
        Assert.Equal("1px", json.GetProperty("headBottom").GetString());
        Assert.Equal("rgb(224, 229, 234)", json.GetProperty("headColor").GetString());
    }

    [Fact(DisplayName = "TC-ACE-042 工具栏按钮统一高度（添加/批量/查询/高级同高）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_042_ToolbarButtonsUniformHeight()
    {
        const String testId = "TC-ACE-042";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 收集工具栏所有按钮高度（添加/批量启用/批量禁用/查询/高级）。
        // 注意：EvaluateAllAsync<T> 的 T 是返回值整体类型（数组），不能写 String
        var heights = await _page.EvaluateAsync<String[]>(
            "() => Array.from(document.querySelectorAll('.tableTools-container .btn')).map(el => getComputedStyle(el).height)");
        Assert.True(heights.Length >= 4, $"[{testId}] 工具栏按钮数量异常: {heights.Length}");
        // 全部同高且为 30px
        foreach (var h in heights)
        {
            Assert.Equal("30px", h);
        }
        // 搜索输入框与按钮同高，避免 input-group 撑高整行
        var inputHeight = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container .input-group .form-control'); return el ? getComputedStyle(el).height : ''; })()");
        Assert.Equal("30px", inputHeight);
    }

    [Fact(DisplayName = "TC-ACE-043 工具栏 flex 布局垂直居中 + 关键字框去图标缩短")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_043_ToolbarFlexAndKeyword()
    {
        const String testId = "TC-ACE-043";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 工具栏 form 为 flex 布局（垂直居中 + 整齐换行）
        var formDisplay = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container form'); return el ? getComputedStyle(el).display : ''; })()");
        Assert.Equal("flex", formDisplay);

        // 关键字输入框：不再有左侧打勾图标（input-group-addon 内 fa-check）
        var checkIcon = await _page.Locator(".tableTools-container .input-group-addon .fa-check").CountAsync();
        Assert.Equal(0, checkIcon);
        // 关键字输入框缩短为 150px
        var kwWidth = await _page.EvaluateAsync<String>(
            "(() => { const el = document.querySelector('.tableTools-container input[name=q]'); return el ? getComputedStyle(el).width : ''; })()");
        Assert.Equal("150px", kwWidth);

        // 用户在线/用户统计 chip 链接存在（toolbar-link）
        var chipCount = await _page.Locator(".tableTools-container .toolbar-link").CountAsync();
        Assert.True(chipCount >= 2, $"[{testId}] 用户在线/用户统计 chip 链接缺失: {chipCount}");
    }

    [Fact(DisplayName = "TC-ACE-044 导航栏头像单显（PC 与移动端刷新均无双头像）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_044_NavbarAvatarSingle()
    {
        const String testId = "TC-ACE-044";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // PC：只显示一个（头像 img 或 fallback 图标，绝不同时）
        await AssertSingleAvatarAsync(testId + "-PC");

        // 切手机模式（CDP 模拟 UA/DPR/触屏）并刷新，仍应单显
        var cdp = await _page.Context.NewCDPSessionAsync(_page);
        await cdp.SendAsync("Network.setUserAgentOverride", new System.Collections.Generic.Dictionary<String, Object>
        {
            ["userAgent"] = "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1",
            ["platform"] = "iPhone",
        });
        await cdp.SendAsync("Emulation.setDeviceMetricsOverride", new System.Collections.Generic.Dictionary<String, Object>
        {
            ["width"] = 375,
            ["height"] = 667,
            ["deviceScaleFactor"] = 3,
            ["mobile"] = true,
            ["screenWidth"] = 375,
            ["screenHeight"] = 667,
        });
        await _page.ReloadAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(800);
        await AssertSingleAvatarAsync(testId + "-Mobile");
    }

    private async Task AssertSingleAvatarAsync(String tag)
    {
        var state = await _page.EvaluateAsync<String>(
            "() => { const img = document.querySelector('#navbar .nav-user-photo'); const icon = document.querySelector('#navbar .nav-user-photo-icon'); const imgVisible = img ? getComputedStyle(img).display !== 'none' : false; const iconVisible = icon ? getComputedStyle(icon).display !== 'none' : false; return JSON.stringify({ imgVisible, iconVisible, imgCount: document.querySelectorAll('#navbar .nav-user-photo').length, iconCount: document.querySelectorAll('#navbar .nav-user-photo-icon').length }); }");
        var json = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(state);
        Assert.True(json.GetProperty("imgCount").GetInt32() <= 1, $"[{tag}] 头像 img 数量异常: {state}");
        Assert.True(json.GetProperty("iconCount").GetInt32() <= 1, $"[{tag}] 图标数量异常: {state}");
        var imgVisible = json.GetProperty("imgVisible").GetBoolean();
        var iconVisible = json.GetProperty("iconVisible").GetBoolean();
        Assert.True(imgVisible != iconVisible, $"[{tag}] 双头像（img 与图标同时可见）: {state}");
    }

    [Fact(DisplayName = "TC-ACE-045 工具栏两端布局（左操作按钮 + 右搜索区右对齐）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_045_ToolbarTwoZone()
    {
        const String testId = "TC-ACE-045";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(400);

        var info = await _page.EvaluateAsync<String>(
            "() => { const pull = document.querySelector('.tableTools-container .pull-right'); const container = document.querySelector('.tableTools-container'); const add = document.querySelector('.tableTools-container a.btn-success'); if (!pull || !container) return JSON.stringify({ error: 'not found' }); const pr = pull.getBoundingClientRect(); const cr = container.getBoundingClientRect(); return JSON.stringify({ pullRight: Math.round(pr.right), containerRight: Math.round(cr.right), rightGap: Math.round(cr.right - pr.right), addX: add ? Math.round(add.getBoundingClientRect().x) : null }); }");
        var json = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(info);
        Assert.True(!json.TryGetProperty("error", out var _), $"[{testId}] 工具栏元素缺失: {info}");
        // 添加按钮在左侧
        var addX = json.GetProperty("addX").GetInt32();
        Assert.True(addX < 100, $"[{testId}] 添加按钮未在左侧: {info}");
        // 搜索区右对齐：右边缘贴近工具栏容器右边缘（gap 很小，说明被推到了右侧而非左对齐）
        var rightGap = json.GetProperty("rightGap").GetInt32();
        Assert.True(rightGap >= 0 && rightGap <= 40, $"[{testId}] 搜索区未右对齐（右缘与容器右缘差 {rightGap}px）: {info}");
    }

    [Fact(DisplayName = "TC-ACE-046 表格分隔样式三档 CSS 生效（轻量/标准/网格）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_046_TableStyleVariants()
    {
        const String testId = "TC-ACE-046";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 服务端默认注入 cube-table-standard（由 TC-ACE-041 断言）；此处切换 body class
        // 验证三档 CSS 变量体系生效：行线色（读 CSS 变量，不依赖数据行数）、竖线开关、斑马纹开关
        var result = await _page.EvaluateAsync<String>(
            """
            () => {
                const body = document.body;
                const snap = () => {
                    const cs = getComputedStyle;
                    const tbl = document.querySelector('.table-data-list');
                    const td = document.querySelector('.table-data-list tbody tr td');
                    const oddTd = document.querySelector('.table-data-list tbody tr:nth-child(odd) td');
                    return {
                        line: cs(tbl).getPropertyValue('--tbl-line').trim(),
                        vline: cs(td).borderRightWidth,
                        stripe: cs(oddTd).backgroundColor,
                    };
                };
                const setStyle = (cls) => {
                    ['cube-table-light', 'cube-table-standard', 'cube-table-grid'].forEach(c => body.classList.remove(c));
                    body.classList.add(cls);
                };
                const out = {};
                setStyle('cube-table-light'); out.light = snap();
                setStyle('cube-table-standard'); out.standard = snap();
                setStyle('cube-table-grid'); out.grid = snap();
                setStyle('cube-table-standard');
                return JSON.stringify(out);
            }
            """);

        using var doc = System.Text.Json.JsonDocument.Parse(result);
        var root = doc.RootElement;
        var light = root.GetProperty("light");
        var standard = root.GetProperty("standard");
        var grid = root.GetProperty("grid");

        // 轻量：极浅行线 #eef1f4，无竖线，保留微斑马纹 #fbfcfd
        Assert.Equal("#eef1f4", light.GetProperty("line").GetString());
        Assert.Equal("0px", light.GetProperty("vline").GetString());
        Assert.Equal("rgb(251, 252, 253)", light.GetProperty("stripe").GetString());

        // 标准（默认）：清晰行线 #e5e9ee，无竖线
        Assert.Equal("#e5e9ee", standard.GetProperty("line").GetString());
        Assert.Equal("0px", standard.GetProperty("vline").GetString());

        // 网格：行线 #e2e7ec + 竖线 1px，关闭斑马纹
        Assert.Equal("#e2e7ec", grid.GetProperty("line").GetString());
        Assert.Equal("1px", grid.GetProperty("vline").GetString());
        Assert.Equal("rgba(0, 0, 0, 0)", grid.GetProperty("stripe").GetString());
    }

    [Fact(DisplayName = "TC-ACE-047 魔方设置页存在表格样式与行高密度配置项")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P2")]
    public async Task TC_ACE_047_SettingFieldsExist()
    {
        const String testId = "TC-ACE-047";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Cube");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 配置项下拉存在（BootstrapSelect 开启时 select 被转为按钮式下拉，但 select 元素仍在 DOM）
        var styleCount = await _page.Locator("select[name=TableStyle]").CountAsync();
        Assert.True(styleCount > 0, $"[{testId}] 表格分隔样式配置项 select[name=TableStyle] 不存在");

        var densityCount = await _page.Locator("select[name=TableDensity]").CountAsync();
        Assert.True(densityCount > 0, $"[{testId}] 表格行高密度配置项 select[name=TableDensity] 不存在");

        // 选项值：Light/Standard/Grid
        var opts = await _page.EvaluateAsync<String>(
            "() => { const s = document.querySelector('select[name=TableStyle]'); return s ? Array.from(s.options).map(o => o.value).join(',') : ''; }");
        Assert.Contains("Light", opts);
        Assert.Contains("Standard", opts);
        Assert.Contains("Grid", opts);
    }

    [Fact(DisplayName = "TC-ACE-048 表单页控件规范（聚焦态/控件高度/输入组拼接）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_048_FormControlVisual()
    {
        const String testId = "TC-ACE-048";

        // 从列表页解析编辑链接，取不到则回退到首个用户
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        var href = await _page.EvaluateAsync<String>(
            "() => { const a = document.querySelector('table tbody a[href*=\"/Edit\"]'); return a ? a.getAttribute('href') : '/Admin/User/Edit/1'; }");
        await PageHelpers.GotoAndWaitAsync(_page, String.IsNullOrEmpty(href) ? "/Admin/User/Edit/1" : href);
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 1) 控件高度与边框色对齐设计稿（30px / #d5dbe3）
        //    ace.min.css 用 input[type=text]（0,1,1）压过 .form-control（0,1,0），此处验证覆盖是否生效
        var input = _page.Locator(".form-horizontal input.form-control[type=text]").First;
        Assert.True(await input.CountAsync() > 0, $"[{testId}] 表单页未找到文本输入框");

        var rest = await input.EvaluateAsync<String>(
            "el => { const s = getComputedStyle(el); return JSON.stringify({ h: s.height, border: s.borderTopColor }); }");
        using (var doc = System.Text.Json.JsonDocument.Parse(rest))
        {
            var root = doc.RootElement;
            Assert.Equal("30px", root.GetProperty("h").GetString());
            Assert.Equal("rgb(213, 219, 227)", root.GetProperty("border").GetString());
        }

        // 2) 聚焦态：主色边框 + 2px 柔光圈（ACE 原生为橙色 #f59942 边框且无光圈，需被覆盖）
        await input.FocusAsync();
        await _page.WaitForTimeoutAsync(250);
        var focused = await input.EvaluateAsync<String>(
            "el => { const s = getComputedStyle(el); return JSON.stringify({ border: s.borderTopColor, shadow: s.boxShadow, active: document.activeElement === el }); }");
        using (var doc = System.Text.Json.JsonDocument.Parse(focused))
        {
            var root = doc.RootElement;
            Assert.True(root.GetProperty("active").GetBoolean(), $"[{testId}] 输入框未获得焦点: {focused}");
            Assert.Equal("rgb(43, 125, 188)", root.GetProperty("border").GetString());
            var shadow = root.GetProperty("shadow").GetString() ?? "";
            Assert.Contains("rgba(43, 125, 188, 0.15)", shadow);
            Assert.Contains("2px", shadow);
        }

        // 3) 日期控件输入组拼接：addon 左圆角 + 右侧无边框，输入框左侧直角（消除"左直角+右圆角"错位）
        var dt = await _page.EvaluateAsync<String>(
            "() => { const i = document.querySelector('.form-horizontal input.form_datetime'); if (!i) return ''; const a = i.parentElement.querySelector('.input-group-addon'); const cs = getComputedStyle; return JSON.stringify({ name: i.name, addonRadius: a ? cs(a).borderRadius : '', addonBorderRight: a ? cs(a).borderRightWidth : '', inputRadius: cs(i).borderRadius, gap: a ? i.getBoundingClientRect().left - a.getBoundingClientRect().right : -99 }); }");
        Assert.False(String.IsNullOrEmpty(dt), $"[{testId}] 表单页未找到日期时间控件");
        using (var doc = System.Text.Json.JsonDocument.Parse(dt!))
        {
            var root = doc.RootElement;
            Assert.Equal("6px 0px 0px 6px", root.GetProperty("addonRadius").GetString());
            Assert.Equal("0px", root.GetProperty("addonBorderRight").GetString());
            Assert.Equal("0px 6px 6px 0px", root.GetProperty("inputRadius").GetString());
            Assert.True(Math.Abs(root.GetProperty("gap").GetDouble()) < 1, $"[{testId}] addon 与输入框未无缝拼接: {dt}");
        }

        // 4) 带图标 addon 的普通输入组（邮件字段）同样规则
        var mail = await _page.EvaluateAsync<String>(
            "() => { const i = document.querySelector('.form-horizontal input[name=Mail], .form-horizontal input[name=mail]'); if (!i) return ''; const a = i.parentElement.querySelector('.input-group-addon'); const cs = getComputedStyle; return JSON.stringify({ addonRadius: a ? cs(a).borderRadius : '', inputRadius: cs(i).borderRadius }); }");
        Assert.False(String.IsNullOrEmpty(mail), $"[{testId}] 表单页未找到邮件字段输入组");
        using (var doc = System.Text.Json.JsonDocument.Parse(mail!))
        {
            var root = doc.RootElement;
            Assert.Equal("6px 0px 0px 6px", root.GetProperty("addonRadius").GetString());
            Assert.Equal("0px 6px 6px 0px", root.GetProperty("inputRadius").GetString());
        }
    }

    [Fact(DisplayName = "TC-ACE-049 列表页搜索框与查询按钮分离（间距 + 完整圆角）")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_049_SearchBoxSeparated()
    {
        const String testId = "TC-ACE-049";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await _page.WaitForTimeoutAsync(300);

        var info = await _page.EvaluateAsync<String>(
            "() => { const q = document.querySelector('.tableTools-container input[name=q]'); if (!q) return ''; const btn = q.parentElement.querySelector('.input-group-btn .btn'); const cs = getComputedStyle; return JSON.stringify({ gap: btn ? btn.getBoundingClientRect().left - q.getBoundingClientRect().right : -99, inputRadius: cs(q).borderRadius, btnRadius: btn ? cs(btn).borderRadius : '', btnText: btn ? btn.innerText.trim() : '' }); }");
        Assert.False(String.IsNullOrEmpty(info), $"[{testId}] 列表页未找到关键字搜索框");

        using var doc = System.Text.Json.JsonDocument.Parse(info!);
        var root = doc.RootElement;

        // 输入框与按钮为两个独立控件（设计稿间距 12px，实际由按钮单元左内边距形成）
        var gap = root.GetProperty("gap").GetDouble();
        Assert.True(gap >= 8, $"[{testId}] 关键字输入框与查询按钮间距过小（{gap}px），未按设计稿拆分: {info}");

        // 两者各自完整圆角（不再拼接为一体）
        Assert.Equal("6px", root.GetProperty("inputRadius").GetString());
        Assert.Equal("6px", root.GetProperty("btnRadius").GetString());
        Assert.Contains("查询", root.GetProperty("btnText").GetString() ?? "");
    }

    #endregion

    #region D.6 多标签

    [Fact(DisplayName = "TC-ACE-050 多标签打开/切换与菜单高亮")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_050_TabsOpenAndSwitch()
    {
        const String testId = "TC-ACE-050";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        Assert.True(await _page.IsVisibleAsync("#cubeTabs"), $"[{testId}] 多标签栏未渲染");
        Assert.True(await _page.Locator(".cube-tab").CountAsync() >= 1, $"[{testId}] 首页标签不存在");

        // 打开用户列表，新增一个标签
        await _page.Locator(".nav-list a[data-url='/Admin/User']").First.EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(600);

        Assert.Equal(2, await _page.Locator(".cube-tab").CountAsync());
        var activeUrl = await _page.Locator(".cube-tab.active").GetAttributeAsync("data-url");
        Assert.Equal("/Admin/User", activeUrl);
        Assert.True(await _page.IsVisibleAsync(".cube-tab-pane.active iframe"), $"[{testId}] 活动标签没有 iframe");

        // 只允许活动 iframe 使用 name=main，保证 target=main 指向当前标签
        var mainCount = await _page.Locator(".cube-tab-pane iframe[name='main']").CountAsync();
        Assert.Equal(1, mainCount);

        // 切回首页，菜单高亮回到首页
        await _page.Locator(".cube-tab.home").EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(400);
        Assert.True(await _page.Locator(".cube-tab.home").EvaluateAsync<Boolean>("el => el.classList.contains('active')"));

        // 再次点击菜单，复用已有标签而不是新建
        await _page.Locator(".nav-list a[data-url='/Admin/User']").First.EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(400);
        Assert.Equal(2, await _page.Locator(".cube-tab").CountAsync());
    }

    [Fact(DisplayName = "TC-ACE-051 多标签关闭与会话恢复")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_051_TabsCloseAndRestore()
    {
        const String testId = "TC-ACE-051";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 打开用户与角色两个标签
        await _page.Locator(".nav-list a[data-url='/Admin/User']").First.EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(400);
        await _page.Locator(".nav-list a[data-url='/Admin/Role']").First.EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(500);
        Assert.Equal(3, await _page.Locator(".cube-tab").CountAsync());

        // 关闭当前角色标签，自动激活相邻标签
        await _page.Locator(".cube-tab[data-url='/Admin/Role'] .close").EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(400);
        Assert.Equal(2, await _page.Locator(".cube-tab").CountAsync());

        // 刷新外壳后恢复标签与激活项
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await _page.WaitForTimeoutAsync(700);
        Assert.Equal(2, await _page.Locator(".cube-tab").CountAsync());
        var activeUrl = await _page.Locator(".cube-tab.active").GetAttributeAsync("data-url");
        Assert.Equal("/Admin/User", activeUrl);

        // 关闭其他：保留首页与当前标签
        await _page.Locator("[data-action='close-others']").EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(400);
        Assert.Equal(2, await _page.Locator(".cube-tab").CountAsync());

        // 关闭全部：只保留首页
        await _page.Locator("[data-action='close-all']").EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(400);
        Assert.Equal(1, await _page.Locator(".cube-tab").CountAsync());
        Assert.True(await _page.Locator(".cube-tab.home.active").CountAsync() == 1);
    }

    #endregion

    #region 多租户

    [Fact(DisplayName = "TC-ACE-050 ACE 顶栏租户菜单与登录页租户提示共用共享分片")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_050_TenantUi()
    {
        const String testId = "TC-ACE-050";

        // 三套皮肤共用 _Login_Tenant/_TenantMenu：这里确认 ACE 外壳下控件也确实渲染出来，
        // 而不是只有共享分片存在、皮肤顶栏忘了挂载
        // 夹具默认皮肤由环境决定，这里显式切到 ACE；顶栏租户入口只在开启多租户时出现
        // 先备一个租户：登录页提示要能说出「正在登录哪个租户」
        DatabaseHelper.EnsureTenant($"E2E-ACE-{DateTime.Now:HHmmss}", $"E2EACE{DateTime.Now:HHmmss}");
        DatabaseHelper.SetSkin("ACE");
        DatabaseHelper.SetTenantUi(true, true);
        // 配置文件缓存优先于数据库参数，必须同步写入；且只能在停机时改，否则运行中的进程会写回旧值
        await _fixture.StopServerAsync();
        DatabaseHelper.SyncTenantSettingFile(null, true, true);
        await _fixture.RestartServerAsync();

        await PageHelpers.LoginAsAdminAsync(_page);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        // ACE 皮肤的 body 标识是 skin-N（N 由主题序号决定），不是 theme-ace
        Assert.Contains("skin-", await _page.EvaluateAsync<String>("document.body.className"));

        var trigger = _page.Locator("[data-role='tenant-trigger']");
        Assert.True(await trigger.CountAsync() > 0, $"[{testId}] ACE 顶栏没有租户切换入口");

        // 登录页租户条由共享分片渲染，其行为已由 TC-TABLER-016 覆盖；
        // 这里只确认 ACE 皮肤把分片引进了登录页（元素或脚本至少有一个在位）
        await PageHelpers.ClearSessionAsync(_context);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        Assert.True(await _page.Locator("script[src*='login-tenant.js']").CountAsync() > 0,
            $"[{testId}] ACE 登录页没有引入租户提示脚本");

        // 复位：关多租户、恢复默认皮肤，避免影响同批次其它用例
        await _fixture.StopServerAsync();
        DatabaseHelper.SetTenantUi(false, false);
        DatabaseHelper.SyncTenantSettingFile(null, false, false);
        DatabaseHelper.SetSkin("");
        await _fixture.RestartServerAsync();
    }

    #endregion

    #region 工作台

    [Fact(DisplayName = "TC-ACE-071 工作台：中等宽度下 KPI 数值不裁切")]
    [Trait("Category", "AceUi")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_071_DashboardKpiNoClipping()
    {
        const String testId = "TC-ACE-071";
        await _page.SetViewportSizeAsync(1280, 800);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin?page=/Admin/Index/Dashboard");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var frame = _page.FrameLocator("#main");
        await frame.Locator(".widget-col-kpi").First.WaitForAsync();
        var clipped = await frame.Locator(".widget-col-kpi").EvaluateAllAsync<String[]>(
            """
            els => els.map(col => {
                const name = col.getAttribute('data-name') || '';
                const card = col.querySelector('.widget-kpi');
                const value = col.querySelector('.widget-kpi-value');
                if (!card || !value) return '';
                const cut = value.scrollWidth > value.clientWidth + 1
                    || value.getBoundingClientRect().right > card.getBoundingClientRect().right + 1;
                return cut ? name + ':' + (value.textContent || '').trim() : '';
            }).filter(Boolean)
            """);
        Assert.Empty(clipped);
    }

    #endregion
}