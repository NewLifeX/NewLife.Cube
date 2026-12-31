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

/// <summary>智页 AI 助手接口。负责生成记录、配额、人工接受与驳回，不自动发布</summary>
[Area("SmartPage")]
[Route("api/SmartPage/Ai")]
public class AiController : ControllerBaseX
{
    private readonly ISmartPageAi _ai;

    /// <summary>实例化</summary>
    /// <param name="ai">智页 AI 调用</param>
    public AiController(ISmartPageAi ai) => _ai = ai;

    private IManageUser Actor => CurrentUser ?? throw new ApiException(401, "Authentication failed.");

    private String? UserIp => HttpContext.GetUserHost();

    private IMenu Demand(PermissionFlags flag)
    {
        var menu = SmartPageMenuService.EnsureAiMenu();
        SmartPageAuth.Demand(Actor, menu, flag);
        return menu!;
    }

    #region 列表与配额
    /// <summary>查询生成记录</summary>
    /// <param name="kind">类型：metadata/sql/html/ddl</param>
    /// <param name="status">状态：Pending/Accepted/Rejected/Executed/Failed</param>
    /// <param name="targetId">目标编号</param>
    /// <param name="pageIndex">页码</param>
    /// <param name="pageSize">每页数量</param>
    /// <returns>分页记录</returns>
    [HttpGet]
    public ApiListResponse<ModelAiSuggestionModel> List(String? kind = null, String? status = null, Int32? targetId = null, Int32 pageIndex = 1, Int32 pageSize = 20)
    {
        Demand(PermissionFlags.Detail);
        if (pageIndex < 1) pageIndex = 1;
        if (pageSize <= 0) pageSize = 20;
        if (pageSize > 200) pageSize = 200;

        IEnumerable<ModelAiSuggestion> query = ModelAiSuggestion.FindAll();
        if (!kind.IsNullOrEmpty()) query = query.Where(e => e.Kind.EqualIgnoreCase(kind));
        if (!status.IsNullOrEmpty()) query = query.Where(e => e.Status.EqualIgnoreCase(status));
        if (targetId.HasValue) query = query.Where(e => e.TargetId == targetId.Value);

        var all = query.OrderByDescending(e => e.Id).ToList();
        var data = all.Skip((pageIndex - 1) * pageSize).Take(pageSize).Select(e => e.ToModel()).ToList();

        return new ApiListResponse<ModelAiSuggestionModel>
        {
            Code = 0,
            Data = data,
            Page = new PageModel { PageIndex = pageIndex, PageSize = pageSize, TotalCount = all.Count },
        };
    }

    /// <summary>获取单条生成记录</summary>
    /// <param name="id">编号</param>
    /// <returns>记录</returns>
    [HttpGet("{id:int}")]
    public ApiResponse<ModelAiSuggestionModel> Get(Int32 id)
    {
        Demand(PermissionFlags.Detail);
        var entity = ModelAiSuggestion.FindById(id) ?? throw new ApiException(404, "Suggestion was not found.");
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>当前用户 AI 配额</summary>
    /// <returns>配额状态</returns>
    [HttpGet("quota")]
    public ApiResponse<Dictionary<String, Object?>> Quota()
    {
        Demand(PermissionFlags.Detail);
        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = SmartPageAiQuota.Status(Actor) };
    }
    #endregion

    #region 生成
    /// <summary>生成元数据建议</summary>
    /// <param name="body">请求体：{ tableId, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("metadata")]
    public async Task<ApiResponse<ModelAiSuggestionModel>> SuggestMetadata([FromBody] JsonElement body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var tableId = SmartPageApiHelper.GetInt(body, "tableId");
        var table = ModelTable.FindById(tableId) ?? throw new ApiException(404, "Table was not found.");
        var columns = ModelColumn.FindAllByTableId(table.Id).OrderBy(e => e.Sort).ThenBy(e => e.Id).ToList();
        SmartPageAiQuota.Check(user);

        var entity = await SmartPageAiService.SuggestMetadataAsync(_ai, table, columns, SmartPageApiHelper.GetString(body, "prompt"), user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>生成 SQL 草稿</summary>
    /// <param name="body">请求体：{ pageId, queryId, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("sql")]
    public async Task<ApiResponse<ModelAiSuggestionModel>> SuggestSql([FromBody] JsonElement body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var pageId = SmartPageApiHelper.GetInt(body, "pageId");
        var queryId = SmartPageApiHelper.GetInt(body, "queryId");
        var page = ModelPage.FindById(pageId) ?? throw new ApiException(404, "Page was not found.");
        var query = ModelQuery.FindById(queryId) ?? throw new ApiException(404, "Query was not found.");
        if (query.PageId != page.Id) throw new ApiException(400, "Query does not belong to the page.");
        SmartPageAiQuota.Check(user);

        var entity = await SmartPageAiService.SuggestSqlAsync(_ai, page, query, SmartPageApiHelper.GetString(body, "prompt"), user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>生成自定义 HTML 草稿</summary>
    /// <param name="body">请求体：{ pageId, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("html")]
    public async Task<ApiResponse<ModelAiSuggestionModel>> SuggestHtml([FromBody] JsonElement body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var pageId = SmartPageApiHelper.GetInt(body, "pageId");
        var page = ModelPage.FindById(pageId) ?? throw new ApiException(404, "Page was not found.");
        SmartPageAiQuota.Check(user);

        var entity = await SmartPageAiService.SuggestHtmlAsync(_ai, page, SmartPageApiHelper.GetString(body, "prompt"), user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>生成 DDL 草稿</summary>
    /// <param name="body">请求体：{ databaseId, tableName?, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("ddl")]
    public async Task<ApiResponse<ModelAiSuggestionModel>> SuggestDdl([FromBody] JsonElement body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var databaseId = SmartPageApiHelper.GetInt(body, "databaseId");
        var database = ModelDatabase.FindById(databaseId) ?? throw new ApiException(404, "Database was not found.");
        SmartPageAiQuota.Check(user);

        var entity = await SmartPageAiService.SuggestDdlAsync(_ai, database, SmartPageApiHelper.GetString(body, "tableName"), SmartPageApiHelper.GetString(body, "prompt"), user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }
    #endregion

    #region 人工处理
    /// <summary>接受建议</summary>
    /// <param name="id">建议编号</param>
    /// <param name="options">选项：metadata { columns?, applyTable? }；html { allowList? }</param>
    /// <returns>更新后的记录</returns>
    [HttpPost("{id:int}/accept")]
    public ApiResponse<ModelAiSuggestionModel> Accept(Int32 id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JsonElement? options = null)
    {
        Demand(PermissionFlags.Update);
        var entity = SmartPageAiService.Accept(id, options, Actor, UserIp);
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>驳回建议</summary>
    /// <param name="id">建议编号</param>
    /// <param name="body">请求体：{ remark? }</param>
    /// <returns>更新后的记录</returns>
    [HttpPost("{id:int}/reject")]
    public ApiResponse<ModelAiSuggestionModel> Reject(Int32 id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JsonElement? body = null)
    {
        Demand(PermissionFlags.Update);
        var remark = body.HasValue ? SmartPageApiHelper.GetString(body.Value, "remark") : null;
        var entity = SmartPageAiService.Reject(id, remark, Actor, UserIp);
        return new ApiResponse<ModelAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }
    #endregion
}
