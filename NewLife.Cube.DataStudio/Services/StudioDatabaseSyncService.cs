using Microsoft.Extensions.Hosting;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Log;
using XCode.DataAccessLayer;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>启动时把 DAL 已注册连接同步到 StudioDatabase。只保存连接名，不保存连接字符串。</summary>
/// <remarks>
/// 手工连接（<see cref="StudioDatabase.IsManual"/>）不会被自动同步覆盖或删除；
/// 手工连接字符串只在使用时通过 <see cref="DAL.AddConnStr"/> 动态注册。
/// </remarks>
public class StudioDatabaseSyncService : IHostedService
{
    /// <summary>启动时同步连接名</summary>
    /// <param name="cancellationToken"></param>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            Sync();
            DataStudioMenuService.TrySyncAll();
        }
        catch (Exception ex)
        {
            // 首次启动时数据表尚未创建等场景不应阻断整个站点
            XTrace.WriteLine("[DataStudio] Sync databases failed: {0}", ex.GetTrue().Message);
        }

        return Task.CompletedTask;
    }

    /// <summary>停止服务</summary>
    /// <param name="cancellationToken"></param>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>把 DAL 已注册连接的连接名同步到数据连接表</summary>
    /// <returns>新增的连接数</returns>
    public static Int32 Sync()
    {
        var names = DAL.ConnStrs?.Keys;
        if (names == null || names.Count == 0) return 0;

        var existing = StudioDatabase.FindAll();
        var map = new Dictionary<String, StudioDatabase>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in existing)
        {
            if (!item.Name.IsNullOrEmpty()) map[item.Name] = item;
        }

        var added = 0;
        foreach (var name in names)
        {
            if (name.IsNullOrEmpty()) continue;

            if (map.TryGetValue(name, out var existed))
            {
                // 历史自动连接缺少数据库类型时补齐，便于连接卡片展示；手工连接保持人工配置
                if (!existed.IsManual && existed.DbType.IsNullOrEmpty())
                {
                    var dbType = ResolveDbType(name);
                    if (!dbType.IsNullOrEmpty())
                    {
                        existed.DbType = dbType;
                        existed.Update();
                    }
                }
                continue;
            }

            var entity = new StudioDatabase
            {
                Name = name,
                DisplayName = name,
                IsManual = false,
                DbType = ResolveDbType(name),
                Enable = true,
            };
            if (entity.Insert() > 0) added++;
        }

        return added;
    }

    private static String? ResolveDbType(String name)
    {
        try
        {
            var dbType = DAL.Create(name)?.DbType ?? DatabaseType.None;
            return dbType == DatabaseType.None ? null : dbType.ToString();
        }
        catch
        {
            return null;
        }
    }
}
