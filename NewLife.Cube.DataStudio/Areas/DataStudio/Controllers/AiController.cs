using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Models;
using NewLife.Cube.DataStudio.Services;
using NewLife.Model;
using NewLife.Remoting;
using NewLife.Web;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Controllers;

/// <summary>数据工坊 AI 助手接口。负责生成记录、配额、人工接受与驳回，不自动发布</summary>
[Route("api/DataStudio/Ai")]
public class AiController : ControllerBaseX
{
    private readonly IDataStudioAi _ai;

    /// <summary>实例化</summary>
    /// <param name="ai">数据工坊 AI 调用</param>
    public AiController(IDataStudioAi ai) => _ai = ai;

    private IManageUser Actor => CurrentUser ?? throw new ApiException(401, "Authentication failed.");

    private String? UserIp => HttpContext.GetUserHost();

    private IMenu Demand(PermissionFlags flag)
    {
        var menu = DataStudioMenuService.EnsureAiMenu();
        DataStudioAuth.Demand(Actor, menu, flag);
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
    public ApiListResponse<StudioAiSuggestionModel> List(String? kind = null, String? status = null, Int32? targetId = null, Int32 pageIndex = 1, Int32 pageSize = 20)
    {
        Demand(PermissionFlags.Detail);
        if (pageIndex < 1) pageIndex = 1;
        if (pageSize <= 0) pageSize = 20;
        if (pageSize > 200) pageSize = 200;

        IEnumerable<StudioAiSuggestion> query = StudioAiSuggestion.FindAll();
        if (!kind.IsNullOrEmpty()) query = query.Where(e => e.Kind.EqualIgnoreCase(kind));
        if (!status.IsNullOrEmpty()) query = query.Where(e => e.Status.EqualIgnoreCase(status));
        if (targetId.HasValue) query = query.Where(e => e.TargetId == targetId.Value);

        var all = query.OrderByDescending(e => e.Id).ToList();
        var data = all.Skip((pageIndex - 1) * pageSize).Take(pageSize).Select(e => e.ToModel()).ToList();

        return new ApiListResponse<StudioAiSuggestionModel>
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
    public ApiResponse<StudioAiSuggestionModel> Get(Int32 id)
    {
        Demand(PermissionFlags.Detail);
        var entity = StudioAiSuggestion.FindById(id) ?? throw new ApiException(404, "Suggestion was not found.");
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>当前用户 AI 配额</summary>
    /// <returns>配额状态</returns>
    [HttpGet("quota")]
    public ApiResponse<Dictionary<String, Object?>> Quota()
    {
        Demand(PermissionFlags.Detail);
        return new ApiResponse<Dictionary<String, Object?>> { Code = 0, Data = DataStudioAiQuota.Status(Actor) };
    }
    #endregion

    #region 生成
    /// <summary>生成元数据建议</summary>
    /// <param name="body">请求体：{ tableId, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("metadata")]
    public async Task<ApiResponse<StudioAiSuggestionModel>> SuggestMetadata([FromBody] DataStudioAiMetadataRequest body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var table = StudioTable.FindById(body.TableId) ?? throw new ApiException(404, "Table was not found.");
        var columns = StudioColumn.FindAllByTableId(table.Id).OrderBy(e => e.Sort).ThenBy(e => e.Id).ToList();
        DataStudioAiQuota.Check(user);

        var entity = await DataStudioAiService.SuggestMetadataAsync(_ai, table, columns, body.Prompt, user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>生成 SQL 草稿</summary>
    /// <param name="body">请求体：{ pageId, queryId, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("sql")]
    public async Task<ApiResponse<StudioAiSuggestionModel>> SuggestSql([FromBody] DataStudioAiSqlRequest body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var page = StudioPage.FindById(body.PageId) ?? throw new ApiException(404, "Page was not found.");
        var query = StudioQuery.FindById(body.QueryId) ?? throw new ApiException(404, "Query was not found.");
        if (query.PageId != page.Id) throw new ApiException(400, "Query does not belong to the page.");
        DataStudioAiQuota.Check(user);

        var entity = await DataStudioAiService.SuggestSqlAsync(_ai, page, query, body.Prompt, user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>生成自定义 HTML 草稿</summary>
    /// <param name="body">请求体：{ pageId, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("html")]
    public async Task<ApiResponse<StudioAiSuggestionModel>> SuggestHtml([FromBody] DataStudioAiHtmlRequest body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var page = StudioPage.FindById(body.PageId) ?? throw new ApiException(404, "Page was not found.");
        DataStudioAiQuota.Check(user);

        var entity = await DataStudioAiService.SuggestHtmlAsync(_ai, page, body.Prompt, user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>生成 DDL 草稿</summary>
    /// <param name="body">请求体：{ databaseId, tableName?, prompt? }</param>
    /// <returns>待处理建议</returns>
    [HttpPost("ddl")]
    public async Task<ApiResponse<StudioAiSuggestionModel>> SuggestDdl([FromBody] DataStudioAiDdlRequest body)
    {
        Demand(PermissionFlags.Insert);
        var user = Actor;
        var database = StudioDatabase.FindById(body.DatabaseId) ?? throw new ApiException(404, "Database was not found.");
        DataStudioAiQuota.Check(user);

        var entity = await DataStudioAiService.SuggestDdlAsync(_ai, database, body.TableName, body.Prompt, user, UserIp, HttpContext.RequestAborted);
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }
    #endregion

    #region 人工处理
    /// <summary>接受建议</summary>
    /// <param name="id">建议编号</param>
    /// <param name="options">选项：metadata { columns?, applyTable? }；html { allowList? }</param>
    /// <returns>更新后的记录</returns>
    [HttpPost("{id:int}/accept")]
    public ApiResponse<StudioAiSuggestionModel> Accept(Int32 id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DataStudioAiAcceptRequest? options = null)
    {
        Demand(PermissionFlags.Update);
        var entity = DataStudioAiService.AcceptRequest(id, options, Actor, UserIp);
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }

    /// <summary>驳回建议</summary>
    /// <param name="id">建议编号</param>
    /// <param name="body">请求体：{ remark? }</param>
    /// <returns>更新后的记录</returns>
    [HttpPost("{id:int}/reject")]
    public ApiResponse<StudioAiSuggestionModel> Reject(Int32 id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DataStudioAiRejectRequest? body = null)
    {
        Demand(PermissionFlags.Update);
        var remark = body?.Remark;
        var entity = DataStudioAiService.Reject(id, remark, Actor, UserIp);
        return new ApiResponse<StudioAiSuggestionModel> { Code = 0, Data = entity.ToModel() };
    }
    #endregion
}
