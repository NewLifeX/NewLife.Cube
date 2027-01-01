using System.Data;
using System.Globalization;
using System.Text;
using System.Text.Json;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using NewLife.Remoting;
using NewLife.Web;
using XCode.DataAccessLayer;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>标准数据工坊资源上下文</summary>
public sealed class DataStudioResource
{
    /// <summary>数据表元数据</summary>
    public StudioTable Table { get; init; } = null!;

    /// <summary>数据连接元数据</summary>
    public StudioDatabase Database { get; init; } = null!;

    /// <summary>字段元数据（全部字段）</summary>
    public IList<StudioColumn> Columns { get; init; } = [];

    /// <summary>主键字段</summary>
    public StudioColumn PrimaryKey { get; init; } = null!;

    /// <summary>数据库访问层</summary>
    public DAL Dal { get; init; } = null!;

    /// <summary>数据库类型</summary>
    public DatabaseType DbType => Dal.DbType;

    /// <summary>带引号的表名</summary>
    public String TableSql { get; init; } = "";

    /// <summary>启用字段</summary>
    public IEnumerable<StudioColumn> Enabled => Columns.Where(e => e.Enable);
}

/// <summary>标准数据工坊列表结果</summary>
public sealed class DataStudioListResult
{
    /// <summary>当前页数据</summary>
    public IList<ApiRow> Data { get; set; } = [];

    /// <summary>分页信息</summary>
    public PageModel Page { get; set; } = new();
}

/// <summary>标准数据工坊数据引擎。元数据驱动的列表、详情、新增、修改、删除与导出，统一执行行级过滤和字段脱敏</summary>
public static class DataStudioDataService
{
    /// <summary>敏感字段掩码</summary>
    public const String SensitiveMask = "******";

    /// <summary>列表默认分页大小</summary>
    public const Int32 DefaultPageSize = 20;

    /// <summary>列表最大分页大小</summary>
    public const Int32 MaxPageSize = 200;

    /// <summary>导出最大行数</summary>
    public const Int32 MaxExportRows = 50000;

    #region 资源与上下文
    /// <summary>按资源编码解析数据表、连接与字段</summary>
    /// <param name="tableName">数据表资源编码</param>
    /// <returns>资源上下文</returns>
    public static DataStudioResource Resolve(String tableName)
    {
        if (tableName.IsNullOrEmpty()) throw new ApiException(404, "Table name is required.");

        var table = StudioTable.FindByName(tableName);
        if (table == null || !table.Enable)
            throw new ApiException(404, String.Format("Table [{0}] was not found or is disabled.", tableName));
        if (table.TableName.IsNullOrWhiteSpace())
            throw new ApiException(409, String.Format("Table [{0}] has no physical table name.", tableName));

        var database = StudioDatabase.FindById(table.DatabaseId);
        if (database == null || !database.Enable)
            throw new ApiException(404, String.Format("Database connection of table [{0}] is unavailable.", tableName));

        var columns = StudioColumn.FindAllByTableId(table.Id).OrderBy(e => e.Sort).ThenBy(e => e.Id).ToList();
        var keys = columns.Where(e => e.PrimaryKey && e.Enable).ToList();
        if (keys.Count == 0)
            throw new ApiException(409, String.Format("Table [{0}] has no enabled primary key.", tableName));
        if (keys.Count > 1)
            throw new ApiException(409, String.Format("Table [{0}] uses composite primary keys, which are not supported.", tableName));

        var dal = DataStudioConnectionResolver.Resolve(database);
        var physicalName = table.TableName.IsNullOrWhiteSpace() ? table.Name : table.TableName;

        return new DataStudioResource
        {
            Table = table,
            Database = database,
            Columns = columns,
            PrimaryKey = keys[0],
            Dal = dal,
            TableSql = DataStudioSql.QuoteTable(physicalName, dal.DbType),
        };
    }

    /// <summary>构造行级过滤上下文</summary>
    /// <param name="user">当前用户</param>
    /// <returns>行级过滤上下文</returns>
    public static RowFilterContext BuildFilterContext(IManageUser? user)
    {
        var roles = DataStudioAuth.GetRoles(user);
        return new RowFilterContext
        {
            UserId = user?.Id ?? 0,
            UserName = user?.Name ?? "",
            TenantId = TenantContext.CurrentId,
            Roles = roles.Select(e => e.Name).Where(e => !e.IsNullOrEmpty()).ToList(),
        };
    }

    /// <summary>构造行级过滤条件</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="user">当前用户</param>
    /// <returns>行级过滤结果</returns>
    public static RowFilterResult BuildRowFilter(DataStudioResource resource, IManageUser? user) =>
        DataStudioRowFilter.Build(resource.Table, resource.Columns, BuildFilterContext(user), resource.DbType);
    #endregion

