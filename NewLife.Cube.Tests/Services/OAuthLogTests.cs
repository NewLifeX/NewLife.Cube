using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using XCode.Membership;
using System.Threading.Tasks;
using NewLife.Cube.Entity;
using NewLife.Cube.Tests.Common;
using NewLife.Cube.Tests.Membership;
using NewLife.Data;
using XCode.DataAccessLayer;
using Xunit;

namespace NewLife.Cube.Tests.Services;

/// <summary>
/// OAUTH-4 OAuth 日志测试。覆盖登录日志落库、按服务商/用户/绑定编号查询与条件检索、按时间批量清理。
/// </summary>
[Collection("TenantAuth")]
public class OAuthLogTests
{
    private static String Unique(String prefix) => prefix + Guid.NewGuid().ToString("N")[..8];

    private static OAuthLog Create(String provider, Int32 userId, Boolean success, Int32 connectId = 0, String? remark = null)
    {
        var log = new OAuthLog
        {
            Provider = provider,
            UserId = userId,
            Success = success,
            ConnectId = connectId,
            Remark = remark,
            CreateTime = DateTime.Now,
        };
        log.Insert();

        return log;
    }

    [Fact(DisplayName = "OAuth日志_按服务商用户与绑定编号查询")]
    public void OAuthLog_FindByKeys()
    {
        using var _ = TestConnections.Use("Cube", "MapTo=Membership");
        var provider = Unique("GitHub");
        var userId = 7001;
        var connectId = 88;
        var log = Create(provider, userId, true, connectId, "登录成功");

        Assert.Equal(log.Id, OAuthLog.FindById(log.Id)?.Id);
        Assert.Contains(OAuthLog.FindAllByProvider(provider), e => e.Id == log.Id);
        Assert.Contains(OAuthLog.FindAllByUserId(userId), e => e.Id == log.Id);
        Assert.Contains(OAuthLog.FindAllByConnectId(connectId), e => e.Id == log.Id);
        Assert.DoesNotContain(OAuthLog.FindAllByProvider(Unique("missing")), e => e.Id == log.Id);
    }

    [Fact(DisplayName = "OAuth日志_条件检索按服务商用户与时间过滤")]
    public void OAuthLog_Search_Filters()
    {
        using var _ = TestConnections.Use("Cube", "MapTo=Membership");
        var provider = Unique("WeChat");
        var userId = 7002;
        var hit = Create(provider, userId, true, 0, "命中");
        Create(Unique("other"), userId, true, 0, "其它服务商");
        Create(provider, 7999, false, 0, "其它用户");

        var start = DateTime.Now.AddHours(-1);
        var end = DateTime.Now.AddHours(1);
        var list = OAuthLog.Search(provider, -1, userId, start, end, null!, new PageParameter { PageIndex = 1, PageSize = 20 });

        Assert.Contains(list, e => e.Id == hit.Id);
        Assert.All(list, e => Assert.Equal(provider, e.Provider));
        Assert.All(list, e => Assert.Equal(userId, e.UserId));

        var outside = OAuthLog.Search(provider, -1, userId, DateTime.Now.AddDays(-10), DateTime.Now.AddDays(-9), null!, new PageParameter { PageIndex = 1, PageSize = 20 });
        Assert.DoesNotContain(outside, e => e.Id == hit.Id);
    }

    [Fact(DisplayName = "OAuth日志_关键字搜索不匹配访问令牌与刷新令牌")]
    public void OAuthLog_Search_ExcludesTokens()
    {
        using var _ = TestConnections.Use("Cube", "MapTo=Membership");
        var provider = Unique("TokenSearch");
        var action = Unique("Action");
        var accessToken = Unique("Access");
        var refreshToken = Unique("Refresh");
        var log = new OAuthLog
        {
            Provider = provider,
            Action = action,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            Success = true,
        };
        log.Insert();
        try
        {
            var start = DateTime.Now.AddHours(-1);
            var end = DateTime.Now.AddHours(1);
            var page = new PageParameter { PageIndex = 1, PageSize = 100 };

            Assert.DoesNotContain(OAuthLog.Search(provider, -1, -1, start, end, accessToken, page), e => e.Id == log.Id);
            Assert.DoesNotContain(OAuthLog.Search(provider, -1, -1, start, end, refreshToken, page), e => e.Id == log.Id);
            Assert.Contains(OAuthLog.Search(provider, -1, -1, start, end, action, page), e => e.Id == log.Id);
        }
        finally
        {
            log.Delete();
        }
    }

