using System;
using System.Net.Http;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>ACE 皮肤视觉对齐补充设计稿：状态页、目录树、权限保存条、响应式与无障碍</summary>
/// <remarks>通知偏好、MFA、验证码换绑属 API 版专属，由 WebAPI + Vue 皮肤承载，不在此覆盖。</remarks>
[Collection("E2E")]
public sealed class AceSupplementTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    /// <summary>实例化</summary>
    /// <param name="fixture">应用夹具</param>
    public AceSupplementTests(AppFixture fixture) => _fixture = fixture;

    /// <summary>初始化浏览器与登录态</summary>
    public async Task InitializeAsync()
    {
        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
    }

    /// <summary>清理浏览器上下文</summary>
    public async Task DisposeAsync() => await _context.DisposeAsync();

    [Fact(DisplayName = "状态页_未找到与限流按状态码渲染")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_064_StatusPages()
    {
        const String testId = "TC-ACE-064";

        // 未登录访问不存在的地址：由状态码页中间件接管，不返回空白
        using var anon = new HttpClient { BaseAddress = new Uri(AppFixture.BaseUrl) };
        var rs = await anon.GetAsync("/cube/supplement-not-exists");
        var html = await rs.Content.ReadAsStringAsync();
        Assert.True(html.Contains("status-card"), $"[{testId}] 未找到页面未渲染状态卡片：{rs.StatusCode}");
        Assert.Contains("HTTP 404", html);

        // 429：告警配色与倒计时重试按钮
        var html429 = await anon.GetStringAsync("/CubeHome/Status/429");
        Assert.Contains("status-card status-warning", html429);
        Assert.Contains("id=\"statusRetry\"", html429);
    }

    [Fact(DisplayName = "文件管理_目录树与拖拽上传区")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_062_FileTreeAndDrop()
    {
        const String testId = "TC-ACE-062";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/File");

        if (await _page.Locator(".cube-files").CountAsync() == 0)
        {
            // 站点未开启文件管理或当前账号无权限：不应白屏
            var body = await _page.ContentAsync();
            Assert.True(body.Length > 0, $"[{testId}] 文件管理页空白");
            return;
        }

        Assert.True(await _page.IsVisibleAsync(".cf-tree"), $"[{testId}] 目录树未渲染");
        Assert.True(await _page.Locator(".cf-tree a.active").CountAsync() >= 1, $"[{testId}] 当前目录未高亮");
        Assert.True(await _page.Locator("#cfDrop").CountAsync() == 1, $"[{testId}] 拖拽上传区未渲染");
    }

    [Fact(DisplayName = "权限树_底部展示已修改计数")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_063_PermissionDirtyBar()
    {
        const String testId = "TC-ACE-063";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Role/SetPermission/1");

        if (await _page.Locator("#permissionSaveBar").CountAsync() > 0)
        {
            Assert.Equal("0", (await _page.Locator("[data-dirty-count]").TextContentAsync())?.Trim());

            // 勾选任一未选权限位后计数变为非零
            var box = _page.Locator("td.childpf input[type=checkbox]:not(:checked)").First;
            if (await box.CountAsync() > 0)
            {
                await box.CheckAsync(new LocatorCheckOptions { Force = true });
                await _page.WaitForTimeoutAsync(300);
                Assert.NotEqual("0", (await _page.Locator("[data-dirty-count]").TextContentAsync())?.Trim());
            }
        }
        else
        {
            Assert.True(await _page.Locator(".status-card").CountAsync() > 0, $"[{testId}] 权限页既无保存条也无状态卡片");
        }
    }

    [Fact(DisplayName = "响应式_窄屏侧栏抽屉与页面不横向溢出")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_065_NarrowScreen()
    {
        const String testId = "TC-ACE-065";

        await _page.SetViewportSizeAsync(768, 900);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");

        Assert.Equal(1, await _page.Locator("#sidebar").CountAsync());

        var toggler = _page.Locator("#sidebar .sidebar-toggle").First;
        Assert.True(await toggler.CountAsync() > 0, $"[{testId}] 窄屏缺少侧栏切换按钮");

        var probe = @"() => {
            var body = document.body.classList;
            return [body.contains('menu-min') ? 'min' : 'full',
                    document.querySelector('#sidebar').className].join('|');
        }";
        var state = await _page.EvaluateAsync<String>(probe);
        await toggler.EvaluateAsync("el => el.click()");
        await _page.WaitForTimeoutAsync(500);
        Assert.NotEqual(state, await _page.EvaluateAsync<String>(probe));

        // 列表页允许容器内横滚，但整页不应横向溢出
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        var overflow = await _page.EvaluateAsync<Int32>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 1, $"[{testId}] 窄屏页面出现横向溢出 {overflow}px");

        await _page.SetViewportSizeAsync(1440, 900);
    }

    [Fact(DisplayName = "无障碍_图标按钮可读且危险操作有确认")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_066_Accessibility()
    {
        const String testId = "TC-ACE-066";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");

        // 顶栏纯图标按钮必须有 aria-label 或 title
        var unlabeled = await _page.EvaluateAsync<Int32>(@"() => {
            var bad = 0;
            document.querySelectorAll('#navbar a, #navbar button').forEach(function (el) {
                var text = (el.textContent || '').trim();
                var has = el.getAttribute('aria-label') || el.getAttribute('title');
                var iconOnly = el.querySelector('i') && text.length === 0;
                if (iconOnly && !has) bad++;
            });
            return bad;
        }");
        Assert.Equal(0, unlabeled);

        // 危险操作统一 data-confirm 二次确认
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        Assert.True(await _page.Locator("a[data-confirm]").CountAsync() >= 1, $"[{testId}] 用户列表删除操作缺少二次确认");
    }

    [Fact(DisplayName = "美化_空态双按钮与设置中心分组页签")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_068_EmptyStateAndSettingsTabs()
    {
        const String testId = "TC-ACE-068";

        // 必然无结果的筛选条件触发列表空态
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User?q=__no_such_user_zzz__");
        if (await _page.Locator(".cube-empty").CountAsync() > 0)
            Assert.True(await _page.Locator(".cube-empty-actions a").CountAsync() >= 2, $"[{testId}] 空态缺少清空筛选/刷新按钮");

        // 设置中心：分组页签替代原 nav-pills 下拉
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Sys");
        if (await _page.Locator(".cube-settings-nav").CountAsync() > 0)
        {
            Assert.Equal(1, await _page.Locator(".cube-settings-nav .cs-tab.on").CountAsync());
            Assert.True(await _page.Locator(".cube-settings-nav .cs-tab").CountAsync() >= 6, $"[{testId}] 设置页签数量不足");
        }
    }

    [Fact(DisplayName = "菜单_侧栏长标题单行省略且悬停可见全名")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_069_SidebarMenuSingleLineEllipsis()
    {
        const String testId = "TC-ACE-069";
        await _page.SetViewportSizeAsync(1440, 900);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await _page.WaitForSelectorAsync("#sidebar .nav-list");

        // 先验证真实菜单的内联标题结构，再给可见子菜单替换一个足够长的标题量测省略效果
        var json = await _page.EvaluateAsync<String>(@"() => {
            const sidebar = document.querySelector('#sidebar');
            const menu = [...sidebar.querySelectorAll('.submenu .menu-text')].find(e => e.offsetParent !== null);
            if (!menu) return '';
            const link = menu.closest('a');
            const original = menu.textContent;
            menu.textContent = '超长时效线路问题定位与双中心切换验证标题';
            const style = getComputedStyle(menu);
            const result = {
                width: sidebar.getBoundingClientRect().width,
                textOverflow: style.textOverflow,
                whiteSpace: style.whiteSpace,
                height: menu.getBoundingClientRect().height,
                clipped: menu.scrollWidth > menu.clientWidth,
                title: link.getAttribute('title') || ''
            };
            menu.textContent = original;
            return JSON.stringify(result);
        }");
        Assert.False(String.IsNullOrEmpty(json), $"[{testId}] 侧栏没有可见的二级菜单标题");

        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.InRange(root.GetProperty("width").GetDouble(), 209, 211);
        Assert.Equal("ellipsis", root.GetProperty("textOverflow").GetString());
        Assert.Equal("nowrap", root.GetProperty("whiteSpace").GetString());
        Assert.True(root.GetProperty("height").GetDouble() < 30, $"[{testId}] 长菜单标题仍然折行");
        Assert.True(root.GetProperty("clipped").GetBoolean(), $"[{testId}] 长菜单标题未触发省略");
        Assert.False(String.IsNullOrWhiteSpace(root.GetProperty("title").GetString()), $"[{testId}] 菜单链接缺少完整标题提示");
    }

    [Fact(DisplayName = "菜单_顶栏模块为轻胶囊且与右侧按钮同高")]
    [Trait("Priority", "P1")]
    public async Task TC_ACE_070_TopModuleMenuFlatPills()
    {
        const String testId = "TC-ACE-070";
        await _page.SetViewportSizeAsync(1440, 900);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");

        // 测试库可能只有一个模块；没有真实模块菜单时插入同结构节点，验证样式表能压过 ACE 默认标签
        var json = await _page.EvaluateAsync<String>(@"() => {
            const navbar = document.querySelector('#navbar');
            let menu = navbar.querySelector('.module-menu-horizontal');
            let fixture = null;
            if (!menu) {
                fixture = document.createElement('ul');
                fixture.className = 'nav nav-pills navbar-nav module-menu-horizontal';
                fixture.innerHTML = '<li><a class=""nav-link"" href=""#"">基础</a></li><li><a class=""nav-link"" href=""#"">系统设置</a></li>';
                navbar.querySelector('.navbar-container').appendChild(fixture);
                menu = fixture;
            }
            const items = [...menu.querySelectorAll(':scope > li')];
            const inactive = items[0];
            const active = items.find(e => e.classList.contains('active')) || items[1] || items[0];
            const addedActive = !active.classList.contains('active');
            if (addedActive) active.classList.add('active');

            const inactiveLink = inactive.querySelector('a');
            const activeLink = active.querySelector('a');
            const linkStyle = getComputedStyle(activeLink);
            const inactiveStyle = getComputedStyle(inactiveLink);
            const itemStyle = getComputedStyle(active);
            const menuStyle = getComputedStyle(menu);
            const itemRect = active.getBoundingClientRect();
            const linkRect = activeLink.getBoundingClientRect();
            const result = {
                display: menuStyle.display,
                itemHeight: itemRect.height,
                linkHeight: linkRect.height,
                linkInsetTop: linkRect.top - itemRect.top,
                borderRadius: linkStyle.borderRadius,
                borderRightWidth: itemStyle.borderRightWidth,
                borderTopWidth: linkStyle.borderTopWidth,
                whiteSpace: linkStyle.whiteSpace,
                activeBackground: linkStyle.backgroundColor,
                inactiveBackground: inactiveStyle.backgroundColor,
                activeFontWeight: linkStyle.fontWeight,
                activeColor: linkStyle.color
            };
            if (addedActive) active.classList.remove('active');
            if (fixture) fixture.remove();
            return JSON.stringify(result);
        }");
        Assert.False(String.IsNullOrEmpty(json), $"[{testId}] 顶栏模块菜单探测失败");

        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal("flex", root.GetProperty("display").GetString());
        Assert.InRange(root.GetProperty("itemHeight").GetDouble(), 45, 47);
        Assert.InRange(root.GetProperty("linkHeight").GetDouble(), 31, 33);
        Assert.InRange(root.GetProperty("linkInsetTop").GetDouble(), 6.5, 7.5);
        Assert.Equal("4px", root.GetProperty("borderRadius").GetString());
        Assert.Equal("0px", root.GetProperty("borderRightWidth").GetString());
        Assert.Equal("0px", root.GetProperty("borderTopWidth").GetString());
        Assert.Equal("nowrap", root.GetProperty("whiteSpace").GetString());
        Assert.Equal("rgba(255, 255, 255, 0.2)", root.GetProperty("activeBackground").GetString());
        Assert.Equal("rgba(0, 0, 0, 0)", root.GetProperty("inactiveBackground").GetString());
        Assert.Equal("600", root.GetProperty("activeFontWeight").GetString());
        Assert.Equal("rgb(255, 255, 255)", root.GetProperty("activeColor").GetString());
    }
}