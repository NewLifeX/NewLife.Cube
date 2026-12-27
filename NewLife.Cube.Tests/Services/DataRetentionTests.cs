using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using NewLife.Cube;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Services.Notifications;
using NewLife.Cube.Tests.Common;
using XCode;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;
using XLog = XCode.Membership.Log;

namespace NewLife.Cube.Tests.Services;

/// <summary>
/// BASE-6 数据保留策略测试。覆盖三个保留窗口、按记录分类、通知终态、验证码过期、独立开关、预算和异常隔离。
/// </summary>
[Collection("TenantAuth")]
public class DataRetentionTests
{
    private const String Provider = "RetentionTest";
    private static Int32 _idSequence;

    #region 辅助
    private sealed class RetentionDb : IDisposable
    {
        private readonly IDisposable _cube;
        private readonly IDisposable _log;
        private readonly IDisposable _membership;
        private readonly String _file;

        public DAL Dal { get; }

        public RetentionDb()
        {
            _file = Path.Combine(Path.GetTempPath(), $"CubeRetentionTests_{Guid.NewGuid():N}.db");
            _cube = TestConnections.Use("Cube", $"Data Source={_file}");
            _log = TestConnections.Use("Log", "MapTo=Cube");
            _membership = TestConnections.Use("Membership", "MapTo=Cube");
            UserToken.ClearTokenCache("Retention test init");
            Dal = DAL.Create("Cube");
            Dal.SetTables(
                (IDataTable)App.Meta.Table.DataTable.Clone(),
                (IDataTable)AppLog.Meta.Table.DataTable.Clone(),
                (IDataTable)OAuthLog.Meta.Table.DataTable.Clone(),
                (IDataTable)NotificationRecord.Meta.Table.DataTable.Clone(),
                (IDataTable)VerifyCodeRecord.Meta.Table.DataTable.Clone(),
                (IDataTable)UserToken.Meta.Table.DataTable.Clone(),
                (IDataTable)XLog.Meta.Table.DataTable.Clone());
        }

        public void Dispose()
        {
            UserToken.ClearTokenCache("Retention test cleanup");
            _membership.Dispose();
            _log.Dispose();
            _cube.Dispose();
            foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
            {
                try
                {
                    var file = _file + suffix;
                    if (File.Exists(file)) File.Delete(file);
                }
                catch
                {
                    // 临时库清理失败不影响测试结论
                }
            }
        }
    }

    private static CubeSetting CreateSetting(Int32 data = 30, Int32 oauth = 7, Int32 user = 365) => new()
    {
        DataRetention = data,
        OAuthLogRetention = oauth,
        UserDataRetention = user,
    };

    private static DateTime NextIdTime(DateTime time) => time.AddMilliseconds(Interlocked.Increment(ref _idSequence));

