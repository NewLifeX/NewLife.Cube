using System;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>从 ACE 切到 Tabler 的真实设置页流程与旧混合配置兼容</summary>
/// <remarks>
/// 设置在数据库参数字典中，改库后重启生效；设置页表单一次提交全部字段，
/// 不能因为下拉缺少空选项而把未修改的“跟随皮肤”默认成 Ace。
/// </remarks>
[Collection("E2E")]
public sealed class SettingsSwitchTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public SettingsSwitchTests(AppFixture fixture) => _fixture = fixture;

    /// <summary>恢复默认 ACE 配置并启动干净会话</summary>
    public async Task InitializeAsync()
    {
        DatabaseHelper.SetSkin("");
        DatabaseHelper.ResetTableStyle();
        await _fixture.RestartServerAsync();

        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
    }

    /// <summary>恢复默认皮肤，避免污染其它测试类</summary>
    public async Task DisposeAsync()
    {
        if (_context != null) await _context.DisposeAsync();
        DatabaseHelper.SetSkin("");
        DatabaseHelper.ResetTableStyle();
        await _fixture.RestartServerAsync();
    }

    /// <summary>导航并断言页面无服务端错误</summary>
    /// <param name="path">相对路径</param>
    /// <param name="testId">用例编号</param>
    private async Task GotoAsync(String path, String testId)
    {
        await PageHelpers.GotoAndWaitAsync(_page, path);
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
    }

    /// <summary>设置下拉值；兼容 ACE/layui 把 select 交给 bootstrap-multiselect 隐藏的场景</summary>
    /// <param name="name">字段名</param>
    /// <param name="value">要选择的值</param>
    private async Task SetSelectValueAsync(String name, String value)
    {
        var select = _page.Locator($"select[name={name}]").First;
        if (await select.IsVisibleAsync())
        {
            await select.SelectOptionAsync(value);
            return;
        }

        await select.EvaluateAsync("(el, v) => { el.value = v; el.dispatchEvent(new Event('change', { bubbles: true })); }", value);
    }

    /// <summary>轮询等待条件成立</summary>
    /// <param name="condition">条件</param>
    /// <param name="message">超时说明</param>
    private static async Task WaitUntilAsync(Func<Task<Boolean>> condition, String message)
    {
        var start = Environment.TickCount64;
        while (Environment.TickCount64 - start < 15_000)
        {
            if (await condition()) return;
            await Task.Delay(200);
        }

        Assert.Fail(message);
    }

    /// <summary>断言当前是 Tabler 整页外壳，而不是 ACE iframe 或嵌套内容</summary>
    /// <param name="testId">用例编号</param>
    private async Task AssertTablerFullPageAsync(String testId)
    {
        await _page.WaitForSelectorAsync("body.theme-tabler", new PageWaitForSelectorOptions { Timeout = 10_000 });
        Assert.True(await _page.Locator("aside.navbar-vertical").IsVisibleAsync(),
            $"[{testId}] 未渲染 Tabler 侧栏，可能是内容页被塞进了 ACE iframe");
        Assert.Equal(0, await _page.Locator("#main-ace-style").CountAsync());
        Assert.Equal(0, await _page.Locator("iframe#main").CountAsync());
    }

    [Fact(DisplayName = "TC-MVCSET-001 设置页只切换 Skin 为 Tabler：Theme 保持跟随且整套 Tabler 生效")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P0")]
    public async Task TC_MVCSET_001_SwitchSkinFromSettings()
    {
        const String testId = "TC-MVCSET-001";
        await GotoAsync("/Admin/Cube", testId);

        // 两个下拉都必须能表达“空/跟随皮肤”，否则首次保存会把默认项 Ace 固化成显式 Theme
        Assert.Equal("", await _page.InputValueAsync("select[name=Theme]"));
        Assert.Equal("", await _page.InputValueAsync("select[name=Skin]"));

        await SetSelectValueAsync("Skin", "Tabler");
        await _page.Locator("form button[type=submit]").First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await WaitUntilAsync(() => Task.FromResult(DatabaseHelper.GetCubeParameter("Skin") == "Tabler"),
            $"[{testId}] Skin 未保存为 Tabler");
        Assert.True(String.IsNullOrEmpty(DatabaseHelper.GetCubeParameter("Theme")),
            $"[{testId}] 未修改的 Theme 被保存成 {DatabaseHelper.GetCubeParameter("Theme")}");

        await AssertTablerFullPageAsync(testId);

        await GotoAsync("/Admin", testId);
        await AssertTablerFullPageAsync(testId);
        Assert.Contains("/Admin/Index/", _page.Url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "TC-MVCSET-002 设置页只切换 Theme 为 Tabler：同样按整页 Tabler 渲染")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P0")]
    public async Task TC_MVCSET_002_SwitchThemeFromSettings()
    {
        const String testId = "TC-MVCSET-002";
        await GotoAsync("/Admin/Cube", testId);

        await SetSelectValueAsync("Theme", "Tabler");
        await _page.Locator("form button[type=submit]").First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await WaitUntilAsync(() => Task.FromResult(DatabaseHelper.GetCubeParameter("Theme") == "Tabler"),
            $"[{testId}] Theme 未保存为 Tabler");
        Assert.True(String.IsNullOrEmpty(DatabaseHelper.GetCubeParameter("Skin")),
            $"[{testId}] 未修改的 Skin 被保存成 {DatabaseHelper.GetCubeParameter("Skin")}");

        await AssertTablerFullPageAsync(testId);

        await GotoAsync("/Admin", testId);
        await AssertTablerFullPageAsync(testId);
    }

    [Fact(DisplayName = "TC-MVCSET-003 旧版已保存的 Tabler 与 Ace 混合配置也按整页 Tabler 渲染")]
    [Trait("Category", "SkinE2E")]
    [Trait("Priority", "P1")]
    public async Task TC_MVCSET_003_LegacyMixedTablerConfig()
    {
        const String testId = "TC-MVCSET-003";

        // 旧设置页缺少空选项时，常见结果是 Skin=Tabler、Theme=Ace（顺序也可能是反的）
        DatabaseHelper.SetSkin("Tabler", "Ace");
        await _fixture.RestartServerAsync();
        await GotoAsync("/Admin", testId);
        await AssertTablerFullPageAsync(testId);

        DatabaseHelper.SetSkin("Ace", "Tabler");
        await _fixture.RestartServerAsync();
        await GotoAsync("/Admin", testId);
        await AssertTablerFullPageAsync(testId);
    }
}