    #region 元数据与查询
    /// <summary>构建标准页元数据</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="user">当前用户</param>
    /// <param name="menu">资源菜单</param>
    /// <param name="canAdd">允许新增</param>
    /// <param name="canUpdate">允许修改</param>
    /// <param name="canDelete">允许删除</param>
    /// <returns>与实体 /meta 同构的元数据</returns>
    public static Dictionary<String, Object?> BuildMeta(DataStudioResource resource, IManageUser? user, IMenu? menu, Boolean canAdd, Boolean canUpdate, Boolean canDelete) =>
        DataStudioMetaBuilder.Build(resource.Table, resource.Columns, user, menu, canAdd, canUpdate, canDelete);

    /// <summary>列表查询</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="query">查询参数，键不区分大小写</param>
    /// <param name="user">当前用户</param>
    /// <returns>列表结果</returns>
    public static DataStudioListResult List(DataStudioResource resource, IDictionary<String, String>? query, IManageUser? user)
    {
        var filters = NormalizeQuery(query);
        var pageIndex = Math.Max(1, GetInt(filters, "pageIndex", 1));
        var pageSize = GetInt(filters, "pageSize", DefaultPageSize);
        if (pageSize <= 0) pageSize = DefaultPageSize;
        if (pageSize > MaxPageSize) pageSize = MaxPageSize;

        var columns = GetListColumns(resource);
        var rows = QueryRows(resource, filters, user, columns, (pageIndex - 1) * pageSize, pageSize, out var total);

        return new DataStudioListResult
        {
            Data = rows,
            Page = new PageModel { PageIndex = pageIndex, PageSize = pageSize, TotalCount = total },
        };
    }

    /// <summary>导出查询，最多返回 <see cref="MaxExportRows"/> 行</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="query">查询参数</param>
    /// <param name="user">当前用户</param>
    /// <returns>导出行</returns>
    public static IList<ApiRow> Export(DataStudioResource resource, IDictionary<String, String>? query, IManageUser? user)
    {
        var filters = NormalizeQuery(query);
        var columns = GetListColumns(resource);
        return QueryRows(resource, filters, user, columns, 0, MaxExportRows, out _);
    }

    /// <summary>获取启用字段中的列表字段。主键始终输出</summary>
    /// <param name="resource">资源上下文</param>
    /// <returns>列表字段</returns>
    public static IList<StudioColumn> GetListColumns(DataStudioResource resource)
    {
        var list = new List<StudioColumn>();
        var pk = resource.PrimaryKey;
        list.Add(pk);
        foreach (var column in resource.Enabled)
        {
            if (column.PrimaryKey || !column.ShowInList) continue;
            list.Add(column);
        }
        return list;
    }

    /// <summary>获取导出字段（列表字段）</summary>
    /// <param name="resource">资源上下文</param>
    /// <returns>导出字段</returns>
    public static IList<StudioColumn> GetExportColumns(DataStudioResource resource) => GetListColumns(resource);
    #endregion

    #region 详情与写入
    /// <summary>按主键获取详情。经过行级过滤</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="id">主键值</param>
    /// <param name="user">当前用户</param>
    /// <returns>详情行</returns>
    public static ApiRow Get(DataStudioResource resource, String id, IManageUser? user)
    {
        var pk = resource.PrimaryKey;
        var keyValue = ParseKey(pk, id);
        var columns = GetDetailColumns(resource);
        var row = LoadVisibleRow(resource, columns, keyValue, user);
        if (row == null) throw new ApiException(404, String.Format("Record [{0}] was not found.", id));

        return row;
    }

    /// <summary>新增数据。只写入新增表单白名单字段，写前校验、写后复核行级可见性</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="data">提交数据</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <returns>新增后的详情行</returns>
    public static ApiRow Insert(DataStudioResource resource, IDictionary<String, Object?> data, IManageUser? user, String? ip = null)
    {
        if (data == null) throw new ApiException(400, "Request body is required.");

        var pk = resource.PrimaryKey;
        var viewSensitive = DataStudioAuth.CanViewSensitive(user);
        var addColumns = resource.Enabled.Where(e => !e.PrimaryKey && e.ShowInAddForm && !e.IsReadOnly).ToList();
        var enabledMap = resource.Enabled.ToDictionary(e => e.Name, StringComparer.OrdinalIgnoreCase);

        var values = new Dictionary<String, Object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in addColumns)
        {
            if (!TryGetValue(data, column.Name, out var raw)) continue;
            if (column.Sensitive && !viewSensitive) continue;

            var value = ConvertForColumn(column, raw);
            if (IsEmpty(value))
            {
                if (column.IsRequired)
                    throw new ApiException(400, String.Format("Field [{0}] is required.", column.DisplayName ?? column.Name));
            }
            ValidateLength(column, value);
            values[column.Name] = value;
        }

