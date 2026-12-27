using NewLife.Cube.Entity;
using NewLife.Log;
using NewLife.Security;
using NewLife.Threading;
using XCode;
using XCode.Exceptions;
using XCode.Membership;
using XLog = XCode.Membership.Log;

namespace NewLife.Cube.Services;

/// <summary>数据保留服务</summary>
/// <remarks>实例化数据保留服务</remarks>
/// <param name="setting">魔方配置，提供数据保留天数等参数</param>
/// <param name="tracer">链路追踪器</param>
public class DataRetentionService(CubeSetting setting, ITracer tracer) : IHostedService
{
    private const Int32 BatchSize = 1000;
    private const Int32 MaxRowsPerBucket = 10000;
    private TimerX _timer;
    private readonly CancellationTokenSource _stop = new();
    private Int32 _running;

    /// <summary>
    /// 开始
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>启动定时器后立即完成的异步任务</returns>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new TimerX(DoWork, null, DateTime.Today.AddMinutes(Rand.Next(60)), 3600 * 1000) { Async = true };

        // 临时来一次
        TimerX.Delay(DoWork, 10_000);

        return Task.CompletedTask;
    }

    /// <summary>
    /// 停止
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>释放定时器后完成的异步任务</returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _stop.Cancel();
        _timer.TryDispose();

        return Task.CompletedTask;
    }

    private void DoWork(Object state)
    {
        if (_stop.IsCancellationRequested) return;
        if (Interlocked.Exchange(ref _running, 1) != 0) return;

        try
        {
            TrimDataCore(DateTime.Now, _stop.Token, BatchSize, MaxRowsPerBucket);
            TrimFile();
        }
        finally
        {
            Interlocked.Exchange(ref _running, 0);
        }
    }

    private Int32 TrimDataCore(DateTime now, CancellationToken cancellationToken, Int32 batchSize, Int32 maxRowsPerBucket)
    {
        if (batchSize <= 0) batchSize = BatchSize;
        if (maxRowsPerBucket <= 0) maxRowsPerBucket = MaxRowsPerBucket;

        using var span = tracer?.NewSpan("DataRetention", new { now, batchSize, maxRowsPerBucket });
        var total = 0;

        // 系统日志：无用户关联的应用日志、审计日志
        if (setting.DataRetention > 0)
        {
            var cutoff = now.AddDays(-setting.DataRetention);
            total += TrimBucket("AppLog.System", cutoff, batchSize, maxRowsPerBucket, AppLog.DeleteSystemBefore, cancellationToken);
            total += TrimBucket("Log.System", cutoff, batchSize, maxRowsPerBucket, DeleteLogSystemBefore, cancellationToken);
        }

        // 无用户的 OAuth 外部访问日志，单独采用更短的保留时间
        if (setting.OAuthLogRetention > 0)
        {
            var cutoff = now.AddDays(-setting.OAuthLogRetention);
            total += TrimBucket("OAuthLog.Anonymous", cutoff, batchSize, maxRowsPerBucket, OAuthLog.DeleteAnonymousBefore, cancellationToken);
        }

        // 用户相关日志和业务记录共用较长保留期
        if (setting.UserDataRetention > 0)
        {
            var cutoff = now.AddDays(-setting.UserDataRetention);
            total += TrimBucket("OAuthLog.User", cutoff, batchSize, maxRowsPerBucket, OAuthLog.DeleteUserBefore, cancellationToken);
            total += TrimBucket("AppLog.User", cutoff, batchSize, maxRowsPerBucket, AppLog.DeleteUserBefore, cancellationToken);
            total += TrimBucket("Log.User", cutoff, batchSize, maxRowsPerBucket, DeleteLogUserBefore, cancellationToken);
            total += TrimBucket("NotificationRecord", cutoff, batchSize, maxRowsPerBucket, NotificationRecord.DeleteClosedBefore, cancellationToken);
            total += TrimBucket("VerifyCodeRecord", cutoff, batchSize, maxRowsPerBucket, (date, rows) => VerifyCodeRecord.DeleteExpiredBefore(date, now, rows), cancellationToken);
            total += TrimBucket("UserToken", cutoff, batchSize, maxRowsPerBucket, UserToken.DeleteRetiredBefore, cancellationToken);
        }

        return total;
    }

