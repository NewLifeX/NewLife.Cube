using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>地区地图默认离线与地图设置入口的浏览器回归</summary>
[Collection("E2E")]
public sealed class AreaMapTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    /// <summary>实例化测试类</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public AreaMapTests(AppFixture fixture) => _fixture = fixture;

    /// <summary>建立浏览器上下文并以管理员身份登录</summary>
    public async Task InitializeAsync()
    {
        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
    }

    /// <summary>关闭浏览器上下文</summary>
    public async Task DisposeAsync()
    {
        if (_context != null) await _context.DisposeAsync();
    }

    [Fact(DisplayName = "TC-MVCMAP-001 魔方设置页提供地图服务商与百度/天地图密钥")]
    [Trait("Category", "MvcView")]
    [Trait("Priority", "P1")]
    public async Task TC_MVCMAP_001_SettingsExposeMapOptions()
    {
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Cube");
        await PageHelpers.AssertNoServerErrorAsync(_page, "TC-MVCMAP-001");

        var provider = _page.Locator("select[name=MapProvider]");
        Assert.Equal(1, await provider.CountAsync());
        var values = await provider.Locator("option").EvaluateAllAsync<String[]>("els => els.map(e => e.value)");
        Assert.Equal(new[] { "Offline", "Baidu", "Tianditu" }, values);
        Assert.Equal("Offline", await provider.EvaluateAsync<String>("el => el.value"));
        Assert.Equal(1, await _page.Locator("input[name=BaiduMapKey]").CountAsync());
        Assert.Equal(1, await _page.Locator("input[name=TiandituMapKey]").CountAsync());
    }

    [Fact(DisplayName = "TC-MVCMAP-002 地区地图默认使用离线地图且不请求第三方地图服务")]
    [Trait("Category", "MvcView")]
    [Trait("Priority", "P0")]
    public async Task TC_MVCMAP_002_MapDefaultsToOffline()
    {
        var externalRequests = new List<String>();
        _page.Request += (_, request) =>
        {
            var url = request.Url;
            if (url.Contains("api.map.baidu.com", StringComparison.OrdinalIgnoreCase)
                || url.Contains("tianditu", StringComparison.OrdinalIgnoreCase))
                externalRequests.Add(url);
        };

        await PageHelpers.GotoAndWaitAsync(_page, "/Cube/Area/Map");
        await PageHelpers.AssertNoServerErrorAsync(_page, "TC-MVCMAP-002");
        await _page.WaitForFunctionAsync("document.body.getAttribute('data-map-ready') === '1'", null, new PageWaitForFunctionOptions { Timeout = 30_000 });

        Assert.Equal("Offline", await _page.GetAttributeAsync("body", "data-map-provider"));
        Assert.True(await _page.Locator("#main canvas").CountAsync() > 0, "离线地图应由 ECharts 绘制到画布");
        Assert.Empty(externalRequests);
    }
}
