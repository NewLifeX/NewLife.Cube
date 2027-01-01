#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.DataStudio.Entity;

/// <summary>数据表。数据工坊可读取和写入的数据表或视图</summary>
public partial class StudioTableModel
{
    #region 属性
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>数据连接</summary>
    public Int32 DatabaseId { get; set; }

    /// <summary>资源编码。稳定且唯一</summary>
    public String Name { get; set; }

    /// <summary>显示名</summary>
    public String DisplayName { get; set; }

    /// <summary>物理表名或视图名</summary>
    public String TableName { get; set; }

    /// <summary>行级权限。表达式，支持服务端变量，如 TenantId={#TenantId}</summary>
    public String RowFilter { get; set; }

    /// <summary>行级权限豁免角色。逗号分隔</summary>
    public String SystemRoles { get; set; }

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
    public void Copy(StudioTableModel model)
    {
        Id = model.Id;
        DatabaseId = model.DatabaseId;
        Name = model.Name;
        DisplayName = model.DisplayName;
        TableName = model.TableName;
        RowFilter = model.RowFilter;
        SystemRoles = model.SystemRoles;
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
