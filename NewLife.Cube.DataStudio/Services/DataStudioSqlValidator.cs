using System.Text;
using NewLife.Remoting;
using XCode.DataAccessLayer;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊只读 SQL 校验器。只允许单条 SELECT/WITH 查询，禁止注释、多语句、写操作与危险函数</summary>
public static class DataStudioSqlValidator
{
    private static readonly HashSet<String> _forbiddenKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "INSERT", "UPDATE", "DELETE", "DROP", "ALTER", "CREATE", "TRUNCATE", "MERGE", "EXEC", "EXECUTE",
        "CALL", "GRANT", "REVOKE", "DENY", "ATTACH", "DETACH", "PRAGMA", "VACUUM", "REINDEX", "ANALYZE",
        "COPY", "LOAD", "OUTFILE", "DUMPFILE", "OPENROWSET", "OPENQUERY", "OPENDATASOURCE", "BULK", "INTO",
        "WAITFOR", "SHUTDOWN", "KILL", "BACKUP", "RESTORE", "SET", "USE", "LOCK", "UNLOCK", "HANDLER",
        "REPLACE", "UPSERT", "BEGIN", "COMMIT", "ROLLBACK", "SAVEPOINT", "PREPARE", "DEALLOCATE",
    };

    private static readonly HashSet<String> _forbiddenFunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "SLEEP", "BENCHMARK", "PG_SLEEP", "DBMS_LOCK", "XP_CMDSHELL", "XP_REGREAD", "SP_EXECUTESQL",
        "LOAD_FILE", "GET_LOCK", "RELEASE_LOCK", "SYS_EXEC", "UTL_HTTP", "UTL_FILE", "UTL_SMTP",
    };

    /// <summary>校验只读 SQL，返回去除首尾空白后的语句</summary>
    /// <param name="sql">SQL 文本</param>
    /// <returns>通过校验的 SQL</returns>
    public static String Validate(String? sql)
    {
        if (sql.IsNullOrWhiteSpace()) throw new ApiException(400, "Query SQL is required.");
        var text = sql.Trim();

        var keywords = new List<String>();
        var parameters = new List<String>();
        Scan(text, keywords, parameters, null, false);

        if (keywords.Count == 0) throw new ApiException(400, "Query SQL is empty.");
        if (!keywords[0].EqualIgnoreCase("SELECT") && !keywords[0].EqualIgnoreCase("WITH"))
            throw new ApiException(400, "Only read-only SELECT or WITH queries are allowed.");

        // 括号配对检查，避免畸形 SQL 绕过关键字扫描
        var depth = 0;
        var inSingle = false;
        var inDouble = false;
        var inBacktick = false;
        var inBracket = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inSingle)
            {
                if (c == '\'') { if (i + 1 < text.Length && text[i + 1] == '\'') i++; else inSingle = false; }
                continue;
            }
            if (inDouble)
            {
                if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') i++; else inDouble = false; }
                continue;
            }
            if (inBacktick)
            {
                if (c == '`') inBacktick = false;
                continue;
            }
            if (inBracket)
            {
                if (c == ']') inBracket = false;
                continue;
            }
            switch (c)
            {
                case '\'': inSingle = true; break;
                case '"': inDouble = true; break;
                case '`': inBacktick = true; break;
                case '[': inBracket = true; break;
                case '(': depth++; break;
                case ')': depth--; if (depth < 0) throw new ApiException(400, "Unbalanced parentheses in query SQL."); break;
            }
        }
        if (depth != 0) throw new ApiException(400, "Unbalanced parentheses in query SQL.");

        // 检查 SELECT ... FOR UPDATE / FOR SHARE
        for (var i = 0; i < keywords.Count - 1; i++)
        {
            if (keywords[i].EqualIgnoreCase("FOR") && (keywords[i + 1].EqualIgnoreCase("UPDATE") || keywords[i + 1].EqualIgnoreCase("SHARE")))
                throw new ApiException(400, "Row locking clauses are not allowed in query SQL.");
        }

        return text;
    }

    /// <summary>提取 SQL 中的命名参数（不含前缀）</summary>
    /// <param name="sql">SQL 文本</param>
    /// <returns>参数名列表（去重，按出现顺序）</returns>
    public static IList<String> ExtractParameters(String? sql)
    {
        var list = new List<String>();
        if (sql.IsNullOrWhiteSpace()) return list;

        Scan(sql!, [], list, null, true);
        return list;
    }

    /// <summary>提取 SQL 中字符串外的命名参数并替换占位符前缀</summary>
    /// <param name="sql">SQL 文本</param>
    /// <param name="dbType">目标数据库类型</param>
    /// <returns>适配当前数据库参数前缀的 SQL</returns>
    public static String RewriteParameters(String sql, DatabaseType dbType)
    {
        if (dbType != DatabaseType.Oracle) return sql;

        var sb = new StringBuilder(sql.Length);
        var i = 0;
        while (i < sql.Length)
        {
            var c = sql[i];
            if (c == '\'')
            {
                sb.Append(c);
                i++;
                while (i < sql.Length)
                {
                    var ch = sql[i++];
                    sb.Append(ch);
                    if (ch == '\'')
                    {
                        if (i < sql.Length && sql[i] == '\'') { sb.Append(sql[i]); i++; continue; }
                        break;
                    }
                }
                continue;
            }
            if (c == '"' || c == '`' || c == '[')
            {
                var endChar = c == '[' ? ']' : c;
                sb.Append(c);
                i++;
                while (i < sql.Length)
                {
                    var ch = sql[i++];
                    sb.Append(ch);
                    if (ch == endChar) break;
                }
                continue;
            }
            if (c == '@')
            {
                sb.Append(':');
                i++;
                continue;
            }
            sb.Append(c);
            i++;
        }
        return sb.ToString();
    }

    private static void Scan(String sql, List<String> keywords, List<String> parameters, Object? unused, Boolean collectParams)
    {
        var i = 0;
        var n = sql.Length;
        while (i < n)
        {
            var c = sql[i];
            if (Char.IsWhiteSpace(c)) { i++; continue; }

            // 注释：直接拒绝
            if (c == '-' && i + 1 < n && sql[i + 1] == '-') throw new ApiException(400, "SQL comments are not allowed.");
            if (c == '/' && i + 1 < n && sql[i + 1] == '*') throw new ApiException(400, "SQL comments are not allowed.");
            if (c == '#') throw new ApiException(400, "SQL comments are not allowed.");

            if (c == ';') throw new ApiException(400, "Multiple SQL statements are not allowed.");

            if (c == '\'')
            {
                i++;
                var closed = false;
                while (i < n)
                {
                    if (sql[i] == '\'')
                    {
                        if (i + 1 < n && sql[i + 1] == '\'') { i += 2; continue; }
                        i++;
                        closed = true;
                        break;
                    }
                    i++;
                }
                if (!closed) throw new ApiException(400, "Unclosed string literal in query SQL.");
                continue;
            }
            if (c == '"' || c == '`')
            {
                i++;
                while (i < n)
                {
                    if (sql[i] == c)
                    {
                        if (i + 1 < n && sql[i + 1] == c) { i += 2; continue; }
                        i++;
                        break;
                    }
                    i++;
                }
                continue;
            }
            if (c == '[')
            {
                while (i < n && sql[i] != ']') i++;
                i++;
                continue;
            }
            if (c == '@')
            {
                i++;
                var start = i;
                while (i < n && (Char.IsLetterOrDigit(sql[i]) || sql[i] == '_' || sql[i] == '$')) i++;
                if (i > start && collectParams)
                {
                    var name = sql[start..i];
                    if (!parameters.Any(e => e.EqualIgnoreCase(name))) parameters.Add(name);
                }
                continue;
            }
            if (Char.IsLetter(c) || c == '_')
            {
                var start = i;
                i++;
                while (i < n && (Char.IsLetterOrDigit(sql[i]) || sql[i] == '_' || sql[i] == '$')) i++;
                var word = sql[start..i];

                if (_forbiddenKeywords.Contains(word))
                    throw new ApiException(400, String.Format("Keyword [{0}] is not allowed in query SQL.", word));
                if (_forbiddenFunctions.Contains(word))
                    throw new ApiException(400, String.Format("Function [{0}] is not allowed in query SQL.", word));

                keywords.Add(word);
                continue;
            }

            i++;
        }
    }
}
