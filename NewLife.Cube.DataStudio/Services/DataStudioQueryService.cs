using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using NewLife.Remoting;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>查询参数定义</summary>
public sealed class DataStudioQueryParameter
{
    /// <summary>参数名（对应 SQL 中的 @name）</summary>
    public String Name { get; set; } = "";

    /// <summary>显示名</summary>
    public String? Label { get; set; }

    /// <summary>类型：String/Int32/Int64/Decimal/Double/Boolean/DateTime/Guid</summary>
    public String Type { get; set; } = "String";

    /// <summary>是否必填</summary>
    public Boolean Required { get; set; }

    /// <summary>默认值</summary>
    public Object? Default { get; set; }

    /// <summary>说明</summary>
    public String? Description { get; set; }
}

/// <summary>查询结果字段定义</summary>
public sealed class DataStudioQueryField
{
    /// <summary>字段名（与 SQL 结果列名一致）</summary>
    public String Name { get; set; } = "";

    /// <summary>显示名</summary>
    public String? Label { get; set; }

    /// <summary>类型</summary>
    public String? Type { get; set; }
}

/// <summary>查询执行结果</summary>
public sealed class DataStudioQueryResult
{
    /// <summary>查询编码</summary>
    public String Name { get; set; } = "";

    /// <summary>查询显示名</summary>
    public String DisplayName { get; set; } = "";

    /// <summary>结果字段</summary>
    public IList<DataStudioQueryField> Fields { get; set; } = [];

    /// <summary>结果行</summary>
    public IList<Dictionary<String, Object?>> Rows { get; set; } = [];

    /// <summary>读取到的行数（受 MaxRows 限制）</summary>
    public Int64 Total { get; set; }

    /// <summary>是否因为超过最大行数被截断</summary>
    public Boolean Truncated { get; set; }

    /// <summary>当前页码</summary>
    public Int32 PageIndex { get; set; } = 1;

    /// <summary>每页行数，0 表示不分页</summary>
    public Int32 PageSize { get; set; }

    /// <summary>执行耗时（毫秒）</summary>
    public Int64 ElapsedMs { get; set; }

    /// <summary>是否命中缓存</summary>
    public Boolean Cached { get; set; }

    /// <summary>最大行数配置</summary>
    public Int32 MaxRows { get; set; }
}

/// <summary>SQL 查询运行时。只读模板 + 参数绑定 + 超时/行数/缓存/限流护栏</summary>
public static class DataStudioQueryService
{
    /// <summary>默认最大行数</summary>
    public const Int32 DefaultMaxRows = 1000;

    /// <summary>最大行数上限</summary>
    public const Int32 HardMaxRows = 10000;

    /// <summary>默认超时秒数</summary>
    public const Int32 DefaultTimeout = 30;

    /// <summary>最大超时秒数</summary>
    public const Int32 HardTimeout = 300;

    private static readonly ConcurrentDictionary<String, CacheEntry> _cache = new();

