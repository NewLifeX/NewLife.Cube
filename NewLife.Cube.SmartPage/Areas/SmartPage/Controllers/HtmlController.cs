using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
using NewLife.Model;
using NewLife.Remoting;
using NewLife.Web;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>自定义 HTML 页面版本、审批、发布与运行时接口</summary>
[Area("SmartPage")]
[Route("api/SmartPage/Html")]
public class HtmlController : ControllerBaseX
{
    private IManageUser Actor => CurrentUser ?? throw new ApiException(401, "Authentication failed.");

    private String? UserIp => HttpContext.GetUserHost();

    private static ModelPage FindPage(String pageCode)
    {
        var page = ModelPage.FindByCode(pageCode);
        if (page == null) throw new ApiException(404, String.Format("Page [{0}] was not found.", pageCode));
        return page;
    }

    private IMenu Demand(ModelPage page, PermissionFlags flag)
    {
        var menu = SmartPageMenuService.EnsurePageMenu(page);
        SmartPageAuth.Demand(Actor, menu, flag);
        return menu!;
    }

    private static Dictionary<String, Object?> ToModel(ModelPageVersion version, ModelPage page) => new()
    {
        ["id"] = version.Id,
        ["version"] = version.Version,
        ["status"] = version.Status,
        ["content"] = version.Content,
        ["actionAllowList"] = SmartPageHtmlService.ParseAllowList(version.ActionAllowList),
        ["approvedBy"] = version.ApprovedBy,
        ["approvedTime"] = version.ApprovedTime,
        ["remark"] = version.Remark,
        ["createUser"] = version.CreateUser,
        ["createTime"] = version.CreateTime,
        ["updateTime"] = version.UpdateTime,
        ["published"] = page.PublishedVersionId == version.Id,
    };

    #region 运行时
    /// <summary>获取已发布版本的运行时内容</summary>
    /// <param name="pageCode">页面编码</param>
    /// <returns>HTML 与动作白名单</returns>
    [HttpGet("{pageCode}/runtime")]
    public ApiResponse<Dictionary<String, Object?>> Runtime(String pageCode)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Detail);
        var runtime = SmartPageHtmlService.GetRuntime(page);
        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = runtime };
    }
    #endregion

    #region 版本管理
    /// <summary>版本列表</summary>
    /// <param name="pageCode">页面编码</param>
    /// <returns>版本列表（含内容）</returns>
    [HttpGet("{pageCode}/versions")]
    public ApiResponse<IList<Dictionary<String, Object?>>> Versions(String pageCode)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Update);
        var list = SmartPageHtmlService.ListVersions(page).Select(e => ToModel(e, page)).ToList();
        return new ApiResponse<IList<Dictionary<String, Object?>>> { Code = 0, Data = list };
    }

    /// <summary>创建版本草稿</summary>
    /// <param name="pageCode">页面编码</param>
    /// <param name="body">请求体：{ content, actionAllowList?, remark? }</param>
    /// <returns>新版本</returns>
    [HttpPost("{pageCode}/versions")]
    public ApiResponse<Dictionary<String, Object?>> CreateDraft(String pageCode, [FromBody] JsonElement body)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Update);

        var content = SmartPageApiHelper.GetString(body, "content");
        var allowList = SmartPageApiHelper.GetStringArray(body, "actionAllowList");
        var remark = SmartPageApiHelper.GetString(body, "remark");
        var version = SmartPageHtmlService.CreateDraft(page, content, allowList, remark, Actor, UserIp);

        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = ToModel(version, page) };
    }

    /// <summary>审批通过草稿</summary>
    /// <param name="pageCode">页面编码</param>
    /// <param name="version">版本号</param>
    /// <param name="body">请求体：{ remark? }</param>
    /// <returns>更新后的版本</returns>
    [HttpPost("{pageCode}/versions/{version:int}/approve")]
    public ApiResponse<Dictionary<String, Object?>> Approve(String pageCode, Int32 version, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JsonElement? body = null)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Update);
        var remark = body.HasValue ? SmartPageApiHelper.GetString(body.Value, "remark") : null;
        var entity = SmartPageHtmlService.Approve(page, version, remark, Actor, UserIp);
        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = ToModel(entity, page) };
    }

    /// <summary>驳回草稿</summary>
    /// <param name="pageCode">页面编码</param>
    /// <param name="version">版本号</param>
    /// <param name="body">请求体：{ remark? }</param>
    /// <returns>更新后的版本</returns>
    [HttpPost("{pageCode}/versions/{version:int}/reject")]
    public ApiResponse<Dictionary<String, Object?>> Reject(String pageCode, Int32 version, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JsonElement? body = null)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Update);
        var remark = body.HasValue ? SmartPageApiHelper.GetString(body.Value, "remark") : null;
        var entity = SmartPageHtmlService.Reject(page, version, remark, Actor, UserIp);
        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = ToModel(entity, page) };
    }

    /// <summary>发布已审批版本</summary>
    /// <param name="pageCode">页面编码</param>
    /// <param name="body">请求体：{ version }</param>
    /// <returns>发布后的版本</returns>
    [HttpPost("{pageCode}/publish")]
    public ApiResponse<Dictionary<String, Object?>> Publish(String pageCode, [FromBody] JsonElement body)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Update);
        var version = SmartPageApiHelper.GetInt(body, "version");
        var entity = SmartPageHtmlService.Publish(page, version, Actor, UserIp);
        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = ToModel(entity, page) };
    }

    /// <summary>回滚到已审批的历史版本</summary>
    /// <param name="pageCode">页面编码</param>
    /// <param name="body">请求体：{ version }</param>
    /// <returns>目标版本</returns>
    [HttpPost("{pageCode}/rollback")]
    public ApiResponse<Dictionary<String, Object?>> Rollback(String pageCode, [FromBody] JsonElement body)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Update);
        var version = SmartPageApiHelper.GetInt(body, "version");
        var entity = SmartPageHtmlService.Rollback(page, version, Actor, UserIp);
        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = ToModel(entity, page) };
    }

    /// <summary>下线页面</summary>
    /// <param name="pageCode">页面编码</param>
    /// <returns>结果</returns>
    [HttpPost("{pageCode}/offline")]
    public ApiResponse<Object> Offline(String pageCode)
    {
        var page = FindPage(pageCode);
        Demand(page, PermissionFlags.Update);
        SmartPageHtmlService.Offline(page, Actor, UserIp);
        return new ApiResponse<Object> { Code = 0, Data = null };
    }
    #endregion
}
