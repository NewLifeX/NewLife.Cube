using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Models;
using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊 AI 辅助服务。AI 仅产出草稿或建议，人工接受后才写入元数据/草稿版本；不自动发布或执行 DDL</summary>
public static class DataStudioAiService
{
    /// <summary>元数据建议</summary>
    public const String KindMetadata = "metadata";

    /// <summary>SQL 草稿</summary>
    public const String KindSql = "sql";

    /// <summary>HTML 草稿</summary>
    public const String KindHtml = "html";

    /// <summary>DDL 草稿</summary>
    public const String KindDdl = "ddl";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly Regex _itemTypeRegex = new("^[A-Za-z][A-Za-z0-9_-]{0,29}$", RegexOptions.Compiled);
    private static readonly Regex _widthRegex = new(@"^\d{1,3}(px|%)?$", RegexOptions.Compiled);
    private static readonly Regex _fieldNameRegex = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    #region 生成
    /// <summary>生成元数据建议</summary>
    /// <param name="ai">AI 调用</param>
    /// <param name="table">数据表</param>
    /// <param name="columns">字段列表</param>
    /// <param name="prompt">用户补充要求</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>待处理建议</returns>
    public static async Task<StudioAiSuggestion> SuggestMetadataAsync(IDataStudioAi ai, StudioTable table, IList<StudioColumn> columns, String? prompt, IManageUser? user, String? ip, CancellationToken cancellationToken = default)
    {
        EnsureAi(ai);
        if (table == null) throw new ApiException(404, "Table was not found.");

        var context = new Dictionary<String, Object?>
        {
            ["table"] = new
            {
                name = table.Name,
                displayName = table.DisplayName,
                description = table.Description,
            },
            ["columns"] = columns.Select(c => new
            {
                name = c.Name,
                dataType = c.DataType,
                length = c.Length,
                nullable = c.Nullable,
                primaryKey = c.PrimaryKey,
                displayName = c.DisplayName,
                description = c.Description,
                showInList = c.ShowInList,
                showInSearch = c.ShowInSearch,
                showInAddForm = c.ShowInAddForm,
                showInEditForm = c.ShowInEditForm,
                showInDetailForm = c.ShowInDetailForm,
                itemType = c.ItemType,
                width = c.Width,
                dataSource = c.DataSource,
            }).ToList(),
        };
        var system = "你是企业后台的数据字典助手。根据给出的表与字段，建议中文显示名、说明、是否在列表/搜索/新增/编辑/详情中展示，以及控件类型 itemType、列宽 width 和枚举数据源 dataSource。只返回 JSON，不要解释。格式："
            + "{\"table\":{\"displayName\":\"\",\"description\":\"\"},\"columns\":[{\"name\":\"字段名\",\"displayName\":\"\",\"description\":\"\",\"showInList\":true,\"showInSearch\":true,\"showInAddForm\":true,\"showInEditForm\":true,\"showInDetailForm\":true,\"itemType\":\"\",\"width\":\"100px\",\"dataSource\":\"\"}]}。"
            + "name 必须使用原字段名；不确定的属性不要返回；itemType 只允许 input/textarea/number/select/radio/checkbox/switch/date/datetime/password 等英文标识；dataSource 可返回 JSON 字符串或 key=value 串。";
        if (!prompt.IsNullOrWhiteSpace()) system += "\n用户补充要求：" + prompt.Trim();

        var data = JsonSerializer.Serialize(context, _jsonOptions);
        var text = await CallAsync(ai, system, data, cancellationToken).ConfigureAwait(false);
        var hash = Hash(system + "\n" + data);
        try
        {
            var result = ParseMetadataResult(text, columns);
            return Save(KindMetadata, table.Id, table.Name, prompt, JsonSerializer.Serialize(result, _jsonOptions), ai.Model, hash, user, ip);
        }
        catch (ApiException ex)
        {
            SaveFailed(KindMetadata, table.Id, table.Name, prompt, ai.Model, hash, user, ip, ex.Message);
            throw;
        }
    }

