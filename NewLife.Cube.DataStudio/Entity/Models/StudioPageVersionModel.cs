#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.DataStudio.Entity;

/// <summary>数据页面版本。自定义 HTML 页面的不可变版本与审批记录</summary>
public partial class StudioPageVersionModel
{
    #region 属性
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>页面</summary>
    public Int32 PageId { get; set; }

    /// <summary>版本号</summary>
    public Int32 Version { get; set; }

    /// <summary>HTML 内容</summary>
    public String Content { get; set; }

    /// <summary>动作白名单 JSON</summary>
    public String ActionAllowList { get; set; }

    /// <summary>状态。Draft/Approved/Rejected</summary>
    public String Status { get; set; }

    /// <summary>审批人</summary>
    public String ApprovedBy { get; set; }

    /// <summary>审批时间</summary>
    public DateTime ApprovedTime { get; set; }

    /// <summary>备注</summary>
    public String Remark { get; set; }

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
    public void Copy(StudioPageVersionModel model)
    {
        Id = model.Id;
        PageId = model.PageId;
        Version = model.Version;
        Content = model.Content;
        ActionAllowList = model.ActionAllowList;
        Status = model.Status;
        ApprovedBy = model.ApprovedBy;
        ApprovedTime = model.ApprovedTime;
        Remark = model.Remark;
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
