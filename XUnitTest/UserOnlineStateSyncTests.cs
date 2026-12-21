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

    private static void SetOnlines(OnlineService service, Int32 count)
    {
        var field = typeof(OnlineService).GetField("_onlines", BindingFlags.Instance | BindingFlags.NonPublic)!;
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
            var service = new OnlineService(null!);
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

            var service = new OnlineService(null!);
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

    [Fact(DisplayName = "在线状态（MVC） - 校准只清理没有活跃会话的假在线用户")]
    public void RepairOnlineState_ClearsStaleOnlineAndKeepsActiveSessions()
    {
        var set = CubeSetting.Current;
        var oldMode = set.EnableUserOnline;
        var stale = CreateUser();
        var active = CreateUser();
        var expired = CreateUser();
        var activeOnline = new UserOnline
        {
            SessionId = Unique("active"),
            UserId = active.Id,
            CreateTime = DateTime.Now,
            UpdateTime = DateTime.Now,
            OnlineTime = 5,
        };
        var expiredOnline = new UserOnline
        {
            SessionId = Unique("expired"),
            UserId = expired.Id,
            CreateTime = DateTime.Now.AddMinutes(-30),
            UpdateTime = DateTime.Now,
            OnlineTime = 10,
        };
        try
        {
            set.EnableUserOnline = 2;
            stale.Online = true;
            active.Online = true;
            expired.Online = true;
            stale.Update();
            active.Update();
            expired.Update();
            activeOnline.Insert();
            expiredOnline.Insert();
            DAL.Create("Log").Execute($"Update UserOnline Set UpdateTime='2000-01-01' Where Id={expiredOnline.Id}");

            var service = new OnlineService(null!);
            var repaired = service.RepairOnlineState();

            Assert.True(repaired > 0);
            Assert.False(User.FindByIdFromDatabase(stale.Id)!.Online);
            Assert.True(User.FindByIdFromDatabase(active.Id)!.Online);
            Assert.False(User.FindByIdFromDatabase(expired.Id)!.Online);
        }
        finally
        {
            set.EnableUserOnline = oldMode;
            CleanupOnline(activeOnline);
            CleanupOnline(expiredOnline);
            stale.Delete();
            active.Delete();
            expired.Delete();
        }
    }

    [Fact(DisplayName = "在线状态（MVC） - 关闭在线记录时校准不清理登录态")]
    public void RepairOnlineState_SkipsWhenOnlineTrackingDisabled()
    {
        var set = CubeSetting.Current;
        var oldMode = set.EnableUserOnline;
        var user = CreateUser();
        user.Online = true;
        user.Update();
        try
        {
            set.EnableUserOnline = 0;
            var service = new OnlineService(null!);
            var repaired = service.RepairOnlineState(60);

            Assert.Equal(0, repaired);
            Assert.True(User.FindByIdFromDatabase(user.Id)!.Online);
        }
        finally
        {
            set.EnableUserOnline = oldMode;
            user.Delete();
        }
    }
}