    /// <summary>生成 SQL 草稿</summary>
    /// <param name="ai">AI 调用</param>
    /// <param name="page">页面</param>
    /// <param name="query">目标查询（必须处于停用状态）</param>
    /// <param name="prompt">用户要求</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>待处理建议</returns>
    public static async Task<StudioAiSuggestion> SuggestSqlAsync(IDataStudioAi ai, StudioPage page, StudioQuery query, String? prompt, IManageUser? user, String? ip, CancellationToken cancellationToken = default)
    {
        EnsureAi(ai);
        if (page == null || query == null) throw new ApiException(404, "Query was not found.");
        if (query.Enable) throw new ApiException(409, "Disable the query before asking AI for a SQL draft.");

        var database = StudioDatabase.FindById(query.DatabaseId);
        var table = query.TableId > 0 ? StudioTable.FindById(query.TableId) : null;
        var columns = table != null ? StudioColumn.FindAllByTableId(table.Id).OrderBy(e => e.Sort).ToList() : [];
        var context = new Dictionary<String, Object?>
        {
            ["page"] = new { code = page.Code, name = page.DisplayName ?? page.Name },
            ["query"] = new { name = query.Name, displayName = query.DisplayName, database = database?.Name, dbType = database?.DbType },
            ["table"] = table == null ? null : new { name = table.TableName.IsNullOrEmpty() ? table.Name : table.TableName, displayName = table.DisplayName },
            ["columns"] = columns.Select(c => new { name = c.Name, dataType = c.DataType, displayName = c.DisplayName }).ToList(),
        };
        var system = "你是只读 SQL 查询助手。根据页面、数据库类型和表结构，编写一条只读 SELECT 或 WITH 查询。硬性要求："
            + "只允许一条 SELECT/WITH；禁止分号、注释、INSERT/UPDATE/DELETE/DDL、存储过程、INTO、锁表与危险函数；参数只能使用 @name 占位符，不要做字符串拼接；"
            + "参数必须逐个在 parameters 中声明，name 不含 @，type 取 String/Int32/Int64/Decimal/Double/Boolean/DateTime/Guid，required 为布尔值，可给 default 与 label；"
            + "可选条件使用 (@name IS NULL OR 条件) 形式；fields 声明返回字段白名单，元素为 {\"name\":\"结果列名\",\"label\":\"中文名\",\"type\":\"String\"}。"
            + "只返回 JSON，不要解释：{\"sql\":\"SELECT ...\",\"parameters\":[...],\"fields\":[...],\"notes\":\"\"}。";
        if (!prompt.IsNullOrWhiteSpace()) system += "\n用户要求：" + prompt.Trim();

        var data = JsonSerializer.Serialize(context, _jsonOptions);
        var text = await CallAsync(ai, system, data, cancellationToken).ConfigureAwait(false);
        var hash = Hash(system + "\n" + data);
        var targetName = page.Code + "/" + query.Name;
        try
        {
            var result = ParseSqlResult(text);
            return Save(KindSql, query.Id, targetName, prompt, JsonSerializer.Serialize(result, _jsonOptions), ai.Model, hash, user, ip);
        }
        catch (ApiException ex)
        {
            SaveFailed(KindSql, query.Id, targetName, prompt, ai.Model, hash, user, ip, ex.Message);
            throw;
        }
    }

