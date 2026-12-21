using System;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NewLife;
using NewLife.Caching;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.ViewModels;
using NewLife.Cube.Web;
using NewLife.Cube.WebMiddleware;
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

    [Fact(DisplayName = "在线客户端 - 合成列排序映射到实际客户端平台")]
    public void Search_ClientSort_UsesPlatformColumn()
    {
        var pager = new Pager { Sort = "ClientName", Desc = true };
        pager["UserId"] = _fx.BoundUser.Id + "";
        var search = typeof(UserOnlineController).GetMethod("Search", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.NotNull(search.Invoke(new UserOnlineController(), [pager]));
        Assert.Equal(UserOnline.__.AppPlatform, pager.Sort);
    }

    [Theory(DisplayName = "在线客户端 - API首次认证后写入用户与租户且不重复计数")]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Middleware_FillsAuthenticatedUser(Int32 mode)
    {
        var ctx = _fx.CreateContext();
        ctx.Request.Path = "/Auth/Login";
        ctx.Request.Headers["X-App-Platform"] = "web";
        var cache = new CacheProvider { Cache = new MemoryCache() };
        var access = new AccessService(cache, null!, new BlockService(cache, null!), null!);
        var oldMode = CubeSetting.Current.EnableUserOnline;
        var oldUser = _fx.Provider.Current;
        UserOnline? online = null;
        try
        {
            CubeSetting.Current.EnableUserOnline = mode;
            _fx.Provider.Current = null!;
            var middleware = new RunTimeMiddleware(_ =>
            {
                _fx.Provider.Current = _fx.BoundUser;
                ctx.Items["TenantId"] = _fx.Tenant1.Id;
                return Task.CompletedTask;
            }, _fx.OnlineService, access);

            await middleware.Invoke(ctx);

            online = Assert.IsType<UserOnline>(ctx.Items["Cube_Online"]);
            Assert.Equal(_fx.BoundUser.Id, online.UserId);
            Assert.Equal(1, online.Times);
            Assert.Equal(_fx.Tenant1.Id, online.TenantId);

            UserOnline? saved = null;
            for (var i = 0; i < 120; i++)
            {
                saved = UserOnline.FindBySessionId(online.SessionId, false);
                if (saved?.UserId == _fx.BoundUser.Id && saved.TenantId == _fx.Tenant1.Id && saved.Times == 1) break;
                await Task.Delay(100);
            }
            Assert.NotNull(saved);
            Assert.Equal(_fx.BoundUser.Id, saved!.UserId);
            Assert.Equal(_fx.Tenant1.Id, saved.TenantId);
            Assert.Equal(1, saved.Times);
        }
        finally
        {
            CubeSetting.Current.EnableUserOnline = oldMode;
            _fx.Provider.Current = oldUser;
            online?.Delete();
        }
    }

    [Theory(DisplayName = "在线客户端 - API列表元数据随请求语言翻译且租户列唯一")]
    [InlineData("zh-CN", "客户端", "租户")]
    [InlineData("en-US", "Client", "Tenant")]
    public void ListFields_LocalizesMetadata(String culture, String clientName, String tenantName)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(UserOnlineController).TypeHandle);
        var fields = (FieldCollection)typeof(UserOnlineController).GetProperty("ListFields", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy)!.GetValue(null)!;
        var oldCulture = Localization.Culture;
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo(culture);
            var localized = DataField.Localize(fields);
            var client = Assert.IsType<ListField>(Assert.Single(localized, e => e.Name == "ClientName"));
            Assert.Equal(clientName, client.DisplayName);
            Assert.Equal(clientName, client.Header);
            var tenant = Assert.Single(localized, e => e.Name == "TenantName" || e.Name == "TenantId");
            Assert.Equal(tenantName, tenant.DisplayName);
        }
        finally
        {
            Localization.Culture = oldCulture;
        }
    }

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
        var online = _fx.OnlineService.SetStatus(null, session, session, "/Auth/Info", null, ua, 0, null, null, null, client);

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
