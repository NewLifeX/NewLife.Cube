using System.ComponentModel;
using System.Reflection;
using System.Text.RegularExpressions;
using NewLife.Cube.ViewModels;
using NewLife.Serialization;
using XCode;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>页面元数据构建器。视图自描述，每个视图直接输出完整字段数组</summary>
/// <remarks>
/// 不下发字段注册表与 patch 差异：list/form/add/detail/search 各自完整可渲染，
/// 消费端无需合并。用户列偏好通过 list.order / list.hidden 表达。
/// </remarks>
internal static class PageMetaBuilder
{
    #region 视图
    /// <summary>构建自描述字段数组</summary>
    /// <param name="fields">字段集合</param>
    /// <param name="skip">需要跳过的字段判定。为空时输出全部字段</param>
    /// <param name="form">是否输出表单必填标记</param>
    /// <returns>字段字典数组，含 name 与 virtual 标记，表单另含 required 布尔值</returns>
    public static List<IDictionary<String, Object>> BuildFields(IEnumerable<DataField> fields, Func<DataField, Boolean> skip = null, Boolean form = false)
    {
        var list = new List<IDictionary<String, Object>>();
        if (fields == null) return list;

        foreach (var field in fields)
        {
            // 敏感字段（密码等）不具备只读展示语义，列表/详情/编辑表单按判定跳过
            if (skip != null && skip(field)) continue;

            var dic = field.ToDictionary();
            // 表单始终下发布尔值，包括 false，避免客户端因缺省标记重新推导必填。
            if (form) dic["required"] = IsRequired(field, dic);
            // 非实体列（链接列、虚拟查询项）由前端只读渲染或交给渲染器
            if (field.Field == null) dic["virtual"] = true;
            // 列表默认隐藏但保留在可用列中，前端表格设置可重新打开
            if (field is ListField { Visible: false }) dic["visible"] = false;
            list.Add(dic);
        }

        return list;
    }

    /// <summary>确定表单字段是否必填</summary>
    /// <param name="field">字段定义</param>
    /// <param name="meta">待下发的字段元数据</param>
    /// <returns>是否要求用户填写</returns>
    private static Boolean IsRequired(DataField field, IDictionary<String, Object> meta)
    {
        // 可编辑映射控件提交关联键，虚拟显示属性本身通常是只读的。
        var mapped = !field.MapField.IsNullOrEmpty();
        var itemType = field.ItemType?.Trim().ToLowerInvariant();
        if (field.PrimaryKey || field.ReadOnly && !mapped || itemType == "readonly")
            return false;

        // 显式设置优先于默认推导。Nullable 描述数据库可空性，RequiredOverride 描述表单要求。
        // 布尔开关有默认值，映射属性通过关联键提交，审计字段通常由服务端填充，三者默认选填。
        var required = field.RequiredOverride ??
            (!mapped && field.Type != typeof(Boolean) && !field.Nullable && !FieldCollection.IsAuditField(field.Name));
        // 控件最终退化为只读展示时，无法要求用户填写，即使控制器显式设置了必填。
        return required && IsEditableFormField(field, meta, mapped, itemType);
    }

    /// <summary>判断字段能否渲染为可编辑的表单控件</summary>
    /// <param name="field">字段定义</param>
    /// <param name="meta">包含数据源及 LOV 配置的字段元数据</param>
    /// <param name="mapped">是否绑定关联键</param>
    /// <param name="itemType">规范化后的控件类型</param>
    /// <returns>是否可编辑</returns>
    private static Boolean IsEditableFormField(DataField field, IDictionary<String, Object> meta, Boolean mapped, String itemType)
    {
        // 普通字段有默认输入控件。映射字段和 Guid 可能仅能只读展示，需要进一步判断。
        if (!mapped && field.Type != typeof(Guid)) return true;

        // 与 Vue 的控件映射一致。无法识别的 ItemType 继续走字段类型的默认分支。
        if (itemType is "json" or "html" or "richtext" or "markdown" or "color" or "icon"
            or "mail" or "email" or "mobile" or "phone" or "fax" or "password" or "url" or "textarea" or "number"
            or "avatar" or "attachment" or "percent" or "percentage" or "money" or "area" or "area1" or "area2"
            or "area3" or "area4" or "singleselect" or "multipleselect" or "lovtable" or "lovtablemulti")
            return true;
        // 文件、图片、时长及带精度参数的 decimal 控件允许类型后缀或参数。
        if (itemType != null && (itemType.StartsWith("file", StringComparison.Ordinal) ||
                                 itemType.StartsWith("image", StringComparison.Ordinal) ||
                                 itemType.StartsWith("timespan", StringComparison.Ordinal) ||
                                 Regex.IsMatch(itemType, @"^decimal\(\s*\d+\s*,\s*\d+\s*\)$")))
            return true;

        // 未指定可编辑控件的映射字段，只有 LOV、非空选项数据源或数值关联键能提供输入能力。
        // 其余映射字段以及未配置专用控件的 Guid 按只读处理。
        return mapped && (meta.ContainsKey("lovCode") ||
                          meta.TryGetValue("dataSource", out var source) && source is IDictionary<String, String> { Count: > 0 } ||
                          field.MapTypeName?.Trim() is "Int32" or "Int64" or "Decimal" or "Double" or "Single");
    }

