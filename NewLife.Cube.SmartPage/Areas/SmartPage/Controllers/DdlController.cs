using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
using NewLife.Model;
using NewLife.Remoting;
using NewLife.Web;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>AI 建模 DDL 执行接口。审批与驳回复用 AI 建议接口</summary>
[Area("SmartPage")]
[Route("api/SmartPage/Ddl")]
public class DdlController : ControllerBaseX
{
    private IManageUser Actor => CurrentUser ?? throw new ApiException(401, "Authentication failed.");

    /// <summary>执行已审批的 DDL 草稿</summary>
    /// <param name="id">建议编号</param>
    /// <returns>执行后的记录</returns>
    [HttpPost("{id:int}/execute")]
    public ApiResponse<ModelAiSuggestionModel> Execute(Int32 id)
    {
        var menu = SmartPageMenuService.EnsureAiMenu();
        // 执行 DDL 属于高危动作，要求删除权限位，与审批分离
        SmartPageAuth.Demand(Actor, menu, PermissionFlags.Delete);

        var suggestion = ModelAiSuggestion.FindById(id) ?? throw new ApiException(404, "DDL draft was not found.");
        var entity = SmartPageDdlService.Execute(suggestion, Actor, HttpContext.GetUserHost());
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }
}
