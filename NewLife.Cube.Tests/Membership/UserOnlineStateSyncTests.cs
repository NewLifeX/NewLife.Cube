using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NewLife.Caching;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Web;
using NewLife.Cube.WebMiddleware;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>用户在线状态同步测试。User.Online 应随 UserOnline 活跃会话回填，并在最后一个会话过期后清除</summary>
[Collection("TenantAuth")]
public class UserOnlineStateSyncTests
{
    private readonly TenantAuthFixture _fx;

    public UserOnlineStateSyncTests(TenantAuthFixture fixture) => _fx = fixture;

    private static String Unique(String prefix) => prefix + "_" + Guid.NewGuid().ToString("N")[..8];

    private User CreateUser()
    {
        var user = new User
        {
            Name = Unique("online"),
            DisplayName = "online",
            Password = "x",
            RoleId = _fx.BoundUser.RoleId,
            AreaId = 310101,
            Enable = true,
            RegisterTime = DateTime.Now,
            Online = false,
        };
        user.Insert();
        return user;
    }

    private static void SetOnlines(UserService service, Int32 count)
    {
        var field = typeof(UserService).GetField("_onlines", BindingFlags.Instance | BindingFlags.NonPublic)!;
        field.SetValue(service, count);
    }

    private static void CleanupOnline(UserOnline? online)
    {
        if (online == null) return;

        try { online.Save(); } catch { }
        try { online.Delete(); } catch { }
    }

    [Fact(DisplayName = "在线状态 - 活跃请求回填用户表的在线标记")]
    public void SetWebStatus_MarksUserOnline()
    {
        var user = CreateUser();
        UserOnline? online = null;
        try
        {
            var session = Unique("set");
            var ua = new UserAgentParser();
            online = _fx.UserService.SetWebStatus(null, session, session, "/Auth/Info", null, ua, user, "127.0.0.1");

            var saved = User.FindByIdFromDatabase(user.Id);
            Assert.NotNull(saved);
            Assert.True(saved!.Online);
        }
        finally
        {
            CleanupOnline(online);
            user.Delete();
        }
    }

    [Fact(DisplayName = "在线状态 - 同一用户还有活跃会话时过期清理不置离线")]
    public void ClearExpire_KeepsOnlineWhileAnotherSessionActive()
    {
        var user = CreateUser();
        user.Online = true;
        user.Update();

        var active = new UserOnline
        {
            SessionId = Unique("active"),
            UserId = user.Id,
            CreateTime = DateTime.Now,
            UpdateTime = DateTime.Now,
            OnlineTime = 5,
        };
        var expired = new UserOnline
        {
            SessionId = Unique("expired"),
            UserId = user.Id,
            CreateTime = DateTime.Now.AddMinutes(-30),
            UpdateTime = DateTime.Now,
            OnlineTime = 10,
        };
        active.Insert();
        expired.Insert();
        DAL.Create("Log").Execute($"Update UserOnline Set UpdateTime='2000-01-01' Where Id={expired.Id}");

        var set = CubeSetting.Current;
        var oldStat = set.EnableUserStat;
        var onlinesField = typeof(UserService).GetField("_onlines", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var oldJobOnlines = onlinesField.GetValue(_fx.UserService);
        var service = new UserService(null!, new CacheProvider { Cache = new MemoryCache() }, null!, null!, null!, null!, null!);
        try
        {
            // 暂停夹具共享服务已启动的后台清理定时器，避免与本用例构造的过期时间竞争
            onlinesField.SetValue(_fx.UserService, 0);
            set.EnableUserStat = false;

            SetOnlines(service, 1);
            var cleaned = service.ClearExpire(60);
            Assert.Contains(expired.Id, cleaned.Select(e => e.Id));
            Assert.DoesNotContain(active.Id, cleaned.Select(e => e.Id));
            Assert.True(User.FindByIdFromDatabase(user.Id)!.Online);
            Assert.NotNull(UserOnline.FindBySessionId(active.SessionId, false));

            DAL.Create("Log").Execute($"Update UserOnline Set UpdateTime='2000-01-01' Where Id={active.Id}");
            SetOnlines(service, 1);
            cleaned = service.ClearExpire(60);
            Assert.Contains(active.Id, cleaned.Select(e => e.Id));
            Assert.False(User.FindByIdFromDatabase(user.Id)!.Online);
        }
        finally
        {
            onlinesField.SetValue(_fx.UserService, oldJobOnlines);
            set.EnableUserStat = oldStat;
            CleanupOnline(active);
            CleanupOnline(expired);
            user.Delete();
        }
    }

    [Fact(DisplayName = "在线状态 - 登录首请求回填在线用户后同步在线标记")]
    public async Task Middleware_AuthenticatedBackfill_MarksUserOnline()
    {
        var user = CreateUser();
        var ctx = _fx.CreateContext();
        ctx.Request.Path = "/Auth/Login";
        ctx.Request.Headers["X-App-Platform"] = "web";
        var cache = new CacheProvider { Cache = new MemoryCache() };
        var access = new AccessService(cache, null!, new BlockService(cache, null!), null!);
        var set = CubeSetting.Current;
        var oldMode = set.EnableUserOnline;
        var oldUser = _fx.Provider.Current;
        UserOnline? online = null;
        try
        {
            set.EnableUserOnline = 2;
            _fx.Provider.Current = null!;
            var middleware = new RunTimeMiddleware(_ =>
            {
                _fx.Provider.Current = user;
                ctx.Items["TenantId"] = _fx.Tenant1.Id;
                return Task.CompletedTask;
            }, _fx.UserService, access);

            await middleware.Invoke(ctx);

            online = Assert.IsType<UserOnline>(ctx.Items["Cube_Online"]);
            Assert.Equal(user.Id, online.UserId);
            Assert.True(User.FindByIdFromDatabase(user.Id)!.Online);
        }
        finally
        {
            set.EnableUserOnline = oldMode;
            _fx.Provider.Current = oldUser;
            CleanupOnline(online);
            user.Delete();
        }
    }
}
