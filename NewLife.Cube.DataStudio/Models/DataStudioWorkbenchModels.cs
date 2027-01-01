using System;
using System.Collections.Generic;

namespace NewLife.Cube.DataStudio.Models;

/// <summary>数据工坊工作台概览。汇总连接、数据表、页面、待办与最近更新，不包含连接串与 SQL 原文</summary>
public class DataStudioWorkbenchOverview
{
    /// <summary>连接总数</summary>
    public Int32 DatabaseCount { get; set; }

    /// <summary>手工连接数</summary>
    public Int32 ManualDatabaseCount { get; set; }

    /// <summary>数据表总数</summary>
    public Int32 TableCount { get; set; }

    /// <summary>启用的数据表数</summary>
    public Int32 EnabledTableCount { get; set; }

    /// <summary>页面总数</summary>
    public Int32 PageCount { get; set; }

    /// <summary>查询页数</summary>
    public Int32 QueryPageCount { get; set; }

    /// <summary>看板页数</summary>
    public Int32 DashboardPageCount { get; set; }

    /// <summary>自定义 HTML 页数</summary>
    public Int32 CustomPageCount { get; set; }

    /// <summary>待处理 AI 建议数</summary>
    public Int32 PendingSuggestionCount { get; set; }

    /// <summary>待处理元数据建议数</summary>
    public Int32 PendingMetadataCount { get; set; }

    /// <summary>待处理 SQL 草稿数</summary>
    public Int32 PendingSqlCount { get; set; }

    /// <summary>待处理 HTML 草稿数</summary>
    public Int32 PendingHtmlCount { get; set; }

    /// <summary>待处理 DDL 草稿数</summary>
    public Int32 PendingDdlCount { get; set; }

    /// <summary>数据连接摘要</summary>
    public IList<DataStudioDatabaseBrief> Databases { get; set; } = [];

    /// <summary>数据表摘要</summary>
    public IList<DataStudioTableBrief> Tables { get; set; } = [];

    /// <summary>页面摘要</summary>
    public IList<DataStudioPageBrief> Pages { get; set; } = [];

    /// <summary>待处理 AI 建议</summary>
    public IList<DataStudioSuggestionBrief> PendingSuggestions { get; set; } = [];

    /// <summary>停用的查询草稿</summary>
    public IList<DataStudioQueryBrief> DisabledQueries { get; set; } = [];

    /// <summary>待审批的 HTML 版本草稿</summary>
    public IList<DataStudioVersionBrief> PendingVersions { get; set; } = [];

    /// <summary>最近更新</summary>
    public IList<DataStudioRecentBrief> Recents { get; set; } = [];
}

/// <summary>工作台数据连接摘要</summary>
public class DataStudioDatabaseBrief
{
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>连接名</summary>
    public String? Name { get; set; }

    /// <summary>显示名</summary>
    public String? DisplayName { get; set; }

    /// <summary>是否手工连接</summary>
    public Boolean IsManual { get; set; }

    /// <summary>数据库类型</summary>
    public String? DbType { get; set; }

    /// <summary>是否启用</summary>
    public Boolean Enable { get; set; }

    /// <summary>引用数据表数</summary>
    public Int32 TableCount { get; set; }

    /// <summary>引用且启用的数据表数</summary>
    public Int32 EnabledTableCount { get; set; }

    /// <summary>更新时间</summary>
    public DateTime UpdateTime { get; set; }
}

/// <summary>工作台数据表摘要</summary>
public class DataStudioTableBrief
{
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>资源编码</summary>
    public String? Name { get; set; }

    /// <summary>显示名</summary>
    public String? DisplayName { get; set; }

    /// <summary>物理表名</summary>
    public String? TableName { get; set; }

    /// <summary>数据连接编号</summary>
    public Int32 DatabaseId { get; set; }

    /// <summary>数据连接名</summary>
    public String? DatabaseName { get; set; }

    /// <summary>是否启用</summary>
    public Boolean Enable { get; set; }

