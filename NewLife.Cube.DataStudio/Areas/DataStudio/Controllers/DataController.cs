using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Services;
using NewLife.Model;
using NewLife.Office.Excel;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Controllers;

/// <summary>标准数据工坊资源接口。按 StudioTable/StudioColumn 元数据提供列表、详情、增删改与导出</summary>
[Route("api/DataStudio/Data")]
public class DataController : ControllerBaseX
{
    #region 辅助
    private IManageUser RequireUser() => CurrentUser ?? throw new ApiException(401, "Authentication failed.");

    private static IMenu DemandMenu(StudioTable table, IManageUser user, PermissionFlags flag)
    {
        Demand(flag, user, table, DataStudioMenuService.EnsureTableMenu(table));

        return DataStudioMenuService.FindMenu(DataStudioMenuService.DataUrlPrefix + table.Name)
            ?? throw new ApiException(403, "Resource menu is unavailable.");
    }

    private static void Demand(PermissionFlags flag, IManageUser user, StudioTable table, IMenu? menu)
    {
        if (menu == null)
            throw new ApiException(403, String.Format("Resource menu of table [{0}] is unavailable.", table?.Name));

        DataStudioAuth.Demand(user, menu, flag);
    }

    private static Dictionary<String, String> ReadQuery(HttpRequest request)
    {
        var dic = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in request.Query)
        {
            dic[item.Key] = item.Value.ToString();
        }
        return dic;
    }

    private DataStudioResource ResolveDemand(String table, PermissionFlags flag)
    {
        var user = RequireUser();
        var resource = DataStudioDataService.Resolve(table);
        DemandMenu(resource.Table, user, flag);
        return resource;
    }

    private String? UserIp => HttpContext.GetUserHost();
    #endregion

    #region 读取接口
    /// <summary>获取标准页元数据</summary>
    /// <param name="table">数据表资源编码</param>
    /// <returns>与实体 /meta 同构的元数据</returns>
    [HttpGet("{table}/meta")]
    public ApiResponse<Object> Meta(String table)
    {
        var user = RequireUser();
        var resource = DataStudioDataService.Resolve(table);
        var menu = DataStudioMenuService.EnsureTableMenu(resource.Table);
        Demand(PermissionFlags.Detail, user, resource.Table, menu);

        var canAdd = DataStudioAuth.Has(user, menu, PermissionFlags.Insert);
        var canUpdate = DataStudioAuth.Has(user, menu, PermissionFlags.Update);
        var canDelete = DataStudioAuth.Has(user, menu, PermissionFlags.Delete);

        var meta = DataStudioDataService.BuildMeta(resource, user, menu, canAdd, canUpdate, canDelete);
        return new ApiResponse<Object> { Code = 0, Data = meta };
    }

    /// <summary>列表查询</summary>
    /// <param name="table">数据表资源编码</param>
    /// <returns>分页数据</returns>
    [HttpGet("{table}")]
    public ApiListResponse<ApiRow> List(String table)
    {
        var resource = ResolveDemand(table, PermissionFlags.Detail);
        var user = RequireUser();
        var result = DataStudioDataService.List(resource, ReadQuery(Request), user);

        return new ApiListResponse<ApiRow> { Code = 0, Data = result.Data, Page = result.Page };
    }

    /// <summary>获取详情</summary>
    /// <param name="table">数据表资源编码</param>
    /// <param name="id">主键值</param>
    /// <returns>详情行</returns>
    [HttpGet("{table}/{id}")]
    public ApiResponse<ApiRow> Get(String table, String id)
    {
        var resource = ResolveDemand(table, PermissionFlags.Detail);
        var row = DataStudioDataService.Get(resource, id, RequireUser());

        return new ApiResponse<ApiRow> { Code = 0, Data = row };
    }
    #endregion

    #region 写入接口
    /// <summary>新增数据</summary>
    /// <param name="table">数据表资源编码</param>
    /// <param name="body">字段值</param>
    /// <returns>新增后的详情行</returns>
    [HttpPost("{table}")]
    public ApiResponse<ApiRow> Insert(String table, [FromBody] JsonElement body)
    {
        var resource = ResolveDemand(table, PermissionFlags.Insert);
        var row = DataStudioDataService.Insert(resource, DataStudioDataService.FromJson(body), RequireUser(), UserIp);

        return new ApiResponse<ApiRow> { Code = 0, Message = "Add succeeded!", Data = row };
    }

    /// <summary>修改数据</summary>
    /// <param name="table">数据表资源编码</param>
    /// <param name="id">主键值</param>
    /// <param name="body">变更字段</param>
    /// <returns>修改后的详情行</returns>
    [HttpPut("{table}/{id}")]
    public ApiResponse<ApiRow> Update(String table, String id, [FromBody] JsonElement body)
    {
        var resource = ResolveDemand(table, PermissionFlags.Update);
        var row = DataStudioDataService.Update(resource, id, DataStudioDataService.FromJson(body), RequireUser(), UserIp);

        return new ApiResponse<ApiRow> { Code = 0, Message = "Save succeeded!", Data = row };
    }

    /// <summary>删除单条数据</summary>
    /// <param name="table">数据表资源编码</param>
    /// <param name="id">主键值</param>
    /// <returns>删除前的详情行</returns>
    [HttpDelete("{table}/{id}")]
    public ApiResponse<ApiRow> Delete(String table, String id)
    {
        var resource = ResolveDemand(table, PermissionFlags.Delete);
        var row = DataStudioDataService.Delete(resource, id, RequireUser(), UserIp);

        return new ApiResponse<ApiRow> { Code = 0, Message = "Delete succeeded!", Data = row };
    }

    /// <summary>批量删除数据</summary>
    /// <param name="table">数据表资源编码</param>
    /// <param name="ids">主键集合，逗号分隔</param>
    /// <returns>删除数量</returns>
    [HttpDelete("{table}")]
    public ApiResponse<Int32> DeleteAll(String table, [FromQuery] String[]? ids = null)
    {
        var resource = ResolveDemand(table, PermissionFlags.Delete);
        var keys = (ids ?? [])
            .SelectMany(e => (e ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(e => e.Length > 0)
            .ToList();
        if (keys.Count == 0) throw new ApiException(400, "No data specified for deletion.");
        if (keys.Count > 100) throw new ApiException(400, "Too many ids to delete at once.");

        var count = DataStudioDataService.DeleteAll(resource, keys, RequireUser(), UserIp);
        return new ApiResponse<Int32> { Code = 0, Message = String.Format("Delete succeeded! Total {0} rows", count), Data = count };
    }
    #endregion

    #region 导出
    /// <summary>导出当前筛选结果</summary>
    /// <param name="table">数据表资源编码</param>
    /// <param name="format">格式：excel/xlsx、csv、json</param>
    /// <returns>文件</returns>
    [HttpGet("{table}/export")]
    public IActionResult Export(String table, String format = "excel")
    {
        var resource = ResolveDemand(table, PermissionFlags.Detail);
        var query = ReadQuery(Request);
        query.Remove("format");
        query.Remove("pageIndex");
        query.Remove("pageSize");

        var rows = DataStudioDataService.Export(resource, query, RequireUser());
        var columns = DataStudioDataService.GetExportColumns(resource);
        var name = resource.Table.DisplayName.IsNullOrEmpty() ? resource.Table.Name : resource.Table.DisplayName;
        var stamp = DateTime.Now.ToString("yyyyMMddHHmmss");

        switch ((format ?? "excel").ToLowerInvariant())
        {
            case "csv":
                return File(BuildCsv(columns, rows), "text/csv; charset=utf-8", $"{name}_{stamp}.csv");
            case "json":
                return File(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(rows)), "application/json; charset=utf-8", $"{name}_{stamp}.json");
            case "excel":
            case "xlsx":
                return File(BuildExcel(columns, rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{name}_{stamp}.xlsx");
            default:
                throw new ApiException(400, String.Format("Unsupported export format: {0}", format));
        }
    }

    private static Byte[] BuildCsv(IList<StudioColumn> columns, IList<ApiRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(String.Join(",", columns.Select(e => CsvEscape(e.DisplayName ?? e.Name))));
        foreach (var row in rows)
        {
            sb.AppendLine(String.Join(",", columns.Select(e => CsvEscape(Convert.ToString(row.TryGetValue(e.Name, out var v) ? v : null, System.Globalization.CultureInfo.InvariantCulture)))));
        }
        // UTF-8 BOM 便于 Excel 识别中文
        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static String CsvEscape(String? value)
    {
        if (value.IsNullOrEmpty()) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    private static Byte[] BuildExcel(IList<StudioColumn> columns, IList<ApiRow> rows)
    {
        using var ms = new MemoryStream();
        using (var excel = new ExcelWriter(ms))
        {
            excel.WriteHeader(null, columns.Select(e => e.DisplayName ?? e.Name).ToList());
            excel.WriteRows(null, rows.Select(row => columns.Select(e => row.TryGetValue(e.Name, out var v) ? v : null).ToArray()));
            excel.Save();
        }
        return ms.ToArray();
    }
    #endregion
}