    /// <summary>生成自定义 HTML 草稿</summary>
    /// <param name="ai">AI 调用</param>
    /// <param name="page">页面（自定义 HTML 类型）</param>
    /// <param name="prompt">用户要求</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>待处理建议</returns>
    public static async Task<StudioAiSuggestion> SuggestHtmlAsync(IDataStudioAi ai, StudioPage page, String? prompt, IManageUser? user, String? ip, CancellationToken cancellationToken = default)
    {
        EnsureAi(ai);
        if (page == null) throw new ApiException(404, "Page was not found.");
        if (!String.Equals(DataStudioPageService.NormalizeKind(page.Kind), DataStudioPageService.KindCustom, StringComparison.OrdinalIgnoreCase))
            throw new ApiException(400, "Page is not a custom HTML page.");

        var queries = StudioQuery.FindAllByPageId(page.Id).Where(e => e.Enable).OrderBy(e => e.Sort).ToList();
        var context = new Dictionary<String, Object?>
        {
            ["page"] = new { code = page.Code, name = page.DisplayName ?? page.Name, layout = page.Layout },
            ["queries"] = queries.Select(q => new
            {
                name = q.Name,
                displayName = q.DisplayName,
                parameters = DataStudioQueryService.ParseParameters(q.Parameters).Select(p => new { name = p.Name, label = p.Label, type = p.Type, required = p.Required }).ToList(),
                fields = DataStudioQueryService.ParseFields(q.Fields).Select(f => new { name = f.Name, label = f.Label, type = f.Type }).ToList(),
            }).ToList(),
        };
        var system = "你是企业后台页面设计助手。生成一个可嵌入沙箱 iframe 的单文件 HTML 页面（内联 CSS 和 JavaScript，不使用外部资源、不发起 fetch/XHR/WebSocket、不使用 eval）。"
            + "页面通过宿主桥查询数据：调用 const req = Math.random().toString(36).slice(2); window.parent.postMessage({ source: 'datastudio', type: 'query', requestId: req, name: '查询编码', params: {} }, '*')；"
            + "在 window.addEventListener('message', e => { ... }) 中接收 { source: 'datastudio-host', type: 'query-result', requestId, ok, data, error }，data.rows 是结果行，data.fields 是字段定义。"
            + "只允许调用上面 queries 中的查询编码；不能访问 cookie、localStorage、顶层窗口跳转或外部网络。界面使用简体中文、简洁现代、适配桌面与窄屏。"
            + "只返回 JSON，不要解释：{\"html\":\"<!DOCTYPE html>...\",\"notes\":\"\"}。";
        if (!prompt.IsNullOrWhiteSpace()) system += "\n用户要求：" + prompt.Trim();

        var data = JsonSerializer.Serialize(context, _jsonOptions);
        var text = await CallAsync(ai, system, data, cancellationToken).ConfigureAwait(false);
        var hash = Hash(system + "\n" + data);
        try
        {
            var result = ParseHtmlResult(text);
            return Save(KindHtml, page.Id, page.Code, prompt, JsonSerializer.Serialize(result, _jsonOptions), ai.Model, hash, user, ip);
        }
        catch (ApiException ex)
        {
            SaveFailed(KindHtml, page.Id, page.Code, prompt, ai.Model, hash, user, ip, ex.Message);
            throw;
        }
    }

    /// <summary>生成 DDL 草稿</summary>
    /// <param name="ai">AI 调用</param>
    /// <param name="database">目标数据库</param>
    /// <param name="tableName">目标表名，可为空</param>
    /// <param name="prompt">用户要求</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">来源地址</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>待处理建议</returns>
    public static async Task<StudioAiSuggestion> SuggestDdlAsync(IDataStudioAi ai, StudioDatabase database, String? tableName, String? prompt, IManageUser? user, String? ip, CancellationToken cancellationToken = default)
    {
        EnsureAi(ai);
        if (database == null) throw new ApiException(404, "Database was not found.");

        var existing = tableName.IsNullOrWhiteSpace() ? null : DataStudioDdlService.TryReadColumns(database, tableName);
        var context = new Dictionary<String, Object?>
        {
            ["database"] = new { name = database.Name, dbType = database.DbType },
            ["tableName"] = tableName,
            ["existingColumns"] = existing,
        };
        var system = "你是数据库结构设计助手。根据目标数据库类型与现有字段，产出受控的建表或加列方案。硬性要求：statements 只能包含 CREATE TABLE、CREATE INDEX、ALTER TABLE ... ADD COLUMN 三种语句；"
            + "每条语句只能有一条 DDL，禁止分号、注释、DROP/TRUNCATE/DML/存储过程/外键/约束/触发器/视图；列类型使用目标数据库语法；语句数量不超过 10 条；"
            + "rollback 给出参考回滚语句。只返回 JSON，不要解释：{\"summary\":\"变更说明\",\"tableName\":\"表名\",\"statements\":[\"CREATE TABLE ...\"],\"rollback\":[\"DROP TABLE ...\"]}。";
        if (!prompt.IsNullOrWhiteSpace()) system += "\n用户要求：" + prompt.Trim();

        var data = JsonSerializer.Serialize(context, _jsonOptions);
        var text = await CallAsync(ai, system, data, cancellationToken).ConfigureAwait(false);
        var hash = Hash(system + "\n" + data);
        var target = tableName ?? database.Name;
        try
        {
            var result = ParseDdlResult(text, database, tableName);
            return Save(KindDdl, database.Id, target, prompt, JsonSerializer.Serialize(result, _jsonOptions), ai.Model, hash, user, ip);
        }
        catch (ApiException ex)
        {
            SaveFailed(KindDdl, database.Id, target, prompt, ai.Model, hash, user, ip, ex.Message);
            throw;
        }
    }
    #endregion