    /// <summary>为 TraceId 列表字段生成星尘追踪链接。控制器显式设置 Url 时不覆盖</summary>
    /// <param name="fields">列表字段集合（就地修改）</param>
    /// <param name="starWeb">星尘 Web 地址。为空时不生成链接</param>
    public static void ApplyTraceUrl(IEnumerable<DataField> fields, String starWeb)
    {
        if (fields == null || starWeb.IsNullOrEmpty()) return;

        // 只处理显式的 TraceId 列；控制器已自定义链接（如 LogController）时以控制器为准
        var field = fields.OfType<ListField>().FirstOrDefault(e => e.Name.EqualIgnoreCase("TraceId"));
        if (field == null || !field.Url.IsNullOrEmpty()) return;

        field.Url = starWeb.Contains("{traceId}", StringComparison.OrdinalIgnoreCase)
            ? starWeb.Replace("{traceId}", "{TraceId}", StringComparison.OrdinalIgnoreCase)
            : starWeb.TrimEnd('/') + "/trace?id={TraceId}";
        field.Target ??= "_blank";
        // 在请求期填入文字和提示，按当前请求语言本地化；不能在静态构造里写死中文。
        // 字段文字使用已有的 Trace 词条，提示复用 MVC 同一词条，确保 31 种语言都有译文。
        field.Text ??= L.T("Trace");
        field.Title ??= L.T("Distributed tracing for APM; restores the call chain of this event");
    }

    /// <summary>构建搜索区查询项</summary>
    /// <param name="fields">搜索字段集合</param>
    /// <param name="factory">实体工厂，用于识别主时间字段；为空时不生成时间区间</param>
    /// <param name="skip">需要跳过的字段判定。为空时输出全部字段</param>
    /// <returns>查询项数组。Q 收敛为 keyword，主时间字段收敛为 dtStart/dtEnd 区间</returns>
    public static List<IDictionary<String, Object>> BuildSearch(IEnumerable<DataField> fields, IEntityFactory factory = null, Func<DataField, Boolean> skip = null)
    {
        var list = BuildFields(fields, skip);
        foreach (var dic in list)
        {
            if (dic.TryGetValue("name", out var name) && String.Equals(name as String, "Q", StringComparison.OrdinalIgnoreCase)
                && !dic.ContainsKey("primaryKey")
                && (!dic.TryGetValue("typeName", out var value) || value is String typeName && typeName.EqualIgnoreCase("String"))
                && !dic.ContainsKey("queryName"))
            {
                dic["name"] = "q";
                dic["kind"] = "keyword";
            }
        }

        // 主时间字段统一收敛为 dtStart/dtEnd，后端默认 Search 已按这两个参数拼接区间
        var masterTime = factory?.MasterTime;
        if (masterTime != null)
        {
            String displayName = null;
            var masterField = list.FirstOrDefault(e => String.Equals(e.TryGetValue("name", out var n) ? n as String : null, masterTime.Name, StringComparison.OrdinalIgnoreCase));
            if (masterField != null && masterField.TryGetValue("displayName", out var dn)) displayName = dn as String;

            // MasterTime 可能是雪花主键（DataScale=time）：主键显示名（如“编号”）不适合当区间标题，
            // 且时间过滤实际由实体的创建/更新时间承担（控制器从 dtStart 换算雪花区间），
            // 因此借用该时间字段的显示名，并把它从搜索项里摘掉，避免搜索区出现两个含义相同的时间区间
            if (masterTime.Type != typeof(DateTime))
            {
                if (TryRemoveTimeField(list, "CreateTime", out var timeName) || TryRemoveTimeField(list, "UpdateTime", out timeName))
                    displayName = timeName;
                else
                {
                    // 搜索字段里没有时间字段时，退回实体字段的显示名（按请求语言翻译）
                    var timeField = factory.Fields.FirstOrDefault(e => e.Name.EqualIgnoreCase("CreateTime"))
                        ?? factory.Fields.FirstOrDefault(e => e.Name.EqualIgnoreCase("UpdateTime"));
                    if (timeField != null && !timeField.DisplayName.IsNullOrEmpty()) displayName = L.T(timeField.DisplayName);
                }
            }

            list.RemoveAll(e => String.Equals(e.TryGetValue("name", out var n) ? n as String : null, masterTime.Name, StringComparison.OrdinalIgnoreCase));

            list.Add(new Dictionary<String, Object>
            {
                ["kind"] = "range",
                ["name"] = "dtStart",
                ["end"] = "dtEnd",
                ["field"] = masterTime.Name,
                ["displayName"] = displayName.IsNullOrEmpty() ? masterTime.DisplayName : displayName,
                ["typeName"] = "DateTime",
                // 列表主时间筛选统一按自然日选择：前端用单日期区间，不暴露时分秒
                ["itemType"] = "Date",
            });
        }

        return list;
    }

