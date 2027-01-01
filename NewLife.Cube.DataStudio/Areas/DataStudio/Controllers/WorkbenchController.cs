using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Models;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;

/// <summary>数据工坊工作台。汇总连接、数据表、页面、AI 待办与最近更新</summary>
[Area("DataStudio")]
[DisplayName("工作台")]
[Description("数据工坊工作台：元数据概况、待办与最近更新")]
[Menu(90, true, Icon = "Odometer", LastUpdate = "20271231")]
[EntityAuthorize(PermissionFlags.Detail)]
[Route("api/DataStudio/Workbench")]
public class WorkbenchController : ControllerBaseX
{
    /// <summary>获取工作台概览</summary>
    /// <returns>统计、待办与最近更新</returns>
    [HttpGet("overview")]
    [EntityAuthorize(PermissionFlags.Detail)]
    public ApiResponse<DataStudioWorkbenchOverview> Overview()
    {
        var databases = StudioDatabase.FindAll().OrderBy(e => e.Sort).ThenBy(e => e.Id).ToList();
        var tables = StudioTable.FindAll().OrderBy(e => e.Sort).ThenBy(e => e.Id).ToList();
        var columns = StudioColumn.FindAll().ToList();
        var pages = StudioPage.FindAll().OrderBy(e => e.Sort).ThenBy(e => e.Id).ToList();
        var queries = StudioQuery.FindAll().ToList();
        var suggestions = StudioAiSuggestion.FindAll().OrderByDescending(e => e.Id).ToList();
        var versions = StudioPageVersion.FindAll().Where(e => e.Status.EqualIgnoreCase("Draft")).OrderByDescending(e => e.Id).ToList();

        var databasesById = databases.ToDictionary(e => e.Id);
        var tablesById = tables.ToDictionary(e => e.Id);
        var pagesById = pages.ToDictionary(e => e.Id);
        var columnsByTable = columns.GroupBy(e => e.TableId).ToDictionary(e => e.Key, e => e.ToList());
        var queriesByPage = queries.GroupBy(e => e.PageId).ToDictionary(e => e.Key, e => e.ToList());

        var pending = suggestions.Where(e => e.Status.EqualIgnoreCase("Pending")).ToList();
        var overview = new DataStudioWorkbenchOverview
        {
            DatabaseCount = databases.Count,
            ManualDatabaseCount = databases.Count(e => e.IsManual),
            TableCount = tables.Count,
            EnabledTableCount = tables.Count(e => e.Enable),
            PageCount = pages.Count,
            QueryPageCount = pages.Count(e => e.Kind.EqualIgnoreCase("query")),
            DashboardPageCount = pages.Count(e => e.Kind.EqualIgnoreCase("dashboard")),
            CustomPageCount = pages.Count(e => e.Kind.EqualIgnoreCase("custom")),
            PendingSuggestionCount = pending.Count,
            PendingMetadataCount = pending.Count(e => e.Kind.EqualIgnoreCase("metadata")),
            PendingSqlCount = pending.Count(e => e.Kind.EqualIgnoreCase("sql")),
            PendingHtmlCount = pending.Count(e => e.Kind.EqualIgnoreCase("html")),
            PendingDdlCount = pending.Count(e => e.Kind.EqualIgnoreCase("ddl")),
        };

        foreach (var item in databases)
        {
            var own = tables.Where(e => e.DatabaseId == item.Id).ToList();
            overview.Databases.Add(new DataStudioDatabaseBrief
            {
                Id = item.Id,
                Name = item.Name,
                DisplayName = item.DisplayName,
                IsManual = item.IsManual,
                DbType = item.DbType,
                Enable = item.Enable,
                TableCount = own.Count,
                EnabledTableCount = own.Count(e => e.Enable),
                UpdateTime = item.UpdateTime,
            });
        }

        foreach (var item in tables)
        {
            columnsByTable.TryGetValue(item.Id, out var cols);
            overview.Tables.Add(new DataStudioTableBrief
            {
                Id = item.Id,
                Name = item.Name,
                DisplayName = item.DisplayName,
                TableName = item.TableName,
                DatabaseId = item.DatabaseId,
                DatabaseName = databasesById.TryGetValue(item.DatabaseId, out var db) ? db.DisplayName ?? db.Name : null,
                Enable = item.Enable,
                ColumnCount = cols?.Count ?? 0,
                EnabledColumnCount = cols?.Count(e => e.Enable) ?? 0,
                HasRowFilter = !item.RowFilter.IsNullOrWhiteSpace(),
                UpdateTime = item.UpdateTime,
            });
        }

        foreach (var item in pages)
        {
            queriesByPage.TryGetValue(item.Id, out var ownQueries);
            overview.Pages.Add(new DataStudioPageBrief
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                DisplayName = item.DisplayName,
                Kind = item.Kind,
                Enable = item.Enable,
                QueryCount = ownQueries?.Count ?? 0,
                PublishedVersion = item.PublishedVersion,
                UpdateTime = item.UpdateTime,
            });
        }