    #region 人工处理
    /// <summary>接受建议。只应用白名单字段或创建草稿，不自动发布</summary>
    /// <param name="id">建议编号</param>
    /// <param name="options">选项：metadata 可传 columns 数组与 applyTable；html 可传 allowList</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的建议</returns>
    public static StudioAiSuggestion Accept(Int32 id, JsonElement? options, IManageUser? user, String? ip)
    {
        var suggestion = StudioAiSuggestion.FindById(id) ?? throw new ApiException(404, String.Format("Suggestion [{0}] was not found.", id));
        if (!String.Equals(suggestion.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(409, "Only pending suggestions can be accepted.");

        switch ((suggestion.Kind ?? "").ToLowerInvariant())
        {
            case KindMetadata:
                ApplyMetadata(suggestion, options, user, ip);
                break;
            case KindSql:
                ApplySql(suggestion, user, ip);
                break;
            case KindHtml:
                ApplyHtml(suggestion, options, user, ip);
                break;
            case KindDdl:
                return DataStudioDdlService.Approve(suggestion, user, ip);
            default:
                throw new ApiException(400, "Unknown suggestion kind.");
        }

        suggestion.Status = "Accepted";
        suggestion.ReviewedBy = user?.Name;
        suggestion.ReviewedTime = DateTime.Now;
        suggestion.Update();
        return suggestion;
    }

    /// <summary>接受建议（契约 DTO 入口）</summary>
    /// <param name="id">建议编号</param>
    /// <param name="options">接受选项</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的建议</returns>
    public static StudioAiSuggestion AcceptRequest(Int32 id, DataStudioAiAcceptRequest? options, IManageUser? user, String? ip)
    {
        JsonElement? json = null;
        if (options != null)
        {
            var dic = new Dictionary<String, Object?>();
            if (options.Columns != null) dic["columns"] = options.Columns;
            if (options.ApplyTable.HasValue) dic["applyTable"] = options.ApplyTable.Value;
            if (options.AllowList != null) dic["allowList"] = options.AllowList;
            json = JsonSerializer.SerializeToElement(dic, _jsonOptions);
        }
        return Accept(id, json, user, ip);
    }

    /// <summary>驳回建议</summary>
    /// <param name="id">建议编号</param>
    /// <param name="remark">原因</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的建议</returns>
    public static StudioAiSuggestion Reject(Int32 id, String? remark, IManageUser? user, String? ip)
    {
        var suggestion = StudioAiSuggestion.FindById(id) ?? throw new ApiException(404, String.Format("Suggestion [{0}] was not found.", id));
        if (String.Equals(suggestion.Kind, KindDdl, StringComparison.OrdinalIgnoreCase))
            return DataStudioDdlService.Reject(suggestion, user, remark, ip);

        if (!String.Equals(suggestion.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(409, "Only pending suggestions can be rejected.");

        suggestion.Status = "Rejected";
        suggestion.ReviewedBy = user?.Name;
        suggestion.ReviewedTime = DateTime.Now;
        if (!remark.IsNullOrWhiteSpace()) suggestion.Remark = remark;
        suggestion.Update();
        DataStudioAudit.Write("Reject", "Ai", suggestion.Id, new { status = "Pending" }, new { status = "Rejected" }, user, ip, suggestion.TargetName);
        return suggestion;
    }

    private static void ApplyMetadata(StudioAiSuggestion suggestion, JsonElement? options, IManageUser? user, String? ip)
    {
        var table = StudioTable.FindById(suggestion.TargetId) ?? throw new ApiException(404, "Target table was not found.");
        var columns = StudioColumn.FindAllByTableId(table.Id);
        var selected = ReadStringList(options, "columns");
        var applyTable = ReadBool(options, "applyTable", true);

        using var doc = JsonDocument.Parse(suggestion.ResultJson ?? "{}");
        var root = doc.RootElement;
        var before = new Dictionary<String, Object?>();
        var after = new Dictionary<String, Object?>();
        var tableChanged = false;

        if (applyTable && root.TryGetProperty("table", out var tableEl) && tableEl.ValueKind == JsonValueKind.Object)
        {
            var displayName = ReadString(tableEl, "displayName");
            var description = ReadString(tableEl, "description");
            if (!displayName.IsNullOrEmpty() && displayName.Length <= 100 && !String.Equals(table.DisplayName, displayName))
            {
                before["table.displayName"] = table.DisplayName;
                table.DisplayName = displayName;
                tableChanged = true;
                after["table.displayName"] = displayName;
            }
            if (!description.IsNullOrEmpty() && description.Length <= 500 && !String.Equals(table.Description, description))
            {
                before["table.description"] = table.Description;
                table.Description = description;
                tableChanged = true;
                after["table.description"] = description;
            }
            if (tableChanged)
            {
                table.Update();
                DataStudioMenuService.SyncTable(table);
            }
        }

        if (root.TryGetProperty("columns", out var colsEl) && colsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in colsEl.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                var name = ReadString(item, "name");
                if (name.IsNullOrEmpty()) continue;
                if (selected != null && !selected.Any(e => e.EqualIgnoreCase(name))) continue;

                var column = columns.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
                if (column == null) continue;

                var changed = false;
                var displayName = ReadString(item, "displayName");
                if (!displayName.IsNullOrEmpty() && displayName.Length <= 100 && column.DisplayName != displayName)
                {
                    before["columns." + column.Name + ".displayName"] = column.DisplayName;
                    column.DisplayName = displayName;
                    after["columns." + column.Name + ".displayName"] = displayName;
                    changed = true;
                }
                var description = ReadString(item, "description");
                if (!description.IsNullOrEmpty() && description.Length <= 500 && column.Description != description)
                {
                    before["columns." + column.Name + ".description"] = column.Description;
                    column.Description = description;
                    after["columns." + column.Name + ".description"] = description;
                    changed = true;
                }
                if (TryReadBool(item, "showInList", out var showInList) && column.ShowInList != showInList)
                {
                    column.ShowInList = showInList;
                    changed = true;
                }
                if (TryReadBool(item, "showInSearch", out var showInSearch) && column.ShowInSearch != showInSearch)
                {
                    column.ShowInSearch = showInSearch;
                    changed = true;
                }
                if (TryReadBool(item, "showInAddForm", out var showInAdd) && column.ShowInAddForm != showInAdd)
                {
                    column.ShowInAddForm = showInAdd;
                    changed = true;
                }
                if (TryReadBool(item, "showInEditForm", out var showInEdit) && column.ShowInEditForm != showInEdit)
                {
                    column.ShowInEditForm = showInEdit;
                    changed = true;
                }
                if (TryReadBool(item, "showInDetailForm", out var showInDetail) && column.ShowInDetailForm != showInDetail)
                {
                    column.ShowInDetailForm = showInDetail;
                    changed = true;
                }
                var itemType = ReadString(item, "itemType");
                if (!itemType.IsNullOrEmpty() && _itemTypeRegex.IsMatch(itemType) && column.ItemType != itemType)
                {
                    column.ItemType = itemType;
                    changed = true;
                }
                var width = ReadString(item, "width");
                if (!width.IsNullOrEmpty() && _widthRegex.IsMatch(width) && column.Width != width)
                {
                    column.Width = width;
                    changed = true;
                }
                var dataSource = ReadString(item, "dataSource");
                if (!dataSource.IsNullOrEmpty() && dataSource.Length <= 1000 && column.DataSource != dataSource)
                {
                    column.DataSource = dataSource;
                    changed = true;
                }
                if (changed)
                {
                    after["columns." + column.Name + ".updated"] = true;
                    column.Update();
                }
            }
        }

        DataStudioAudit.Write("Accept", "Ai", suggestion.Id, before, after, user, ip, "metadata:" + table.Name);
    }

    private static void ApplySql(StudioAiSuggestion suggestion, IManageUser? user, String? ip)
    {
        var query = StudioQuery.FindById(suggestion.TargetId) ?? throw new ApiException(404, "Target query was not found.");
        if (query.Enable) throw new ApiException(409, "Disable the query before applying an AI draft.");

        using var doc = JsonDocument.Parse(suggestion.ResultJson ?? "{}");
        var root = doc.RootElement;
        var sql = ReadString(root, "sql");
        if (sql.IsNullOrWhiteSpace()) throw new ApiException(400, "SQL draft is empty.");
        if (!root.TryGetProperty("parameters", out var parametersEl) || parametersEl.ValueKind != JsonValueKind.Array)
            parametersEl = JsonDocument.Parse("[]").RootElement;
        if (!root.TryGetProperty("fields", out var fieldsEl) || fieldsEl.ValueKind != JsonValueKind.Array)
            fieldsEl = JsonDocument.Parse("[]").RootElement;

        var parameters = parametersEl.GetRawText();
        var fields = fieldsEl.GetRawText();
        DataStudioQueryService.ValidateDefinition(sql, parameters, fields);

        var before = new { query.Sql, query.Parameters, query.Fields };
        query.Sql = sql;
        query.Parameters = parameters;
        query.Fields = fields;
        query.Update();
        DataStudioAudit.Write("Accept", "Ai", suggestion.Id, before, new { query.Sql, query.Parameters, query.Fields }, user, ip, suggestion.TargetName);
    }

    private static void ApplyHtml(StudioAiSuggestion suggestion, JsonElement? options, IManageUser? user, String? ip)
    {
        var page = StudioPage.FindById(suggestion.TargetId) ?? throw new ApiException(404, "Target page was not found.");
        using var doc = JsonDocument.Parse(suggestion.ResultJson ?? "{}");
        var html = ReadString(doc.RootElement, "html");
        if (html.IsNullOrWhiteSpace()) throw new ApiException(400, "HTML draft is empty.");

        var allowList = ReadStringList(options, "allowList");
        if (allowList == null && doc.RootElement.TryGetProperty("allowList", out var al) && al.ValueKind == JsonValueKind.Array)
        {
            allowList = al.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList();
        }

        var version = DataStudioHtmlService.CreateDraft(page, html, allowList, "AI suggestion #" + suggestion.Id, user, ip);
        suggestion.Remark = String.Format("Draft version {0} created from AI suggestion.", version.Version);
        DataStudioAudit.Write("Accept", "Ai", suggestion.Id, null, new { version = version.Version, page = page.Code }, user, ip, suggestion.TargetName);
    }
    #endregion

    #region 解析与保存
    private static Dictionary<String, Object?> ParseMetadataResult(String text, IList<StudioColumn> columns)
    {
        var root = ParseObject(text);
        var result = new Dictionary<String, Object?> { ["table"] = new Dictionary<String, Object?>(), ["columns"] = new List<Object?>() };

        if (root.TryGetProperty("table", out var tableEl) && tableEl.ValueKind == JsonValueKind.Object)
        {
            var table = new Dictionary<String, Object?>();
            var displayName = Limit(ReadString(tableEl, "displayName"), 100);
            var description = Limit(ReadString(tableEl, "description"), 500);
            if (!displayName.IsNullOrEmpty()) table["displayName"] = displayName;
            if (!description.IsNullOrEmpty()) table["description"] = description;
            result["table"] = table;
        }

        var list = new List<Object?>();
        if (root.TryGetProperty("columns", out var colsEl) && colsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in colsEl.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                var name = ReadString(item, "name");
                if (name.IsNullOrEmpty()) continue;
                var column = columns.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
                if (column == null) continue;

                var dic = new Dictionary<String, Object?> { ["name"] = column.Name };
                var displayName = Limit(ReadString(item, "displayName"), 100);
                var description = Limit(ReadString(item, "description"), 500);
                if (!displayName.IsNullOrEmpty()) dic["displayName"] = displayName;
                if (!description.IsNullOrEmpty()) dic["description"] = description;
                foreach (var key in new[] { "showInList", "showInSearch", "showInAddForm", "showInEditForm", "showInDetailForm" })
                {
                    if (TryReadBool(item, key, out var b)) dic[key] = b;
                }
                var itemType = ReadString(item, "itemType");
                if (!itemType.IsNullOrEmpty() && _itemTypeRegex.IsMatch(itemType)) dic["itemType"] = itemType;
                var width = ReadString(item, "width");
                if (!width.IsNullOrEmpty() && _widthRegex.IsMatch(width)) dic["width"] = width;
                var dataSource = ReadString(item, "dataSource");
                if (!dataSource.IsNullOrEmpty()) dic["dataSource"] = Limit(dataSource, 1000);
                if (dic.Count > 1) list.Add(dic);
            }
        }
        result["columns"] = list;

        var tableDic = (Dictionary<String, Object?>)result["table"]!;
        if (tableDic.Count == 0 && list.Count == 0) throw new ApiException(400, "AI response contains no usable metadata suggestions.");
        return result;
    }

    private static Dictionary<String, Object?> ParseSqlResult(String text)
    {
        var root = ParseObject(text);
        var sql = ReadString(root, "sql");
        if (sql.IsNullOrWhiteSpace()) throw new ApiException(400, "AI response does not contain a SQL draft.");
        sql = sql.Trim();

        var parametersText = ReadRawArray(root, "parameters") ?? "[]";
        var fieldsText = ReadRawArray(root, "fields") ?? "[]";
        DataStudioQueryService.ValidateDefinition(sql, parametersText, fieldsText);

        var result = new Dictionary<String, Object?>
        {
            ["sql"] = sql,
            ["parameters"] = JsonSerializer.Deserialize<JsonElement>(parametersText),
            ["fields"] = JsonSerializer.Deserialize<JsonElement>(fieldsText),
            ["notes"] = Limit(ReadString(root, "notes"), 500) ?? "",
        };
        return result;
    }

    private static Dictionary<String, Object?> ParseHtmlResult(String text)
    {
        String? html = null;
        String? notes = null;
        var trimmed = text.Trim();
        if (trimmed.Contains("{"))
        {
            try
            {
                var root = ParseObject(trimmed);
                html = ReadString(root, "html");
                notes = ReadString(root, "notes");
            }
            catch (ApiException) { }
        }
        if (html.IsNullOrWhiteSpace())
        {
            var t = trimmed;
            if (t.StartsWith("```")) t = StripFences(t);
            if (t.Contains("<") && (t.Contains("<html", StringComparison.OrdinalIgnoreCase) || t.Contains("<div", StringComparison.OrdinalIgnoreCase) || t.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) || t.Contains("<table", StringComparison.OrdinalIgnoreCase)))
                html = t;
        }
        if (html.IsNullOrWhiteSpace()) throw new ApiException(400, "AI response does not contain an HTML draft.");
        if (html.Length > DataStudioHtmlService.MaxContentLength) throw new ApiException(400, "AI HTML draft is too large.");

        return new Dictionary<String, Object?>
        {
            ["html"] = html,
            ["notes"] = Limit(notes, 500) ?? "",
        };
    }

    private static Dictionary<String, Object?> ParseDdlResult(String text, StudioDatabase database, String? fallbackTable)
    {
        var root = ParseObject(text);
        var tableName = ReadString(root, "tableName") ?? fallbackTable ?? "";
        var statements = new List<String>();
        if (root.TryGetProperty("statements", out var statementsEl) && statementsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in statementsEl.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && !item.GetString().IsNullOrWhiteSpace()) statements.Add(item.GetString()!.Trim());
            }
        }
        DataStudioDdlService.ValidateStatements(statements);

