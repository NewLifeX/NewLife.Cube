using System.Text;
using XCode.DataAccessLayer;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊 SQL 方言辅助。标识符与值一律经过受控引用或参数绑定</summary>
public static class DataStudioSql
{
    /// <summary>引用标识符</summary>
    /// <param name="identifier">标识符</param>
    /// <param name="dbType">数据库类型</param>
    /// <returns>带引号的标识符</returns>
    public static String Quote(String identifier, DatabaseType dbType)
    {
        if (identifier.IsNullOrEmpty()) throw new ArgumentException("Identifier is required.", nameof(identifier));

        return dbType switch
        {
            DatabaseType.SqlServer or DatabaseType.Access or DatabaseType.SqlCe => "[" + identifier.Replace("]", "]]") + "]",
            DatabaseType.MySql => "`" + identifier.Replace("`", "``") + "`",
            _ => "\"" + identifier.Replace("\"", "\"\"") + "\"",
        };
    }

    /// <summary>引用表名。支持 schema.table 形式</summary>
    /// <param name="tableName">表名</param>
    /// <param name="dbType">数据库类型</param>
    /// <returns>带引号的表名</returns>
    public static String QuoteTable(String? tableName, DatabaseType dbType)
    {
        if (tableName.IsNullOrWhiteSpace()) throw new InvalidOperationException("Table name is required.");

        var parts = tableName.Trim().Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0 || parts.Length > 3) throw new InvalidOperationException("Invalid table name.");

        foreach (var part in parts)
        {
            var name = part.Trim('[', ']', '`', '"');
            if (name.Length == 0 || !IsValidIdentifier(name)) throw new InvalidOperationException($"Invalid table name [{tableName}].");
        }

        var sb = new StringBuilder();
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0) sb.Append('.');
            sb.Append(Quote(parts[i].Trim('[', ']', '`', '"'), dbType));
        }
        return sb.ToString();
    }

    /// <summary>判断是否为安全的标识符</summary>
    /// <param name="name">名称</param>
    /// <returns>是否安全</returns>
    public static Boolean IsValidIdentifier(String name)
    {
        if (name.IsNullOrEmpty()) return false;

        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (i == 0 && (Char.IsDigit(c) || c == '$')) return false;
            if (!Char.IsLetterOrDigit(c) && c != '_' && c != '$' && c != '#') return false;
        }
        return true;
    }

    /// <summary>生成参数占位符</summary>
    /// <param name="dbType">数据库类型</param>
    /// <param name="name">参数名（不带前缀）</param>
    /// <returns>占位符</returns>
    public static String Param(DatabaseType dbType, String name) => (dbType == DatabaseType.Oracle ? ":" : "@") + name;

    /// <summary>转义 LIKE 通配符，使用 ! 作为转义字符</summary>
    /// <param name="value">原始值</param>
    /// <returns>转义后的值</returns>
    public static String EscapeLike(String value) => value.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");

    /// <summary>构造分页子句。不支持的数据库返回 null，由调用方在内存中截断</summary>
    /// <param name="dbType">数据库类型</param>
    /// <param name="offset">跳过行数</param>
    /// <param name="limit">返回行数</param>
    /// <returns>分页 SQL 子句；不支持时返回 null</returns>
    public static String? BuildPaging(DatabaseType dbType, Int32 offset, Int32 limit)
    {
        if (offset < 0) offset = 0;
        if (limit <= 0) return null;

        return dbType switch
        {
            DatabaseType.SqlServer or DatabaseType.Oracle or DatabaseType.DB2 => $" OFFSET {offset} ROWS FETCH NEXT {limit} ROWS ONLY",
            DatabaseType.SQLite or DatabaseType.MySql or DatabaseType.PostgreSQL or DatabaseType.DuckDB or DatabaseType.ClickHouse or DatabaseType.Hana or DatabaseType.KingBase or DatabaseType.HighGo or DatabaseType.VastBase => $" LIMIT {limit} OFFSET {offset}",
            _ => null,
        };
    }

    /// <summary>按数据库类型返回布尔真值表达式</summary>
    /// <param name="value">布尔值</param>
    /// <returns>SQL 字面量</returns>
    public static String Bool(Boolean value) => value ? "1" : "0";
}
