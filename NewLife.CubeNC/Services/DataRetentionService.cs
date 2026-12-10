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
    private TimerX _timer;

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
        _timer.TryDispose();

        return Task.CompletedTask;
    }

    private void DoWork(Object state)
    {
        TrimData();
        TrimFile();
    }

    private void TrimData()
    {
        var set = setting;
        if (set.DataRetention <= 0) return;

        // 保留数据的起点
        var time = DateTime.Now.AddDays(-set.DataRetention);

        using var span = tracer?.NewSpan("DataRetention", new { time });
        try
        {
            var rs = OAuthLog.DeleteBefore(time, 10000);
            XTrace.WriteLine(L.TLog("Deleted OAuthLog rows before [{0}]: {1:n0}", time.ToFullString(), rs));

            rs = AppLog.DeleteBefore(time);
            XTrace.WriteLine(L.TLog("Deleted AppLog rows before [{0}]: {1:n0}", time.ToFullString(), rs));

            rs = DeleteLogBefore(time);
            XTrace.WriteLine(L.TLog("Deleted Log rows before [{0}]: {1:n0}", time.ToFullString(), rs));
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
        }
    }

    static Int32 DeleteLogBefore(DateTime date) => XLog.DeleteBefore(date);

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
                    var msg = $"删除[{time.ToFullString()}]之前的备份文件：{fi.FullName}";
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