#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.DataStudio.Entity;

/// <summary>数据页面。数据工坊的查询页或看板页面</summary>
public partial class StudioPageModel
{
    #region 属性
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>页面编码</summary>
    public String Code { get; set; }

    /// <summary>名称</summary>
    public String Name { get; set; }

    /// <summary>显示名</summary>
    public String DisplayName { get; set; }

    /// <summary>类型。query/dashboard/custom</summary>
    public String Kind { get; set; }

    /// <summary>路由</summary>
    public String Route { get; set; }

    /// <summary>布局 JSON</summary>
    public String Layout { get; set; }

    /// <summary>已发布版本编号。自定义 HTML 页面使用</summary>
    public Int32 PublishedVersionId { get; set; }

    /// <summary>已发布版本号</summary>
    public Int32 PublishedVersion { get; set; }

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
    public void Copy(StudioPageModel model)
    {
        Id = model.Id;
        Code = model.Code;
        Name = model.Name;
        DisplayName = model.DisplayName;
        Kind = model.Kind;
        Route = model.Route;
        Layout = model.Layout;
        PublishedVersionId = model.PublishedVersionId;
        PublishedVersion = model.PublishedVersion;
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
