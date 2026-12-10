using System.ComponentModel;
using System.Diagnostics;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Threading;
using XCode.DataAccessLayer;

namespace NewLife.Cube.Jobs;

/// <summary>备份数据库服务</summary>
public class BackupDbService
{
    /// <summary>初始化默认作业</summary>
    public static void Init()
    {
        // 传统简单的定时作业
        CronJob.Add(null, BackupDb, "5 0 0 * * ? *", false);
    }

    /// <summary>备份数据库</summary>
    /// <param name="connNames">连接名列表，多个用逗号或分号隔开</param>
    [DisplayName("备份数据库")]
    [Description("参数是连接名connName，多个逗号隔开。仅支持SQLite")]
    public static void BackupDb(String connNames)
    {
        // 定时器状态挂的是MyJob，取出CronJob用于写作业日志
        var job = (TimerX.Current?.State as MyJob)?.Job;
        foreach (var name in connNames.Split(",", ";"))
        {
            if (name.IsNullOrEmpty() || !DAL.ConnStrs.ContainsKey(name)) continue;

            XTrace.WriteLine(L.TLog("Back up database on [{0}]", name));

            var sw = Stopwatch.StartNew();
            var success = false;
            String target;
            try
            {
                target = BackupOne(name, ref success);
            }
            catch (Exception ex)
            {
                XTrace.WriteLine(L.TLog("Failed to back up database: {0}", ex.Message));
                WriteLog(job, L.TLog("Failed to back up database {0}, {1}", name, ex.Message), false);
                continue;
            }

            if (success)
                WriteLog(job, L.TLog("Backed up database {0} to {1} in {2}", name, target, sw.Elapsed), true);
            else
                // 压缩失败不能当成功：裸库文件未压缩就留着，磁盘会被逐日撑满
                WriteLog(job, L.TLog("Backed up database {0} to {1} but failed to compress it in {2}", name, target, sw.Elapsed), false);
        }
    }

    /// <summary>备份单个数据库并尽量压缩为zip</summary>
    /// <param name="name">连接名</param>
    /// <param name="success">是否成功；压缩失败时为 false，但仍返回备份文件路径</param>
    /// <returns>备份产物路径，可能是zip或未压缩的备份文件</returns>
    private static String BackupOne(String name, ref Boolean success)
    {
        var dal = DAL.Create(name);
        var bak = dal.Db.CreateMetaData().BackupDatabase();

        // 备份结果已经是zip，无需再压缩
        if (BackupHelper.IsCompressedBackup(bak))
        {
            success = true;
            return bak as String;
        }

        // SQLite备份文件多做一步收缩回收空间（WAL checkpoint + VACUUM，仅对.db文件有效）
        if (bak is String bakFile && !bakFile.IsNullOrEmpty())
            BackupHelper.CompactBackupFile(bakFile);

        // 压缩备份文件为zip
        var file = BackupHelper.GetBackupFile(bak);
        if (file == null) return bak as String;

        var rs = BackupHelper.CompressBackupFile(file);
        success = !rs.IsNullOrEmpty();

        // 压缩失败不能当成功：裸库文件未压缩就留着，磁盘会被逐日撑满
        return success ? rs : file;
    }

    private static void WriteLog(CronJob job, String message, Boolean success)
    {
        if (job == null) return;

        try
        {
            job.WriteLog(nameof(BackupDb), success, message);
        }
        catch (Exception ex)
        {
            // 写日志失败不能拖垮整轮备份
            XTrace.WriteLine(L.TLog("Failed to write job log: {0}", ex.Message));
        }
    }
}
