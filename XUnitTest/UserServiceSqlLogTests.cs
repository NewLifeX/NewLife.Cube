using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NewLife.Caching;
using NewLife.Cube;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Log;
using XCode;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>后台定时任务 SQL 日志抑制测试。验证在线清理与用户统计不会把周期性 SQL 写入日志</summary>
[Collection("SqliteDb")]
public class UserServiceSqlLogTests
{
    public UserServiceSqlLogTests() => SqliteDb.Ensure();

    [Fact(DisplayName = "在线清理与用户统计复用已缓存会话时仍能隐藏SQL日志")]
    public void PeriodicJobs_ReuseCachedSession_SuppressSqlLog()
    {
        Exception error = null;
        var thread = new Thread(() =>
        {
            try
            {
                Run();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.Start();
        thread.Join();

        if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }

    private static void Run()
    {
        var set = CubeSetting.Current;
        var oldLog = XTrace.Log;
        var oldSqlPath = XCodeSetting.Current.SQLPath;
        var oldShow = XCodeSetting.Current.ShowSQL;
        var oldOnline = set.EnableUserOnline;
        var oldStat = set.EnableUserStat;
        var oldDbShow = DAL.Create("Membership").Db.ShowSQL;
        var oldLogShow = DAL.Create("Log").Db.ShowSQL;
        var oldProvider = ManageProvider.Provider;

        var capture = new CaptureLog();
        User user = null;
        try
        {
            XTrace.Log = capture;
            XCodeSetting.Current.SQLPath = null;
            XCodeSetting.Current.ShowSQL = true;
            DAL.Create("Membership").Db.ShowSQL = true;
            DAL.Create("Log").Db.ShowSQL = true;
            set.EnableUserOnline = 0;
            set.EnableUserStat = true;
            ManageProvider.Provider = new ManageProvider2();

            user = new User { Name = "sql-log-" + Guid.NewGuid().ToString("N"), Password = "x", Enable = true };
            user.Insert();

            // 先触发一次查询，让当前线程缓存 DbSession；定时任务线程复用的正是这种旧会话
            _ = UserOnline.Meta.Count;
            _ = User.Meta.Count;

            var online = new UserOnline
            {
                SessionId = Guid.NewGuid().ToString("N"),
                UserId = user.Id,
                CreateTime = DateTime.Now,
                UpdateTime = DateTime.Now,
            };
            online.Insert();
            DAL.Create("Log").Execute($"Update UserOnline Set UpdateTime='2000-01-01' Where Id={online.Id}");

            var service = new UserService(null!, new CacheProvider { Cache = new MemoryCache() }, null!, null!, null!, null!, null!);
            typeof(UserService).GetField("_onlines", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(service, 1);

            capture.Clear();

            var list = service.ClearExpire(60);
            Assert.Contains(online.Id, list.Select(e => e.Id));

            typeof(UserService).GetMethod("DoStat", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(service, [null]);

            Assert.DoesNotContain(capture.Logs, e => e.Contains("From UserOnline"));
            Assert.DoesNotContain(capture.Logs, e => e.Contains("From UserStat"));
            Assert.DoesNotContain(capture.Logs, e => e.Contains("From User "));
        }
        finally
        {
            XTrace.Log = oldLog;
            XCodeSetting.Current.SQLPath = oldSqlPath;
            XCodeSetting.Current.ShowSQL = oldShow;
            set.EnableUserOnline = oldOnline;
            set.EnableUserStat = oldStat;
            DAL.Create("Membership").Db.ShowSQL = oldDbShow;
            DAL.Create("Log").Db.ShowSQL = oldLogShow;
            ManageProvider.Provider = oldProvider;
            try { user?.Delete(); } catch { }
        }
    }

    private sealed class CaptureLog : Logger
    {
        public List<String> Logs { get; } = [];

        public void Clear() => Logs.Clear();

        protected override void OnWrite(LogLevel level, String format, params Object?[] args) => Logs.Add(Format(format, args));
    }
}
