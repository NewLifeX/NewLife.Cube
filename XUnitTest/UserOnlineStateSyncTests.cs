using System;
using System.Linq;
using System.Reflection;
using NewLife.Caching;
using NewLife.Cube;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Web;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>用户在线状态同步测试（MVC）。User.Online 应与 UserOnline 活跃会话保持一致</summary>
[Collection("SqliteDb")]
public class UserOnlineStateSyncTests
{
    public UserOnlineStateSyncTests() => SqliteDb.Ensure();

    private static String Unique(String prefix) => prefix + "_" + Guid.NewGuid().ToString("N")[..8];

    private static User CreateUser(Boolean online = false)
    {
        var user = new User
        {
            Name = Unique("online"),
            DisplayName = "online",
            Password = "x",
            Enable = true,
            AreaId = 310101,
            RegisterTime = DateTime.Now,
            Online = online,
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

    [Fact(DisplayName = "在线状态（MVC） - 活跃请求回填用户表的在线标记")]
    public void SetWebStatus_MarksUserOnline()
    {
        var oldProvider = ManageProvider.Provider;
        var user = CreateUser();
        UserOnline? online = null;
        try
        {
            ManageProvider.Provider = new ManageProvider2();
            var service = new UserService(null!, new CacheProvider { Cache = new MemoryCache() }, null!, null!, null!, null!, null!);
            var session = Unique("set");
            var ua = new UserAgentParser();
            online = service.SetWebStatus(null, session, session, "/Admin/User/Info", null, ua, user, "127.0.0.1");

            var saved = User.FindByIdFromDatabase(user.Id);
            Assert.NotNull(saved);
            Assert.True(saved!.Online);
        }
        finally
        {
            CleanupOnline(online);
            user.Delete();
            ManageProvider.Provider = oldProvider;
        }
    }

    [Fact(DisplayName = "在线状态（MVC） - 仅最后一个会话过期后才标记离线")]
    public void ClearExpire_KeepsOnlineWhileAnotherSessionActive()
    {
        var oldProvider = ManageProvider.Provider;
        var set = CubeSetting.Current;
        var oldStat = set.EnableUserStat;
        var user = CreateUser(true);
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
        try
        {
            ManageProvider.Provider = new ManageProvider2();
            set.EnableUserStat = false;
            active.Insert();
            expired.Insert();
            DAL.Create("Log").Execute($"Update UserOnline Set UpdateTime='2000-01-01' Where Id={expired.Id}");

            var service = new UserService(null!, new CacheProvider { Cache = new MemoryCache() }, null!, null!, null!, null!, null!);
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
            set.EnableUserStat = oldStat;
            CleanupOnline(active);
            CleanupOnline(expired);
            user.Delete();
            ManageProvider.Provider = oldProvider;
        }
    }
}
