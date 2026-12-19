using System;
using System.Linq;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>MVC 主题皮肤通用业务场景（同一套用例分别跑 Tabler 与 layui）</summary>
/// <remarks>
/// 覆盖列表搜索/分页/空状态、标准 CRUD 与校验、错误与未登录拦截、工具栏高级菜单、日期控件、
/// 设置页保存/取消、软删除恢复。每个皮肤只切一次，避免逐例重启站点。
/// </remarks>
public abstract class SkinComprehensiveTestsBase : IAsyncLifetime
{
    /// <summary>全局 E2E 夹具</summary>
    protected AppFixture Fixture { get; }

    /// <summary>当前皮肤名称</summary>
    protected String SkinName { get; }

    /// <summary>当前浏览器上下文</summary>
    protected IBrowserContext Context = null!;

    /// <summary>当前页面</summary>
    protected IPage Page = null!;

    /// <summary>实例化测试基类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    /// <param name="skinName">当前皮肤名称</param>
    protected SkinComprehensiveTestsBase(AppFixture fixture, String skinName)
    {
        Fixture = fixture;
        SkinName = skinName;
    }

    /// <summary>创建浏览器上下文并以管理员登录</summary>
    public async Task InitializeAsync()
    {
        Context = await Fixture.NewContextAsync();
        Page = await Context.NewPageAsync();
        Page.Dialog += async (_, dialog) =>
        {
            try { await dialog.AcceptAsync(); } catch { }
        };
        await PageHelpers.LoginAsAdminAsync(Page);
    }

    /// <summary>关闭浏览器上下文</summary>
    public async Task DisposeAsync()
    {
        if (Page != null) await Page.CloseAsync();
        if (Context != null) await Context.DisposeAsync();
    }

    #region 辅助

    /// <summary>导航并断言页面无服务端错误</summary>
    /// <param name="path">相对路径</param>
    /// <param name="testId">用例编号</param>
    private async Task GotoAsync(String path, String testId)
    {
        await PageHelpers.GotoAndWaitAsync(Page, path);
        await PageHelpers.AssertNoServerErrorAsync(Page, testId);
    }

    /// <summary>轮询等待条件成立，超时抛出断言失败</summary>
    /// <param name="condition">条件</param>
    /// <param name="message">超时说明</param>
    /// <param name="timeoutMs">超时毫秒数</param>
    private static async Task WaitUntilAsync(Func<Task<Boolean>> condition, String message, Int32 timeoutMs = 15_000)
    {
        var start = Environment.TickCount64;
        while (Environment.TickCount64 - start < timeoutMs)
        {
            if (await condition()) return;
            await Task.Delay(200);
        }

        Assert.Fail(message);
    }

    /// <summary>判断任一错误提示元素可见</summary>
    /// <returns>存在可见错误提示时返回 true</returns>
    private async Task<Boolean> HasVisibleErrorAsync()
    {
        var locator = Page.Locator(".alert-danger, .cube-field-error, .text-danger, .validation-summary-errors");
        var count = await locator.CountAsync();
        for (var i = 0; i < count; i++)
        {
            if (await locator.Nth(i).IsVisibleAsync()) return true;
        }

        return await Page.Locator("text=不可以为空").CountAsync() > 0
            || await Page.Locator("text=is required").CountAsync() > 0;
    }

    /// <summary>设置下拉值；兼容 layui 把 select 隐藏后由 bootstrap-multiselect 接管的场景</summary>
    /// <param name="name">字段名</param>
    /// <param name="value">要选择的值</param>
    private async Task SetSelectValueAsync(String name, String value)
    {
        var select = Page.Locator($"select[name={name}]").First;
        if (await select.IsVisibleAsync())
        {
            await select.SelectOptionAsync(value);
            return;
        }

        await select.EvaluateAsync("(el, v) => { el.value = v; el.dispatchEvent(new Event('change', { bubbles: true })); }", value);
    }

    /// <summary>确认 artDialog 确认框（若出现）</summary>
    private async Task AcceptConfirmDialogAsync()
    {
        try
        {
            await Page.WaitForSelectorAsync(".ui-dialog-footer button", new PageWaitForSelectorOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 800,
            });
        }
        catch
        {
            // Tabler 下没有 artDialog，走浏览器原生 confirm（由 Page.Dialog 处理器接受）
            return;
        }