    /// <summary>从字段输出列表中摘除指定字段，并取出其显示名</summary>
    /// <param name="list">已构建的字段输出列表（就地修改）</param>
    /// <param name="name">字段名</param>
    /// <param name="displayName">被摘除字段的显示名，可能为空</param>
    /// <returns>是否找到并摘除</returns>
    private static Boolean TryRemoveTimeField(List<IDictionary<String, Object>> list, String name, out String displayName)
    {
        displayName = null;

        var index = list.FindIndex(e => String.Equals(e.TryGetValue("name", out var n) ? n as String : null, name, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return false;

        if (list[index].TryGetValue("displayName", out var dn) && dn is String str) displayName = str;
        list.RemoveAt(index);

        return true;
    }

    /// <summary>构建实体标识块</summary>
    /// <param name="entityType">实体类型</param>
    /// <param name="factory">实体工厂，可为空（单对象页）</param>
    /// <returns>实体名称、显示名与主键名</returns>
    public static IDictionary<String, Object> BuildEntity(Type entityType, IEntityFactory factory)
    {
        var dic = new Dictionary<String, Object>(StringComparer.OrdinalIgnoreCase);
        if (entityType == null) return dic;

        var name = entityType.Name;
        var displayName = entityType.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName
            ?? factory?.Table?.DataTable?.DisplayName;
        var primaryKey = factory?.Unique?.Name
            ?? factory?.Table?.PrimaryKeys?.FirstOrDefault()?.Name;

        dic["name"] = name;
        if (!displayName.IsNullOrEmpty()) dic["displayName"] = L.T(displayName);
        if (!primaryKey.IsNullOrEmpty()) dic["primaryKey"] = primaryKey;

        return dic;
    }
    #endregion

    #region 比较
    /// <summary>判断两个字段集合的名称与属性是否完全一致</summary>
    /// <param name="source">基准字段集合</param>
    /// <param name="target">目标字段集合</param>
    /// <returns>名称顺序与属性均一致时返回 true</returns>
    public static Boolean SameFields(IList<DataField> source, IList<DataField> target)
    {
        if (ReferenceEquals(source, target)) return true;
        if (source == null || target == null) return false;
        if (source.Count != target.Count) return false;

        for (var i = 0; i < source.Count; i++)
        {
            var x = source[i];
            var y = target[i];
            if (!String.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase)) return false;
            if (!DictionaryEquals(x.ToDictionary(), y.ToDictionary())) return false;
        }

        return true;
    }

    /// <summary>判断两个已构建的字段输出是否完全一致</summary>
    /// <param name="source">基准字段输出</param>
    /// <param name="target">目标字段输出</param>
    /// <returns>名称顺序与属性均一致时返回 true</returns>
    public static Boolean SameFields(IList<IDictionary<String, Object>> source, IList<IDictionary<String, Object>> target)
    {
        if (ReferenceEquals(source, target)) return true;
        if (source == null || target == null) return false;
        if (source.Count != target.Count) return false;

        for (var i = 0; i < source.Count; i++)
        {
            var x = source[i];
            var y = target[i];
            if (!String.Equals(x.TryGetValue("name", out var xn) ? xn as String : null, y.TryGetValue("name", out var yn) ? yn as String : null, StringComparison.OrdinalIgnoreCase)) return false;
            if (!DictionaryEquals(x, y)) return false;
        }

        return true;
    }

    #endregion

    #region 辅助
    private static Boolean DictionaryEquals(IDictionary<String, Object> x, IDictionary<String, Object> y)
    {
        if (x == null || y == null) return x == y;
        if (x.Count != y.Count) return false;

        foreach (var kv in x)
        {
            if (!y.TryGetValue(kv.Key, out var v) || !ValueEquals(kv.Value, v)) return false;
        }

        return true;
    }

    private static Boolean ValueEquals(Object x, Object y)
    {
        if (Equals(x, y)) return true;
        if (x == null || y == null) return false;
        if (x is String || y is String) return x + "" == y + "";

        return x.ToJson() == y.ToJson();
    }
    #endregion
}