    private static Int32 TrimData(DataRetentionService service, DateTime now, CancellationToken cancellationToken = default, Int32 batchSize = 1000, Int32 maxRows = 10000)
    {
        var method = typeof(DataRetentionService).GetMethod("TrimDataCore", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        try
        {
            return (Int32)method!.Invoke(service, [now, cancellationToken, batchSize, maxRows])!;
        }
        catch (TargetInvocationException ex) when (ex.InnerException != null)
        {
            throw ex.InnerException;
        }
    }

    private static App CreateApp(RetentionDb db)
    {
        var app = new App { Name = "ret_" + Guid.NewGuid().ToString("N")[..8], DisplayName = "保留策略测试", Enable = true };
        app.Insert();
        return app;
    }

    private static OAuthLog InsertOAuth(DateTime time, Int32 userId = 0, Int32 connectId = 0, Boolean success = false)
    {
        var log = new OAuthLog
        {
            Id = OAuthLog.Meta.Factory.Snow.GetId(NextIdTime(time)),
            Provider = Provider,
            UserId = userId,
            ConnectId = connectId,
            Action = "Login",
            Success = success,
            CreateTime = time,
            CreateIP = "127.0.0.1",
        };
        log.Insert();
        return log;
    }

    private static AppLog InsertAppLog(App app, DateTime time, String action, Boolean success = true)
    {
        var log = new AppLog
        {
            Id = AppLog.Meta.Factory.Snow.GetId(NextIdTime(time)),
            AppId = app.Id,
            Action = action,
            Success = success,
            ClientId = "RetentionTest",
            CreateTime = time,
        };
        log.Insert();
        return log;
    }

    private static XLog InsertLog(DateTime time, Int32 userId, String action)
    {
        var log = new XLog
        {
            Id = XLog.Meta.Factory.Snow.GetId(NextIdTime(time)),
            Category = "RetentionTest",
            Action = action,
            Success = true,
            CreateUserId = userId,
            CreateUser = userId > 0 ? "tester" : null,
            CreateTime = time,
            Remark = action,
        };
        log.Insert();

        // UserFilter 可能按当前测试用户覆盖创建者，这里明确还原系统/用户两类记录
        DAL.Create("Log").Execute($"Update Log Set CreateUserId={userId}, CreateUser={(userId > 0 ? "'tester'" : "Null")} Where Id={log.Id}");
        return log;
    }

    private static NotificationRecord InsertNotification(DateTime time, NotificationStatus status, Boolean deleted = false, Int32 attempts = 0, Boolean read = false)
    {
        var record = new NotificationRecord
        {
            Id = NotificationRecord.Meta.Factory.Snow.GetId(NextIdTime(time)),
            TenantId = 1,
            BizId = "ret_" + Guid.NewGuid().ToString("N"),
            Action = "RetentionTest",
            Channel = NotificationChannels.InApp,
            UserId = 1,
            Title = "保留策略测试",
            Status = (Int32)status,
            Attempts = attempts,
            Deleted = deleted,
            Read = read,
            Success = status == NotificationStatus.Success,
            CreateTime = time,
            ExpireTime = time.AddYears(100),
        };
        record.Insert();
        return record;
    }

    private static VerifyCodeRecord InsertVerify(DateTime time, DateTime expireTime)
    {
        var record = new VerifyCodeRecord
        {
            Id = VerifyCodeRecord.Meta.Factory.Snow.GetId(NextIdTime(time)),
            TenantId = 1,
            Action = "login",
            Channel = NotificationChannels.Sms,
            UserId = 0,
            Target = "13800000000",
            Success = true,
            ExpireTime = expireTime,
            CreateTime = time,
        };
        record.Insert();
        return record;
    }

    private static UserToken InsertToken(String name, DateTime expire, DateTime updateTime, Boolean enable = true, UserTokenTypes tokenType = UserTokenTypes.Unknown)
    {
        var token = new UserToken
        {
            Token = "ret_" + name + "_" + Guid.NewGuid().ToString("N"),
            UserId = 1,
            TokenType = tokenType,
            Enable = enable,
            Expire = expire,
            CreateTime = updateTime,
            UpdateTime = updateTime,
            CreateIP = "127.0.0.1",
        };
        token.Insert();

        // 自动时间字段可能覆盖写入值，清理按最后更新判断时固定到测试时间
        UserToken.Meta.Session.Dal.Execute($"Update UserToken Set UpdateTime='{updateTime:yyyy-MM-dd HH:mm:ss}' Where Id={token.Id}");
        return token;
    }

    private static Boolean ExistsToken(Int32 id)
    {
        using var scope = EntityFilterScope.SuppressAll();
        return UserToken.FindCount(UserToken._.Id == id) > 0;
    }

    private static Boolean ExistsOAuth(Int64 id)
    {
        using var scope = EntityFilterScope.SuppressAll();
        return OAuthLog.FindCount(OAuthLog._.Id == id) > 0;
    }

    private static Boolean ExistsAppLog(Int64 id)
    {
        using var scope = EntityFilterScope.SuppressAll();
        return AppLog.FindCount(AppLog._.Id == id) > 0;
    }

    private static Boolean ExistsLog(Int64 id)
    {
        using var scope = EntityFilterScope.SuppressAll();
        return XLog.FindCount(XLog._.Id == id) > 0;
    }

    private static Boolean ExistsNotification(Int64 id)
    {
        using var scope = EntityFilterScope.SuppressAll();
        return NotificationRecord.FindCount(NotificationRecord._.Id == id) > 0;
    }

    private static Boolean ExistsVerify(Int64 id)
    {
        using var scope = EntityFilterScope.SuppressAll();
        return VerifyCodeRecord.FindCount(VerifyCodeRecord._.Id == id) > 0;
    }
    #endregion

    #region 配置
    [Fact(DisplayName = "保留策略_默认值为系统30天匿名OAuth7天用户数据365天")]
    public void RetentionDefaults_AreConfiguredAsPlanned()
    {
        var set = new CubeSetting();

        Assert.Equal(30, set.DataRetention);
        Assert.Equal(7, set.OAuthLogRetention);
        Assert.Equal(365, set.UserDataRetention);
    }
    #endregion

    #region 日志分类
    [Fact(DisplayName = "保留策略_三类日志按记录归属采用30天7天和365天窗口")]
    public void TrimData_LogTablesFollowPerRecordPolicy()
    {
        using var db = new RetentionDb();
        var set = CreateSetting();
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);

        // OAuthLog：匿名7天，用户关联365天
        var anonOld = InsertOAuth(now.AddDays(-8));
        var anonRecent = InsertOAuth(now.AddDays(-6));
        var anonVeryOld = InsertOAuth(now.AddDays(-400));
        var userWithin = InsertOAuth(now.AddDays(-8), userId: 7, success: true);
        var userOld = InsertOAuth(now.AddDays(-400), userId: 7, success: true);
        var connectOld = InsertOAuth(now.AddDays(-400), connectId: 9);
        var userWithinLong = InsertOAuth(now.AddDays(-200), userId: 8, success: true);

        // AppLog：明确的系统/外部动作30天；其余动作（包括未知动作）365天
        var authorizeOld = InsertAppLog(app, now.AddDays(-31), "Authorize");
        var authorizeStored = AppLog.FindById(authorizeOld.Id);
        Assert.False(authorizeStored.CreateUser.IsNullOrEmpty());
        var clientOld = InsertAppLog(app, now.AddDays(-31), "ClientCredentials");
        var emptyOld = InsertAppLog(app, now.AddDays(-31), "");
        var systemRecent = InsertAppLog(app, now.AddDays(-29), "Authorize");
        var getResultWithin = InsertAppLog(app, now.AddDays(-31), "GetResult");
        var getResultOld = InsertAppLog(app, now.AddDays(-400), "GetResult");
        var getTokenOld = InsertAppLog(app, now.AddDays(-400), "GetToken");
        var passwordOld = InsertAppLog(app, now.AddDays(-400), "Password", false);
        var refreshOld = InsertAppLog(app, now.AddDays(-400), "RefreshToken");
        var futureWithin = InsertAppLog(app, now.AddDays(-200), "FutureAction");
        var futureOld = InsertAppLog(app, now.AddDays(-400), "FutureAction");

        // XLog：CreateUserId=0 的系统日志30天，用户审计365天
        var systemLogOld = InsertLog(now.AddDays(-31), 0, "SystemOld");
        var systemLogRecent = InsertLog(now.AddDays(-29), 0, "SystemRecent");
        var userLogWithin = InsertLog(now.AddDays(-200), 7, "UserWithin");
        var userLogOld = InsertLog(now.AddDays(-400), 7, "UserOld");

        var deleted = TrimData(service, now);
        Assert.True(deleted >= 11);

        Assert.False(ExistsOAuth(anonOld.Id));
        Assert.False(ExistsOAuth(anonVeryOld.Id));
        Assert.True(ExistsOAuth(anonRecent.Id));
        Assert.True(ExistsOAuth(userWithin.Id));
        Assert.False(ExistsOAuth(userOld.Id));
        Assert.False(ExistsOAuth(connectOld.Id));
        Assert.True(ExistsOAuth(userWithinLong.Id));

        Assert.False(ExistsAppLog(authorizeOld.Id));
        Assert.False(ExistsAppLog(clientOld.Id));
        Assert.False(ExistsAppLog(emptyOld.Id));
        Assert.True(ExistsAppLog(systemRecent.Id));
        Assert.True(ExistsAppLog(getResultWithin.Id));
        Assert.False(ExistsAppLog(getResultOld.Id));
        Assert.False(ExistsAppLog(getTokenOld.Id));
        Assert.False(ExistsAppLog(passwordOld.Id));
        Assert.False(ExistsAppLog(refreshOld.Id));
        Assert.True(ExistsAppLog(futureWithin.Id));
        Assert.False(ExistsAppLog(futureOld.Id));

        Assert.False(ExistsLog(systemLogOld.Id));
        Assert.True(ExistsLog(systemLogRecent.Id));
        Assert.True(ExistsLog(userLogWithin.Id));
        Assert.False(ExistsLog(userLogOld.Id));
    }
    #endregion

