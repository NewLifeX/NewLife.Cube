using System;
using Microsoft.AspNetCore.Http;
using NewLife.Cube;
using NewLife.Cube.Entity;
using NewLife.Cube.Web;
using NewLife.Data;
using NewLife.Web;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>用户在线记录的客户端应用与租户信息测试。复用 <see cref="TenantAuthFixture"/> 的 SQLite 库</summary>
[Collection("TenantAuth")]
public class UserOnlineClientInfoTests
{
    private readonly TenantAuthFixture _fx;

    /// <summary>实例化</summary>
    /// <param name="fixture">多租户认证夹具</param>
    public UserOnlineClientInfoTests(TenantAuthFixture fixture) => _fx = fixture;

    private static String Unique(String prefix) => prefix + "_" + Guid.NewGuid().ToString("N")[..8];

    [Fact(DisplayName = "在线客户端 - 从请求头读取并按列长度截断")]
    public void GetAppClient_ReadsHeaders()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-App-Id"] = new String('a', 80);
        ctx.Request.Headers["X-App-Version"] = " 2.3.0 ";
        ctx.Request.Headers["X-App-Platform"] = "mp-weixin";

        var client = ctx.GetAppClient();

        Assert.Equal(50, client.AppId.Length);
        Assert.Equal("2.3.0", client.Version);
        Assert.Equal("mp-weixin", client.Platform);

        var empty = new DefaultHttpContext().GetAppClient();
        Assert.Null(empty.AppId);
        Assert.Null(empty.Version);
        Assert.Null(empty.Platform);
    }

    [Fact(DisplayName = "在线客户端 - SetStatus 写入应用与版本，客户端列合成可读文本")]
    public void SetStatus_WritesClientInfo()
    {
        var ua = new UserAgentParser();
        ua.Parse("Mozilla/5.0 (Linux; Android 15; MEIZU Note 16 Pro) AppleWebKit/537.36 (KHTML, like Gecko) Mobile Safari/537.36 MicroMessenger/8.0.80.3220");

        var session = Unique("client");
        var client = new AppClient("wx1234567890", "2.3.0", "mp-weixin");
        var online = _fx.UserService.SetStatus(null, session, session, "/Auth/Info", null, ua, 0, null, null, null, client);

        Assert.Equal("wx1234567890", online.AppId);
        Assert.Equal("2.3.0", online.AppVersion);
        Assert.Equal("mp-weixin", online.AppPlatform);
        Assert.Equal("小程序 2.3.0", online.ClientName);
    }

    [Fact(DisplayName = "在线客户端 - 按应用与租户筛选，关键字命中AppId")]
    public void Search_FiltersByAppAndTenant()
    {
        var appId = Unique("wx");
        var session = Unique("sess");
        new UserOnline
        {
            SessionId = session,
            AppId = appId,
            AppVersion = "9.9.9",
            AppPlatform = "mp-weixin",
            TenantId = 5,
            CreateTime = DateTime.Now,
        }.Insert();
        UserOnline.Meta.Cache.Clear("在线客户端筛选测试", true);

        var start = DateTime.Now.AddHours(-1);
        var end = DateTime.Now.AddHours(1);

        var byApp = UserOnline.Search(-1, null!, 5, appId, start, end, null!, new PageParameter { PageIndex = 1, PageSize = 10 });
        Assert.Contains(byApp, e => e.SessionId == session);

        var byKey = UserOnline.Search(-1, null!, -1, null!, start, end, appId, new PageParameter { PageIndex = 1, PageSize = 10 });
        Assert.Contains(byKey, e => e.SessionId == session);

        var otherTenant = UserOnline.Search(-1, null!, 6, appId, start, end, null!, new PageParameter { PageIndex = 1, PageSize = 10 });
        Assert.DoesNotContain(otherTenant, e => e.SessionId == session);
    }
}