    [Fact(DisplayName = "OAuth日志_受限清理匿名旧日志并保留最近记录")]
    public void OAuthLog_DeleteAnonymousBefore_RemovesOldRows()
    {
        using var _ = TestConnections.Use("Cube", "MapTo=Membership");
        var provider = Unique("DingTalk");
        var now = DateTime.Now;
        var old = new OAuthLog { Id = OAuthLog.Meta.Factory.Snow.GetId(now.AddDays(-40)), Provider = provider, UserId = 0, Success = false, CreateTime = now.AddDays(-40) };
        old.Insert();
        var recent = new OAuthLog { Id = OAuthLog.Meta.Factory.Snow.GetId(now.AddDays(-2)), Provider = provider, UserId = 0, Success = true, CreateTime = now.AddDays(-2) };
        recent.Insert();

        var count = OAuthLog.DeleteAnonymousBefore(now.AddDays(-10), 1000);

        Assert.True(count >= 1);
        Assert.Null(OAuthLog.FindById(old.Id));
        Assert.NotNull(OAuthLog.FindById(recent.Id));
    }

    [Fact(DisplayName = "OAuth日志_识别数据库繁忙异常")]
    public void OAuthLog_IsDatabaseBusy()
    {
        Assert.True(OAuthLog.IsDatabaseBusy(new InvalidOperationException("database is locked")));
        Assert.True(OAuthLog.IsDatabaseBusy(new InvalidOperationException("insert failed", new Exception("System.Data.SQLite.SQLiteException: database is locked"))));
        Assert.False(OAuthLog.IsDatabaseBusy(new InvalidOperationException("Duplicate entry")));
        Assert.False(OAuthLog.IsDatabaseBusy(null!));
    }

