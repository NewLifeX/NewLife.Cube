using System.ComponentModel;

namespace NewLife.Cube.DataStudio.Models;

/// <summary>AI 元数据建议请求</summary>
public class DataStudioAiMetadataRequest
{
    /// <summary>数据表编号</summary>
    public Int32 TableId { get; set; }

    /// <summary>用户补充要求</summary>
    public String? Prompt { get; set; }
}

/// <summary>AI SQL 草稿请求</summary>
public class DataStudioAiSqlRequest
{
    /// <summary>页面编号</summary>
    public Int32 PageId { get; set; }

    /// <summary>查询编号（必须为停用状态）</summary>
    public Int32 QueryId { get; set; }

    /// <summary>用户要求</summary>
    public String? Prompt { get; set; }
}

/// <summary>AI 自定义 HTML 草稿请求</summary>
public class DataStudioAiHtmlRequest
{
    /// <summary>页面编号</summary>
    public Int32 PageId { get; set; }

    /// <summary>用户要求</summary>
    public String? Prompt { get; set; }
}

/// <summary>AI DDL 草稿请求</summary>
public class DataStudioAiDdlRequest
{
    /// <summary>数据连接编号</summary>
    public Int32 DatabaseId { get; set; }

    /// <summary>目标表名</summary>
    public String? TableName { get; set; }

    /// <summary>用户要求</summary>
    public String? Prompt { get; set; }
}

/// <summary>AI 建议接受请求。按建议类型使用对应选项</summary>
public class DataStudioAiAcceptRequest
{
    /// <summary>元数据建议：只接受指定字段名的建议；为空表示全部</summary>
    public List<String>? Columns { get; set; }

    /// <summary>元数据建议：是否应用表级建议，默认 true</summary>
    public Boolean? ApplyTable { get; set; }

    /// <summary>HTML 草稿：允许宿主调用的查询编码</summary>
    public List<String>? AllowList { get; set; }
}

/// <summary>AI 建议驳回请求</summary>
public class DataStudioAiRejectRequest
{
    /// <summary>驳回原因</summary>
    public String? Remark { get; set; }
}

/// <summary>自定义 HTML 版本草稿请求</summary>
public class DataStudioHtmlDraftRequest
{
    /// <summary>HTML 内容</summary>
    public String? Content { get; set; }

    /// <summary>动作白名单：允许宿主代为调用的查询编码</summary>
    public List<String>? ActionAllowList { get; set; }

    /// <summary>备注</summary>
    public String? Remark { get; set; }
}

/// <summary>自定义 HTML 审批备注请求</summary>
public class DataStudioHtmlRemarkRequest
{
    /// <summary>备注</summary>
    public String? Remark { get; set; }
}

/// <summary>自定义 HTML 版本操作请求</summary>
public class DataStudioHtmlVersionRequest
{
    /// <summary>版本号</summary>
    public Int32 Version { get; set; }
}

/// <summary>只读查询执行请求</summary>
public class DataStudioQueryRunRequest
{
    /// <summary>查询参数值，键为参数声明名</summary>
    public Dictionary<String, String?>? Params { get; set; }

    /// <summary>页码，从 1 开始；不传则返回全部读取行</summary>
    public Int32? PageIndex { get; set; }

    /// <summary>每页行数；不传或 0 表示不分页</summary>
    public Int32? PageSize { get; set; }
}
