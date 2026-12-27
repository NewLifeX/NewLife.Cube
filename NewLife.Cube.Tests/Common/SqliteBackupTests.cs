using System;
using System.IO;
using System.IO.Compression;
using Microsoft.Data.Sqlite;
using NewLife.Cube.Jobs;
using XCode.DataAccessLayer;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>SQLite 定时备份测试。覆盖 Microsoft.Data.Sqlite 连接池下 WAL 备份文件的收缩与压缩</summary>
public class SqliteBackupTests : IDisposable
{
    private readonly String _dir;

    /// <summary>实例化，创建独立临时目录</summary>
    public SqliteBackupTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "cube-sqlite-backup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    /// <summary>清理临时目录</summary>
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }
        catch { }
    }

    [Fact(DisplayName = "定时备份：Microsoft.Data.Sqlite 的 WAL 数据库只留下一个可读取的 zip")]
    public void BackupDb_MicrosoftSqlite_WalDatabase_LeavesOnlyZip()
    {
        var backupDir = Path.Combine(_dir, "backup");
        var sourceDir = Path.Combine(_dir, "source");
        var extractDir = Path.Combine(_dir, "extract");
        Directory.CreateDirectory(backupDir);
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(extractDir);

        var oldBackupPath = NewLife.Setting.Current.BackupPath;
        var sourceFile = Path.Combine(sourceDir, "BackupSample.db");
        var connName = "bak_ms_" + Guid.NewGuid().ToString("N");
        try
        {
            NewLife.Setting.Current.BackupPath = backupDir;

            using (var conn = new SqliteConnection($"Data Source={sourceFile};Pooling=False"))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    PRAGMA journal_mode=WAL;
                    Create Table BackupSample (Id Integer Primary Key, Name Text);
                    Insert Into BackupSample (Id, Name) Values (1, 'wal-data');
                    """;
                cmd.ExecuteNonQuery();
                Assert.True(File.Exists(sourceFile + "-wal"));

                DAL.AddConnStr(connName, $"Data Source={sourceFile};provider=sqlite", null, "SQLite");
                BackupDbService.BackupDb(connName);

                var zip = Assert.Single(Directory.GetFiles(backupDir, "*.zip"));
                Assert.Empty(Directory.GetFiles(backupDir, "*.db"));
                Assert.Empty(Directory.GetFiles(backupDir, "*.db-wal"));
                Assert.Empty(Directory.GetFiles(backupDir, "*.db-shm"));

                using var archive = ZipFile.OpenRead(zip);
                var entry = Assert.Single(archive.Entries);
                var extracted = Path.Combine(extractDir, entry.Name);
                entry.ExtractToFile(extracted);

                using var check = new SqliteConnection($"Data Source={extracted};Mode=ReadOnly;Pooling=False");
                check.Open();
                using var query = check.CreateCommand();
                query.CommandText = "Select Name From BackupSample Where Id=1";
                Assert.Equal("wal-data", query.ExecuteScalar());
            }
        }
        finally
        {
            NewLife.Setting.Current.BackupPath = oldBackupPath;
            DAL.ConnStrs?.TryRemove(connName, out _);
            using var poolKey = new SqliteConnection($"Data Source={sourceFile}");
            SqliteConnection.ClearPool(poolKey);
        }
    }
}