        var buttons = Page.Locator(".ui-dialog-footer button");
        var count = await buttons.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var text = (await buttons.Nth(i).InnerTextAsync()).Trim();
            if (text.Contains("确定") || text.Contains("确认") || String.Equals(text, "OK", StringComparison.OrdinalIgnoreCase)
                || String.Equals(text, "Confirm", StringComparison.OrdinalIgnoreCase))
            {
                await buttons.Nth(i).ClickAsync();
                return;
            }
        }

        if (count > 0) await buttons.Last.ClickAsync();
    }

    #endregion

    #region 标准 CRUD

    [Fact(DisplayName = "TC-MVCSKIN-001 列表搜索、分页、空状态与工具栏高级菜单")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P0")]
    public async Task TC_MVCSKIN_001_ListSearchPaginationAndToolbar()
    {
        const String testId = "TC-MVCSKIN-001";
        var ts = DateTime.Now.ToString("HHmmssfff");
        var prefix = $"E2E-PAGE-{SkinName}-{ts}";
        var names = Enumerable.Range(0, 6).Select(i => $"{prefix}-{i}").ToArray();
        foreach (var name in names) DatabaseHelper.SeedParameter(name);

        try
        {
            await GotoAsync($"/Admin/Parameter?q={prefix}", testId);
            Assert.Equal(6, await Page.Locator($"table tbody tr:has-text('{prefix}')").CountAsync());

            // 分页：切到每页 5 条，列表实际只渲染 5 行
            await Page.SelectOptionAsync("#PageSize", "5");
            await WaitUntilAsync(async () => await Page.Locator($"table tbody tr:has-text('{prefix}')").CountAsync() == 5,
                $"[{testId}] 切换每页 5 条后列表行数未收敛为 5");
            Assert.Equal("5", await Page.InputValueAsync("#PageSize"));

            // 搜索：只命中目标记录
            await GotoAsync($"/Admin/Parameter?q={names[3]}", testId);
            Assert.Equal(1, await Page.Locator($"table tbody tr:has-text('{names[3]}')").CountAsync());

            // 高级菜单：点击后展开而不是提交搜索表单
            var adv = Page.Locator(".tableTools-container button.btn-info.dropdown-toggle").First;
            Assert.True(await adv.CountAsync() > 0, $"[{testId}] 工具栏缺少高级菜单按钮");
            await adv.ClickAsync();
            await Page.WaitForTimeoutAsync(300);
            var menu = adv.Locator("xpath=following-sibling::ul[contains(@class,'dropdown-menu')]").First;
            Assert.True(await menu.IsVisibleAsync(), $"[{testId}] 点击高级按钮后下拉菜单未展开");
            Assert.True(await menu.Locator("a[href*='ExportExcel']").CountAsync() > 0,
                $"[{testId}] 高级菜单缺少导出 Excel 入口");

            // 空状态
            await GotoAsync($"/Admin/Parameter?q=E2E-NOSUCH-{ts}", testId);
            Assert.True(await Page.Locator(".cube-empty").IsVisibleAsync(), $"[{testId}] 搜索无结果时未显示空状态");
        }
        finally
        {
            foreach (var name in names) DatabaseHelper.DeleteParameterByName(name);
        }
    }

    [Fact(DisplayName = "TC-MVCSKIN-002 角色新增/校验/编辑/删除全流程落库")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P0")]
    public async Task TC_MVCSKIN_002_CrudStandardFlow()
    {
        const String testId = "TC-MVCSKIN-002";
        var ts = DateTime.Now.ToString("HHmmssfff");
        var name = $"E2E-SKIN-{SkinName}-{ts}";
        var renamed = name + "-R";

        try
        {
            // 必填校验：空名称提交被拦截并显示错误
            await GotoAsync("/Admin/Role/Add", testId);
            Assert.True(await Page.Locator("form input[name=Name]").CountAsync() > 0, $"[{testId}] 新增页缺少 Name 输入框");
            await Page.FillAsync("form input[name=Name]", "");
            await Page.Locator("form button[type=submit]").First.ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            Assert.Contains("/Add", Page.Url, StringComparison.OrdinalIgnoreCase);
            Assert.True(await HasVisibleErrorAsync(), $"[{testId}] 必填校验未显示错误提示。URL={Page.Url}");

            // 新增：真实提交按钮写入数据库
            await Page.FillAsync("form input[name=Name]", name);
            await Page.Locator("form button[type=submit]").First.ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await PageHelpers.AssertNoServerErrorAsync(Page, testId);
            Assert.Equal(1, DatabaseHelper.CountRolesByName(name));
            var id = DatabaseHelper.GetRoleIdByName(name);
            Assert.True(id > 0, $"[{testId}] 新增角色未查到编号");

            // 编辑：回填并改名校验落库
            await GotoAsync($"/Admin/Role/Edit/{id}", testId);
            Assert.Equal(name, await Page.InputValueAsync("form input[name=Name]"));
            await Page.FillAsync("form input[name=Name]", renamed);
            await Page.Locator("form button[type=submit]").First.ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await PageHelpers.AssertNoServerErrorAsync(Page, testId);
            Assert.Equal(0, DatabaseHelper.CountRolesByName(name));
            Assert.Equal(1, DatabaseHelper.CountRolesByName(renamed));

            // 删除：列表行内操作 + 确认框 + 落库
            await GotoAsync($"/Admin/Role?Q={renamed}", testId);
            var row = Page.Locator($"table tbody tr:has-text('{renamed}')").First;
            Assert.True(await row.CountAsync() > 0, $"[{testId}] 搜索未查到编辑后的角色");
            await row.Locator("a[href*='/Delete/']").First.ClickAsync();
            await AcceptConfirmDialogAsync();
            await WaitUntilAsync(() => Task.FromResult(DatabaseHelper.CountRolesByName(renamed) == 0),
                $"[{testId}] 行内删除后记录仍存在");
        }
        finally
        {
            DatabaseHelper.DeleteRoleByName(name);
            DatabaseHelper.DeleteRoleByName(renamed);
        }
    }

    [Fact(DisplayName = "TC-MVCSKIN-003 错误记录与未登录访问的表现")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_MVCSKIN_003_ErrorAndUnauthorized()
    {
        const String testId = "TC-MVCSKIN-003";

        await GotoAsync("/Admin/Role/Edit/999999999", testId);
        var hasError = await Page.Locator(".text-danger, .alert-danger").CountAsync() > 0
            || await Page.Locator("text=不存在").CountAsync() > 0
            || await Page.Locator("text=not exist").CountAsync() > 0;
        Assert.True(hasError, $"[{testId}] 不存在的记录未给出错误提示。URL={Page.Url}");

        var anonymous = await Fixture.NewContextAsync();
        try
        {
            var page = await anonymous.NewPageAsync();
            await page.GotoAsync(AppFixture.BaseUrl + "/Admin/Role");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            Assert.Contains("/Login", page.Url, StringComparison.OrdinalIgnoreCase);
            await PageHelpers.AssertNoServerErrorAsync(page, testId);
        }
        finally
        {
            await anonymous.DisposeAsync();
        }
    }

    #endregion

    #region 表单与设置

    [Fact(DisplayName = "TC-MVCSKIN-004 日期字段初始化选择器且表单页无服务器错误")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_MVCSKIN_004_DatePicker()
    {
        const String testId = "TC-MVCSKIN-004";
        await GotoAsync("/Admin/User/Info", testId);

        var dateInput = Page.Locator("input.form_datetime").First;
        Assert.True(await dateInput.CountAsync() > 0, $"[{testId}] 用户资料页没有日期字段");
        await dateInput.ClickAsync();
        await Page.WaitForSelectorAsync(".datetimepicker.dropdown-menu", new PageWaitForSelectorOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5_000,
        });
    }

    [Fact(DisplayName = "TC-MVCSKIN-005 设置页字段/导航/颜色控件齐全，取消不保存、保存生效")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P0")]
    public async Task TC_MVCSKIN_005_SettingsForm()
    {
        const String testId = "TC-MVCSKIN-005";
        var originalDensity = DatabaseHelper.GetCubeParameter("TableDensity");

        try
        {
            await GotoAsync("/Admin/Cube", testId);

            // 主题/皮肤下拉必须保留空选项（默认跟随皮肤），避免保存其它项时被浏览器默选成 Ace
            Assert.True(await Page.Locator("select[name=Theme] option[value='']").CountAsync() > 0,
                $"[{testId}] Theme 下拉缺少默认空选项");
            Assert.True(await Page.Locator("select[name=Skin] option[value='']").CountAsync() > 0,
                $"[{testId}] Skin 下拉缺少默认空选项");

            // 设置中心入口齐全，OAuth 入口保留 nav=1（列表页才会挂上设置导航）
            Assert.True(await Page.Locator("a[href*='/Admin/Star']").CountAsync() > 0, $"[{testId}] 设置导航缺少 Star");
            Assert.True(await Page.Locator("a[href*='/Admin/SmsConfig']").CountAsync() > 0, $"[{testId}] 设置导航缺少 SMS");
            Assert.True(await Page.Locator("a[href*='/Admin/MailConfig']").CountAsync() > 0, $"[{testId}] 设置导航缺少 Mail");
            Assert.True(await Page.Locator("a[href*='/Admin/OAuthConfig'][href*='nav=1']").CountAsync() > 0,
                $"[{testId}] 设置导航的 OAuth 入口缺少 nav=1");

            // ItemType=color 字段必须保留颜色选择器
            Assert.True(await Page.Locator("input[type=color][name=AIPrimaryColor]").CountAsync() > 0,
                $"[{testId}] 设置页 AIPrimaryColor 未渲染成颜色选择器");

            // 取消：修改了值也不应写入数据库
            var changedDensity = originalDensity == "Normal" ? "Compact" : "Normal";
            await SetSelectValueAsync("TableDensity", changedDensity);
            var cancel = Page.Locator("form button[type=button]").First;
            Assert.True(await cancel.CountAsync() > 0, $"[{testId}] 设置页缺少非提交的取消按钮");
            await cancel.ClickAsync();
            await Page.WaitForTimeoutAsync(600);
            Assert.Equal(originalDensity, DatabaseHelper.GetCubeParameter("TableDensity"));

            // 保存：切到 Normal 后提交，数据库与页面令牌同步生效
            await GotoAsync("/Admin/Cube", testId);
            await SetSelectValueAsync("TableDensity", "Normal");
            await Page.Locator("form button[type=submit]").First.ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await WaitUntilAsync(() => Task.FromResult(DatabaseHelper.GetCubeParameter("TableDensity") == "Normal"),
                $"[{testId}] 点击保存后 TableDensity 未落库为 Normal");

            await GotoAsync("/Admin/User", testId);
            var bodyClass = await Page.EvaluateAsync<String>("document.body.className");
            Assert.Contains("cube-density-normal", bodyClass);
        }
        finally
        {
            DatabaseHelper.ResetTableStyle();
            await Fixture.RestartServerAsync();
        }
    }

    [Fact(DisplayName = "TC-MVCSKIN-006 软删除记录列表“恢复”后仍存在且 IsDeleted 归零")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P0")]
    public async Task TC_MVCSKIN_006_SoftDeleteRestore()
    {
        const String testId = "TC-MVCSKIN-006";
        var name = $"E2E-RESTORE-{SkinName}-{DateTime.Now:HHmmssfff}";

        try
        {
            Assert.True(DatabaseHelper.SeedDeletedOAuthConfig(name) > 0, $"[{testId}] 写入软删除样本失败");
            await GotoAsync($"/Admin/OAuthConfig?Q={name}", testId);

            var row = Page.Locator($"table tbody tr:has-text('{name}')").First;
            Assert.True(await row.CountAsync() > 0, $"[{testId}] 搜索未命中软删除记录");

            // 恢复按钮必须带 restore=1；否则对软删除行再次删除会执行物理删除
            await row.Locator("a[href*='/Delete/']").First.ClickAsync();
            await AcceptConfirmDialogAsync();
            await WaitUntilAsync(() => Task.FromResult(DatabaseHelper.GetOAuthConfigIsDeleted(name) == 0),
                $"[{testId}] 点击恢复后记录未回归有效或已被物理删除");
        }
        finally
        {
            DatabaseHelper.DeleteOAuthConfig(name);
        }
    }

    [Fact(DisplayName = "TC-MVCSKIN-007 列表单元格双击进入编辑页")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_MVCSKIN_007_TableDoubleClick()
    {
        const String testId = "TC-MVCSKIN-007";
        var name = $"E2E-DBLCLICK-{SkinName}-{DateTime.Now:HHmmssfff}";
        DatabaseHelper.SeedParameter(name);

        try
        {
            await GotoAsync($"/Admin/Parameter?q={name}", testId);
            var row = Page.Locator($"table tbody tr:has-text('{name}')").First;
            Assert.True(await row.CountAsync() > 0, $"[{testId}] 搜索未命中参数样本");

            var cells = row.Locator("td");
            var count = await cells.CountAsync();
            var index = -1;
            for (var i = 0; i < count; i++)
            {
                if ((await cells.Nth(i).InnerTextAsync()).Contains(name, StringComparison.Ordinal))
                {
                    index = i;
                    break;
                }
            }
            Assert.True(index >= 0, $"[{testId}] 未找到名称单元格");

            await cells.Nth(index).DblClickAsync();
            await Page.WaitForURLAsync("**/Parameter/Edit**", new PageWaitForURLOptions { Timeout = 8_000 });
            await PageHelpers.AssertNoServerErrorAsync(Page, testId);
        }
        finally
        {
            DatabaseHelper.DeleteParameterByName(name);
        }
    }

    [Fact(DisplayName = "TC-MVCSKIN-008 附件列表按 GMK 格式化文件大小")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_MVCSKIN_008_ListGmkFormat()
    {
        const String testId = "TC-MVCSKIN-008";
        var title = $"E2E-SIZE-{SkinName}-{DateTime.Now:HHmmssfff}";
        var adminId = DatabaseHelper.GetUserIdByName(AppFixture.AdminUser);
        DatabaseHelper.SeedAttachment(title, adminId, 2048);

        try
        {
            await GotoAsync($"/Cube/Attachment?Q={title}", testId);
            var row = Page.Locator($"table tbody tr:has-text('{title}')").First;
            Assert.True(await row.CountAsync() > 0, $"[{testId}] 未找到附件样本");
            Assert.Contains("2.00K", await row.InnerTextAsync());
        }
        finally
        {
            // 附件种子没有公开删除辅助方法，测试运行目录按次隔离，不清理生产数据
        }
    }

    #endregion
}

/// <summary>Tabler 皮肤通用业务场景</summary>
[Collection("E2E")]
public sealed class TablerSkinComprehensiveTests : SkinComprehensiveTestsBase, IClassFixture<TablerSkinFixture>
{
    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    /// <param name="skin">Tabler 皮肤夹具</param>
    public TablerSkinComprehensiveTests(AppFixture fixture, TablerSkinFixture skin) : base(fixture, skin.SkinName) { }

    [Fact(DisplayName = "TC-TABLER-029 内容页菜单搜索也有数据并可跳转")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_029_MenuSearchOnContentPage()
    {
        const String testId = "TC-TABLER-029";
        await PageHelpers.GotoAndWaitAsync(Page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(Page, testId);

        await Page.Keyboard.PressAsync("Control+K");
        var focused = await Page.EvaluateAsync<String>("document.activeElement && document.activeElement.className");
        Assert.Contains("cube-menu-search-input", focused);

        await Page.Keyboard.TypeAsync("角色");
        await Page.WaitForSelectorAsync(".cube-menu-search-result", new PageWaitForSelectorOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5_000,
        });

        var first = Page.Locator(".cube-menu-search-result").First;
        var href = await first.EvaluateAsync<String>("el => el.dataset.url || ''");
        await first.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Contains("/Admin/Role", Page.Url, StringComparison.OrdinalIgnoreCase);
        if (!String.IsNullOrEmpty(href)) Assert.Contains(href, Page.Url);
    }

    [Fact(DisplayName = "TC-TABLER-030 顶栏语言切换入口可用并保持 Tabler 外壳")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_030_LanguageSwitch()
    {
        const String testId = "TC-TABLER-030";
        await PageHelpers.GotoAndWaitAsync(Page, "/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(Page, testId);

        var item = Page.Locator(".cube-lang-item").First;
        Assert.True(await item.CountAsync() > 0, $"[{testId}] Tabler 顶栏缺少语言切换入口");
        await item.Locator("[data-bs-toggle='dropdown']").First.ClickAsync();
        await Page.WaitForTimeoutAsync(200);

        var en = item.Locator("a[data-lang='en-US']").First;
        Assert.True(await en.IsVisibleAsync(), $"[{testId}] 语言下拉未展开或缺少英文选项");
        await en.ClickAsync();
        await Page.WaitForFunctionAsync("() => document.documentElement.lang === 'en-US'", null,
            new PageWaitForFunctionOptions { Timeout = 8_000 });

        Assert.Contains("theme-tabler", await Page.EvaluateAsync<String>("document.body.className"));
        Assert.True(await Page.Locator("aside.navbar-vertical").IsVisibleAsync(), $"[{testId}] 切换语言后 Tabler 外壳丢失");
    }

    [Fact(DisplayName = "TC-TABLER-031 旧书签 /Admin?page= 直接打开目标内容页")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_TABLER_031_AdminPageQuery()
    {
        const String testId = "TC-TABLER-031";
        await PageHelpers.GotoAndWaitAsync(Page, "/Admin?page=/Admin/User");
        await PageHelpers.AssertNoServerErrorAsync(Page, testId);
        Assert.Contains("/Admin/User", Page.Url, StringComparison.OrdinalIgnoreCase);
        Assert.True(await Page.Locator("body.theme-tabler").CountAsync() > 0, $"[{testId}] 未按 Tabler 整页渲染");
        Assert.True(await Page.Locator("aside.navbar-vertical").IsVisibleAsync(), $"[{testId}] 未渲染 Tabler 侧栏");
    }
}

/// <summary>layui 皮肤通用业务场景</summary>
[Collection("E2E")]
public sealed class LayuiSkinComprehensiveTests : SkinComprehensiveTestsBase, IClassFixture<LayuiSkinFixture>
{
    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    /// <param name="skin">layui 皮肤夹具</param>
    public LayuiSkinComprehensiveTests(AppFixture fixture, LayuiSkinFixture skin) : base(fixture, skin.SkinName) { }

    [Fact(DisplayName = "TC-LAYUI-013 顶栏刷新只重载当前活动标签的 iframe")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_013_RefreshActiveTab()
    {
        const String testId = "TC-LAYUI-013";
        await PageHelpers.GotoAndWaitAsync(Page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(Page, testId);

        var link = Page.Locator(".layui-side .layui-nav-tree a[data-url*='/Admin/User']").First;
        Assert.True(await link.CountAsync() > 0, $"[{testId}] 侧栏缺少用户管理入口");
        await link.ClickAsync();
        await Page.WaitForTimeoutAsync(1200);

        var active = Page.Locator(".cube-tab-content > .layui-tab-item.layui-show iframe").First;
        Assert.True(await active.CountAsync() > 0, $"[{testId}] 未找到当前活动标签的 iframe");
        await active.EvaluateAsync(@"el => {
            el.__e2eLoads = 0;
            el.addEventListener('load', () => { el.__e2eLoads = (el.__e2eLoads || 0) + 1; });
        }");

        await Page.Locator("#cubeRefresh").ClickAsync();
        await Page.WaitForFunctionAsync(@"() => {
            const f = document.querySelector('.cube-tab-content > .layui-tab-item.layui-show iframe');
            return !!(f && f.__e2eLoads > 0);
        }", null, new PageWaitForFunctionOptions { Timeout = 8_000 });
    }

    [Fact(DisplayName = "TC-LAYUI-014 菜单设置新窗口打开时使用 target=_blank 而不是塞进 iframe")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_LAYUI_014_NewWindowMenu()
    {
        const String testId = "TC-LAYUI-014";
        const String url = "/Admin/User";

        Assert.True(DatabaseHelper.SetMenuNewWindow(url, true) > 0, $"[{testId}] 未找到 URL 为 {url} 的菜单记录");
        await Fixture.RestartServerAsync();
        try
        {
            await PageHelpers.GotoAndWaitAsync(Page, "/Admin");
            await PageHelpers.AssertNoServerErrorAsync(Page, testId);

            var link = Page.Locator($".layui-side a[href='{url}']").First;
            Assert.True(await link.CountAsync() > 0, $"[{testId}] 新窗口菜单没有保留真实 href 链接");
            Assert.Equal("_blank", await link.GetAttributeAsync("target"));

            var popup = await Page.RunAndWaitForPopupAsync(async () => await link.ClickAsync());
            await popup.WaitForLoadStateAsync(LoadState.NetworkIdle);
            Assert.Contains(url, popup.Url, StringComparison.OrdinalIgnoreCase);
            await popup.CloseAsync();
        }
        finally
        {
            DatabaseHelper.SetMenuNewWindow(url, false);
            await Fixture.RestartServerAsync();
        }
    }
}