    #region 定义解析
    /// <summary>解析查询参数定义</summary>
    /// <param name="json">JSON 数组</param>
    /// <returns>参数定义</returns>
    public static IList<DataStudioQueryParameter> ParseParameters(String? json)
    {
        var list = new List<DataStudioQueryParameter>();
        if (json.IsNullOrWhiteSpace()) return list;

        JsonDocument doc;
        try { doc = JsonDocument.Parse(json!); }
        catch (JsonException) { throw new ApiException(400, "Query parameters definition is not valid JSON."); }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                throw new ApiException(400, "Query parameters definition must be a JSON array.");

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;

                var name = ReadString(item, "name");
                if (name.IsNullOrWhiteSpace()) throw new ApiException(400, "Query parameter name is required.");
                if (!IsParameterName(name)) throw new ApiException(400, String.Format("Invalid query parameter name [{0}].", name));
                if (list.Any(e => e.Name.EqualIgnoreCase(name))) throw new ApiException(400, String.Format("Duplicate query parameter [{0}].", name));

                var parameter = new DataStudioQueryParameter
                {
                    Name = name,
                    Label = ReadString(item, "label") ?? ReadString(item, "displayName"),
                    Type = ReadString(item, "type") ?? "String",
                    Required = ReadBoolean(item, "required"),
                    Description = ReadString(item, "description"),
                };
                if (TryGetProperty(item, "default", out var def) && def.ValueKind != JsonValueKind.Null)
                    parameter.Default = DataStudioDataService.ToValue(def);
                list.Add(parameter);
            }
        }
        return list;
    }

    /// <summary>解析结果字段定义</summary>
    /// <param name="json">JSON 数组，元素可为字段名字符串或对象</param>
    /// <returns>字段定义</returns>
    public static IList<DataStudioQueryField> ParseFields(String? json)
    {
        var list = new List<DataStudioQueryField>();
        if (json.IsNullOrWhiteSpace()) return list;

        JsonDocument doc;
        try { doc = JsonDocument.Parse(json!); }
        catch (JsonException) { throw new ApiException(400, "Query fields definition is not valid JSON."); }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                throw new ApiException(400, "Query fields definition must be a JSON array.");

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var name = item.GetString();
                    if (!name.IsNullOrWhiteSpace()) list.Add(new DataStudioQueryField { Name = name });
                }
                else if (item.ValueKind == JsonValueKind.Object)
                {
                    var name = ReadString(item, "name");
                    if (name.IsNullOrWhiteSpace()) throw new ApiException(400, "Query field name is required.");
                    if (list.Any(e => e.Name.EqualIgnoreCase(name))) throw new ApiException(400, String.Format("Duplicate query field [{0}].", name));
                    list.Add(new DataStudioQueryField
                    {
                        Name = name,
                        Label = ReadString(item, "label") ?? ReadString(item, "displayName"),
                        Type = ReadString(item, "type") ?? ReadString(item, "typeName"),
                    });
                }
            }
        }
        return list;
    }

    /// <summary>校验查询定义。保存时调用，SQL 与参数声明必须一致</summary>
    /// <param name="sql">SQL 模板</param>
    /// <param name="parameters">参数定义 JSON</param>
    /// <param name="fields">字段定义 JSON</param>
    public static void ValidateDefinition(String? sql, String? parameters, String? fields)
    {
        var text = DataStudioSqlValidator.Validate(sql);
        var defs = ParseParameters(parameters);
        _ = ParseFields(fields);

        var used = DataStudioSqlValidator.ExtractParameters(text);
        foreach (var name in used)
        {
            if (!defs.Any(e => e.Name.EqualIgnoreCase(name)))
                throw new ApiException(400, String.Format("SQL uses undeclared parameter [@{0}].", name));
        }
    }
    #endregion

    #region 执行
    /// <summary>执行只读查询</summary>
    /// <param name="query">查询元数据</param>
    /// <param name="input">参数值</param>
    /// <param name="user">当前用户</param>
    /// <param name="pageIndex">页码，从 1 开始</param>
    /// <param name="pageSize">每页行数，0 表示不分页</param>
    /// <returns>查询结果</returns>
    public static DataStudioQueryResult Run(StudioQuery query, IDictionary<String, Object?>? input, IManageUser? user, Int32 pageIndex = 1, Int32 pageSize = 0)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));

        var sql = DataStudioSqlValidator.Validate(query.Sql);
        var defs = ParseParameters(query.Parameters);
        var fieldDefs = ParseFields(query.Fields);

        var used = DataStudioSqlValidator.ExtractParameters(sql);
        foreach (var name in used)
        {
            if (!defs.Any(e => e.Name.EqualIgnoreCase(name)))
                throw new ApiException(400, String.Format("SQL uses undeclared parameter [@{0}].", name));
        }

        // 未定义参数不接受
        if (input != null)
        {
            foreach (var key in input.Keys)
            {
                if (!defs.Any(e => e.Name.EqualIgnoreCase(key)))
                    throw new ApiException(400, String.Format("Unknown query parameter [{0}].", key));
            }
        }

        var ps = new Dictionary<String, Object>(StringComparer.OrdinalIgnoreCase);
        foreach (var def in defs)
        {
            Object? raw = null;
            var hasValue = false;
            if (input != null)
            {
                foreach (var item in input)
                {
                    if (item.Key.EqualIgnoreCase(def.Name)) { raw = item.Value; hasValue = true; break; }
                }
            }
            if (!hasValue || IsEmpty(raw))
            {
                raw = def.Default;
                hasValue = !IsEmpty(raw);
            }
            if (!hasValue)
            {
                if (def.Required) throw new ApiException(400, String.Format("Missing required parameter [{0}].", def.Name));
                ps[def.Name] = DBNull.Value;
                continue;
            }

            ps[def.Name] = ConvertParameter(def, raw);
        }

        var maxRows = query.MaxRows > 0 ? Math.Min(query.MaxRows, HardMaxRows) : DefaultMaxRows;
        var timeout = query.Timeout > 0 ? Math.Min(query.Timeout, HardTimeout) : DefaultTimeout;
        var effectivePageIndex = Math.Max(1, pageIndex);
        var effectivePageSize = pageSize > 0 ? Math.Min(pageSize, maxRows) : 0;

        var cacheKey = BuildCacheKey(query, ps, effectivePageIndex, effectivePageSize);
        if (query.CacheSeconds > 0 && _cache.TryGetValue(cacheKey, out var cached) && cached.Expire > DateTime.Now)
        {
            return Clone(cached.Result, true);
        }

        var db = DataStudioConnectionResolver.Resolve(StudioDatabase.FindById(query.DatabaseId)
            ?? throw new ApiException(404, "Query database is unavailable."));

        var execSql = DataStudioSqlValidator.RewriteParameters(sql, db.DbType);

        using var lease = DataStudioQueryLimiter.Acquire(user, query.Id);
        var watch = Stopwatch.StartNew();
        ExecResult exec;
        try
        {
            exec = Execute(db, execSql, ps, fieldDefs, maxRows, timeout);
        }
        catch (ApiException) { throw; }
        catch (Exception ex)
        {
            var message = ex.GetTrue().Message;
            if (message.Contains("timeout", StringComparison.OrdinalIgnoreCase) || message.Contains("超时"))
                throw new ApiException(504, "Query execution timed out.");
            throw new ApiException(400, "Query execution failed: " + message);
        }
        watch.Stop();

        var result = new DataStudioQueryResult
        {
            Name = query.Name,
            DisplayName = query.DisplayName ?? query.Name,
            Fields = exec.Fields,
            Rows = exec.Rows,
            Total = exec.Rows.Count,
            Truncated = exec.Truncated,
            PageIndex = effectivePageIndex,
            PageSize = effectivePageSize,
            ElapsedMs = watch.ElapsedMilliseconds,
            Cached = false,
            MaxRows = maxRows,
        };

        if (effectivePageSize > 0)
        {
            result.Rows = exec.Rows
                .Skip((effectivePageIndex - 1) * effectivePageSize)
                .Take(effectivePageSize)
                .Select(e => new Dictionary<String, Object?>(e, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }
        else
        {
            result.Rows = exec.Rows
                .Select(e => new Dictionary<String, Object?>(e, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        if (query.CacheSeconds > 0)
        {
            _cache[cacheKey] = new CacheEntry { Result = Clone(result, false), Expire = DateTime.Now.AddSeconds(Math.Min(query.CacheSeconds, 3600)) };
            if (_cache.Count > 500) CleanCache();
        }

        return result;
    }

    /// <summary>清空查询结果缓存</summary>
    public static void ClearCache() => _cache.Clear();

    private sealed class ExecResult
    {
        public IList<DataStudioQueryField> Fields { get; set; } = [];
        public IList<Dictionary<String, Object?>> Rows { get; set; } = [];
        public Boolean Truncated { get; set; }
    }

    private static ExecResult Execute(XCode.DataAccessLayer.DAL db, String sql, Dictionary<String, Object> ps, IList<DataStudioQueryField> fieldDefs, Int32 maxRows, Int32 timeout)
    {
        var session = db.Session;
        return session.Process(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.CommandType = CommandType.Text;
            cmd.CommandTimeout = timeout;
            foreach (var dp in db.Db.CreateParameters(ps)) cmd.Parameters.Add(dp);

            using var reader = cmd.ExecuteReader();
            var ordinals = new Dictionary<String, Int32>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                var name = reader.GetName(i);
                if (!ordinals.ContainsKey(name)) ordinals[name] = i;
            }

            var fields = new List<DataStudioQueryField>();
            if (fieldDefs.Count > 0)
            {
                foreach (var def in fieldDefs)
                {
                    if (!ordinals.ContainsKey(def.Name))
                        throw new ApiException(500, String.Format("Query field [{0}] does not exist in the result set.", def.Name));

                    var index = ordinals[def.Name];
                    fields.Add(new DataStudioQueryField
                    {
                        Name = def.Name,
                        Label = def.Label ?? def.Name,
                        Type = def.Type ?? DataStudioMetaBuilder.NormalizeType(reader.GetFieldType(index).Name),
                    });
                }
            }
            else
            {
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    var name = reader.GetName(i);
                    fields.Add(new DataStudioQueryField
                    {
                        Name = name,
                        Label = name,
                        Type = DataStudioMetaBuilder.NormalizeType(reader.GetFieldType(i).Name),
                    });
                }
            }

            var rows = new List<Dictionary<String, Object?>>();
            var truncated = false;
            while (reader.Read())
            {
                if (rows.Count >= maxRows)
                {
                    truncated = true;
                    break;
                }

                var row = new Dictionary<String, Object?>(StringComparer.OrdinalIgnoreCase);
                foreach (var field in fields)
                {
                    var value = reader[ordinals[field.Name]];
                    row[field.Name] = value == DBNull.Value ? null : value;
                }
                rows.Add(row);
            }

            return new ExecResult { Fields = fields, Rows = rows, Truncated = truncated };
        });
    }

    private static Object ConvertParameter(DataStudioQueryParameter def, Object? raw)
    {
        if (raw is JsonElement json) raw = DataStudioDataService.ToValue(json);
        if (raw == null) return DBNull.Value;

        var type = (def.Type ?? "String").Trim().ToLowerInvariant();
        var text = raw as String;
        try
        {
            return type switch
            {
                "string" or "text" => Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "",
                "int" or "int32" or "integer" => text != null ? Int32.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture) : Convert.ToInt32(raw, CultureInfo.InvariantCulture),
                "long" or "int64" => text != null ? Int64.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture) : Convert.ToInt64(raw, CultureInfo.InvariantCulture),
                "decimal" or "number" => text != null ? Decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture) : Convert.ToDecimal(raw, CultureInfo.InvariantCulture),
                "double" or "float" => text != null ? Double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture) : Convert.ToDouble(raw, CultureInfo.InvariantCulture),
                "bool" or "boolean" => text != null ? ParseBool(text) : Convert.ToBoolean(raw, CultureInfo.InvariantCulture),
                "date" or "datetime" => text != null ? DateTime.Parse(text, CultureInfo.InvariantCulture) : Convert.ToDateTime(raw, CultureInfo.InvariantCulture),
                "guid" or "uuid" => Guid.Parse(Convert.ToString(raw, CultureInfo.InvariantCulture)!),
                _ => Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "",
            };
        }
        catch
        {
            throw new ApiException(400, String.Format("Invalid value for parameter [{0}].", def.Name));
        }
    }

    private static Boolean ParseBool(String text)
    {
        var t = text.Trim().ToLowerInvariant();
        return t switch
        {
            "true" or "1" or "yes" or "on" or "是" => true,
            "false" or "0" or "no" or "off" or "否" => false,
            _ => throw new FormatException(),
        };
    }

    private static Boolean IsEmpty(Object? value)
    {
        if (value == null) return true;
        if (value is JsonElement json)
        {
            if (json.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return true;
            if (json.ValueKind == JsonValueKind.String) return (json.GetString() ?? "").Length == 0;
            return false;
        }
        return value is String s && s.Length == 0;
    }

    private static String BuildCacheKey(StudioQuery query, Dictionary<String, Object> ps, Int32 pageIndex, Int32 pageSize)
    {
        var sb = new StringBuilder();
        sb.Append(query.Id).Append(':').Append(query.UpdateTime.Ticks).Append(':').Append(pageIndex).Append(':').Append(pageSize).Append(':');
        foreach (var item in ps.OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase))
        {
            sb.Append(item.Key).Append('=');
            var value = item.Value;
            if (value is DateTime dt) sb.Append(dt.ToString("O", CultureInfo.InvariantCulture));
            else if (value is Byte[] bytes) sb.Append(Convert.ToBase64String(bytes));
            else sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
            sb.Append(';');
        }
        return sb.ToString();
    }

    private static DataStudioQueryResult Clone(DataStudioQueryResult source, Boolean cached) => new()
    {
        Name = source.Name,
        DisplayName = source.DisplayName,
        Fields = source.Fields.Select(e => new DataStudioQueryField { Name = e.Name, Label = e.Label, Type = e.Type }).ToList(),
        Rows = source.Rows.Select(e => new Dictionary<String, Object?>(e, StringComparer.OrdinalIgnoreCase)).ToList(),
        Total = source.Total,
        Truncated = source.Truncated,
        PageIndex = source.PageIndex,
        PageSize = source.PageSize,
        ElapsedMs = cached ? 0 : source.ElapsedMs,
        Cached = cached,
        MaxRows = source.MaxRows,
    };

    private static void CleanCache()
    {
        var now = DateTime.Now;
        foreach (var item in _cache)
        {
            if (item.Value.Expire <= now) _cache.TryRemove(item.Key, out _);
        }
    }

    private sealed class CacheEntry
    {
        public DataStudioQueryResult Result { get; set; } = new();
        public DateTime Expire { get; set; }
    }
    #endregion

    #region JSON 辅助
    private static Boolean IsParameterName(String name)
    {
        if (name.IsNullOrEmpty()) return false;
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (i == 0 && !(Char.IsLetter(c) || c == '_')) return false;
            if (!(Char.IsLetterOrDigit(c) || c == '_')) return false;
        }
        return true;
    }

    private static Boolean TryGetProperty(JsonElement element, String name, out JsonElement value)
    {
        foreach (var item in element.EnumerateObject())
        {
            if (item.Name.EqualIgnoreCase(name))
            {
                value = item.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static String? ReadString(JsonElement element, String name) =>
        TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static Boolean ReadBoolean(JsonElement element, String name)
    {
        if (!TryGetProperty(element, name, out var value)) return false;
        if (value.ValueKind == JsonValueKind.True) return true;
        if (value.ValueKind == JsonValueKind.False) return false;
        if (value.ValueKind == JsonValueKind.String) return ParseBool(value.GetString() ?? "");
        return false;
    }
    #endregion
}
