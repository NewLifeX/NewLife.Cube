using System.Data;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using NewLife.Remoting;
using XCode.DataAccessLayer;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>AI 建模 DDL 草稿的校验、审批与执行。只允许建表、建索引与加列，执行前落盘结构备份</summary>
public static class DataStudioDdlService
{
    /// <summary>最大语句数量</summary>
    public const Int32 MaxStatements = 20;

    /// <summary>单条语句最大长度</summary>
    public const Int32 MaxStatementLength = 4000;

    private static readonly HashSet<String> _forbidden = new(StringComparer.OrdinalIgnoreCase)
    {
        "INSERT", "UPDATE", "DELETE", "TRUNCATE", "MERGE", "EXEC", "EXECUTE", "CALL", "GRANT", "REVOKE", "DENY",
        "DROP", "ALTER", "CREATE", "RENAME", "ATTACH", "DETACH", "PRAGMA", "VACUUM", "REINDEX", "ANALYZE",
        "COPY", "LOAD", "OUTFILE", "DUMPFILE", "OPENROWSET", "OPENQUERY", "OPENDATASOURCE", "BULK", "INTO",
        "WAITFOR", "SHUTDOWN", "KILL", "BACKUP", "RESTORE", "SELECT", "REPLACE", "CONSTRAINT", "REFERENCES",
        "TRIGGER", "VIEW", "PROCEDURE", "FUNCTION", "DATABASE", "SCHEMA", "USER", "LOGIN", "ROLE",
    };

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
    };

    /// <summary>校验 DDL 语句集合</summary>
    /// <param name="statements">语句集合</param>
    public static void ValidateStatements(IEnumerable<String>? statements)
    {
        if (statements == null) throw new ApiException(400, "DDL statements are required.");
        var list = statements.Where(e => !e.IsNullOrWhiteSpace()).ToList();
        if (list.Count == 0) throw new ApiException(400, "DDL statements are required.");
        if (list.Count > MaxStatements) throw new ApiException(400, "Too many DDL statements.");

        foreach (var item in list) ValidateStatement(item);
    }

    /// <summary>校验单条 DDL 语句</summary>
    /// <param name="statement">语句</param>
    public static void ValidateStatement(String? statement)
    {
        if (statement.IsNullOrWhiteSpace()) throw new ApiException(400, "DDL statement is empty.");
        var text = statement!.Trim();
        if (text.Length > MaxStatementLength) throw new ApiException(400, "DDL statement is too long.");

        var words = ScanWords(text);
        if (words.Count == 0) throw new ApiException(400, "DDL statement is empty.");

        var first = words[0];
        if (first.EqualIgnoreCase("CREATE"))
        {
            if (words.Count < 3) throw new ApiException(400, "Invalid CREATE statement.");

            if (words[1].EqualIgnoreCase("TABLE") || words[1].EqualIgnoreCase("INDEX") || words[1].EqualIgnoreCase("UNIQUE"))
            {
                if (words[1].EqualIgnoreCase("UNIQUE") && (words.Count < 4 || !words[2].EqualIgnoreCase("INDEX")))
                    throw new ApiException(400, "Only CREATE TABLE, CREATE INDEX and ALTER TABLE ADD COLUMN are allowed.");

                for (var i = 1; i < words.Count; i++)
                {
                    if (_forbidden.Contains(words[i]))
                        throw new ApiException(400, String.Format("Keyword [{0}] is not allowed in DDL.", words[i]));
                }
                return;
            }
            throw new ApiException(400, "Only CREATE TABLE, CREATE INDEX and ALTER TABLE ADD COLUMN are allowed.");
        }

        if (first.EqualIgnoreCase("ALTER"))
        {
            if (words.Count < 5 || !words[1].EqualIgnoreCase("TABLE") || !words[3].EqualIgnoreCase("ADD"))
                throw new ApiException(400, "Only ALTER TABLE <table> ADD [COLUMN] is allowed.");

            for (var i = 2; i < words.Count; i++)
            {
                if (i == 3) continue;
                if (_forbidden.Contains(words[i]))
                    throw new ApiException(400, String.Format("Keyword [{0}] is not allowed in DDL.", words[i]));
            }
            return;
        }

        throw new ApiException(400, "Only CREATE TABLE, CREATE INDEX and ALTER TABLE ADD COLUMN are allowed.");
    }

    /// <summary>生成参考回滚语句。仅记录，不自动执行</summary>
    /// <param name="statements">DDL 语句</param>
    /// <returns>回滚语句</returns>
    public static IList<String> BuildRollback(IEnumerable<String>? statements)
    {
        var list = new List<String>();
        if (statements == null) return list;

        foreach (var statement in statements)
        {
            if (statement.IsNullOrWhiteSpace()) continue;
            var words = ScanWords(statement);
            if (words.Count < 3) continue;

            if (words[0].EqualIgnoreCase("CREATE") && words[1].EqualIgnoreCase("TABLE"))
            {
                var index = 2;
                if (words.Count > 5 && words[2].EqualIgnoreCase("IF") && words[3].EqualIgnoreCase("NOT") && words[4].EqualIgnoreCase("EXISTS")) index = 5;
                if (index < words.Count) list.Add($"DROP TABLE {words[index]}");
            }
            else if (words[0].EqualIgnoreCase("ALTER") && words[1].EqualIgnoreCase("TABLE") && words.Count > 4)
            {
                var col = words[4].EqualIgnoreCase("COLUMN") ? (words.Count > 5 ? words[5] : "") : words[4];
                if (!col.IsNullOrEmpty()) list.Add($"ALTER TABLE {words[2]} DROP COLUMN {col}");
            }
            else if (words[0].EqualIgnoreCase("CREATE"))
            {
                var idx = words[1].EqualIgnoreCase("UNIQUE") ? 2 : 1;
                if (idx + 1 < words.Count && words[idx].EqualIgnoreCase("INDEX")) list.Add($"DROP INDEX {words[idx + 1]}");
            }
        }
        return list;
    }

    /// <summary>审批通过 DDL 草稿</summary>
    /// <param name="suggestion">建议记录</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的记录</returns>
    public static StudioAiSuggestion Approve(StudioAiSuggestion suggestion, IManageUser? user, String? ip)
    {
        RequireSuggestion(suggestion, "Pending", "Only pending DDL drafts can be approved.");
        suggestion.Status = "Accepted";
        suggestion.ReviewedBy = user?.Name;
        suggestion.ReviewedTime = DateTime.Now;
        suggestion.Update();
        DataStudioAudit.Write("Approve", "Ddl", suggestion.Id, new { status = "Pending" }, new { status = "Accepted" }, user, ip, suggestion.TargetName);
        return suggestion;
    }

    /// <summary>驳回 DDL 草稿</summary>
    /// <param name="suggestion">建议记录</param>
    /// <param name="user">操作人</param>
    /// <param name="remark">原因</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的记录</returns>
    public static StudioAiSuggestion Reject(StudioAiSuggestion suggestion, IManageUser? user, String? remark, String? ip)
    {
        RequireSuggestion(suggestion, "Pending", "Only pending DDL drafts can be rejected.");
        suggestion.Status = "Rejected";
        suggestion.ReviewedBy = user?.Name;
        suggestion.ReviewedTime = DateTime.Now;
        if (!remark.IsNullOrEmpty()) suggestion.Remark = remark;
        suggestion.Update();
        DataStudioAudit.Write("Reject", "Ddl", suggestion.Id, new { status = "Pending" }, new { status = "Rejected" }, user, ip, suggestion.TargetName);
        return suggestion;
    }

    /// <summary>执行已审批 DDL。执行前写结构备份，失败标记 Failed</summary>
    /// <param name="suggestion">已审批建议</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的记录</returns>
    public static StudioAiSuggestion Execute(StudioAiSuggestion suggestion, IManageUser? user, String? ip)
    {
        RequireSuggestion(suggestion, "Accepted", "Only approved DDL drafts can be executed.");

        using var doc = JsonDocument.Parse(suggestion.ResultJson ?? "{}");
        var root = doc.RootElement;
        var databaseId = ReadInt(root, "databaseId");
        var tableName = ReadString(root, "tableName") ?? suggestion.TargetName ?? "";
        var statements = ReadStringArray(root, "statements");
        ValidateStatements(statements);

        var database = StudioDatabase.FindById(databaseId) ?? throw new ApiException(404, "DDL target database was not found.");
        var dal = DataStudioConnectionResolver.Resolve(database);
        var backupPath = WriteBackup(suggestion, database, dal, tableName, statements);

        suggestion.BackupPath = backupPath;
        try
        {
            dal.BeginTransaction();
            try
            {
                foreach (var statement in statements)
                {
                    dal.Execute(statement);
                }
                dal.Commit();
            }
            catch
            {
                dal.Rollback();
                throw;
            }

            var after = TryReadColumns(dal, tableName);
            suggestion.Status = "Executed";
            suggestion.ExecutedBy = user?.Name;
            suggestion.ExecutedTime = DateTime.Now;
            suggestion.Update();
            DataStudioAudit.Write("Execute", "Ddl", suggestion.Id, new { status = "Accepted" }, new { status = "Executed", statements, backupPath, afterColumns = after }, user, ip, tableName);
            return suggestion;
        }
        catch (Exception ex)
        {
            suggestion.Status = "Failed";
            suggestion.ExecutedBy = user?.Name;
            suggestion.ExecutedTime = DateTime.Now;
            suggestion.Remark = "DDL execution failed: " + ex.GetTrue().Message;
            suggestion.Update();
            DataStudioAudit.Write("Execute", "Ddl", suggestion.Id, new { status = "Accepted" }, new { status = "Failed", error = ex.GetTrue().Message, backupPath }, user, ip, tableName);
            if (ex is ApiException) throw;
            throw new ApiException(400, "DDL execution failed: " + ex.GetTrue().Message);
        }
    }

    /// <summary>读取表当前字段结构，用于 AI 上下文与执行后回读</summary>
    /// <param name="database">数据库连接</param>
    /// <param name="tableName">表名</param>
    /// <returns>字段列表；表不存在返回 null</returns>
    public static IList<Dictionary<String, Object?>>? TryReadColumns(StudioDatabase database, String tableName)
    {
        if (database == null || tableName.IsNullOrWhiteSpace()) return null;
        try
        {
            var dal = DataStudioConnectionResolver.Resolve(database);
            return TryReadColumns(dal, tableName);
        }
        catch
        {
            return null;
        }
    }

    private static IList<Dictionary<String, Object?>>? TryReadColumns(DAL dal, String tableName)
    {
        try
        {
            var quoted = DataStudioSql.QuoteTable(tableName, dal.DbType);
            return dal.Session.Process(conn =>
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = $"SELECT * FROM {quoted} WHERE 1=0";
                cmd.CommandType = CommandType.Text;
                using var reader = cmd.ExecuteReader();
                var list = new List<Dictionary<String, Object?>>();
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    list.Add(new Dictionary<String, Object?>
                    {
                        ["name"] = reader.GetName(i),
                        ["type"] = reader.GetDataTypeName(i),
                    });
                }
                return list;
            });
        }
        catch
        {
            return null;
        }
    }

    private static String WriteBackup(StudioAiSuggestion suggestion, StudioDatabase database, DAL dal, String tableName, IList<String> statements)
    {
        var previous = TryReadColumns(dal, tableName);
        var backup = new Dictionary<String, Object?>
        {
            ["time"] = DateTime.Now,
            ["database"] = database.Name,
            ["dbType"] = dal.DbType.ToString(),
            ["table"] = tableName,
            ["statements"] = statements,
            ["rollback"] = BuildRollback(statements),
            ["previousColumns"] = previous,
        };
        var json = JsonSerializer.Serialize(backup, _jsonOptions);

        try
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "Backups", "DataStudio");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"ddl_{suggestion.Id}_{DateTime.Now:yyyyMMddHHmmss}.json");
            File.WriteAllText(path, json, new UTF8Encoding(false));
            return path;
        }
        catch (Exception ex)
        {
            throw new ApiException(500, "Failed to create DDL backup: " + ex.Message);
        }
    }

    private static void RequireSuggestion(StudioAiSuggestion suggestion, String status, String message)
    {
        if (suggestion == null) throw new ApiException(404, "DDL draft was not found.");
        if (!String.Equals(suggestion.Kind, "ddl", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(400, "Suggestion is not a DDL draft.");
        if (!String.Equals(suggestion.Status, status, StringComparison.OrdinalIgnoreCase))
            throw new ApiException(409, message);
    }

    private static List<String> ScanWords(String text)
    {
        var words = new List<String>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (Char.IsWhiteSpace(c)) { i++; continue; }
            if (c == ';') throw new ApiException(400, "Multiple DDL statements in one item are not allowed.");
            if (c == '-' && i + 1 < text.Length && text[i + 1] == '-') throw new ApiException(400, "SQL comments are not allowed in DDL.");
            if (c == '/' && i + 1 < text.Length && text[i + 1] == '*') throw new ApiException(400, "SQL comments are not allowed in DDL.");
            if (c == '\'')
            {
                i++;
                while (i < text.Length)
                {
                    if (text[i] == '\'')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '\'') { i += 2; continue; }
                        i++;
                        break;
                    }
                    i++;
                }
                continue;
            }
            if (c == '"' || c == '`')
            {
                i++;
                while (i < text.Length && text[i] != c) i++;
                i++;
                continue;
            }
            if (c == '[')
            {
                while (i < text.Length && text[i] != ']') i++;
                i++;
                continue;
            }
            if (Char.IsLetter(c) || c == '_')
            {
                var start = i;
                i++;
                while (i < text.Length && (Char.IsLetterOrDigit(text[i]) || text[i] == '_' || text[i] == '$')) i++;
                words.Add(text[start..i]);
                continue;
            }
            i++;
        }
        return words;
    }

    private static String? ReadString(JsonElement element, String name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static Int32 ReadInt(JsonElement element, String name) =>
        element.TryGetProperty(name, out var value) && value.TryGetInt32(out var v) ? v : 0;

    private static List<String> ReadStringArray(JsonElement element, String name)
    {
        var list = new List<String>();
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && !item.GetString().IsNullOrWhiteSpace()) list.Add(item.GetString()!);
        }
        return list;
    }
}