        // 主键：整数默认走自增；业务主键由提交值或新 Guid 提供
        var pkType = DataStudioMetaBuilder.NormalizeType(pk.DataType);
        Object? pkValue = null;
        var hasExplicitPk = false;
        if (TryGetValue(data, pk.Name, out var rawPk) && !IsEmpty(rawPk))
        {
            var converted = ConvertForColumn(pk, rawPk);
            if (converted != null)
            {
                pkValue = converted;
                hasExplicitPk = true;
            }
        }
        var autoIdentity = pkType is "Int32" or "Int64" or "Int16" or "Byte";
        if (!hasExplicitPk && !autoIdentity)
        {
            if (pkType == "Guid") pkValue = Guid.NewGuid();
            else throw new ApiException(400, String.Format("Primary key field [{0}] is required.", pk.DisplayName ?? pk.Name));
        }
        if (hasExplicitPk && pkType == "Guid" && pkValue is String gs && Guid.TryParse(gs, out var g)) pkValue = g;

        var dal = resource.Dal;
        var ps = new Dictionary<String, Object>(StringComparer.OrdinalIgnoreCase);
        var cols = new List<String>();
        var vals = new List<String>();
        var index = 0;
        if (hasExplicitPk)
        {
            var name = "p" + index++;
            ps[name] = pkValue!;
            cols.Add(DataStudioSql.Quote(pk.Name, resource.DbType));
            vals.Add(DataStudioSql.Param(resource.DbType, name));
        }
        foreach (var item in values)
        {
            if (item.Value == null) continue;

            var name = "p" + index++;
            ps[name] = item.Value;
            cols.Add(DataStudioSql.Quote(item.Key, resource.DbType));
            vals.Add(DataStudioSql.Param(resource.DbType, name));
        }

        // 无提交字段时使用默认值插入
        var sql = cols.Count > 0
            ? $"INSERT INTO {resource.TableSql} ({String.Join(", ", cols)}) VALUES ({String.Join(", ", vals)})"
            : GetDefaultInsertSql(resource);

