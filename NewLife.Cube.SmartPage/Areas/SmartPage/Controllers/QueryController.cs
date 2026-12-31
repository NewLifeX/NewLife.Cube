using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>智页查询执行接口</summary>
[Area("SmartPage")]
public class QueryController : ControllerBaseX
{
    /// <summary>执行只读查询</summary>
    /// <param name="pageCode">页面编码</param>
    /// <param name="queryName">查询编码</param>
    /// <param name="body">请求体：{ params: {...}, pageIndex, pageSize }</param>
    /// <returns>查询结果</returns>
    [HttpPost("/api/SmartPage/Query/{pageCode}/{queryName}/run")]
    public ApiResponse<SmartPageQueryResult> Run(String pageCode, String queryName, [FromBody] JsonElement body)
    {
        var user = CurrentUser ?? throw new ApiException(401, "Authentication failed.");
        var page = ModelPage.FindByCode(pageCode);
        if (page == null || !page.Enable) throw new ApiException(404, String.Format("Page [{0}] was not found or is disabled.", pageCode));

        var pageMenu = SmartPageMenuService.EnsurePageMenu(page);
        SmartPageAuth.Demand(user, pageMenu, PermissionFlags.Detail);

        var query = ModelQuery.FindByPageIdAndName(page.Id, queryName);
        if (query == null || !query.Enable) throw new ApiException(404, String.Format("Query [{0}/{1}] was not found or is disabled.", pageCode, queryName));

        var queryMenu = SmartPageMenuService.EnsureQueryMenu(page, query);
        if (queryMenu != null) SmartPageAuth.Demand(user, queryMenu, PermissionFlags.Detail);

        var input = new Dictionary<String, Object?>(StringComparer.OrdinalIgnoreCase);
        var pageIndex = 1;
        var pageSize = 0;
        if (body.ValueKind == JsonValueKind.Object)
        {
            foreach (var item in body.EnumerateObject())
            {
                if (item.Name.EqualIgnoreCase("params") || item.Name.EqualIgnoreCase("parameters"))
                {
                    if (item.Value.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var p in item.Value.EnumerateObject())
                            input[p.Name] = SmartPageDataService.ToValue(p.Value);
                    }
                }
                else if (item.Name.EqualIgnoreCase("pageIndex") && item.Value.TryGetInt32(out var pi)) pageIndex = pi;
                else if (item.Name.EqualIgnoreCase("pageSize") && item.Value.TryGetInt32(out var ps)) pageSize = ps;
            }
        }
        if (Request.Query.TryGetValue("pageIndex", out var qpi) && qpi.ToString().ToInt() > 0) pageIndex = qpi.ToString().ToInt();
        if (Request.Query.TryGetValue("pageSize", out var qps) && qps.ToString().ToInt() >= 0) pageSize = qps.ToString().ToInt();

        var result = SmartPageQueryService.Run(query, input, user, pageIndex, pageSize);
        return new ApiResponse<SmartPageQueryResult> { Code = 0, Data = result };
    }
}
