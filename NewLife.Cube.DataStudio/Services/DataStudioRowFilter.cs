using System.Text;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using XCode.DataAccessLayer;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>行级权限筛选条件构造结果</summary>
public sealed class RowFilterResult
{
    /// <summary>SQL 片段，不含最外层括号</summary>
    public String Sql { get; set; } = "";

    /// <summary>参数</summary>
    public Dictionary<String, Object> Parameters { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>行级权限上下文</summary>
public sealed class RowFilterContext
{
    /// <summary>用户编号</summary>
    public Int32 UserId { get; set; }

    /// <summary>用户名</summary>
    public String UserName { get; set; } = "";

    /// <summary>租户编号</summary>
    public Int32 TenantId { get; set; }

    /// <summary>角色名集合</summary>
    public IList<String> Roles { get; set; } = [];
}

/// <summary>行级权限解析器。把 StudioTable.RowFilter 中的受控表达式转换为参数化 SQL</summary>
public sealed class DataStudioRowFilter
{
    private readonly StudioTable _table;
    private readonly IList<StudioColumn> _columns;
    private readonly RowFilterContext _context;
    private readonly DatabaseType _dbType;
    private readonly Dictionary<String, Object> _parameters = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<String> _tokens = [];
    private Int32 _index;
    private Int32 _paramIndex;

    private DataStudioRowFilter(StudioTable table, IList<StudioColumn> columns, RowFilterContext context, DatabaseType dbType)
    {
        _table = table;
        _columns = columns;
        _context = context;
        _dbType = dbType;
    }

    /// <summary>构造行级筛选条件。为空或命中豁免角色时返回空结果</summary>
    /// <param name="table">数据表元数据</param>
    /// <param name="columns">字段元数据</param>
    /// <param name="context">当前用户上下文</param>
    /// <param name="dbType">目标数据库类型，用于标识符引用</param>
    /// <returns>筛选结果</returns>
    public static RowFilterResult Build(StudioTable table, IList<StudioColumn> columns, RowFilterContext context, DatabaseType dbType = DatabaseType.SQLite)
    {
        var result = new RowFilterResult();
        if (table == null || table.RowFilter.IsNullOrWhiteSpace()) return result;

        if (IsExempt(table.SystemRoles, context.Roles)) return result;

        var parser = new DataStudioRowFilter(table, columns, context, dbType);
        parser.Tokenize(table.RowFilter);
        if (parser._tokens.Count == 0) return result;

        var sql = parser.ParseOr();
        if (parser._index < parser._tokens.Count)
            throw new InvalidOperationException($"Unsupported row filter expression: {table.RowFilter}");

        result.Sql = sql;
        foreach (var item in parser._parameters) result.Parameters[item.Key] = item.Value;
        return result;
    }

    /// <summary>解析角色名集合</summary>
    /// <param name="user">用户</param>
    /// <returns>角色名列表</returns>
    public static IList<String> ResolveRoles(IManageUser? user)
    {
        var list = new List<String>();
        if (user is not IUser u) return list;

        var ids = new HashSet<Int32>();
        if (user is User account)
        {
            foreach (var id in account.GetRoleIds()) ids.Add(id);
        }
        else
        {
            if (u.RoleId > 0) ids.Add(u.RoleId);
            if (!u.RoleIds.IsNullOrEmpty())
            {
                foreach (var part in u.RoleIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (Int32.TryParse(part, out var id) && id > 0) ids.Add(id);
                }
            }
        }

        foreach (var role in Role.FindAllWithCache())
        {
            if (ids.Contains(role.Id) && !role.Name.IsNullOrEmpty()) list.Add(role.Name);
        }
        return list;
    }

    /// <summary>判断是否为系统角色或命中豁免角色</summary>
    /// <param name="systemRoles">豁免角色配置，逗号分隔</param>
    /// <param name="roles">当前用户角色</param>
    /// <returns>是否豁免</returns>
    public static Boolean IsExempt(String? systemRoles, IList<String> roles)
    {
        if (systemRoles.IsNullOrWhiteSpace() || roles == null || roles.Count == 0) return false;

        var names = systemRoles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var name in names)
        {
            if (roles.Any(e => e.EqualIgnoreCase(name))) return true;
        }
        return false;
    }

    #region 词法
    private void Tokenize(String expression)
    {
        var i = 0;
        while (i < expression.Length)
        {
            var c = expression[i];
            if (Char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }
            if (c == '\'' )
            {
                var sb = new StringBuilder();
                sb.Append('\'');
                i++;
                var closed = false;
                while (i < expression.Length)
                {
                    var ch = expression[i++];
                    if (ch == '\'')
                    {
                        if (i < expression.Length && expression[i] == '\'')
                        {
                            sb.Append("''");
                            i++;
                            continue;
                        }
                        sb.Append('\'');
                        closed = true;
                        break;
                    }
                    sb.Append(ch);
                }
                if (!closed) throw new InvalidOperationException("Unclosed string literal in row filter.");
                _tokens.Add(sb.ToString());
                continue;
            }
            if (c == '{' && i + 1 < expression.Length && expression[i + 1] == '#')
            {
                var end = expression.IndexOf('}', i + 2);
                if (end < 0) throw new InvalidOperationException("Unclosed variable in row filter.");
                _tokens.Add(expression[i..(end + 1)]);
                i = end + 1;
                continue;
            }
            if (c == '(' || c == ')' || c == ',')
            {
                _tokens.Add(c.ToString());
                i++;
                continue;
            }
            if ("=<>!".Contains(c))
            {
                if (i + 1 < expression.Length && "=>".Contains(expression[i + 1]) && (c == '<' || c == '>'))
                {
                    _tokens.Add(expression.Substring(i, 2));
                    i += 2;
                }
                else if (c == '!' && i + 1 < expression.Length && expression[i + 1] == '=')
                {
                    _tokens.Add("!=");
                    i += 2;
                }
                else
                {
                    _tokens.Add(c.ToString());
                    i++;
                }
                continue;
            }
            if (Char.IsDigit(c) || (c == '-' && i + 1 < expression.Length && Char.IsDigit(expression[i + 1])))
            {
                var start = i++;
                while (i < expression.Length && (Char.IsDigit(expression[i]) || expression[i] == '.')) i++;
                _tokens.Add(expression[start..i]);
                continue;
            }
            if (Char.IsLetter(c) || c == '_' || c == '[')
            {
                var start = i;
                if (c == '[')
                {
                    var end = expression.IndexOf(']', i + 1);
                    if (end < 0) throw new InvalidOperationException("Unclosed identifier in row filter.");
                    i = end + 1;
                }
                else
                {
                    i++;
                    while (i < expression.Length && (Char.IsLetterOrDigit(expression[i]) || expression[i] == '_' || expression[i] == '.')) i++;
                }
                _tokens.Add(expression[start..i]);
                continue;
            }

            throw new InvalidOperationException($"Unsupported character '{c}' in row filter.");
        }
    }
    #endregion

    #region 语法
    private String ParseOr()
    {
        var left = ParseAnd();
        while (PeekKeyword("OR"))
        {
            _index++;
            var right = ParseAnd();
            left = $"({left} OR {right})";
        }
        return left;
    }

    private String ParseAnd()
    {
        var left = ParseFactor();
        while (PeekKeyword("AND"))
        {
            _index++;
            var right = ParseFactor();
            left = $"({left} AND {right})";
        }
        return left;
    }

    private String ParseFactor()
    {
        if (Match("("))
        {
            var inner = ParseOr();
            if (!Match(")")) throw new InvalidOperationException("Missing ')' in row filter.");
            return inner;
        }
        return ParsePredicate();
    }

    private String ParsePredicate()
    {
        var columnName = Next();
        var column = _columns.FirstOrDefault(e => e.Name.EqualIgnoreCase(columnName.Trim('[', ']')))
            ?? throw new InvalidOperationException($"Unknown column [{columnName}] in row filter.");
        var col = Quote(column.Name, _dbType);

        var token = Next();
        if (token.EqualIgnoreCase("IS"))
        {
            var negate = false;
            if (PeekKeyword("NOT"))
            {
                negate = true;
                _index++;
            }
            if (!Next().EqualIgnoreCase("NULL")) throw new InvalidOperationException("Only IS [NOT] NULL is supported in row filter.");
            return $"{col} IS {(negate ? "NOT " : "")}NULL";
        }
        if (token.EqualIgnoreCase("IN"))
        {
            if (!Match("(")) throw new InvalidOperationException("Missing '(' after IN in row filter.");
            var values = new List<String>();
            while (true)
            {
                values.Add(Parameter(Next()));
                if (Match(",")) continue;
                if (!Match(")")) throw new InvalidOperationException("Missing ')' in row filter IN list.");
                break;
            }
            if (values.Count == 0) throw new InvalidOperationException("Empty IN list in row filter.");
            return $"{col} IN ({String.Join(", ", values)})";
        }
        if (token.EqualIgnoreCase("NOT") && PeekKeyword("IN"))
        {
            _index++;
            if (!Match("(")) throw new InvalidOperationException("Missing '(' after NOT IN in row filter.");
            var values = new List<String>();
            while (true)
            {
                values.Add(Parameter(Next()));
                if (Match(",")) continue;
                if (!Match(")")) throw new InvalidOperationException("Missing ')' in row filter NOT IN list.");
                break;
            }
            if (values.Count == 0) throw new InvalidOperationException("Empty NOT IN list in row filter.");
            return $"{col} NOT IN ({String.Join(", ", values)})";
        }

        var op = token switch
        {
            "=" => "=",
            "!=" or "<>" => "<>",
            ">" => ">",
            ">=" => ">=",
            "<" => "<",
            "<=" => "<=",
            "LIKE" => "LIKE",
            _ => throw new InvalidOperationException($"Unsupported operator [{token}] in row filter."),
        };

        if (op == "LIKE" && PeekKeyword("NOT"))
        {
            _index++;
            op = "NOT LIKE";
        }
        var value = Next();
        return $"{col} {op} {Parameter(value)}";
    }

    private String Parameter(String token)
    {
        Object? value;
        if (token.StartsWith("{#") && token.EndsWith("}"))
        {
            var name = token[2..^1];
            value = ResolveVariable(name);
        }
        else if (token.StartsWith("'") && token.EndsWith("'"))
        {
            value = token[1..^1].Replace("''", "'");
        }
        else if (token.EqualIgnoreCase("NULL"))
        {
            return "NULL";
        }
        else if (Decimal.TryParse(token, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number))
        {
            value = number;
        }
        else
        {
            throw new InvalidOperationException($"Invalid value [{token}] in row filter.");
        }

        if (value == null) throw new InvalidOperationException("Row filter variable is empty.");
        // 参数名不带前缀，执行层统一按数据库格式化；SQL 内的占位符按当前数据库方言生成
        var key = "rf" + (_paramIndex++);
        _parameters[key] = value;
        return _dbType == DatabaseType.Oracle ? ":" + key : "@" + key;
    }

    private Object? ResolveVariable(String name) => name.ToLowerInvariant() switch
    {
        "userid" => _context.UserId,
        "username" => _context.UserName,
        "tenantid" => _context.TenantId,
        _ => throw new InvalidOperationException($"Unknown row filter variable [{name}]."),
    };

    private String Next()
    {
        if (_index >= _tokens.Count) throw new InvalidOperationException("Unexpected end of row filter.");
        return _tokens[_index++];
    }

    private Boolean PeekKeyword(String keyword) => _index < _tokens.Count && _tokens[_index].EqualIgnoreCase(keyword);

    private Boolean Match(String token)
    {
        if (_index >= _tokens.Count || _tokens[_index] != token) return false;
        _index++;
        return true;
    }
    #endregion

    private static String Quote(String identifier, DatabaseType dbType)
    {
        // 仅允许元数据中存在的列名，按数据库类型引用标识符
        return dbType switch
        {
            DatabaseType.SqlServer => "[" + identifier.Replace("]", "]]") + "]",
            DatabaseType.MySql => "`" + identifier.Replace("`", "``") + "`",
            _ => "\"" + identifier.Replace("\"", "\"\"") + "\"",
        };
    }
}
