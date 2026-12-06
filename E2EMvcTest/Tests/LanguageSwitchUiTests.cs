using System;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>语言切换入口显隐验证（TC-LANG-0xx）</summary>
/// <remarks>
/// 魔方设置 <c>EnableLanguageSwitch</c> 由数据库参数字典提供且进程内缓存，
/// 用例开始/结束时改库并重启被测应用。关闭后 ACE 顶栏不再显示语言切换入口，
/// 但服务端语言解析与基本设置中的界面语言/默认语言仍然生效。
/// </remarks>
[Collection("E2E")]
public sealed class LanguageSwitchUiTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public LanguageSwitchUiTests(AppFixture fixture) => _fixture = fixture;

    /// <summary>关闭语言切换（重启应用使配置生效）并登录</summary>
    public async Task InitializeAsync()
    {
        DatabaseHelper.SetLanguageSwitch(false);
        await _fixture.RestartServerAsync();

        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
    }

    /// <summary>恢复语言切换并重启应用，避免影响后续用例</summary>
    public async Task DisposeAsync()
    {
        if (_page != null)
        {
            try { await PageHelpers.LogoutAsync(_page); } catch { }
        }
        if (_context != null) await _context.DisposeAsync();

        DatabaseHelper.SetLanguageSwitch(true);
        await _fixture.RestartServerAsync();
    }

    [Fact(DisplayName = "TC-LANG-001 ACE：关闭语言切换后顶栏不显示语言入口")]
    [Trait("Category", "LanguageSwitch")]
    [Trait("Priority", "P1")]
    public async Task TC_LANG_001_Ace_Hides_Language_Switch()
    {
        const String testId = "TC-LANG-001";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        Assert.Equal(0, await _page.Locator(".cube-lang-item").CountAsync());
    }
}