#pragma warning disable XC0001 // 保持对当前 XCode NuGet 包的编译兼容，清理条件集中在数据保留服务内
    private static Int32 DeleteLogSystemBefore(DateTime date, Int32 maximumRows) => DeleteLogBefore(date, false, maximumRows);

    private static Int32 DeleteLogUserBefore(DateTime date, Int32 maximumRows) => DeleteLogBefore(date, true, maximumRows);

    private static Int32 DeleteLogBefore(DateTime date, Boolean userRelated, Int32 maximumRows)
    {
        var snow = XLog.Meta.Factory.Snow;
        Expression exp = snow != null ? XLog._.Id < snow.GetId(date) : XLog._.CreateTime < date;
        exp &= userRelated ? XLog._.CreateUserId > 0 : XLog._.CreateUserId <= 0;

        using var scope = EntityFilterScope.SuppressAll();
        return XLog.Delete(exp, maximumRows);
    }
#pragma warning restore XC0001

    private Int32 TrimBucket(String bucket, DateTime cutoff, Int32 batchSize, Int32 maxRows, Func<DateTime, Int32, Int32> delete, CancellationToken cancellationToken)
    {
        var total = 0;
        using var span = tracer?.NewSpan("DataRetention." + bucket, new { cutoff, batchSize, maxRows });

        try
        {
            while (total < maxRows && !cancellationToken.IsCancellationRequested)
            {
                var limit = Math.Min(batchSize, maxRows - total);
                var rows = delete(cutoff, limit);
                if (rows <= 0) break;

                total += rows;
                if (rows < limit) break;

                if (total < maxRows && !cancellationToken.IsCancellationRequested)
                {
                    var interval = XCodeSetting.Current.BatchInterval;
                    if (interval > 0 && cancellationToken.WaitHandle.WaitOne(interval)) break;
                }
            }

            if (total >= maxRows)
                XTrace.WriteLine(L.TLog("DataRetention {0}: deleted {1:n0} rows before [{2}], budget {3:n0} (capped)", bucket, total, cutoff.ToFullString(), maxRows));
            else
                XTrace.WriteLine(L.TLog("DataRetention {0}: deleted {1:n0} rows before [{2}], budget {3:n0}", bucket, total, cutoff.ToFullString(), maxRows));
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            XTrace.WriteLine(L.TLog("DataRetention {0}: failed after deleting {1:n0} rows: {2}", bucket, total, ex.Message));
            XTrace.WriteException(ex);
        }

        return total;
    }

    private void TrimFile()
    {
        var set = setting;
        if (set.FileRetention <= 0) return;

        var di = NewLife.Setting.Current.BackupPath.AsDirectory();
        if (!di.Exists) return;

        // 小于该大小的文件将不会被删除，即使超过保留时间
        var minSize = set.FileRetentionSize * 1024;

        // 保留数据的起点
        var time = DateTime.Now.AddDays(-set.FileRetention);

        using var span = tracer?.NewSpan("FileRetention", new { time });
        try
        {
            // 递归扫描：下载残留子目录与旧版本套娃目录里的备份同样要清理
            foreach (var fi in di.GetAllFiles("*.*", true))
            {
                if (minSize > 0 && fi.Length < minSize) continue;

                // 文件时间取文件名时间后缀，兼容 名称_时间.zip 与 名称_yyyyMMddHHmmss.db-journal；取不到时按最后写入时间
                var dt = GetBackupTime(fi.Name, fi.LastWriteTime);
                if (dt < time)
                {
                    var msg = L.TLog("Deleting backup file dated before [{0}]: {1}", time.ToFullString(), fi.FullName);
                    XTrace.WriteLine(msg);
                    LogProvider.Provider?.WriteLog("FileRetention", "Delete", true, msg);

                    try
                    {
                        fi.Delete();
                    }
                    catch (Exception ex)
                    {
                        XTrace.WriteLine(ex.Message);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
        }
    }

    /// <summary>从备份文件名解析备份时间，解析失败时退回文件最后写入时间</summary>
    /// <param name="name">文件名，如 Cube_20261210000005.zip、Cube_20261210000005.db-journal</param>
    /// <param name="lastWriteTime">文件最后写入时间</param>
    /// <returns>备份时间</returns>
    public static DateTime GetBackupTime(String name, DateTime lastWriteTime)
    {
        var p = name.LastIndexOf('_');
        if (p > 0)
        {
            var p2 = name.IndexOf('.', p);
            if (p2 < 0) p2 = name.Length;

            // 兼容带毫秒的 20261210000005123 与不带毫秒的 20261210000005
            var part = name.Substring(p + 1, p2 - p - 1);
            if (part.Length >= 14)
            {
                var dt = part.ToDateTime();
                if (dt.Year > 2000) return dt;
            }
        }

        return lastWriteTime;
    }
}