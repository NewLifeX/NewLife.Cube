using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>智页页面运行时定义接口</summary>
[Area("SmartPage")]
public class PageController : ControllerBaseX
{
    /// <summary>获取页面定义。查询结果字段白名单与参数声明随定义下发，不包含 SQL 文本</summary>
    /// <param name="code">页面编码</param>
    /// <returns>页面定义</returns>
    [HttpGet("/api/SmartPage/Page/{code}")]
    public ApiResponse<Object> Get(String code)
    {
        var user = CurrentUser ?? throw new ApiException(401, "Authentication failed.");
        var page = ModelPage.FindByCode(code);
        if (page == null || !page.Enable) throw new ApiException(404, String.Format("Page [{0}] was not found or is disabled.", code));

        var menu = SmartPageMenuService.EnsurePageMenu(page);
        SmartPageAuth.Demand(user, menu, PermissionFlags.Detail);

        return new ApiResponse<Object> { Code = 0, Data = SmartPagePageService.BuildDefinition(page, user) };
    }
}
