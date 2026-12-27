using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>用户令牌列表：令牌列宽度、单行省略和分享格式链接显隐</summary>
[Collection("E2E")]
public sealed class UserTokenListTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private readonly List<String> _tokens = [];
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public UserTokenListTests(AppFixture fixture) => _fixture = fixture;

    /// <summary>登录管理员</summary>
    public async Task InitializeAsync()
    {
        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
    }

    /// <summary>清理测试令牌并退出</summary>
    public async Task DisposeAsync()
    {
        foreach (var token in _tokens)
        {
            try { DatabaseHelper.DeleteUserToken(token); } catch { }
        }
        if (_page != null)
        {
            try { await PageHelpers.LogoutAsync(_page); } catch { }
        }
        if (_context != null) await _context.DisposeAsync();
    }

    [Fact(DisplayName = "用户令牌页_令牌列在360像素内省略且仅分享令牌显示格式链接")]
    public async Task TokenColumn_IsNarrow_AndShareLinksRequireShareToken()
    {
        var userId = DatabaseHelper.GetUserIdByName(AppFixture.AdminUser);
        Assert.True(userId > 0);

        var shareToken = "share-" + Guid.NewGuid().ToString("N")[..12];
        var longToken = "login-" + Guid.NewGuid().ToString("N") + "-" + new String('T', 160);
        var shareUrl = "/Admin/User?q=e2e-share-" + Guid.NewGuid().ToString("N");
        DatabaseHelper.SeedUserToken(shareToken, userId, shareUrl, 2, DateTime.Now.AddHours(1));
        DatabaseHelper.SeedUserToken(longToken, userId, "", 1, DateTime.Now.AddHours(1));
        _tokens.Add(shareToken);
        _tokens.Add(longToken);

        await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/UserToken?userId={userId}");
        await PageHelpers.AssertNoServerErrorAsync(_page, "USERTOKEN-LIST");

        var tokenValue = _page.Locator($"span[title='{longToken}']");
        Assert.Equal(1, await tokenValue.CountAsync());
        var title = await tokenValue.GetAttributeAsync("title");
        Assert.Equal(longToken, title);

        var width = await tokenValue.EvaluateAsync<Double>("e => e.getBoundingClientRect().width");
        Assert.InRange(width, 299, 361);
        var clipped = await tokenValue.EvaluateAsync<Boolean>("e => e.scrollWidth > e.clientWidth");
        Assert.True(clipped, $"长令牌应在列宽内省略；实际宽度 {width:F0}px");

        var shareRow = _page.Locator("tbody tr").Filter(new() { HasText = shareToken });
        Assert.Equal(1, await shareRow.CountAsync());
        var shareLinks = shareRow.Locator("a[target='_blank']");
        Assert.Equal(5, await shareLinks.CountAsync());
        var labels = await shareLinks.AllTextContentsAsync();
        Assert.Equal(["页面", "Json数据", "Xml数据", "Csv数据", "Excel数据"], labels.Select(e => e.Trim()).ToArray());
        var hrefs = await shareLinks.EvaluateAllAsync<String[]>("els => els.map(e => e.getAttribute('href'))");
        Assert.All(hrefs, href => Assert.Contains("token=" + shareToken, href));

        var loginRow = tokenValue.Locator("xpath=ancestor::tr");
        Assert.Equal(0, await loginRow.Locator("a[target='_blank']").CountAsync());
        Assert.Contains("—", await loginRow.InnerTextAsync());
    }
}