    [Fact(DisplayName = "OAuth日志_数据库繁忙时自动重试并成功")]
    public async Task OAuthLog_Insert_RetriesOnDatabaseBusy()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"OAuthLogBusy_{Guid.NewGuid():N}.db");
        using var _ = TestConnections.Use("Cube", $"Data Source={dbFile};provider=sqlite;Default Timeout=0");
        try
        {
            DAL.Create("Cube").SetTables((IDataTable)OAuthLog.Meta.Table.DataTable.Clone());

            // 先占住SQLite写锁，模拟并发写入时的 database is locked
            var db = DAL.Create("Cube").Db;
            using var locker = db.OpenConnection();
            using (var cmd = locker.CreateCommand())
            {
                cmd.CommandText = "BEGIN EXCLUSIVE";
                cmd.ExecuteNonQuery();
            }

            var log = new OAuthLog { Provider = Unique("Busy"), Action = "Login", CreateTime = DateTime.Now };

            // 首次插入立即失败，100ms后重试；主线程50ms后释放写锁，重试应当成功
            var task = Task.Run(() => log.Insert());
            await Task.Delay(50);
            using (var cmd = locker.CreateCommand())
            {
                cmd.CommandText = "COMMIT";
                cmd.ExecuteNonQuery();
            }

            Assert.Equal(1, await task);
            Assert.NotNull(OAuthLog.FindById(log.Id));
        }
        finally
        {
            try
            {
                if (File.Exists(dbFile)) File.Delete(dbFile);
            }
            catch
            {
                // ignore cleanup failure
            }
        }
    }
    [Fact(DisplayName = "用户令牌：精确匹配完整 token，普通关键字可查备注")]
    public void UserToken_RequiresExactToken()
    {
        using var _ = TestConnections.Use("Cube", "MapTo=Membership");
        var mark = "_mid_" + Unique("T")[..9];
        var match = new UserToken { Token = Unique("tok") + mark + "end", UserId = 8511, Enable = true, Remark = mark, Expire = DateTime.Now.AddDays(1) };
        var other = new UserToken { Token = Unique("tok"), UserId = 8511, Enable = true, Remark = mark, Expire = DateTime.Now.AddDays(1) };
        match.Insert(); other.Insert();
        try
        {
            var pager = new NewLife.Web.Pager { PageIndex = 1, PageSize = 20 };
            var found = UserToken.Search(match.Token, 8511, null, DateTime.MinValue, DateTime.MinValue, null, pager);
            Assert.Contains(found, e => e.Id == match.Id);
            Assert.DoesNotContain(found, e => e.Id == other.Id);
            Assert.DoesNotContain(UserToken.Search(mark, 8511, null, DateTime.MinValue, DateTime.MinValue, null, pager), e => e.Id == match.Id || e.Id == other.Id);
            var keyword = UserToken.Search(null, 8511, null, DateTime.MinValue, DateTime.MinValue, mark, pager);
            Assert.Contains(keyword, e => e.Id == match.Id);
            Assert.Contains(keyword, e => e.Id == other.Id);
        }
        finally { match.Delete(); other.Delete(); }
    }
    [Fact(DisplayName = "OAuth日志：普通用户查询他人时仍受数据权限限制")]
    public void ScopedLogQuery_KeepsDataPermission()
    {
        using var _ = TestConnections.Use("Cube", "MapTo=Membership");
        var provider = Unique("scope");
        var first = Create(provider, 8611, true, remark: "scope");
        var second = Create(provider, 8612, true, remark: "scope");
        try
        {
            var controller = new NewLife.Cube.Areas.Admin.Controllers.OAuthLogController
            {
                ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext() },
            };
            var http = controller.HttpContext;
            var user = new User { Id = 8611 };
            http.Items["Session"] = new Dictionary<String, Object>();
            http.Items["CurrentUser"] = user;
            http.Items["userId"] = user.Id;
            controller.CurrentUser = user;
            var method = typeof(NewLife.Cube.ReadOnlyEntityController<OAuthLog>).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic).First(m => m.Name == "SearchData" && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType == typeof(Boolean) && m.GetParameters()[2].ParameterType == typeof(Boolean));
            var p = new NewLife.Web.Pager(new Dictionary<String, String> { ["userId"] = "8612", ["provider"] = provider, ["PageSize"] = "1000" });
            var all = ((IEnumerable<OAuthLog>)method!.Invoke(controller, [p, false, true])!).ToList();

            var emptySession = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            emptySession.Items["Session"] = new Dictionary<String, Object>();
            emptySession.Items["CurrentUser"] = user;
            emptySession.Items["userId"] = user.Id;
            controller.ControllerContext.HttpContext = emptySession;
            var mine = ((IEnumerable<OAuthLog>)method!.Invoke(controller, [new NewLife.Web.Pager(new Dictionary<String, String> { ["provider"] = provider, ["PageSize"] = "1000" }), false, true])!).ToList();
            Assert.DoesNotContain(all, e => e.Id == second.Id);
            Assert.Contains(mine, e => e.Id == first.Id);
            Assert.Equal("8612", p["userId"]);
        }
        finally { first.Delete(); second.Delete(); }
    }

    [Fact(DisplayName = "用户令牌：管理员按用户筛选后保留范围，更换关键字仍只返回该用户")]
    public void UserToken_AdminFiltersUserAndKeyword()
    {
        using var _ = TestConnections.Use("Cube", "MapTo=Membership");
        var mark = Unique("token");
        var first = new UserToken { Token = Unique("tok") + mark + "a", UserId = 8711, Enable = false, Remark = "first_" + mark, Expire = DateTime.Now.AddDays(1) };
        var second = new UserToken { Token = Unique("tok") + mark + "b", UserId = 8712, Enable = true, Remark = "second_" + mark, Expire = DateTime.Now.AddDays(1) };
        first.Insert();
        second.Insert();
        var controller = new NewLife.Cube.Areas.Admin.Controllers.UserTokenController
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext() },
        };
        Role? role = null;
        User? admin = null;
        var method = typeof(NewLife.Cube.ReadOnlyEntityController<UserToken>).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic).First(m => m.Name == "SearchData" && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType == typeof(Boolean) && m.GetParameters()[2].ParameterType == typeof(Boolean));
        try
        {
            role = new Role { Name = Unique("Admin"), Enable = true, IsSystem = true };
            role.Insert();
            var adminName = Unique("admin");
            admin = new User { Name = adminName, DisplayName = adminName, RoleId = role.Id, Enable = true };
            admin.Insert();
            var http = controller.HttpContext;
            http.Request.Method = "GET";
            http.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString($"?userId={first.UserId}&token={first.Token}");
            http.Items["Session"] = new Dictionary<String, Object>();
            http.Items["CurrentUser"] = admin;
            http.Items["userId"] = admin.Id;
            controller.CurrentUser = admin;

            var own = new Dictionary<String, String> { ["userId"] = first.UserId.ToString(), ["token"] = first.Token };
            var otherUserData = ((IEnumerable<UserToken>)method!.Invoke(controller, [new NewLife.Web.Pager(new Dictionary<String, String>(own) { ["userId"] = second.UserId.ToString() }), false, true])!).ToList();
            Assert.DoesNotContain(otherUserData, e => e.Id == first.Id || e.Id == second.Id);
            var all = new NewLife.Web.Pager(new Dictionary<String, String> { ["userId"] = "", ["token"] = "", ["PageSize"] = "1000" });
            var users = ((IEnumerable<UserToken>)method!.Invoke(controller, [all, false, true])!).Select(e => e.Id).ToList();
            Assert.Contains(first.Id, users);
            Assert.Contains(second.Id, users);

            var p = new NewLife.Web.Pager(new Dictionary<String, String> { ["userId"] = "8711", ["token"] = first.Token, ["PageIndex"] = "1", ["PageSize"] = "20" });
            var found = ((IEnumerable<UserToken>)method!.Invoke(controller, [p, false, true])!).ToList();
            Assert.Contains(found, e => e.Id == first.Id);
            Assert.DoesNotContain(found, e => e.Id == second.Id);

            var keyword = new NewLife.Web.Pager(new Dictionary<String, String> { ["userId"] = "8711", ["q"] = mark, ["PageSize"] = "20" });
            var byKeyword = ((IEnumerable<UserToken>)method!.Invoke(controller, [keyword, false, true])!).ToList();
            Assert.Contains(byKeyword, e => e.Id == first.Id);
            Assert.DoesNotContain(byKeyword, e => e.Id == second.Id);

            var next = new NewLife.Web.Pager(new Dictionary<String, String> { ["userId"] = "8711", ["token"] = first.Token, ["PageIndex"] = "2", ["PageSize"] = "1" }) { Desc = true };
            Assert.Contains("userId=8711", next.GetBaseUrl(true, true, false).ToString());
            var nextFound = ((IEnumerable<UserToken>)method!.Invoke(controller, [next, false, true])!).ToList();
            Assert.DoesNotContain(nextFound, e => e.UserId != 8711);

            var onlyUser = new NewLife.Web.Pager(new Dictionary<String, String> { ["userId"] = "8711", ["token"] = first.Token, ["PageSize"] = "20" });
            var restricted = ((IEnumerable<UserToken>)method!.Invoke(controller, [onlyUser, false, true])!).ToList();
            Assert.Contains(restricted, e => e.Id == first.Id);
            Assert.DoesNotContain(restricted, e => e.Id == second.Id);
        }
        finally
        {
            first.Delete();
            second.Delete();
            admin?.Delete();
            if (role != null)
            {
                role.IsSystem = false;
                role.Save();
                role.Delete();
            }
        }
    }
}
