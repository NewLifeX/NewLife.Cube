using System;
using System.IO;
using System.IO.Compression;
using NewLife.Cube.Jobs;
using XCode.DataAccessLayer;
using Xunit;

namespace XUnitTest;

/// <summary>备份辅助类单测。覆盖备份结果判定、路径提取、压缩与 SQLite 收缩的边界</summary>
public class BackupHelperTests : IDisposable
{
    private readonly String _dir;

    public BackupHelperTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "cube-backup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }
        catch { }
    }

    private String CreateFile(String name, String? content = null)
    {
        var file = Path.Combine(_dir, name);
        File.WriteAllText(file, content ?? "backup-content");
        return file;
    }

    private static String CreateWalDatabase(String dbFile, String connName)
    {
        DAL.AddConnStr(connName, $"Data Source={dbFile};provider=sqlite", null, "SQLite");
        var dal = DAL.Create(connName);
        dal.Execute("Create Table BackupSample (Id Integer Primary Key, Name Text)");
        dal.Execute("Insert Into BackupSample (Id, Name) Values (1, 'wal-data')");

        return connName;
    }

    private static void ReleaseDatabase(String connName)
    {
        try
        {
            // SQLite 适配器销毁时会清空驱动连接池，释放备份文件句柄
            DAL.Create(connName).Db.Dispose();
        }
        catch { }

        DAL.ConnStrs?.TryRemove(connName, out _);
    }

    [Fact(DisplayName = "备份结果判定：仅存在且以 .zip 结尾的字符串算已压缩")]
    public void IsCompressedBackup_Variants()
    {
        var zip = CreateFile("db.zip");
        var upper = CreateFile("db2.ZIP");
        var bak = CreateFile("db.bak");

        Assert.False(BackupHelper.IsCompressedBackup(null));
        Assert.False(BackupHelper.IsCompressedBackup(123));
        Assert.False(BackupHelper.IsCompressedBackup(Path.Combine(_dir, "missing.zip")));
        Assert.False(BackupHelper.IsCompressedBackup(bak));
        Assert.True(BackupHelper.IsCompressedBackup(zip));
        // 扩展名判定忽略大小写；用真实存在的大写扩展名文件验证，兼容 Linux 大小写敏感路径
        Assert.True(BackupHelper.IsCompressedBackup(upper));
    }

    [Fact(DisplayName = "获取备份文件路径：空值与不存在的文件返回 null")]
    public void GetBackupFile_Variants()
    {
        var file = CreateFile("db.bak");

        Assert.Null(BackupHelper.GetBackupFile(null));
        Assert.Null(BackupHelper.GetBackupFile(""));
        Assert.Null(BackupHelper.GetBackupFile(Path.Combine(_dir, "missing.bak")));
        Assert.Null(BackupHelper.GetBackupFile(123));
        Assert.Equal(file, BackupHelper.GetBackupFile(file));
    }

    [Fact(DisplayName = "压缩备份：生成 zip 并删除原文件及 SQLite 旁路文件")]
    public void CompressBackupFile_CreatesZipAndRemovesSource()
    {
        var file = CreateFile("cube.db", "payload");
        File.WriteAllText(file + "-wal", "old-wal");
        File.WriteAllText(file + "-shm", "old-shm");
        File.WriteAllText(file + "-journal", "old-journal");

        var zip = BackupHelper.CompressBackupFile(file);

        Assert.NotNull(zip);
        Assert.Equal(Path.ChangeExtension(file, ".zip"), zip);
        Assert.True(File.Exists(zip));
        Assert.False(File.Exists(file));
        Assert.False(File.Exists(file + "-wal"));
        Assert.False(File.Exists(file + "-shm"));
        Assert.False(File.Exists(file + "-journal"));

        using var archive = ZipFile.OpenRead(zip!);
        Assert.Single(archive.Entries);
    }

    [Fact(DisplayName = "压缩备份：已是 zip 原样返回，文件不存在返回 null")]
    public void CompressBackupFile_EdgeCases()
    {
        var zip = CreateFile("cube.zip", "already-zip");

        Assert.Equal(zip, BackupHelper.CompressBackupFile(zip));
        Assert.Null(BackupHelper.CompressBackupFile(Path.Combine(_dir, "missing.db")));
        Assert.Null(BackupHelper.CompressBackupFile(""));
    }

    [Fact(DisplayName = "SQLite 收缩：非 db 与不存在的文件直接跳过且不抛异常")]
    public void CompactBackupFile_SkipsNonDatabase()
    {
        var txt = CreateFile("note.txt", "hello");

        Assert.False(BackupHelper.CompactBackupFile(txt));
        Assert.False(BackupHelper.CompactBackupFile(Path.Combine(_dir, "missing.db")));
        Assert.False(BackupHelper.CompactBackupFile(""));
    }

    [Fact(DisplayName = "SQLite 收缩：WAL 数据库收缩后不残留 wal/shm 且数据完整")]
    public void CompactBackupFile_WalDatabase_RemovesSidecarsAndKeepsData()
    {
        var dbFile = Path.Combine(_dir, "snapshot.db");
        var connName = "bak_wal_" + Guid.NewGuid().ToString("N");
        try
        {
            CreateWalDatabase(dbFile, connName);
            ReleaseDatabase(connName);

            // 关闭连接后 WAL 已合并，但文件头仍保留 WAL 模式标记
            Assert.Equal(2, File.ReadAllBytes(dbFile)[18]);
            Assert.Equal(2, File.ReadAllBytes(dbFile)[19]);

            Assert.True(BackupHelper.CompactBackupFile(dbFile));

            Assert.True(File.Exists(dbFile));
            Assert.False(File.Exists(dbFile + "-wal"));
            Assert.False(File.Exists(dbFile + "-shm"));
            Assert.Equal(1, File.ReadAllBytes(dbFile)[18]);
            Assert.Equal(1, File.ReadAllBytes(dbFile)[19]);

            var readName = "bak_wal_read_" + Guid.NewGuid().ToString("N");
            try
            {
                DAL.AddConnStr(readName, $"Data Source={dbFile};provider=sqlite", null, "SQLite");
                Assert.Equal("wal-data", DAL.Create(readName).ExecuteScalar<String>("Select Name From BackupSample Where Id=1"));
            }
            finally
            {
                ReleaseDatabase(readName);
            }
        }
        finally
        {
            ReleaseDatabase(connName);
        }
    }

    [Fact(DisplayName = "定时备份：WAL 数据库生成单个 zip 且不残留 db/wal/shm")]
    public void BackupDb_WalDatabase_LeavesOnlyZip()
    {
        var backupDir = Path.Combine(_dir, "backup");
        var sourceDir = Path.Combine(_dir, "source");
        Directory.CreateDirectory(backupDir);
        Directory.CreateDirectory(sourceDir);

        var oldBackupPath = NewLife.Setting.Current.BackupPath;
        var dbFile = Path.Combine(sourceDir, "BackupSample.db");
        var connName = "bak_job_" + Guid.NewGuid().ToString("N");
        try
        {
            NewLife.Setting.Current.BackupPath = backupDir;
            CreateWalDatabase(dbFile, connName);

            BackupDbService.BackupDb(connName);

            var zip = Assert.Single(Directory.GetFiles(backupDir, "*.zip"));
            Assert.Empty(Directory.GetFiles(backupDir, "*.db"));
            Assert.Empty(Directory.GetFiles(backupDir, "*.db-wal"));
            Assert.Empty(Directory.GetFiles(backupDir, "*.db-shm"));
            using var archive = ZipFile.OpenRead(zip);
            var entry = Assert.Single(archive.Entries);
            Assert.EndsWith(".db", entry.Name, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            NewLife.Setting.Current.BackupPath = oldBackupPath;
            ReleaseDatabase(connName);
        }
    }

    [Fact(DisplayName = "磁盘空间查询：有效路径返回正数，无效路径不抛异常")]
    public void GetFreeSpace_Variants()
    {
        var file = CreateFile("cube.db", "payload");

        Assert.True(BackupHelper.GetFreeSpace(file) > 0);
        Assert.Equal(0, BackupHelper.GetFreeSpace(""));
    }
}