    #region 通知与验证码
    [Fact(DisplayName = "保留策略_通知只清终态并保留待发送发送中和可重试失败")]
    public void TrimData_NotificationsFollowClosedStatePolicy()
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 0, oauth: 0, user: 365);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;

        var successOld = InsertNotification(now.AddDays(-366), NotificationStatus.Success, read: false);
        var successWithin = InsertNotification(now.AddDays(-200), NotificationStatus.Success);
        var skippedOld = InsertNotification(now.AddDays(-366), NotificationStatus.Skipped);
        var failedExhausted = InsertNotification(now.AddDays(-366), NotificationStatus.Failed, attempts: 3);
        var failedRetryable = InsertNotification(now.AddDays(-400), NotificationStatus.Failed, attempts: 2);
        var pendingOld = InsertNotification(now.AddDays(-400), NotificationStatus.Pending);
        var sendingOld = InsertNotification(now.AddDays(-400), NotificationStatus.Sending, attempts: 1);
        var deletedOld = InsertNotification(now.AddDays(-400), NotificationStatus.Pending, deleted: true);

        TrimData(service, now);

        Assert.False(ExistsNotification(successOld.Id));
        Assert.True(ExistsNotification(successWithin.Id));
        Assert.False(ExistsNotification(skippedOld.Id));
        Assert.False(ExistsNotification(failedExhausted.Id));
        Assert.True(ExistsNotification(failedRetryable.Id));
        Assert.True(ExistsNotification(pendingOld.Id));
        Assert.True(ExistsNotification(sendingOld.Id));
        Assert.False(ExistsNotification(deletedOld.Id));
    }

    [Fact(DisplayName = "保留策略_验证码只清超过保留期且已经过期的记录")]
    public void TrimData_VerificationCodesRequireExpiry()
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 0, oauth: 0, user: 365);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;

        var expiredOld = InsertVerify(now.AddDays(-366), now.AddDays(-365));
        var expiredWithin = InsertVerify(now.AddDays(-200), now.AddDays(-199));
        var activeOld = InsertVerify(now.AddDays(-366), now.AddDays(1));
        var expiredRecent = InsertVerify(now.AddDays(-1), now.AddHours(-1));
        var noExpiryOld = InsertVerify(now.AddDays(-366), DateTime.MinValue);

        TrimData(service, now);

        Assert.False(ExistsVerify(expiredOld.Id));
        Assert.True(ExistsVerify(expiredWithin.Id));
        Assert.True(ExistsVerify(activeOld.Id));
        Assert.True(ExistsVerify(expiredRecent.Id));
        Assert.False(ExistsVerify(noExpiryOld.Id));
    }
    #endregion

    #region 用户令牌
    [Fact(DisplayName = "保留策略_只删除超过保留期的过期或已停用用户令牌")]
    public void TrimData_RetiredUserTokensFollowRetention()
    {
        using var db = new RetentionDb();
        var now = DateTime.Now;
        var service = new DataRetentionService(CreateSetting(data: 0, oauth: 0, user: 365), null!);

        var expiredOld = InsertToken("expired-old", now.AddDays(-400), now, tokenType: UserTokenTypes.Login);
        var expiredWithin = InsertToken("expired-within", now.AddDays(-200), now, tokenType: UserTokenTypes.ListShare);
        var activeLong = InsertToken("active-long", now.AddYears(10), now.AddYears(-5), tokenType: UserTokenTypes.Api);
        var neverExpire = InsertToken("never-expire", DateTime.MinValue, now.AddYears(-5), tokenType: UserTokenTypes.Api);
        var disabledOld = InsertToken("disabled-old", now.AddYears(1), now.AddDays(-400), false, UserTokenTypes.Login);
        var disabledWithin = InsertToken("disabled-within", now.AddYears(1), now.AddDays(-200), false, UserTokenTypes.Login);

        // 预热缓存，删除后下一次查询必须重新从数据库读取
        Assert.NotNull(UserToken.FindByToken(expiredOld.Token));

        var deleted = TrimData(service, now);

        Assert.Equal(2, deleted);
        Assert.False(ExistsToken(expiredOld.Id));
        Assert.False(ExistsToken(disabledOld.Id));
        Assert.True(ExistsToken(expiredWithin.Id));
        Assert.True(ExistsToken(activeLong.Id));
        Assert.True(ExistsToken(neverExpire.Id));
        Assert.True(ExistsToken(disabledWithin.Id));
        Assert.Null(UserToken.FindByToken(expiredOld.Token));
    }

    [Fact(DisplayName = "令牌清理_独立定时任务只停用已过期的有限有效期令牌")]
    public void DisableExpiredTokens_OnlyDisablesExpiredEnabledTokens()
    {
        using var db = new RetentionDb();
        var now = DateTime.Now;

        var expired1 = InsertToken("expired-1", now.AddMinutes(-2), now, tokenType: UserTokenTypes.Login);
        var expired2 = InsertToken("expired-2", now.AddMinutes(-1), now, tokenType: UserTokenTypes.ListShare);
        var active = InsertToken("active", now.AddYears(1), now, tokenType: UserTokenTypes.Api);
        var neverExpire = InsertToken("never-expire-online", DateTime.MinValue, now, tokenType: UserTokenTypes.Api);
        var alreadyDisabled = InsertToken("disabled", now.AddMinutes(-10), now, false, UserTokenTypes.Login);

        var cached = UserToken.FindByToken(expired1.Token);
        Assert.NotNull(cached);
        Assert.True(cached.Enable);

        var disabled = new OnlineService(null!).DisableExpiredTokens(batchSize: 1);

        Assert.Equal(2, disabled);
        var reloaded = UserToken.FindByIdNoCache(expired1.Id);
        Assert.NotNull(reloaded);
        Assert.False(reloaded.Enable);
        Assert.NotSame(cached, reloaded);
        Assert.False(UserToken.FindByIdNoCache(expired2.Id)!.Enable);
        Assert.True(UserToken.FindByIdNoCache(active.Id)!.Enable);
        Assert.True(UserToken.FindByIdNoCache(neverExpire.Id)!.Enable);
        Assert.False(UserToken.FindByIdNoCache(alreadyDisabled.Id)!.Enable);
    }

    [Fact(DisplayName = "令牌清理_过期停用按批次和单轮上限分批推进")]
    public void DisableExpiredTokens_RespectsPerRunLimit()
    {
        using var db = new RetentionDb();
        var now = DateTime.Now;
        var tokens = Enumerable.Range(0, 5).Select(i => InsertToken("disable-budget-" + i, now.AddMinutes(-1), now)).ToArray();

        var first = UserToken.DisableExpired(now, batchSize: 1, maximumRows: 2);
        Assert.Equal(2, first);
        Assert.Equal(2, tokens.Count(e => UserToken.FindByIdNoCache(e.Id)?.Enable == false));
        Assert.Equal(3, tokens.Count(e => UserToken.FindByIdNoCache(e.Id)?.Enable == true));

        var rest = new OnlineService(null!).DisableExpiredTokens(batchSize: 2);
        Assert.Equal(3, rest);
        Assert.All(tokens, e => Assert.False(UserToken.FindByIdNoCache(e.Id)!.Enable));
    }

    [Theory(DisplayName = "保留策略_关闭用户数据保留时不删除失效用户令牌")]
    [InlineData(0)]
    [InlineData(-1)]
    public void TrimData_DisabledUserTokenRetentionKeepsRecords(Int32 retention)
    {
        using var db = new RetentionDb();
        var now = DateTime.Now;
        var service = new DataRetentionService(CreateSetting(data: 0, oauth: 0, user: retention), null!);
        var expired = InsertToken("keep-expired", now.AddDays(-400), now);
        var disabled = InsertToken("keep-disabled", now.AddYears(1), now.AddDays(-400), false);

        var deleted = TrimData(service, now);

        Assert.Equal(0, deleted);
        Assert.True(ExistsToken(expired.Id));
        Assert.True(ExistsToken(disabled.Id));
    }

    [Fact(DisplayName = "保留策略_用户令牌桶按批次和每轮预算删除")]
    public void TrimData_UserTokenBucketRespectsBudget()
    {
        using var db = new RetentionDb();
        var now = DateTime.Now;
        var service = new DataRetentionService(CreateSetting(data: 0, oauth: 0, user: 365), null!);
        var ids = Enumerable.Range(0, 5).Select(i => InsertToken("budget-" + i, now.AddDays(-400), now).Id).ToArray();

        var first = TrimData(service, now, batchSize: 2, maxRows: 3);
        Assert.Equal(3, first);
        Assert.Equal(2, ids.Count(ExistsToken));

        var second = TrimData(service, now, batchSize: 2, maxRows: 3);
        Assert.Equal(2, second);
        Assert.Equal(0, ids.Count(ExistsToken));
    }
    #endregion

    #region 开关与预算
    [Theory(DisplayName = "保留策略_关闭用户数据保留不影响系统和匿名OAuth清理")]
    [InlineData(0)]
    [InlineData(-1)]
    public void TrimData_DisabledUserDataKeepsUserRecordsButStillCleansSystemAndOAuth(Int32 retention)
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 30, oauth: 7, user: retention);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);

        var oauthAnon = InsertOAuth(now.AddDays(-8));
        var oauthUser = InsertOAuth(now.AddDays(-400), userId: 7);
        var appSystem = InsertAppLog(app, now.AddDays(-31), "Authorize");
        var appUser = InsertAppLog(app, now.AddDays(-400), "GetResult");
        var logUser = InsertLog(now.AddDays(-400), 7, "UserOld");
        var notice = InsertNotification(now.AddDays(-400), NotificationStatus.Success);
        var verify = InsertVerify(now.AddDays(-400), now.AddDays(-399));

        TrimData(service, now);

        Assert.False(ExistsOAuth(oauthAnon.Id));
        Assert.False(ExistsAppLog(appSystem.Id));
        Assert.True(ExistsOAuth(oauthUser.Id));
        Assert.True(ExistsAppLog(appUser.Id));
        Assert.True(ExistsLog(logUser.Id));
        Assert.True(ExistsNotification(notice.Id));
        Assert.True(ExistsVerify(verify.Id));
    }

    [Fact(DisplayName = "保留策略_匿名OAuth保留为0时只跳过匿名OAuth清理")]
    public void TrimData_DisabledOAuthRetentionKeepsAnonymousOAuth()
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 30, oauth: 0, user: 365);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);

        var anon = InsertOAuth(now.AddDays(-400));
        var user = InsertOAuth(now.AddDays(-400), userId: 7);
        var appSystem = InsertAppLog(app, now.AddDays(-31), "Authorize");

        TrimData(service, now);

        Assert.True(ExistsOAuth(anon.Id));
        Assert.False(ExistsOAuth(user.Id));
        Assert.False(ExistsAppLog(appSystem.Id));
    }

    [Fact(DisplayName = "保留策略_系统日志保留为0时仍清匿名OAuth和用户数据")]
    public void TrimData_DisabledSystemRetentionStillCleansOtherCategories()
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 0, oauth: 7, user: 365);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);

        var appSystem = InsertAppLog(app, now.AddDays(-31), "Authorize");
        var logSystem = InsertLog(now.AddDays(-31), 0, "SystemOld");
        var anon = InsertOAuth(now.AddDays(-8));
        var user = InsertOAuth(now.AddDays(-400), userId: 7);

        TrimData(service, now);

        Assert.True(ExistsAppLog(appSystem.Id));
        Assert.True(ExistsLog(logSystem.Id));
        Assert.False(ExistsOAuth(anon.Id));
        Assert.False(ExistsOAuth(user.Id));
    }

    [Fact(DisplayName = "保留策略_每桶按批和总预算删除并把剩余留给下一轮")]
    public void TrimData_RespectsPerBucketBudget()
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 30, oauth: 0, user: 0);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);
        var ids = new Int64[25];
        for (var i = 0; i < ids.Length; i++) ids[i] = InsertAppLog(app, now.AddDays(-31), "Authorize").Id;

        var first = TrimData(service, now, batchSize: 5, maxRows: 12);
        var remaining = 0;
        foreach (var id in ids)
            if (ExistsAppLog(id)) remaining++;
        Assert.Equal(12, first);
        Assert.Equal(13, remaining);

        var second = TrimData(service, now, batchSize: 5, maxRows: 12);
        remaining = 0;
        foreach (var id in ids)
            if (ExistsAppLog(id)) remaining++;
        Assert.Equal(12, second);
        Assert.Equal(1, remaining);

        var third = TrimData(service, now, batchSize: 5, maxRows: 12);
        remaining = 0;
        foreach (var id in ids)
            if (ExistsAppLog(id)) remaining++;
        Assert.Equal(1, third);
        Assert.Equal(0, remaining);
    }

    [Fact(DisplayName = "保留策略_已取消时不再开始删除")]
    public void TrimData_CanceledDoesNotDelete()
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 30, oauth: 0, user: 0);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);
        var row = InsertAppLog(app, now.AddDays(-31), "Authorize");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var deleted = TrimData(service, now, cts.Token);

        Assert.Equal(0, deleted);
        Assert.True(ExistsAppLog(row.Id));
    }

    [Fact(DisplayName = "保留策略_上一轮未结束时跳过重入")]
    public void DoWork_SkipsWhenAlreadyRunning()
    {
        using var db = new RetentionDb();
        var set = CreateSetting(data: 30, oauth: 0, user: 0);
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);
        var row = InsertAppLog(app, now.AddDays(-31), "Authorize");

        var field = typeof(DataRetentionService).GetField("_running", BindingFlags.Instance | BindingFlags.NonPublic);
        var method = typeof(DataRetentionService).GetMethod("DoWork", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        Assert.NotNull(method);
        field!.SetValue(service, 1);
        try
        {
            method!.Invoke(service, [null]);
        }
        finally
        {
            field.SetValue(service, 0);
        }

        Assert.True(ExistsAppLog(row.Id));
    }

    [Fact(DisplayName = "保留策略_单桶异常不影响其他桶继续清理")]
    public void TrimData_OneBucketFailureDoesNotBlockOthers()
    {
        using var db = new RetentionDb();
        var set = CreateSetting();
        var service = new DataRetentionService(set, null!);
        var now = DateTime.Now;
        var app = CreateApp(db);

        var appSystem = InsertAppLog(app, now.AddDays(-31), "Authorize");
        var anon = InsertOAuth(now.AddDays(-8));
        var appUser = InsertAppLog(app, now.AddDays(-400), "GetResult");
        var verify = InsertVerify(now.AddDays(-400), now.AddDays(-399));
        var logSystem = InsertLog(now.AddDays(-31), 0, "SystemOld");

        // 只移除审计日志表，Log.System/Log.User 会失败；后续通知和验证码桶仍必须继续
        db.Dal.Execute("Drop Table Log");
        var deleted = TrimData(service, now);

        Assert.Equal(4, deleted);
        Assert.False(ExistsAppLog(appSystem.Id));
        Assert.False(ExistsOAuth(anon.Id));
        Assert.False(ExistsAppLog(appUser.Id));
        Assert.False(ExistsVerify(verify.Id));
        Assert.NotNull(logSystem);
    }
    #endregion

    #region 备份时间解析
    [Theory(DisplayName = "保留期文件名解析_兼容zip库文件与journal附属文件")]
    [InlineData("Cube_20261210000005.zip", 2026, 12, 10)]
    [InlineData("Cube_20261210000005.db", 2026, 12, 10)]
    [InlineData("Cube_20260731000004.db-shm", 2026, 7, 31)]
    [InlineData("Log_20261209021833.zip", 2026, 12, 9)]
    public void GetBackupTime_ParsesNameSuffix(String fileName, Int32 year, Int32 month, Int32 day)
    {
        var dt = DataRetentionService.GetBackupTime(fileName, new DateTime(2026, 1, 1, 8, 0, 0));

        Assert.Equal(new DateTime(year, month, day), dt.Date);
    }

    [Fact(DisplayName = "保留期文件名解析_无时间后缀时退回文件写入时间")]
    public void GetBackupTime_FallsBackToWriteTime()
    {
        var fallback = new DateTime(2026, 3, 4, 5, 6, 7);

        Assert.Equal(fallback, DataRetentionService.GetBackupTime("download-1234abcd", fallback));
    }
    #endregion
}
