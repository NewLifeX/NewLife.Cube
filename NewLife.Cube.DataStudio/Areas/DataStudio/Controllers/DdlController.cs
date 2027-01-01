using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Services;
using NewLife.Model;
using NewLife.Remoting;
using NewLife.Web;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Controllers;

/// <summary>AI 建模 DDL 执行接口。审批与驳回复用 AI 建议接口</summary>
[Route("api/DataStudio/Ddl")]
public class DdlController : ControllerBaseX
{
    private IManageUser Actor => CurrentUser ?? throw new ApiException(401, "Authentication failed.");

    /// <summary>执行已审批的 DDL 草稿</summary>
    /// <param name="id">建议编号</param>
    /// <returns>执行后的记录</returns>
    [HttpPost("{id:int}/execute")]
    public ApiResponse<StudioAiSuggestionModel> Execute(Int32 id)
    {
        var menu = DataStudioMenuService.EnsureAiMenu();
        // 执行 DDL 属于高危动作，要求删除权限位，与审批分离
        DataStudioAuth.Demand(Actor, menu, PermissionFlags.Delete);

        var suggestion = StudioAiSuggestion.FindById(id) ?? throw new ApiException(404, "DDL draft was not found.");
        var entity = DataStudioDdlService.Execute(suggestion, Actor, HttpContext.GetUserHost());
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }
}
