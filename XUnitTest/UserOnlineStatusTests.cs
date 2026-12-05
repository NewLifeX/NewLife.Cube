using System;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NewLife;
using NewLife.Caching;
using NewLife.Model;
using NewLife.Web;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.ViewModels;
using NewLife.Cube.WebMiddleware;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>用户在线记录恢复与列表元数据回归测试</summary>
[Collection("SqliteDb")]
public class UserOnlineStatusTests
{
    public UserOnlineStatusTests() => SqliteDb.Ensure();

    [Fact(DisplayName = "客户端合成列排序使用实际平台字段，不查询不存在的ClientName列")]
    public void Search_ClientSort_UsesPlatformColumn()
    {
        var pager = new Pager { Sort = "ClientName", Desc = true };
        pager["UserId"] = "123";
        var search = typeof(UserOnlineController).GetMethod("Search", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.NotNull(search.Invoke(new UserOnlineController(), [pager]));
        Assert.Equal(UserOnline.__.AppPlatform, pager.Sort);
    }

    [Theory(DisplayName = "认证完成后回填在线用户，尊重统计开关且不重复计数")]
    [InlineData(0, true, false)]
    [InlineData(1, false, false)]
    [InlineData(1, true, true)]
    [InlineData(2, true, true)]
    public async Task Middleware_AuthenticationAfterTracking_FillsOnlineUser(Int32 mode, Boolean login, Boolean expected)
    {
        var set = CubeSetting.Current;
        var oldMode = set.EnableUserOnline;
        var oldProvider = ManageProvider.Provider;
        var provider = new OnlineTestProvider();
        var cache = new CacheProvider { Cache = new MemoryCache() };
        AccessRule.Meta.Session.Dal.SetTables((IDataTable)AccessRule.Meta.Table.DataTable.Clone());
        var service = new UserService(null!, cache, null!, null!, null!, null!, null!);
        var access = new AccessService(cache, null!, new BlockService(cache, null!), null!);
        var ctx = new DefaultHttpContext();
        ctx.Request.Scheme = "http";
        ctx.Request.Host = new HostString("localhost");
        ctx.Request.Path = "/Admin/User/Login";
        ctx.Request.Headers["X-App-Id"] = "online-test";
        ctx.Request.Headers["X-App-Platform"] = "web";
        UserOnline? online = null;
        try
        {
            set.EnableUserOnline = mode;
            ManageProvider.Provider = provider;
            var middleware = new RunTimeMiddleware(_ =>
            {
                if (login) provider.Current = new User { Id = 123, Name = "online-test", AreaId = 310101 };
                ctx.Items["TenantId"] = 7;
                return Task.CompletedTask;
            }, service, access);

            await middleware.Invoke(ctx);

            online = ctx.Items["Cube_Online"] as UserOnline;
            if (!expected)
            {
                Assert.Null(online);
                return;
            }
            Assert.NotNull(online);
            Assert.Equal(123, online!.UserId);
            Assert.Equal(1, online.Times);
            Assert.Equal(7, online.TenantId);
            Assert.Equal("online-test", online.AppId);

            UserOnline? saved = null;
            for (var i = 0; i < 120; i++)
            {
                saved = UserOnline.FindBySessionId(online.SessionId, false);
                if (saved?.UserId == 123 && saved.TenantId == 7 && saved.Times == 1) break;
                await Task.Delay(100);
            }
            Assert.NotNull(saved);
            Assert.Equal(123, saved!.UserId);
            Assert.Equal(7, saved.TenantId);
            Assert.Equal(1, saved.Times);
        }
        finally
        {
            set.EnableUserOnline = oldMode;
            ManageProvider.Provider = oldProvider;
            online?.Delete();
        }
    }

    [Theory(DisplayName = "在线记录删除或被另一请求重建后，不再更新会话缓存中的旧主键")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetStatus_DeletedSessionRecord_IsRecreated(Boolean recreated)
    {
        var sessionId = Guid.NewGuid().ToString("N");
        var online = new UserOnline
        {
            SessionId = sessionId,
            UserId = 123,
            CreateTime = DateTime.Now,
            UpdateTime = DateTime.Now,
        };
        online.Insert();
        online.Delete();
        if (recreated)
        {
            new UserOnline
            {
                SessionId = sessionId,
                CreateTime = DateTime.Now,
                UpdateTime = DateTime.Now,
            }.Insert();
        }

        var service = new UserService(null!, new CacheProvider { Cache = new MemoryCache() }, null!, null!, null!, null!, null!);
        var current = service.SetStatus(online, sessionId, sessionId, "/Admin/UserOnline", null!, null!, 123, "online-test");

        UserOnline? saved = null;
        for (var i = 0; i < 120; i++)
        {
            saved = UserOnline.FindBySessionId(sessionId, false);
            if (saved?.UserId == 123 && saved.Times > 0) break;
            await Task.Delay(100);
        }
        Assert.NotNull(saved);
        Assert.Equal(123, saved!.UserId);
        Assert.True(saved.Times > 0);
        Assert.NotEqual(online.Id, current.Id);
        saved.Delete();
    }

    [Theory(DisplayName = "在线列表客户端列头随语言切换且租户列不重复")]
    [InlineData("zh-CN", "客户端", "租户")]
    [InlineData("en-US", "Client", "Tenant")]
    public void ListFields_ClientAndTenant_HaveLocalizedUniqueHeaders(String culture, String clientHeader, String tenantHeader)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(UserOnlineController).TypeHandle);
        var fields = (FieldCollection)typeof(UserOnlineController).GetProperty("ListFields", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)!.GetValue(null)!;
        var oldCulture = Localization.Culture;
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo(culture);
            var localized = DataField.Localize(fields);
            var tenant = Assert.Single(localized, e => e.Name == "TenantName" || e.Name == "TenantId");
            Assert.Equal(tenantHeader, Assert.IsType<ListField>(tenant).Header);
            var client = Assert.IsType<ListField>(Assert.Single(localized, e => e.Name == "ClientName"));
            Assert.Equal(clientHeader, client.Header);
            Assert.Equal(clientHeader, client.DisplayName);
        }
        finally
        {
            Localization.Culture = oldCulture;
        }
    }

    private sealed class OnlineTestProvider : ManageProvider
    {
        private IManageUser _current;
        public override IManageUser GetCurrent(IServiceProvider context = null) => _current;
        public override void SetCurrent(IManageUser user, IServiceProvider context = null) => _current = user;
    }
}