        foreach (var item in pending.Take(50))
        {
            overview.PendingSuggestions.Add(new DataStudioSuggestionBrief
            {
                Id = item.Id,
                Kind = item.Kind,
                TargetId = item.TargetId,
                TargetName = item.TargetName,
                Status = item.Status,
                Model = item.Model,
                CreateUser = item.CreateUser,
                CreateTime = item.CreateTime,
                Prompt = item.Prompt,
            });
        }

        foreach (var item in queries.Where(e => !e.Enable).OrderByDescending(e => e.UpdateTime).Take(30))
        {
            pagesById.TryGetValue(item.PageId, out var page);
            overview.DisabledQueries.Add(new DataStudioQueryBrief
            {
                Id = item.Id,
                PageId = item.PageId,
                PageCode = page?.Code,
                PageDisplayName = page?.DisplayName ?? page?.Name,
                Name = item.Name,
                DisplayName = item.DisplayName,
                Enable = item.Enable,
                UpdateTime = item.UpdateTime,
            });
        }

        foreach (var item in versions.Take(30))
        {
            pagesById.TryGetValue(item.PageId, out var page);
            overview.PendingVersions.Add(new DataStudioVersionBrief
            {
                Id = item.Id,
                PageId = item.PageId,
                PageCode = page?.Code,
                PageDisplayName = page?.DisplayName ?? page?.Name,
                Version = item.Version,
                Status = item.Status,
                CreateUser = item.CreateUser,
                CreateTime = item.CreateTime,
                Remark = item.Remark,
            });
        }

        var recents = new List<DataStudioRecentBrief>();
        foreach (var item in databases)
        {
            recents.Add(new DataStudioRecentBrief
            {
                Type = "database",
                Title = item.DisplayName ?? item.Name,
                Description = item.IsManual ? "手工连接配置已更新" : "自动同步连接已更新",
                Time = item.UpdateTime,
                Link = "/DataStudio/StudioDatabase",
            });
        }
        foreach (var item in tables)
        {
            recents.Add(new DataStudioRecentBrief
            {
                Type = "table",
                Title = item.DisplayName ?? item.Name,
                Description = "数据表与字段配置已更新",
                Time = item.UpdateTime,
                Link = $"/DataStudio/StudioTable?focus={item.Id}",
            });
        }
        foreach (var item in pages)
        {
            recents.Add(new DataStudioRecentBrief
            {
                Type = "page",
                Title = item.DisplayName ?? item.Name ?? item.Code,
                Description = "页面配置已更新",
                Time = item.UpdateTime,
                Link = $"/DataStudio/StudioPage?focus={item.Id}",
            });
        }
        foreach (var item in pending.Take(20))
        {
            recents.Add(new DataStudioRecentBrief
            {
                Type = "suggestion",
                Title = item.TargetName ?? item.Kind,
                Description = $"{item.Kind} 草稿等待人工处理",
                Time = item.CreateTime,
                Link = $"/DataStudio/Ai?focus={item.Id}",
            });
        }
        foreach (var item in versions.Take(20))
        {
            var page = pagesById.TryGetValue(item.PageId, out var p) ? p : null;
            recents.Add(new DataStudioRecentBrief
            {
                Type = "version",
                Title = $"{page?.DisplayName ?? page?.Name ?? "页面"} v{item.Version}",
                Description = "HTML 草稿等待审批",
                Time = item.CreateTime,
                Link = $"/DataStudio/Ai?focus={item.Id}",
            });
        }
        overview.Recents = recents.OrderByDescending(e => e.Time).Take(6).ToList();

        return new ApiResponse<DataStudioWorkbenchOverview> { Code = 0, Data = overview };
    }
}