        if (tableName.IsNullOrWhiteSpace())
        {
            // 从第一条语句推断表名
            var first = statements[0];
            var words = first.Split([' ', '\t', '\r', '\n', '('], StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 3 && words[0].EqualIgnoreCase("CREATE") && words[1].EqualIgnoreCase("TABLE")) tableName = words[2].Trim('`', '"', '[', ']');
            else if (words.Length >= 3 && words[0].EqualIgnoreCase("ALTER") && words[1].EqualIgnoreCase("TABLE")) tableName = words[2].Trim('`', '"', '[', ']');
        }
        if (tableName.IsNullOrWhiteSpace()) throw new ApiException(400, "AI response does not specify a target table.");

        return new Dictionary<String, Object?>
        {
            ["databaseId"] = database.Id,
            ["databaseName"] = database.Name,
            ["dbType"] = database.DbType,
            ["tableName"] = tableName,
            ["summary"] = Limit(ReadString(root, "summary"), 500) ?? "",
            ["statements"] = statements,
            ["rollback"] = DataStudioDdlService.BuildRollback(statements),
        };
    }

    private static JsonElement ParseObject(String text)
    {
        var json = ExtractJsonObject(text);
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new ApiException(400, "AI response is not a JSON object.");
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new ApiException(400, "AI response is not valid JSON.");
        }
    }

    private static String ExtractJsonObject(String text)
    {
        var t = StripFences(text.Trim());
        var start = t.IndexOf('{');
        var end = t.LastIndexOf('}');
        if (start < 0 || end <= start) throw new ApiException(400, "AI response does not contain a JSON object.");
        return t[start..(end + 1)];
    }

    private static String StripFences(String text)
    {
        var t = text.Trim();
        if (!t.StartsWith("```")) return t;
        var firstLine = t.IndexOf('\n');
        if (firstLine < 0) return t.Trim('`', ' ');
        t = t[(firstLine + 1)..];
        var fence = t.LastIndexOf("```", StringComparison.Ordinal);
        if (fence >= 0) t = t[..fence];
        return t.Trim();
    }

    private static async Task<String> CallAsync(IDataStudioAi ai, String prompt, String data, CancellationToken cancellationToken)
    {
        EnsureAi(ai);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var text = await ai.ChatAsync(prompt, data, cts.Token).ConfigureAwait(false);
            if (text.IsNullOrWhiteSpace()) throw new ApiException(502, "AI returned an empty response.");
            return text;
        }
        catch (ApiException) { throw; }
        catch (OperationCanceledException) { throw new ApiException(504, "AI request timed out."); }
        catch (Exception ex) { throw new ApiException(502, "AI call failed: " + ex.GetTrue().Message); }
    }

    private static void EnsureAi(IDataStudioAi ai)
    {
        if (ai == null) throw new ApiException(500, "AI service is not registered.");
        if (!ai.Enabled) throw new ApiException(400, "AI is not enabled. Turn on AISwitch in system settings.");
    }

    private static StudioAiSuggestion Save(String kind, Int32 targetId, String targetName, String? prompt, String resultJson, String? model, String hash, IManageUser? user, String? ip)
    {
        var entity = new StudioAiSuggestion
        {
            Kind = kind,
            TargetId = targetId,
            TargetName = Limit(targetName, 100) ?? "",
            Prompt = Limit(prompt, 2000) ?? "",
            ResultJson = resultJson,
            Status = "Pending",
            Model = Limit(model, 50) ?? "",
            PromptHash = hash,
            CreateUser = user?.Name,
            CreateIP = ip,
            CreateTime = DateTime.Now,
        };
        entity.Insert();
        return entity;
    }

    private static void SaveFailed(String kind, Int32 targetId, String targetName, String? prompt, String? model, String hash, IManageUser? user, String? ip, String error)
    {
        try
        {
            var entity = new StudioAiSuggestion
            {
                Kind = kind,
                TargetId = targetId,
                TargetName = Limit(targetName, 100) ?? "",
                Prompt = Limit(prompt, 2000) ?? "",
                ResultJson = "",
                Status = "Failed",
                Model = Limit(model, 50) ?? "",
                PromptHash = hash,
                Remark = Limit(error, 500),
                CreateUser = user?.Name,
                CreateIP = ip,
                CreateTime = DateTime.Now,
            };
            entity.Insert();
        }
        catch { }
    }

    private static String? ReadRawArray(JsonElement root, String name)
    {
        if (!root.TryGetProperty(name, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Array) return value.GetRawText();
        if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString();
            if (text.IsNullOrWhiteSpace()) return "[]";
            try { using var doc = JsonDocument.Parse(text!); if (doc.RootElement.ValueKind == JsonValueKind.Array) return text; }
            catch (JsonException) { }
            throw new ApiException(400, String.Format("AI response field [{0}] is not a JSON array.", name));
        }
        if (value.ValueKind == JsonValueKind.Null) return "[]";
        throw new ApiException(400, String.Format("AI response field [{0}] is not a JSON array.", name));
    }

    private static String? ReadString(JsonElement element, String name)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;
        if (!element.TryGetProperty(name, out var value)) return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static Boolean TryReadBool(JsonElement element, String name, out Boolean value)
    {
        value = false;
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var el)) return false;
        if (el.ValueKind == JsonValueKind.True) { value = true; return true; }
        if (el.ValueKind == JsonValueKind.False) { value = false; return true; }
        return false;
    }

    private static Boolean ReadBool(JsonElement? options, String name, Boolean defaultValue)
    {
        if (options == null || options.Value.ValueKind != JsonValueKind.Object) return defaultValue;
        return TryReadBool(options.Value, name, out var value) ? value : defaultValue;
    }

    private static List<String>? ReadStringList(JsonElement? options, String name)
    {
        if (options == null || options.Value.ValueKind != JsonValueKind.Object) return null;
        if (!options.Value.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array) return null;

        var list = new List<String>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && !item.GetString().IsNullOrWhiteSpace()) list.Add(item.GetString()!);
        }
        return list;
    }

    private static String? Limit(String? value, Int32 max)
    {
        if (value == null) return null;
        value = value.Trim();
        return value.Length <= max ? value : value[..max];
    }

    private static String Hash(String text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    #endregion
}
