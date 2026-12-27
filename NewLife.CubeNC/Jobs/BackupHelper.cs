using System.Data.Common;
using System.IO.Compression;
using System.Reflection;
using NewLife.Log;
using XCode.DataAccessLayer;

namespace NewLife.Cube.Jobs;

/// <summary>备份辅助类</summary>
public static class BackupHelper
{
    private static readonly String[] _sqliteSidecarSuffixes = ["-wal", "-shm", "-journal"];

    /// <summary>判断备份结果是否为已压缩的zip文件</summary>
    /// <param name="bak">备份方法返回的结果</param>
    /// <returns>备份结果为存在的 zip 文件时返回 true</returns>
    public static Boolean IsCompressedBackup(Object bak)
    {
        if (bak == null) return false;
        if (bak is not String file) return false;

        return file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(file);
    }

    /// <summary>获取备份文件路径。备份结果不是zip且文件存在时返回路径</summary>
    /// <param name="bak">备份方法返回的结果</param>
    /// <returns>文件路径，null表示无需处理</returns>
    public static String GetBackupFile(Object bak)
    {
        if (bak == null) return null;
        if (bak is not String file) return null;
        if (file.IsNullOrEmpty()) return null;
        if (!File.Exists(file)) return null;

        return file;
    }

    /// <summary>对SQLite备份文件执行WAL checkpoint和VACUUM，回收空闲页，减小文件体积</summary>
    /// <remarks>
    /// 备份后的 SQLite 文件可能附带 WAL 日志，且存在空闲页导致体积偏大。
    /// 本方法依次执行：
    /// 1. 释放备份库连接池中可能遗留的连接
    /// 2. PRAGMA wal_checkpoint(TRUNCATE) — 将 WAL 合并到主库并截断
    /// 3. PRAGMA journal_mode=DELETE — 切回单文件日志模式，使备份不再依赖 WAL/SHM
    /// 4. VACUUM — 重建数据库文件，回收空闲页，减小文件体积
    /// 磁盘剩余空间不足时跳过 VACUUM：VACUUM 需要约等于库文件大小的临时空间，空间不足只会把库写坏。
    /// </remarks>
    /// <param name="bakFile">备份的数据库文件路径</param>
    /// <returns>是否执行成功；跳过或失败返回 false（失败不影响后续压缩）</returns>
    public static Boolean CompactBackupFile(String bakFile)
    {
        if (bakFile.IsNullOrEmpty() || !File.Exists(bakFile)) return false;
        if (!bakFile.EndsWith(".db", StringComparison.OrdinalIgnoreCase)) return false;

        var tempName = "__wal_" + Guid.NewGuid().ToString("N");
        var switched = false;
        try
        {
            // 取得备份文件对应的 SQLite 驱动工厂。这里不通过 DAL 打开连接，避免 XCode 再次启用 WAL 和连接池
            DAL.AddConnStr(tempName, "Data Source=" + bakFile, null, "SQLite");
            var bakDal = DAL.Create(tempName);
            var factory = bakDal.Db.Factory;

            // XCode 备份目标连接可能还在连接池里，只清备份文件对应的连接池，避免影响其他数据库连接
            ClearPool(factory, bakFile);

            using var conn = factory.CreateConnection()!;
            conn.ConnectionString = "Data Source=" + bakFile + ";Pooling=False";
            conn.Open();

            // 在线备份得到的文件可能继承源库的 WAL 模式，先合并日志再切回单文件模式
            ExecuteNonQuery(conn, "PRAGMA wal_checkpoint(TRUNCATE)");
            var mode = Convert.ToString(ExecuteScalar(conn, "PRAGMA journal_mode=DELETE"));
            if (!String.Equals(mode, "delete", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(L.TLog("Failed to switch backup file {0} to rollback journal mode, current mode: {1}", bakFile, mode));
            switched = true;

            // VACUUM 需要与库文件相当的临时空间，空间不足时跳过，避免把备份写坏
            var need = new FileInfo(bakFile).Length + 64L * 1024 * 1024;
            var free = GetFreeSpace(bakFile);
            if (free > 0 && free < need)
            {
                XTrace.WriteLine(L.TLog("Skip VACUUM for backup file {0}: only {1:n0} bytes free, need {2:n0}", bakFile, free, need));
                return false;
            }

            // VACUUM 重建数据库，回收空闲页，减小文件体积
            ExecuteNonQuery(conn, "VACUUM");

            return true;
        }
        catch (Exception ex)
        {
            XTrace.WriteLine(L.TLog("Failed to compress backup file: {0}", ex.Message));
            return false;
        }
        finally
        {
            // 用完清理临时连接名
            DAL.ConnStrs?.TryRemove(tempName, out _);

            // 只有确认已切回单文件日志模式后才清理旁路文件；仍被其他连接使用的 WAL 不能删除
            if (switched) DeleteSqliteSidecars(bakFile);
        }
    }

    private static void ClearPool(DbProviderFactory factory, String dbFile)
    {
        try
        {
            using var conn = factory.CreateConnection()!;
            conn.ConnectionString = "Data Source=" + dbFile;

            var type = conn.GetType();
            var method = type.GetMethod("ClearPool", BindingFlags.Public | BindingFlags.Static, null, new[] { type }, null);
            method?.Invoke(null, new Object[] { conn });
        }
        catch (ObjectDisposedException) { }
        catch (Exception ex)
        {
            XTrace.WriteLine(L.TLog("Failed to clear SQLite connection pool for {0}: {1}", dbFile, ex.Message));
        }
    }

    private static void ExecuteNonQuery(DbConnection conn, String sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static Object ExecuteScalar(DbConnection conn, String sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        return cmd.ExecuteScalar();
    }

    private static void DeleteSqliteSidecars(String dbFile)
    {
        if (dbFile.IsNullOrEmpty()) return;

        foreach (var suffix in _sqliteSidecarSuffixes)
        {
            var sidecar = dbFile + suffix;
            try
            {
                if (File.Exists(sidecar)) File.Delete(sidecar);
            }
            catch (Exception ex)
            {
                XTrace.WriteLine(L.TLog("Failed to delete SQLite sidecar {0}: {1}", sidecar, ex.Message));
            }
        }
    }

    /// <summary>获取指定文件所在磁盘的可用空间，取不到时返回 0</summary>
    /// <param name="path">文件路径</param>
    /// <returns>可用字节数</returns>
    public static Int64 GetFreeSpace(String path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            if (root.IsNullOrEmpty()) return 0;

            return new DriveInfo(root).AvailableFreeSpace;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>压缩备份文件为Zip。压缩成功后删除原始文件</summary>
    /// <remarks>
    /// 备份临时文件通常与数据库同盘，长驻服务持续写日志时磁盘空间会不断收紧，
    /// 压缩前先确认能容纳 zip，空间不足直接报错，避免留下半截 zip 和原文件双份占用把磁盘撑满。
    /// </remarks>
    /// <param name="bakFile">备份文件路径</param>
    /// <returns>压缩后的zip文件路径，压缩失败返回null</returns>
    public static String CompressBackupFile(String bakFile)
    {
        if (bakFile.IsNullOrEmpty() || !File.Exists(bakFile)) return null;
        if (bakFile.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return bakFile;

        var zipFile = Path.ChangeExtension(bakFile, ".zip");
        var zipCreated = false;
        try
        {
            var fi0 = new FileInfo(bakFile);
            var free = GetFreeSpace(bakFile);
            if (free > 0 && free < fi0.Length)
                XTrace.WriteLine(L.TLog("Compress backup file {0}: only {1:n0} bytes free, zip needs up to {2:n0} bytes", bakFile, free, fi0.Length));

            var fi = new FileInfo(bakFile);
            XTrace.WriteLine(L.TLog("Start compressing backup file {0}, size {1:n0} bytes", bakFile, fi.Length));

            // 如果已存在同名zip，先删除
            if (File.Exists(zipFile)) File.Delete(zipFile);

            // 创建zip包，把备份文件添加进去
            using (var archive = ZipFile.Open(zipFile, ZipArchiveMode.Create))
            {
                zipCreated = true;
                archive.CreateEntryFromFile(bakFile, fi.Name, CompressionLevel.Optimal);
            }

            var fi2 = new FileInfo(zipFile);
            XTrace.WriteLine(L.TLog("Backup compressed: {0}, size {1:n0} bytes, ratio {2:P1}",
                zipFile, fi2.Length, (Double)fi2.Length / fi.Length));

            // 压缩成功后删除原始文件
            File.Delete(bakFile);
            DeleteSqliteSidecars(bakFile);

            return zipFile;
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);

            // 半截 zip 不能留给下次备份或清理程序误当成可用备份
            if (zipCreated)
            {
                try
                {
                    if (File.Exists(zipFile)) File.Delete(zipFile);
                }
                catch (Exception deleteEx)
                {
                    XTrace.WriteLine(L.TLog("Failed to delete incomplete backup archive {0}: {1}", zipFile, deleteEx.Message));
                }
            }

            return null;
        }
    }
}
