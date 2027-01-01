using NewLife.Cube.DataStudio.Entity;
using NewLife.Security;
using XCode.DataAccessLayer;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊数据库连接解析。自动连接只按名称使用已注册连接；手工连接按需解密并动态注册</summary>
public static class DataStudioConnectionResolver
{
    /// <summary>解析数据连接并返回可用的 DAL 实例</summary>
    /// <param name="database">数据连接元数据</param>
    /// <returns>数据库访问层</returns>
    public static DAL Resolve(StudioDatabase database)
    {
        if (database == null) throw new ArgumentNullException(nameof(database));
        if (!database.Enable) throw new InvalidOperationException(String.Format("Database [{0}] is disabled.", database.Name));
        if (database.Name.IsNullOrEmpty()) throw new InvalidOperationException("Database name is required.");

        // 自动连接只保存名称，若运行环境未注册该连接则明确报错；不使用未受审计的连接串
        if (!DAL.ConnStrs.ContainsKey(database.Name))
        {
            if (!database.IsManual || database.ConnectionString.IsNullOrEmpty())
                throw new InvalidOperationException(String.Format("Database connection [{0}] is not registered.", database.Name));

            var connStr = ProtectedKey.Instance.Unprotect(database.ConnectionString);
            DAL.AddConnStr(database.Name, connStr, null, database.DbType.IsNullOrEmpty() ? null : database.DbType);
        }

        var dal = DAL.Create(database.Name);
        if (dal == null || dal.DbType == DatabaseType.None)
            throw new InvalidOperationException(String.Format("Database connection [{0}] is not available.", database.Name));

        return dal;
    }
}
