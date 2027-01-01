#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.DataStudio.Entity;

/// <summary>数据工坊 AI 建议。元数据、SQL、DDL 或 HTML 草稿，人工逐项接受或拒绝</summary>
public partial class StudioAiSuggestionModel
{
    #region 属性
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>类型。metadata/sql/ddl/html</summary>
    public String Kind { get; set; }

    /// <summary>目标编号。根据类型指向表、页面或连接</summary>
    public Int32 TargetId { get; set; }

    /// <summary>目标名称</summary>
    public String TargetName { get; set; }

    /// <summary>提示或需求</summary>
    public String Prompt { get; set; }

    /// <summary>AI 返回 JSON</summary>
    public String ResultJson { get; set; }

    /// <summary>状态。Pending/Accepted/Rejected/Executed/Failed</summary>
    public String Status { get; set; }

    /// <summary>模型</summary>
    public String Model { get; set; }

    /// <summary>提示摘要哈希</summary>
    public String PromptHash { get; set; }

    /// <summary>审核人</summary>
    public String ReviewedBy { get; set; }

    /// <summary>审核时间</summary>
    public DateTime ReviewedTime { get; set; }

    /// <summary>审核意见</summary>
    public String ReviewRemark { get; set; }

    /// <summary>执行人</summary>
    public String ExecutedBy { get; set; }

    /// <summary>执行时间</summary>
    public DateTime ExecutedTime { get; set; }

    /// <summary>备份位置</summary>
    public String BackupPath { get; set; }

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
    public void Copy(StudioAiSuggestionModel model)
    {
        Id = model.Id;
        Kind = model.Kind;
        TargetId = model.TargetId;
        TargetName = model.TargetName;
        Prompt = model.Prompt;
        ResultJson = model.ResultJson;
        Status = model.Status;
        Model = model.Model;
        PromptHash = model.PromptHash;
        ReviewedBy = model.ReviewedBy;
        ReviewedTime = model.ReviewedTime;
        ReviewRemark = model.ReviewRemark;
        ExecutedBy = model.ExecutedBy;
        ExecutedTime = model.ExecutedTime;
        BackupPath = model.BackupPath;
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
