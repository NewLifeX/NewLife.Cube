using System.Text.Json;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>查询页与看板页定义服务。按当前用户裁剪查询，不向前端暴露 SQL 与连接信息</summary>
public static class DataStudioPageService
{
    /// <summary>页面类型：查询页</summary>
    public const String KindQuery = "query";

    /// <summary>页面类型：看板页</summary>
    public const String KindDashboard = "dashboard";

    /// <summary>页面类型：自定义 HTML</summary>
    public const String KindCustom = "custom";

    /// <summary>构建页面运行时定义</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="user">当前用户</param>
    /// <returns>页面定义（不含 SQL）</returns>
    public static Dictionary<String, Object?> BuildDefinition(StudioPage page, IManageUser? user)
    {
        if (page == null) throw new ArgumentNullException(nameof(page));

        var queries = new List<Dictionary<String, Object?>>();
        foreach (var query in StudioQuery.FindAllByPageId(page.Id).Where(e => e.Enable).OrderBy(e => e.Sort).ThenBy(e => e.Id))
        {
            if (!CanRunQuery(page, query, user)) continue;

            var parameters = DataStudioQueryService.ParseParameters(query.Parameters)
                .Select(e => new Dictionary<String, Object?>
                {
                    ["name"] = e.Name,
                    ["label"] = e.Label ?? e.Name,
                    ["type"] = e.Type,
                    ["required"] = e.Required,
                    ["default"] = e.Default,
                    ["description"] = e.Description,
                })
                .ToList();
            var fields = DataStudioQueryService.ParseFields(query.Fields)
                .Select(e => new Dictionary<String, Object?>
                {
                    ["name"] = e.Name,
                    ["label"] = e.Label ?? e.Name,
                    ["type"] = e.Type,
                })
                .ToList();

            queries.Add(new Dictionary<String, Object?>
            {
                ["id"] = query.Id,
                ["name"] = query.Name,
                ["displayName"] = query.DisplayName ?? query.Name,
                ["parameters"] = parameters,
                ["fields"] = fields,
                ["maxRows"] = query.MaxRows > 0 ? Math.Min(query.MaxRows, DataStudioQueryService.HardMaxRows) : DataStudioQueryService.DefaultMaxRows,
                ["timeout"] = query.Timeout > 0 ? Math.Min(query.Timeout, DataStudioQueryService.HardTimeout) : DataStudioQueryService.DefaultTimeout,
                ["cacheSeconds"] = query.CacheSeconds,
            });
        }

        return new Dictionary<String, Object?>
        {
            ["code"] = page.Code,
            ["name"] = page.Name ?? page.Code,
            ["displayName"] = page.DisplayName ?? page.Name ?? page.Code,
            ["kind"] = NormalizeKind(page.Kind),
            ["route"] = page.Route,
            ["layout"] = ParseJsonObject(page.Layout),
            ["publishedVersion"] = page.PublishedVersion,
            ["queries"] = queries,
        };
    }

    /// <summary>判断当前用户是否可执行指定查询</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="query">查询元数据</param>
    /// <param name="user">当前用户</param>
    /// <returns>是否可执行</returns>
    public static Boolean CanRunQuery(StudioPage page, StudioQuery query, IManageUser? user)
    {
        if (page == null || query == null || !query.Enable) return false;

        return CanAccessQuery(page, query, user);
    }

    /// <summary>检查查询权限菜单。查询权限菜单存在时要求查看权限</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="query">查询元数据</param>
    /// <param name="user">当前用户</param>
    /// <returns>是否有权限</returns>
    public static Boolean CanAccessQuery(StudioPage page, StudioQuery query, IManageUser? user)
    {
        var menu = DataStudioMenuService.EnsureQueryMenu(page, query);
        if (menu == null) return true;

        return DataStudioAuth.Has(user, menu, PermissionFlags.Detail);
    }

    /// <summary>归一页面类型</summary>
    /// <param name="kind">类型文本</param>
    /// <returns>归一后的类型</returns>
    public static String NormalizeKind(String? kind)
    {
        if (kind.IsNullOrWhiteSpace()) return KindQuery;
        return kind.Trim().ToLowerInvariant();
    }

    /// <summary>解析布局 JSON</summary>
    /// <param name="layout">布局文本</param>
    /// <returns>解析后的 JSON；无效时返回 null</returns>
    public static JsonElement? ParseJsonObject(String? layout)
    {
        if (layout.IsNullOrWhiteSpace()) return null;
        try
        {
            using var doc = JsonDocument.Parse(layout!);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
