using Microsoft.Extensions.Hosting;
using NewLife.Cube.Entity;
using NewLife.Cube.Web;
using NewLife.Log;
using NewLife.Threading;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Services;

/// <summary>用户在线服务</summary>
/// <remarks>
/// 维护在线会话 UserOnline、用户表的 Online 标记、在线统计与定时清理。
/// 用户列表只读 User.Online；UserOnline 只用于在线会话维护和低频校准。
/// </remarks>
/// <param name="tracer">追踪器</param>
public class OnlineService(ITracer tracer) : IHostedService
{
    #region 生命周期
    private const Int32 ClearInterval = 60 * 1000;
    private const Int32 RepairStartupDelay = 10 * 1000;
    private const Int32 RepairInterval = 60 * 60 * 1000;
    private const Int32 TokenCleanupInterval = 10 * 60 * 1000;
    private const Int32 MaxExpiredTokensPerRun = 10000;

    private TimerX _timer;
    private TimerX _repairTimer;
    private TimerX _tokenTimer;
    private Int32 _onlines;
    private Int32 _lastOnlineTotal;

    /// <summary>启动定时任务</summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns></returns>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        StartTimer();

        return Task.CompletedTask;
    }

    /// <summary>停止定时任务</summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns></returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer.TryDispose();
        _repairTimer.TryDispose();
        _tokenTimer.TryDispose();

        return Task.CompletedTask;
    }

    private void StartTimer()
    {
        if (_timer != null) return;

        lock (this)
        {
            if (_timer != null) return;

            //!!! 临时关闭OnlineTime累加字段
            User.Meta.Factory.AdditionalFields.Remove("OnlineTime");

            _timer = new TimerX(DoWork, null, 1000, ClearInterval) { Async = true };
            _repairTimer = new TimerX(s => RepairOnlineState(), null, RepairStartupDelay, RepairInterval) { Async = true };
            _tokenTimer = new TimerX(s => DisableExpiredTokens(), null, RepairStartupDelay, TokenCleanupInterval) { Async = true };
        }
    }

    private void DoWork(Object state)
    {
        try
        {
            ClearExpire();
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        try
        {
            DoStat(null);
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }
    }
    #endregion

    #region 令牌清理
    /// <summary>停用已经过期的用户令牌。独立于在线会话清理，不受在线人数和在线统计开关影响</summary>
    /// <param name="batchSize">每批处理的令牌数</param>
    /// <returns>本次停用的令牌数</returns>
    public Int32 DisableExpiredTokens(Int32 batchSize = 1000)
    {
        using var span = tracer?.NewSpan("DisableExpiredUserTokens");
        try
        {
            var count = UserToken.DisableExpired(DateTime.Now, batchSize, MaxExpiredTokensPerRun);
            span?.Value = count;
            if (count > 0) XTrace.WriteLine("Disabled {0} expired user tokens", count);

            return count;
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            XTrace.WriteException(ex);
            return 0;
        }
    }
    #endregion

    #region 用户在线
    /// <summary>设置会话状态</summary>
    /// <returns></returns>
    public UserOnline SetStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, Int32 userid = 0, String name = null, String ip = null, String refer = null)
        => SetStatus(online, sessionId, deviceId, page, status, userAgent, userid, name, ip, refer, default);

    /// <summary>设置会话状态，并记录客户端应用信息</summary>
    /// <param name="online">在线对象</param>
    /// <param name="sessionId">会话标识</param>
    /// <param name="deviceId">设备标识</param>
    /// <param name="page">页面</param>
    /// <param name="status">状态</param>
    /// <param name="userAgent">客户端UA解析器</param>
    /// <param name="userid">用户编号</param>
    /// <param name="name">用户名称</param>
    /// <param name="ip">IP地址</param>
    /// <param name="refer">外部跳转来源</param>
    /// <param name="client">客户端应用信息</param>
    /// <returns></returns>
    public UserOnline SetStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, Int32 userid, String name, String ip, String refer, AppClient client)
    {
        // 清理过期或注销可能已删除记录，但会话中仍持有旧对象；不能继续更新已不存在的主键
        if (online != null && (online.SessionId != sessionId || UserOnline.FindBySessionId(sessionId)?.Id != online.Id)) online = null;

        // LastError 设计缺陷，非空设计导致无法在插入中忽略
        online ??= UserOnline.GetOrAdd(sessionId, UserOnline.FindBySessionId, k => new UserOnline
        {
            SessionId = k,
            LastError = new DateTime(1970, 1, 2),//MSSql不能使用1973年之前的日期
            CreateIP = ip,
            CreateTime = DateTime.Now
        });
        online.DeviceId = deviceId;
        online.Page = page;

        if (userAgent != null)
        {
            online.Platform = userAgent.Platform;
            online.OS = userAgent.OSorCPU;
            if (userAgent.Device.IsNullOrEmpty() || !userAgent.DeviceBuild.IsNullOrEmpty() && userAgent.DeviceBuild.Contains(userAgent.Device))
                online.Device = userAgent.DeviceBuild;
            else
                online.Device = userAgent.Device;
            online.Brower = userAgent.Brower;
            online.NetType = userAgent.NetType;
        }

        if (!status.IsNullOrEmpty() || online.LastError.AddMinutes(3) < DateTime.Now) online.Status = status;

        online.Times++;
        if (userid > 0)
        {
            online.UserId = userid;
            if (ManageProvider.Provider?.FindByID(userid) is IUser user) MarkOnline(user);
        }
        if (!name.IsNullOrEmpty()) online.Name = name;

        online.Address = ip.IPToAddress();

        // 累加在线时间
        online.UpdateTime = DateTime.Now;
        online.UpdateIP = ip;
        online.OnlineTime = (Int32)(online.UpdateTime - online.CreateTime).TotalSeconds;
        online.TraceId = DefaultSpan.Current?.TraceId;

        // 记录外部跳转来源。仅在为空时写入，站内跳转不清空，保持会话首次外部来源
        if (!refer.IsNullOrEmpty() && online.Referer.IsNullOrEmpty()) online.Referer = refer;

        // 客户端应用信息。请求头缺失时保留历史值，避免同一会话被不同来源覆盖
        if (!client.AppId.IsNullOrEmpty()) online.AppId = client.AppId;
        if (!client.Version.IsNullOrEmpty()) online.AppVersion = client.Version;
        if (!client.Platform.IsNullOrEmpty()) online.AppPlatform = client.Platform;

        online.SaveAsync(5_000);

        if (_onlines == 0 || online.Times <= 1)
            Interlocked.Increment(ref _onlines);

        return online;
    }

    /// <summary>设置网页会话状态</summary>
    /// <returns></returns>
    public UserOnline SetWebStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, IUser user, String ip, String refer = null)
        => SetWebStatus(online, sessionId, deviceId, page, status, userAgent, user, ip, refer, default);

    /// <summary>设置网页会话状态，并记录客户端应用信息</summary>
    /// <param name="online">在线对象</param>
    /// <param name="sessionId">会话标识</param>
    /// <param name="deviceId">设备标识</param>
    /// <param name="page">页面</param>
    /// <param name="status">状态</param>
    /// <param name="userAgent">客户端UA解析器</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">IP地址</param>
    /// <param name="refer">外部跳转来源</param>
    /// <param name="client">客户端应用信息</param>
    /// <returns></returns>
    public UserOnline SetWebStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, IUser user, String ip, String refer, AppClient client)
    {
        if (user == null) return SetStatus(online, sessionId, deviceId, page, status, userAgent, 0, null, ip, refer, client);

        // 根据IP修正用户城市
        if (user is User user2 && (user2.AreaId == 0 || user2.AreaId % 10000 == 0))
        {
            try
            {
                var rs = Area.SearchIP(ip, 2);
                if (rs.Count > 0)
                {
                    user2.AreaId = rs[rs.Count - 1].Id;
                    user2.SaveAsync();
                }
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }

        return SetStatus(online, sessionId, deviceId, page, status, userAgent, user.Id, user + "", ip, refer, client);
    }

    /// <summary>将存在活跃在线会话的用户标记为在线</summary>
    /// <param name="user">用户</param>
    public void MarkOnline(IUser user)
    {
        if (user is not User entity || entity.Online) return;

        // User.Online 是 UserOnline 会话状态的聚合标记，旧登录路径或过期清理可能留下离线脏值。
        // 有活跃会话就回填为在线，详情页与列表随后即可读到真实状态。
        entity.Online = true;
        entity.Update();
    }

    /// <summary>校准用户在线标记</summary>
    /// <remarks>
    /// 只清理 User.Online=true 但已不存在活跃 UserOnline 会话的用户，不参与用户列表读取。
    /// 未开启在线记录时 UserOnline 没有参考意义，直接跳过。
    /// </remarks>
    /// <param name="secTimeout">会话超时时间，默认 20 * 60 秒</param>
    /// <returns>被置为离线的用户数</returns>
    public Int32 RepairOnlineState(Int32 secTimeout = 20 * 60)
    {
        using var span = tracer?.NewSpan("OnlineStateRepair");
        try
        {
            var set = CubeSetting.Current;
            if (set.EnableUserOnline <= 0) return 0;

            var onlineField = User.Meta.Table.FindByName(nameof(User.Online));
            var idField = User.Meta.Table.FindByName(nameof(User.Id));
            if (onlineField is null || idField is null) return 0;

            // 减少Sql日志。DbSession 按线程缓存，Db.ShowSQL 只影响之后新建的会话，必须直接关闭当前线程会话
            var dal = User.Meta.Session.Dal;
            var repaired = 0;
            var lastId = 0;
            const Int32 batchSize = 500;

            using var showSql = dal.Session.SetShowSql(false);
            var cutoff = DateTime.Now.AddSeconds(-secTimeout);
            while (true)
            {
                var exp = new FieldExpression(onlineField, "=", true) & new FieldExpression(idField, ">", lastId);
                var users = User.FindAll(exp, nameof(User.Id), null, 0, batchSize);
                if (users.Count == 0) break;

                lastId = users[users.Count - 1].Id;

                var userIds = users.Select(e => e.Id).ToArray();
                var activeIds = UserOnline.FindOnlineUserIds(userIds, cutoff);

                var stale = new List<User>();
                foreach (var user in users)
                {
                    if (!activeIds.Contains(user.Id)) stale.Add(user);
                }
                if (stale.Count > 0)
                {
                    foreach (var user in stale)
                    {
                        user.Online = false;
                    }
                    stale.Update(false);
                    repaired += stale.Count;
                }

                if (users.Count < batchSize) break;
            }

            if (repaired > 0)
            {
                span?.Value = repaired;
                XTrace.WriteLine(L.TLog("Repaired {0} stale online users", repaired));
            }

            return repaired;
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            XTrace.WriteException(ex);
            return 0;
        }
    }

    /// <summary>删除过期，指定过期时间</summary>
    /// <param name="secTimeout">超时时间，20 * 60秒</param>
    /// <returns></returns>
    public IList<UserOnline> ClearExpire(Int32 secTimeout = 20 * 60)
    {
        // 无在线则不执行
        if (_onlines == 0) return [];

        using var span = tracer?.NewSpan("ClearExpireOnline");

        var set = CubeSetting.Current;

        // 减少Sql日志。DbSession 按线程缓存，Db.ShowSQL 只影响之后新建的会话，必须直接关闭当前线程会话
        var dal = UserOnline.Meta.Session.Dal;
        var memberDal = UserStat.Meta.Session.Dal;
        try
        {
            using var showSql = dal.Session.SetShowSql(false);
            using var showMemberSql = memberDal.Session.SetShowSql(false);

            // 10分钟不活跃将会被删除
            var exp = UserOnline._.UpdateTime < DateTime.Now.AddSeconds(-secTimeout);
            var list = UserOnline.FindAll(exp, null, null, 0, 0);

            // 删除前读取在线总数（Meta.Count 带短缓存，删除后再读可能返回含过期行的旧值导致重复扣减）
            var total0 = UserOnline.Meta.Count;
            list.Delete();

            // 删除后真实在线数 = 删除前总数 - 删除行数
            var total = total0 - list.Count;

            // 在线数变化时，检查是否突破历史纪录（在线新高告警，内部自行判断开关与门槛）
            if (total != _lastOnlineTotal)
            {
                _lastOnlineTotal = total;
                OnlineAlertService.Check(total, DateTime.Now);
            }

            // 设置统计
            UserStat stat = null;
            if (total != _onlines || list.Count > 0)
            {
                if (set.EnableUserStat)
                {
                    stat = UserStat.GetOrAdd(DateTime.Today);
                    if (stat != null)
                    {
                        if (total > stat.MaxOnline) stat.MaxOnline = total;
                    }
                }
            }

            _onlines = total;

            // 设置离线。同一用户可能有多条过期会话，全部删除后仍有剩余会话时不能置为离线
            var users = new Dictionary<Int32, User>();
            foreach (var item in list)
            {
                if (stat != null) stat.OnlineTime += item.OnlineTime;
                if (item.UserId <= 0) continue;

                if (!users.TryGetValue(item.UserId, out var user))
                {
                    user = ManageProvider.Provider?.FindByID(item.UserId) as User;
                    if (user != null) users[item.UserId] = user;
                }
                if (user != null) user.OnlineTime += item.OnlineTime;
            }
            if (users.Count > 0)
            {
                // 删除后查回受影响用户中仍有会话的编号，避免逐用户 Count
                var onlineIds = UserOnline.FindOnlineUserIds(users.Keys);

                foreach (var item in users)
                {
                    var user = item.Value;
                    user.Online = onlineIds.Contains(item.Key);
                    user.Save();
                }
            }
            stat?.Update();

            return list;
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            throw;
        }
    }

    /// <summary>
    /// 注销用户时，更新在线表和统计表
    /// </summary>
    /// <param name="user"></param>
    public static void ClearOnline(User user)
    {
        var set = CubeSetting.Current;

        // 在线表删除
        var olts = UserOnline.FindAllByUserId(user.Id);
        if (olts.Count > 0)
        {
            foreach (var olt in olts)
            {
                user.OnlineTime += olt.OnlineTime;
                olt.Delete();
            }
            if (set.EnableUserStat)
            {
                var stat = UserStat.GetOrAdd(DateTime.Today);
                foreach (var olt in olts)
                {
                    stat.OnlineTime += olt.OnlineTime;
                }
                stat.Update();
            }
        }

        user.Online = false;
        user.SaveAsync();
    }
    #endregion

    #region 用户统计
    private void DoStat(Object state)
    {
        // 无在线则不执行
        if (_onlines == 0) return;

        var set = CubeSetting.Current;
        if (!set.EnableUserStat) return;

        using var span = tracer?.NewSpan("UserStat");

        // 减少Sql日志。DbSession 按线程缓存，Db.ShowSQL 只影响之后新建的会话，必须直接关闭当前线程会话
        var dal = User.Meta.Session.Dal;
        try
        {
            using var showSql = dal.Session.SetShowSql(false);

            var t1 = DateTime.Today.AddDays(-0);
            var t7 = DateTime.Today.AddDays(-7);
            var t30 = DateTime.Today.AddDays(-30);

            var selects = UserStat._.Id.Count();
            selects &= User.BuildStatSelects(t1, t7, t30);

            var list = User.FindAll(null, null, selects, 0, 1);
            if (list.Count > 0)
            {
                var user = list[0];

                var st = UserStat.GetOrAdd(DateTime.Today);
                st.Total = user.Id;
                st.Actives = user["activeT1"].ToInt();
                st.ActivesT7 = user["activeT7"].ToInt();
                st.ActivesT30 = user["activeT30"].ToInt();
                st.News = user["newT1"].ToInt();
                st.NewsT7 = user["newT7"].ToInt();
                st.NewsT30 = user["newT30"].ToInt();

                st.Update();
            }
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            throw;
        }
    }
    #endregion
}