    /// <summary>字段数</summary>
    public Int32 ColumnCount { get; set; }

    /// <summary>启用字段数</summary>
    public Int32 EnabledColumnCount { get; set; }

    /// <summary>是否配置行级权限</summary>
    public Boolean HasRowFilter { get; set; }

    /// <summary>更新时间</summary>
    public DateTime UpdateTime { get; set; }
}

/// <summary>工作台页面摘要</summary>
public class DataStudioPageBrief
{
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>页面编码</summary>
    public String? Code { get; set; }

    /// <summary>名称</summary>
    public String? Name { get; set; }

    /// <summary>显示名</summary>
    public String? DisplayName { get; set; }

    /// <summary>页面类型：query/dashboard/custom</summary>
    public String? Kind { get; set; }

    /// <summary>是否启用</summary>
    public Boolean Enable { get; set; }

    /// <summary>查询数</summary>
    public Int32 QueryCount { get; set; }

    /// <summary>已发布版本号</summary>
    public Int32 PublishedVersion { get; set; }

    /// <summary>更新时间</summary>
    public DateTime UpdateTime { get; set; }
}

/// <summary>工作台 AI 建议摘要</summary>
public class DataStudioSuggestionBrief
{
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>类型：metadata/sql/html/ddl</summary>
    public String? Kind { get; set; }

    /// <summary>目标编号</summary>
    public Int32 TargetId { get; set; }

    /// <summary>目标名称</summary>
    public String? TargetName { get; set; }

    /// <summary>状态</summary>
    public String? Status { get; set; }

    /// <summary>模型</summary>
    public String? Model { get; set; }

    /// <summary>创建人</summary>
    public String? CreateUser { get; set; }

    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }

    /// <summary>提示摘要</summary>
    public String? Prompt { get; set; }
}

/// <summary>工作台停用查询摘要</summary>
public class DataStudioQueryBrief
{
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>所属页面编号</summary>
    public Int32 PageId { get; set; }

    /// <summary>所属页面编码</summary>
    public String? PageCode { get; set; }

    /// <summary>所属页面显示名</summary>
    public String? PageDisplayName { get; set; }

    /// <summary>查询编码</summary>
    public String? Name { get; set; }

    /// <summary>查询显示名</summary>
    public String? DisplayName { get; set; }

    /// <summary>是否启用</summary>
    public Boolean Enable { get; set; }

    /// <summary>更新时间</summary>
    public DateTime UpdateTime { get; set; }
}

/// <summary>工作台待审批 HTML 版本摘要</summary>
public class DataStudioVersionBrief
{
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>所属页面编号</summary>
    public Int32 PageId { get; set; }

    /// <summary>所属页面编码</summary>
    public String? PageCode { get; set; }

    /// <summary>所属页面显示名</summary>
    public String? PageDisplayName { get; set; }

    /// <summary>版本号</summary>
    public Int32 Version { get; set; }

    /// <summary>状态</summary>
    public String? Status { get; set; }

    /// <summary>创建人</summary>
    public String? CreateUser { get; set; }

    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }

    /// <summary>备注</summary>
    public String? Remark { get; set; }
}

/// <summary>工作台最近更新条目</summary>
public class DataStudioRecentBrief
{
    /// <summary>类型：database/table/page/suggestion/version</summary>
    public String? Type { get; set; }

    /// <summary>标题</summary>
    public String? Title { get; set; }

    /// <summary>说明</summary>
    public String? Description { get; set; }

    /// <summary>时间</summary>
    public DateTime Time { get; set; }

    /// <summary>跳转地址</summary>
    public String? Link { get; set; }
}

/// <summary>数据连接测试结果</summary>
public class DataStudioConnectionTestResult
{
    /// <summary>是否成功</summary>
    public Boolean Success { get; set; }

    /// <summary>耗时毫秒</summary>
    public Int64 ElapsedMs { get; set; }

    /// <summary>错误消息</summary>
    public String? Message { get; set; }
}
