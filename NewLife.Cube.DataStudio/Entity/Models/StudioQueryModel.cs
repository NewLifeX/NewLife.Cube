#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.DataStudio.Entity;

/// <summary>数据查询。数据工坊的只读 SQL 查询模板</summary>
public partial class StudioQueryModel
{
    #region 属性
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>页面</summary>
    public Int32 PageId { get; set; }

    /// <summary>数据连接</summary>
    public Int32 DatabaseId { get; set; }

    /// <summary>数据表。可选</summary>
    public Int32 TableId { get; set; }

    /// <summary>查询编码</summary>
    public String Name { get; set; }

    /// <summary>显示名</summary>
    public String DisplayName { get; set; }

    /// <summary>SQL 模板。只读查询，@name 参数</summary>
    public String Sql { get; set; }

    /// <summary>参数定义 JSON</summary>
    public String Parameters { get; set; }

    /// <summary>结果字段 JSON</summary>
    public String Fields { get; set; }

    /// <summary>超时秒数</summary>
    public Int32 Timeout { get; set; }

    /// <summary>最大行数</summary>
    public Int32 MaxRows { get; set; }

    /// <summary>缓存秒数</summary>
    public Int32 CacheSeconds { get; set; }

    /// <summary>启用</summary>
    public Boolean Enable { get; set; }

    /// <summary>排序</summary>
    public Int32 Sort { get; set; }

    /// <summary>说明</summary>
    public String Description { get; set; }

    /// <summary>创建者</summary>
    public Int32 CreateUserId { get; set; }

    /// <summary>创建人</summary>
    public String CreateUser { get; set; }

    /// <summary>创建地址</summary>
    public String CreateIP { get; set; }

    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }

    /// <summary>更新者</summary>
    public Int32 UpdateUserId { get; set; }

    /// <summary>更新人</summary>
    public String UpdateUser { get; set; }

    /// <summary>更新地址</summary>
    public String UpdateIP { get; set; }

    /// <summary>更新时间</summary>
    public DateTime UpdateTime { get; set; }
    #endregion

    #region 拷贝
    /// <summary>拷贝模型对象</summary>
    /// <param name="model">模型</param>
    public void Copy(StudioQueryModel model)
    {
        Id = model.Id;
        PageId = model.PageId;
        DatabaseId = model.DatabaseId;
        TableId = model.TableId;
        Name = model.Name;
        DisplayName = model.DisplayName;
        Sql = model.Sql;
        Parameters = model.Parameters;
        Fields = model.Fields;
        Timeout = model.Timeout;
        MaxRows = model.MaxRows;
        CacheSeconds = model.CacheSeconds;
        Enable = model.Enable;
        Sort = model.Sort;
        Description = model.Description;
        CreateUserId = model.CreateUserId;
        CreateUser = model.CreateUser;
        CreateIP = model.CreateIP;
        CreateTime = model.CreateTime;
        UpdateUserId = model.UpdateUserId;
        UpdateUser = model.UpdateUser;
        UpdateIP = model.UpdateIP;
        UpdateTime = model.UpdateTime;
    }
    #endregion
}