        var detailColumns = GetDetailColumns(resource);
        var trans = dal.BeginTransaction();
        try
        {
            if (autoIdentity && !hasExplicitPk)
            {
                var id = dal.InsertAndGetIdentity(sql, CommandType.Text, dal.Db.CreateParameters(ps));
                if (id != 0) pkValue = Convert.ChangeType(id, GetClrType(pkType), CultureInfo.InvariantCulture);
                else if (TryGetValue(data, pk.Name, out var rawPk2) && !IsEmpty(rawPk2)) pkValue = ConvertForColumn(pk, rawPk2);
            }
            else
            {
                var affected = dal.Execute(sql, CommandType.Text, ps);
                if (affected != 1) throw new ApiException(400, "Failed to insert the record.");
            }
            if (pkValue == null) throw new ApiException(400, "Failed to retrieve the generated primary key.");

            var row = LoadVisibleRow(resource, detailColumns, pkValue, user);
            if (row == null) throw new ApiException(403, "The new record is not visible under the current row filter.");

            dal.Commit();
            DataStudioAudit.Write("Insert", "Data", ToLinkId(pkValue), null, row, user, ip, resource.Table.Name);

            return row;
        }
        catch (Exception ex)
        {
            dal.Rollback();
            if (ex is ApiException) throw;
            throw new ApiException(400, "Insert failed: " + ex.GetTrue().Message);
        }
    }

    /// <summary>修改数据。只写入编辑表单白名单字段，修改后复核行级可见性</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="id">主键值</param>
    /// <param name="data">提交数据</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <returns>修改后的详情行</returns>
    public static ApiRow Update(DataStudioResource resource, String id, IDictionary<String, Object?> data, IManageUser? user, String? ip = null)
    {
        if (data == null) throw new ApiException(400, "Request body is required.");

        var pk = resource.PrimaryKey;
        var keyValue = ParseKey(pk, id);
        var viewSensitive = DataStudioAuth.CanViewSensitive(user);
        var editColumns = resource.Enabled.Where(e => !e.PrimaryKey && e.ShowInEditForm && !e.IsReadOnly).ToList();
        var detailColumns = GetDetailColumns(resource);

        var before = LoadVisibleRow(resource, detailColumns, keyValue, user);
        if (before == null) throw new ApiException(404, String.Format("Record [{0}] was not found.", id));

        // 显式拒绝修改主键
        if (TryGetValue(data, pk.Name, out var rawPk) && !IsEmpty(rawPk))
        {
            var newKey = ConvertForColumn(pk, rawPk);
            if (newKey != null && !Equals(Convert.ToString(newKey, CultureInfo.InvariantCulture), Convert.ToString(keyValue, CultureInfo.InvariantCulture)))
                throw new ApiException(400, "Primary key cannot be changed.");
        }

        var assignments = new List<String>();
        var ps = new Dictionary<String, Object>(StringComparer.OrdinalIgnoreCase);
        var index = 0;
        foreach (var column in editColumns)
        {
            if (!TryGetValue(data, column.Name, out var raw)) continue;
            if (column.Sensitive && !viewSensitive) continue;

            var value = ConvertForColumn(column, raw);
            if (IsEmpty(value))
            {
                if (column.IsRequired)
                    throw new ApiException(400, String.Format("Field [{0}] is required.", column.DisplayName ?? column.Name));
            }
            ValidateLength(column, value);

            var name = "p" + index++;
            ps[name] = (Object?)value ?? DBNull.Value;
            assignments.Add($"{DataStudioSql.Quote(column.Name, resource.DbType)} = {DataStudioSql.Param(resource.DbType, name)}");
        }
        if (assignments.Count == 0) throw new ApiException(400, "No updatable fields were submitted.");

        var rf = BuildRowFilter(resource, user);
        foreach (var item in rf.Parameters) ps[item.Key] = item.Value;

        var pkParam = DataStudioSql.Param(resource.DbType, "pkValue");
        ps["pkValue"] = keyValue;
        var where = $"{DataStudioSql.Quote(pk.Name, resource.DbType)} = {pkParam}";
        if (!rf.Sql.IsNullOrWhiteSpace()) where += $" AND ({rf.Sql})";
        var sql = $"UPDATE {resource.TableSql} SET {String.Join(", ", assignments)} WHERE {where}";

        var dal = resource.Dal;
        var trans = dal.BeginTransaction();
        try
        {
            var affected = dal.Execute(sql, CommandType.Text, ps);
            if (affected != 1) throw new ApiException(404, String.Format("Record [{0}] was not found.", id));

            var after = LoadVisibleRow(resource, detailColumns, keyValue, user);
            if (after == null) throw new ApiException(403, "The updated record is no longer visible under the current row filter.");

            dal.Commit();
            DataStudioAudit.Write("Update", "Data", ToLinkId(keyValue), before, after, user, ip, resource.Table.Name);

            return after;
        }
        catch (Exception ex)
        {
            dal.Rollback();
            if (ex is ApiException) throw;
            throw new ApiException(400, "Update failed: " + ex.GetTrue().Message);
        }
    }

    /// <summary>删除数据。删除前校验行级可见性</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="id">主键值</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <returns>删除前的详情行</returns>
    public static ApiRow Delete(DataStudioResource resource, String id, IManageUser? user, String? ip = null)
    {
        var pk = resource.PrimaryKey;
        var keyValue = ParseKey(pk, id);
        var detailColumns = GetDetailColumns(resource);
        var before = LoadVisibleRow(resource, detailColumns, keyValue, user);
        if (before == null) throw new ApiException(404, String.Format("Record [{0}] was not found.", id));

        var rf = BuildRowFilter(resource, user);
        var ps = new Dictionary<String, Object>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in rf.Parameters) ps[item.Key] = item.Value;
        ps["pkValue"] = keyValue;

        var where = $"{DataStudioSql.Quote(pk.Name, resource.DbType)} = {DataStudioSql.Param(resource.DbType, "pkValue")}";
        if (!rf.Sql.IsNullOrWhiteSpace()) where += $" AND ({rf.Sql})";
        var sql = $"DELETE FROM {resource.TableSql} WHERE {where}";

        var dal = resource.Dal;
        var trans = dal.BeginTransaction();
        try
        {
            var affected = dal.Execute(sql, CommandType.Text, ps);
            if (affected != 1) throw new ApiException(404, String.Format("Record [{0}] was not found.", id));

            dal.Commit();
            DataStudioAudit.Write("Delete", "Data", ToLinkId(keyValue), before, null, user, ip, resource.Table.Name);

            return before;
        }
        catch (Exception ex)
        {
            dal.Rollback();
            if (ex is ApiException) throw;
            throw new ApiException(400, "Delete failed: " + ex.GetTrue().Message);
        }
    }

    /// <summary>批量删除</summary>
    /// <param name="resource">资源上下文</param>
    /// <param name="ids">主键集合</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <returns>删除数量</returns>
    public static Int32 DeleteAll(DataStudioResource resource, IEnumerable<String> ids, IManageUser? user, String? ip = null)
    {
        var count = 0;
        foreach (var id in ids.Select(e => e?.Trim()).Where(e => !e.IsNullOrEmpty()).Distinct())
        {
            Delete(resource, id!, user, ip);
            count++;
        }
        return count;
    }

    /// <summary>把请求 JSON 转为值字典</summary>
    /// <param name="body">JSON 对象</param>
    /// <returns>值字典</returns>
    public static Dictionary<String, Object?> FromJson(JsonElement body)
    {
        var dic = new Dictionary<String, Object?>(StringComparer.OrdinalIgnoreCase);
        if (body.ValueKind != JsonValueKind.Object) return dic;

        foreach (var property in body.EnumerateObject())
        {
            dic[property.Name] = ToValue(property.Value);
        }
        return dic;
    }

    /// <summary>把 JSON 值转为 CLR 值</summary>
    /// <param name="value">JSON 值</param>
    /// <returns>CLR 值</returns>
    public static Object? ToValue(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;
            case JsonValueKind.String:
                return value.GetString();
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Number:
                if (value.TryGetInt64(out var lv)) return lv;
                if (value.TryGetDecimal(out var dv)) return dv;
                return value.GetDouble();
            case JsonValueKind.Object:
            case JsonValueKind.Array:
                return value.GetRawText();
            default:
                return value.ToString();
        }
    }
    #endregion

    #region 查询实现
    private static List<ApiRow> QueryRows(DataStudioResource resource, Dictionary<String, String> filters, IManageUser? user, IList<StudioColumn> columns, Int32 offset, Int32 limit, out Int64 total)
    {
        var dbType = resource.DbType;
        var where = new SqlWhere(dbType);

        // 行级过滤：列表、详情、导出统一追加
        var rf = BuildRowFilter(resource, user);
        if (!rf.Sql.IsNullOrWhiteSpace())
        {
            where.Parts.Add(rf.Sql);
            foreach (var item in rf.Parameters) where.Parameters[item.Key] = item.Value;
        }

        BuildSearch(resource, filters, where);

        var whereSql = where.ToSql();
        var dal = resource.Dal;

        // 总数
        var countSql = $"SELECT COUNT(*) FROM {resource.TableSql}{whereSql}";
        total = dal.ExecuteScalar<Int64>(countSql, CommandType.Text, where.Parameters);

        // 排序
        var orderSql = BuildOrderBy(resource, filters);

        // 数据
        var selectCols = String.Join(", ", columns.Select(e => DataStudioSql.Quote(e.Name, dbType)));
        var sql = new StringBuilder();
        sql.Append("SELECT ").Append(selectCols).Append(" FROM ").Append(resource.TableSql).Append(whereSql);
        sql.Append(" ORDER BY ").Append(orderSql);

        var paging = DataStudioSql.BuildPaging(dbType, offset, limit);
        if (paging != null) sql.Append(paging);

        var ds = dal.Select(sql.ToString(), CommandType.Text, where.Parameters);
        var table = ds.Tables.Count > 0 ? ds.Tables[0] : null;
        var result = new List<ApiRow>();
        if (table == null) return result;

        var viewSensitive = DataStudioAuth.CanViewSensitive(user);
        var skip = paging == null ? offset : 0;
        var take = limit;
        foreach (DataRow row in table.Rows)
        {
            if (skip > 0) { skip--; continue; }
            if (take-- <= 0) break;

            result.Add(BuildRow(row, columns, viewSensitive));
        }
        return result;
    }

    private static void BuildSearch(DataStudioResource resource, Dictionary<String, String> filters, SqlWhere where)
    {
        var enabled = resource.Enabled.ToList();
        var searchColumns = enabled.Where(e => e.ShowInSearch && !e.Sensitive).ToList();
        var timeColumn = searchColumns.FirstOrDefault(e => DataStudioMetaBuilder.NormalizeType(e.DataType) == "DateTime");
        var dbType = resource.DbType;

        foreach (var column in searchColumns)
        {
            if (column == timeColumn) continue;
            if (!filters.TryGetValue(column.Name, out var raw) || raw.IsNullOrWhiteSpace()) continue;

            var value = raw.Trim();
            var type = DataStudioMetaBuilder.NormalizeType(column.DataType);
            var col = DataStudioSql.Quote(column.Name, dbType);
            if (type == "String")
            {
                var p = where.Add("%" + DataStudioSql.EscapeLike(value) + "%");
                where.Parts.Add($"{col} LIKE {DataStudioSql.Param(dbType, p)} ESCAPE '!'");
            }
            else if (type == "DateTime")
            {
                if (TryParseDate(value, out var dt))
                {
                    if (IsDateOnly(value))
                    {
                        var start = where.Add(dt.Date);
                        var end = where.Add(dt.Date.AddDays(1));
                        where.Parts.Add($"{col} >= {DataStudioSql.Param(dbType, start)} AND {col} < {DataStudioSql.Param(dbType, end)}");
                    }
                    else
                    {
                        var p = where.Add(dt);
                        where.Parts.Add($"{col} = {DataStudioSql.Param(dbType, p)}");
                    }
                }
                else throw new ApiException(400, String.Format("Invalid value for filter [{0}].", column.Name));
            }
            else
            {
                var p = where.Add(ConvertFilterValue(column, value));
                where.Parts.Add($"{col} = {DataStudioSql.Param(dbType, p)}");
            }
        }

        if (timeColumn != null)
        {
            var col = DataStudioSql.Quote(timeColumn.Name, dbType);
            if (filters.TryGetValue("dtStart", out var startRaw) && !startRaw.IsNullOrWhiteSpace())
            {
                if (!TryParseDate(startRaw, out var start)) throw new ApiException(400, "Invalid value for filter [dtStart].");
                var p = where.Add(start);
                where.Parts.Add($"{col} >= {DataStudioSql.Param(dbType, p)}");
            }
            if (filters.TryGetValue("dtEnd", out var endRaw) && !endRaw.IsNullOrWhiteSpace())
            {
                if (!TryParseDate(endRaw, out var end)) throw new ApiException(400, "Invalid value for filter [dtEnd].");
                if (IsDateOnly(endRaw)) end = end.Date.AddDays(1).AddTicks(-1);
                var p = where.Add(end);
                where.Parts.Add($"{col} <= {DataStudioSql.Param(dbType, p)}");
            }
        }

        // 关键字：命中所选字符串搜索字段
        if (filters.TryGetValue("q", out var keyword) && !keyword.IsNullOrWhiteSpace())
        {
            var strings = searchColumns.Where(e => DataStudioMetaBuilder.NormalizeType(e.DataType) == "String").ToList();
            if (strings.Count > 0)
            {
                var p = where.Add("%" + DataStudioSql.EscapeLike(keyword.Trim()) + "%");
                var parts = strings.Select(e => $"{DataStudioSql.Quote(e.Name, dbType)} LIKE {DataStudioSql.Param(dbType, p)} ESCAPE '!'");
                where.Parts.Add("(" + String.Join(" OR ", parts) + ")");
            }
        }
    }

    private static String BuildOrderBy(DataStudioResource resource, Dictionary<String, String> filters)
    {
        var dbType = resource.DbType;
        var enabled = resource.Enabled.ToList();
        var pk = resource.PrimaryKey;
        var parts = new List<String>();

        if (filters.TryGetValue("orderBy", out var orderBy) && !orderBy.IsNullOrWhiteSpace())
        {
            foreach (var segment in orderBy.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var pieces = segment.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (pieces.Length == 0 || pieces.Length > 2) throw new ApiException(400, String.Format("Invalid orderBy [{0}].", segment));

                var column = enabled.FirstOrDefault(e => e.Name.EqualIgnoreCase(pieces[0]))
                    ?? throw new ApiException(400, String.Format("Unknown sort field [{0}].", pieces[0]));
                var direction = "ASC";
                if (pieces.Length == 2)
                {
                    if (pieces[1].EqualIgnoreCase("asc")) direction = "ASC";
                    else if (pieces[1].EqualIgnoreCase("desc")) direction = "DESC";
                    else throw new ApiException(400, String.Format("Invalid sort direction [{0}].", pieces[1]));
                }
                parts.Add($"{DataStudioSql.Quote(column.Name, dbType)} {direction}");
            }
        }
        else if (filters.TryGetValue("sort", out var sort) && !sort.IsNullOrWhiteSpace())
        {
            var column = enabled.FirstOrDefault(e => e.Name.EqualIgnoreCase(sort.Trim()))
                ?? throw new ApiException(400, String.Format("Unknown sort field [{0}].", sort));
            var desc = filters.TryGetValue("desc", out var descRaw) && ParseBool(descRaw);
            parts.Add($"{DataStudioSql.Quote(column.Name, dbType)} {(desc ? "DESC" : "ASC")}");
        }

        if (parts.Count == 0) return $"{DataStudioSql.Quote(pk.Name, dbType)} DESC";

        var pkText = DataStudioSql.Quote(pk.Name, dbType);
        if (!parts.Any(e => e.StartsWith(pkText + " ", StringComparison.OrdinalIgnoreCase))) parts.Add(pkText + " ASC");

        return String.Join(", ", parts);
    }

    private sealed class SqlWhere
    {
        private readonly DatabaseType _dbType;
        private Int32 _index;

        public SqlWhere(DatabaseType dbType) => _dbType = dbType;

        public List<String> Parts { get; } = [];

        public Dictionary<String, Object> Parameters { get; } = new(StringComparer.OrdinalIgnoreCase);

        public String Add(Object value)
        {
            var name = "p" + _index++;
            Parameters[name] = value;
            return name;
        }

        public String ToSql() => Parts.Count == 0 ? "" : " WHERE " + String.Join(" AND ", Parts.Select(e => "(" + e + ")"));
    }
    #endregion

    #region 行读取与转换
    private static IList<StudioColumn> GetDetailColumns(DataStudioResource resource)
    {
        var pk = resource.PrimaryKey;
        var list = new List<StudioColumn> { pk };
        foreach (var column in resource.Enabled)
        {
            if (column.PrimaryKey || !column.ShowInDetailForm) continue;
            list.Add(column);
        }
        return list;
    }

    private static ApiRow? LoadVisibleRow(DataStudioResource resource, IList<StudioColumn> columns, Object pkValue, IManageUser? user)
    {
        var pk = resource.PrimaryKey;
        var dbType = resource.DbType;
        var rf = BuildRowFilter(resource, user);

        var ps = new Dictionary<String, Object>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in rf.Parameters) ps[item.Key] = item.Value;
        ps["pkValue"] = pkValue;

        var where = $"{DataStudioSql.Quote(pk.Name, dbType)} = {DataStudioSql.Param(dbType, "pkValue")}";
        if (!rf.Sql.IsNullOrWhiteSpace()) where += $" AND ({rf.Sql})";

        var selectCols = String.Join(", ", columns.Select(e => DataStudioSql.Quote(e.Name, dbType)));
        var sql = $"SELECT {selectCols} FROM {resource.TableSql} WHERE {where}";
        var ds = resource.Dal.Select(sql, CommandType.Text, ps);
        var table = ds.Tables.Count > 0 ? ds.Tables[0] : null;
        if (table == null || table.Rows.Count == 0) return null;

        return BuildRow(table.Rows[0], columns, DataStudioAuth.CanViewSensitive(user));
    }

    private static ApiRow BuildRow(DataRow row, IList<StudioColumn> columns, Boolean viewSensitive)
    {
        var result = new ApiRow();
        for (var i = 0; i < columns.Count && i < row.Table.Columns.Count; i++)
        {
            var column = columns[i];
            var value = row[i];
            if (value == DBNull.Value) value = null;

            if (column.Sensitive && !viewSensitive) value = SensitiveMask;

            result[column.Name] = value;
        }
        return result;
    }

    private static String GetDefaultInsertSql(DataStudioResource resource)
    {
        var dbType = resource.DbType;
        return dbType switch
        {
            DatabaseType.MySql => $"INSERT INTO {resource.TableSql} () VALUES ()",
            DatabaseType.SQLite => $"INSERT INTO {resource.TableSql} DEFAULT VALUES",
            DatabaseType.PostgreSQL => $"INSERT INTO {resource.TableSql} DEFAULT VALUES",
            DatabaseType.SqlServer => $"INSERT INTO {resource.TableSql} DEFAULT VALUES",
            DatabaseType.Oracle => $"INSERT INTO {resource.TableSql} DEFAULT VALUES",
            _ => $"INSERT INTO {resource.TableSql} DEFAULT VALUES",
        };
    }

    private static Dictionary<String, String> NormalizeQuery(IDictionary<String, String>? query)
    {
        var result = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        if (query == null) return result;

        foreach (var item in query)
        {
            if (item.Key.IsNullOrEmpty() || item.Value == null) continue;
            result[item.Key] = item.Value;
        }
        return result;
    }

    private static Int32 GetInt(Dictionary<String, String> query, String name, Int32 defaultValue) =>
        query.TryGetValue(name, out var raw) && Int32.TryParse(raw, out var value) ? value : defaultValue;

    private static Boolean TryGetValue(IDictionary<String, Object?> data, String name, out Object? value)
    {
        if (data.TryGetValue(name, out value)) return true;

        foreach (var item in data)
        {
            if (item.Key.EqualIgnoreCase(name))
            {
                value = item.Value;
                return true;
            }
        }
        value = null;
        return false;
    }

    private static Object? ConvertForColumn(StudioColumn column, Object? value)
    {
        if (value is JsonElement json) value = ToValue(json);

        var type = DataStudioMetaBuilder.NormalizeType(column.DataType);
        if (value == null) return null;

        if (value is String s)
        {
            if (s.Length == 0)
            {
                if (type == "String") return "";
                return null;
            }
            try
            {
                switch (type)
                {
                    case "String":
                        break;
                    case "Int32":
                        if (!Int32.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i32)) throw new FormatException();
                        return i32;
                    case "Int64":
                        if (!Int64.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i64)) throw new FormatException();
                        return i64;
                    case "Int16":
                        if (!Int16.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i16)) throw new FormatException();
                        return i16;
                    case "Byte":
                        if (!Byte.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var b)) throw new FormatException();
                        return b;
                    case "Boolean":
                        return ParseBoolStrict(s);
                    case "Decimal":
                        if (!Decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var dec)) throw new FormatException();
                        return dec;
                    case "Double":
                        if (!Double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var dbl)) throw new FormatException();
                        return dbl;
                    case "DateTime":
                        if (TryParseDate(s, out var dt)) return dt;
                        throw new FormatException();
                    case "Guid":
                        if (Guid.TryParse(s, out var guid)) return guid;
                        throw new FormatException();
                    case "Byte[]":
                        try { return Convert.FromBase64String(s); } catch { throw new FormatException(); }
                }
            }
            catch (FormatException)
            {
                throw new ApiException(400, String.Format("Invalid value for field [{0}].", column.DisplayName ?? column.Name));
            }
            return s;
        }

        try
        {
            switch (type)
            {
                case "Int32": return Convert.ToInt32(value, CultureInfo.InvariantCulture);
                case "Int64": return Convert.ToInt64(value, CultureInfo.InvariantCulture);
                case "Int16": return Convert.ToInt16(value, CultureInfo.InvariantCulture);
                case "Byte": return Convert.ToByte(value, CultureInfo.InvariantCulture);
                case "Boolean": return value is Boolean bv ? bv : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                case "Decimal": return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                case "Double": return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                case "DateTime": return value is DateTime dtv ? dtv : DateTime.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);
                case "Guid":
                    if (value is Guid gv) return gv;
                    if (Guid.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out var g2)) return g2;
                    throw new FormatException();
                case "Byte[]":
                    if (value is Byte[] bytes) return bytes;
                    throw new FormatException();
                default:
                    return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
        {
            throw new ApiException(400, String.Format("Invalid value for field [{0}].", column.DisplayName ?? column.Name));
        }
    }

    private static Boolean ParseBoolStrict(String text)
    {
        var t = text.Trim().ToLowerInvariant();
        return t switch
        {
            "true" or "1" or "yes" or "on" or "是" => true,
            "false" or "0" or "no" or "off" or "否" => false,
            _ => throw new FormatException(),
        };
    }

    private static Boolean ParseBool(String? text)
    {
        if (text.IsNullOrWhiteSpace()) return false;
        try { return ParseBoolStrict(text!); }
        catch { return false; }
    }

    private static Object ConvertFilterValue(StudioColumn column, String text)
    {
        var type = DataStudioMetaBuilder.NormalizeType(column.DataType);
        try
        {
            return type switch
            {
                "Int32" => Int32.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture),
                "Int64" => Int64.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture),
                "Int16" => Int16.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture),
                "Byte" => Byte.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture),
                "Boolean" => ParseBoolStrict(text),
                "Decimal" => Decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture),
                "Double" => Double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
                "Guid" => Guid.Parse(text),
                _ => text,
            };
        }
        catch
        {
            throw new ApiException(400, String.Format("Invalid value for filter [{0}].", column.Name));
        }
    }

    private static Boolean TryParseDate(String text, out DateTime value)
    {
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out value)) return true;
        return DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out value);
    }

    private static Boolean IsDateOnly(String text)
    {
        var s = text.Trim();
        return s.Length <= 10 && !s.Contains(':') && !s.Contains('T');
    }

    private static Boolean IsEmpty(Object? value)
    {
        if (value == null) return true;
        if (value is String s) return s.Length == 0;
        return false;
    }

    private static void ValidateLength(StudioColumn column, Object? value)
    {
        if (value is String s && column.Length > 0 && s.Length > column.Length)
            throw new ApiException(400, String.Format("Field [{0}] cannot exceed {1} characters.", column.DisplayName ?? column.Name, column.Length));
    }

    private static Object ParseKey(StudioColumn pk, String id)
    {
        if (id.IsNullOrEmpty()) throw new ApiException(400, "Primary key is required.");

        var converted = ConvertForColumn(pk, id);
        if (converted == null) throw new ApiException(400, "Invalid primary key.");
        return converted;
    }

    private static Type GetClrType(String typeName) => typeName switch
    {
        "Int32" => typeof(Int32),
        "Int64" => typeof(Int64),
        "Int16" => typeof(Int16),
        "Byte" => typeof(Byte),
        _ => typeof(String),
    };

    private static Int64 ToLinkId(Object? value)
    {
        if (value == null) return 0;
        if (value is Int32 i) return i;
        if (value is Int64 l) return l;
        if (value is Int16 s) return s;
        if (value is Byte b) return b;
        return Int64.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out var v) ? v : 0;
    }
    #endregion
}
