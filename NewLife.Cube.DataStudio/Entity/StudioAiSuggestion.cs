#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife;
using NewLife.Data;
using XCode;
using XCode.Cache;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace NewLife.Cube.DataStudio.Entity;

/// <summary>数据工坊 AI 建议。元数据、SQL、DDL 或 HTML 草稿，人工逐项接受或拒绝</summary>
[Serializable]
[DataObject]
[Description("数据工坊 AI 建议。元数据、SQL、DDL 或 HTML 草稿，人工逐项接受或拒绝")]
[BindIndex("IX_StudioAiSuggestion_Kind_TargetId", false, "Kind,TargetId")]
[BindIndex("IX_StudioAiSuggestion_Status", false, "Status")]
[BindTable("StudioAiSuggestion", Description = "数据工坊 AI 建议。元数据、SQL、DDL 或 HTML 草稿，人工逐项接受或拒绝", ConnName = "Cube", DbType = DatabaseType.None)]
public partial class StudioAiSuggestion : IEntity<StudioAiSuggestionModel>
{
    #region 属性
    private Int32 _Id;
    /// <summary>编号</summary>
    [DisplayName("编号")]
    [Description("编号")]
    [DataObjectField(true, true, false, 0)]
    [BindColumn("Id", "编号", "")]
    public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

    private String _Kind;
    /// <summary>类型。metadata/sql/ddl/html</summary>
    [DisplayName("类型")]
    [Description("类型。metadata/sql/ddl/html")]
    [DataObjectField(false, false, false, 20)]
    [BindColumn("Kind", "类型。metadata/sql/ddl/html", "", Master = true)]
    public String Kind { get => _Kind; set { if (OnPropertyChanging("Kind", value)) { _Kind = value; OnPropertyChanged("Kind"); } } }

    private Int32 _TargetId;
    /// <summary>目标编号。根据类型指向表、页面或连接</summary>
    [DisplayName("目标编号")]
    [Description("目标编号。根据类型指向表、页面或连接")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("TargetId", "目标编号。根据类型指向表、页面或连接", "")]
    public Int32 TargetId { get => _TargetId; set { if (OnPropertyChanging("TargetId", value)) { _TargetId = value; OnPropertyChanged("TargetId"); } } }

    private String _TargetName;
    /// <summary>目标名称</summary>
    [DisplayName("目标名称")]
    [Description("目标名称")]
    [DataObjectField(false, false, true, 100)]
    [BindColumn("TargetName", "目标名称", "")]
    public String TargetName { get => _TargetName; set { if (OnPropertyChanging("TargetName", value)) { _TargetName = value; OnPropertyChanged("TargetName"); } } }

    private String _Prompt;
    /// <summary>提示或需求</summary>
    [DisplayName("提示或需求")]
    [Description("提示或需求")]
    [DataObjectField(false, false, true, 2000)]
    [BindColumn("Prompt", "提示或需求", "")]
    public String Prompt { get => _Prompt; set { if (OnPropertyChanging("Prompt", value)) { _Prompt = value; OnPropertyChanged("Prompt"); } } }

    private String _ResultJson;
    /// <summary>AI 返回 JSON</summary>
    [DisplayName("AI返回JSON")]
    [Description("AI 返回 JSON")]
    [DataObjectField(false, false, true, -1)]
    [BindColumn("ResultJson", "AI 返回 JSON", "")]
    public String ResultJson { get => _ResultJson; set { if (OnPropertyChanging("ResultJson", value)) { _ResultJson = value; OnPropertyChanged("ResultJson"); } } }

    private String _Status;
    /// <summary>状态。Pending/Accepted/Rejected/Executed/Failed</summary>
    [DisplayName("状态")]
    [Description("状态。Pending/Accepted/Rejected/Executed/Failed")]
    [DataObjectField(false, false, true, 20)]
    [BindColumn("Status", "状态。Pending/Accepted/Rejected/Executed/Failed", "")]
    public String Status { get => _Status; set { if (OnPropertyChanging("Status", value)) { _Status = value; OnPropertyChanged("Status"); } } }

    private String _Model;
    /// <summary>模型</summary>
    [DisplayName("模型")]
    [Description("模型")]
    [DataObjectField(false, false, true, 100)]
    [BindColumn("Model", "模型", "")]
    public String Model { get => _Model; set { if (OnPropertyChanging("Model", value)) { _Model = value; OnPropertyChanged("Model"); } } }

    private String _PromptHash;
    /// <summary>提示摘要哈希</summary>
    [DisplayName("提示摘要哈希")]
    [Description("提示摘要哈希")]
    [DataObjectField(false, false, true, 64)]
    [BindColumn("PromptHash", "提示摘要哈希", "")]
    public String PromptHash { get => _PromptHash; set { if (OnPropertyChanging("PromptHash", value)) { _PromptHash = value; OnPropertyChanged("PromptHash"); } } }

    private String _ReviewedBy;
    /// <summary>审核人</summary>
    [DisplayName("审核人")]
    [Description("审核人")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("ReviewedBy", "审核人", "")]
    public String ReviewedBy { get => _ReviewedBy; set { if (OnPropertyChanging("ReviewedBy", value)) { _ReviewedBy = value; OnPropertyChanged("ReviewedBy"); } } }

    private DateTime _ReviewedTime;
    /// <summary>审核时间</summary>
    [DisplayName("审核时间")]
    [Description("审核时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("ReviewedTime", "审核时间", "")]
    public DateTime ReviewedTime { get => _ReviewedTime; set { if (OnPropertyChanging("ReviewedTime", value)) { _ReviewedTime = value; OnPropertyChanged("ReviewedTime"); } } }

    private String _ReviewRemark;
    /// <summary>审核意见</summary>
    [DisplayName("审核意见")]
    [Description("审核意见")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("ReviewRemark", "审核意见", "")]
    public String ReviewRemark { get => _ReviewRemark; set { if (OnPropertyChanging("ReviewRemark", value)) { _ReviewRemark = value; OnPropertyChanged("ReviewRemark"); } } }

    private String _ExecutedBy;
    /// <summary>执行人</summary>
    [DisplayName("执行人")]
    [Description("执行人")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("ExecutedBy", "执行人", "")]
    public String ExecutedBy { get => _ExecutedBy; set { if (OnPropertyChanging("ExecutedBy", value)) { _ExecutedBy = value; OnPropertyChanged("ExecutedBy"); } } }

    private DateTime _ExecutedTime;
    /// <summary>执行时间</summary>
    [DisplayName("执行时间")]
    [Description("执行时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("ExecutedTime", "执行时间", "")]
    public DateTime ExecutedTime { get => _ExecutedTime; set { if (OnPropertyChanging("ExecutedTime", value)) { _ExecutedTime = value; OnPropertyChanged("ExecutedTime"); } } }

    private String _BackupPath;
    /// <summary>备份位置</summary>
    [DisplayName("备份位置")]
    [Description("备份位置")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("BackupPath", "备份位置", "")]
    public String BackupPath { get => _BackupPath; set { if (OnPropertyChanging("BackupPath", value)) { _BackupPath = value; OnPropertyChanged("BackupPath"); } } }

    private String _Remark;
    /// <summary>备注</summary>
    [DisplayName("备注")]
    [Description("备注")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("Remark", "备注", "")]
    public String Remark { get => _Remark; set { if (OnPropertyChanging("Remark", value)) { _Remark = value; OnPropertyChanged("Remark"); } } }

    private Int32 _CreateUserId;
    /// <summary>创建者</summary>
    [Category("扩展")]
    [DisplayName("创建者")]
    [Description("创建者")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("CreateUserId", "创建者", "")]
    public Int32 CreateUserId { get => _CreateUserId; set { if (OnPropertyChanging("CreateUserId", value)) { _CreateUserId = value; OnPropertyChanged("CreateUserId"); } } }

    private String _CreateUser;
    /// <summary>创建人</summary>
    [Category("扩展")]
    [DisplayName("创建人")]
    [Description("创建人")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("CreateUser", "创建人", "")]
    public String CreateUser { get => _CreateUser; set { if (OnPropertyChanging("CreateUser", value)) { _CreateUser = value; OnPropertyChanged("CreateUser"); } } }

    private String _CreateIP;
    /// <summary>创建地址</summary>
    [Category("扩展")]
    [DisplayName("创建地址")]
    [Description("创建地址")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("CreateIP", "创建地址", "")]
    public String CreateIP { get => _CreateIP; set { if (OnPropertyChanging("CreateIP", value)) { _CreateIP = value; OnPropertyChanged("CreateIP"); } } }

    private DateTime _CreateTime;
    /// <summary>创建时间</summary>
    [Category("扩展")]
    [DisplayName("创建时间")]
    [Description("创建时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("CreateTime", "创建时间", "")]
    public DateTime CreateTime { get => _CreateTime; set { if (OnPropertyChanging("CreateTime", value)) { _CreateTime = value; OnPropertyChanged("CreateTime"); } } }

    private Int32 _UpdateUserId;
    /// <summary>更新者</summary>
    [Category("扩展")]
    [DisplayName("更新者")]
    [Description("更新者")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("UpdateUserId", "更新者", "")]
    public Int32 UpdateUserId { get => _UpdateUserId; set { if (OnPropertyChanging("UpdateUserId", value)) { _UpdateUserId = value; OnPropertyChanged("UpdateUserId"); } } }

    private String _UpdateUser;
    /// <summary>更新人</summary>
    [Category("扩展")]
    [DisplayName("更新人")]
    [Description("更新人")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("UpdateUser", "更新人", "")]
    public String UpdateUser { get => _UpdateUser; set { if (OnPropertyChanging("UpdateUser", value)) { _UpdateUser = value; OnPropertyChanged("UpdateUser"); } } }

    private String _UpdateIP;
    /// <summary>更新地址</summary>
    [Category("扩展")]
    [DisplayName("更新地址")]
    [Description("更新地址")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("UpdateIP", "更新地址", "")]
    public String UpdateIP { get => _UpdateIP; set { if (OnPropertyChanging("UpdateIP", value)) { _UpdateIP = value; OnPropertyChanged("UpdateIP"); } } }

    private DateTime _UpdateTime;
    /// <summary>更新时间</summary>
    [Category("扩展")]
    [DisplayName("更新时间")]
    [Description("更新时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("UpdateTime", "更新时间", "")]
    public DateTime UpdateTime { get => _UpdateTime; set { if (OnPropertyChanging("UpdateTime", value)) { _UpdateTime = value; OnPropertyChanged("UpdateTime"); } } }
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

    #region 获取/设置 字段值
    /// <summary>获取/设置 字段值</summary>
    /// <param name="name">字段名</param>
    /// <returns></returns>
    public override Object this[String name]
    {
        get => name switch
        {
            "Id" => _Id,
            "Kind" => _Kind,
            "TargetId" => _TargetId,
            "TargetName" => _TargetName,
            "Prompt" => _Prompt,
            "ResultJson" => _ResultJson,
            "Status" => _Status,
            "Model" => _Model,
            "PromptHash" => _PromptHash,
            "ReviewedBy" => _ReviewedBy,
            "ReviewedTime" => _ReviewedTime,
            "ReviewRemark" => _ReviewRemark,
            "ExecutedBy" => _ExecutedBy,
            "ExecutedTime" => _ExecutedTime,
            "BackupPath" => _BackupPath,
            "Remark" => _Remark,
            "CreateUserId" => _CreateUserId,
            "CreateUser" => _CreateUser,
            "CreateIP" => _CreateIP,
            "CreateTime" => _CreateTime,
            "UpdateUserId" => _UpdateUserId,
            "UpdateUser" => _UpdateUser,
            "UpdateIP" => _UpdateIP,
            "UpdateTime" => _UpdateTime,
            _ => base[name]
        };
        set
        {
            switch (name)
            {
                case "Id": _Id = value.ToInt(); break;
                case "Kind": _Kind = value?.ToString() ?? ""; break;
                case "TargetId": _TargetId = value.ToInt(); break;
                case "TargetName": _TargetName = value?.ToString() ?? ""; break;
                case "Prompt": _Prompt = value?.ToString() ?? ""; break;
                case "ResultJson": _ResultJson = value?.ToString() ?? ""; break;
                case "Status": _Status = value?.ToString() ?? ""; break;
                case "Model": _Model = value?.ToString() ?? ""; break;
                case "PromptHash": _PromptHash = value?.ToString() ?? ""; break;
                case "ReviewedBy": _ReviewedBy = value?.ToString() ?? ""; break;
                case "ReviewedTime": _ReviewedTime = value.ToDateTime(); break;
                case "ReviewRemark": _ReviewRemark = value?.ToString() ?? ""; break;
                case "ExecutedBy": _ExecutedBy = value?.ToString() ?? ""; break;
                case "ExecutedTime": _ExecutedTime = value.ToDateTime(); break;
                case "BackupPath": _BackupPath = value?.ToString() ?? ""; break;
                case "Remark": _Remark = value?.ToString() ?? ""; break;
                case "CreateUserId": _CreateUserId = value.ToInt(); break;
                case "CreateUser": _CreateUser = value?.ToString() ?? ""; break;
                case "CreateIP": _CreateIP = value?.ToString() ?? ""; break;
                case "CreateTime": _CreateTime = value.ToDateTime(); break;
                case "UpdateUserId": _UpdateUserId = value.ToInt(); break;
                case "UpdateUser": _UpdateUser = value?.ToString() ?? ""; break;
                case "UpdateIP": _UpdateIP = value?.ToString() ?? ""; break;
                case "UpdateTime": _UpdateTime = value.ToDateTime(); break;
                default: base[name] = value; break;
            }
        }
    }
    #endregion

    #region 关联映射
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static StudioAiSuggestion FindById(Int32 id)
    {
        if (id < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据类型、目标编号查找</summary>
    /// <param name="kind">类型</param>
    /// <param name="targetId">目标编号</param>
    /// <returns>实体列表</returns>
    public static IList<StudioAiSuggestion> FindAllByKindAndTargetId(String kind, Int32 targetId)
    {
        if (kind.IsNullOrEmpty()) return [];
        if (targetId < 0) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.Kind.EqualIgnoreCase(kind) && e.TargetId == targetId);

        return FindAll(_.Kind == kind & _.TargetId == targetId);
    }

    /// <summary>根据状态查找</summary>
    /// <param name="status">状态</param>
    /// <returns>实体列表</returns>
    public static IList<StudioAiSuggestion> FindAllByStatus(String status)
    {
        if (status.IsNullOrEmpty()) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.Status.EqualIgnoreCase(status));

        return FindAll(_.Status == status);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="targetId">目标编号。根据类型指向表、页面或连接</param>
    /// <param name="status">状态。Pending/Accepted/Rejected/Executed/Failed</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<StudioAiSuggestion> Search(Int32 targetId, String status, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (targetId >= 0) exp &= _.TargetId == targetId;
        if (!status.IsNullOrEmpty()) exp &= _.Status == status;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);

        return FindAll(exp, page);
    }
    #endregion

    #region 字段名
    /// <summary>取得数据工坊AI建议字段信息的快捷方式</summary>
    public partial class _
    {
        /// <summary>编号</summary>
        public static readonly Field Id = FindByName("Id");

        /// <summary>类型。metadata/sql/ddl/html</summary>
        public static readonly Field Kind = FindByName("Kind");

        /// <summary>目标编号。根据类型指向表、页面或连接</summary>
        public static readonly Field TargetId = FindByName("TargetId");

        /// <summary>目标名称</summary>
        public static readonly Field TargetName = FindByName("TargetName");

        /// <summary>提示或需求</summary>
        public static readonly Field Prompt = FindByName("Prompt");

        /// <summary>AI 返回 JSON</summary>
        public static readonly Field ResultJson = FindByName("ResultJson");

        /// <summary>状态。Pending/Accepted/Rejected/Executed/Failed</summary>
        public static readonly Field Status = FindByName("Status");

        /// <summary>模型</summary>
        public static readonly Field Model = FindByName("Model");

        /// <summary>提示摘要哈希</summary>
        public static readonly Field PromptHash = FindByName("PromptHash");

        /// <summary>审核人</summary>
        public static readonly Field ReviewedBy = FindByName("ReviewedBy");

        /// <summary>审核时间</summary>
        public static readonly Field ReviewedTime = FindByName("ReviewedTime");

        /// <summary>审核意见</summary>
        public static readonly Field ReviewRemark = FindByName("ReviewRemark");

        /// <summary>执行人</summary>
        public static readonly Field ExecutedBy = FindByName("ExecutedBy");

        /// <summary>执行时间</summary>
        public static readonly Field ExecutedTime = FindByName("ExecutedTime");

        /// <summary>备份位置</summary>
        public static readonly Field BackupPath = FindByName("BackupPath");

        /// <summary>备注</summary>
        public static readonly Field Remark = FindByName("Remark");

        /// <summary>创建者</summary>
        public static readonly Field CreateUserId = FindByName("CreateUserId");

        /// <summary>创建人</summary>
        public static readonly Field CreateUser = FindByName("CreateUser");

        /// <summary>创建地址</summary>
        public static readonly Field CreateIP = FindByName("CreateIP");

        /// <summary>创建时间</summary>
        public static readonly Field CreateTime = FindByName("CreateTime");

        /// <summary>更新者</summary>
        public static readonly Field UpdateUserId = FindByName("UpdateUserId");

        /// <summary>更新人</summary>
        public static readonly Field UpdateUser = FindByName("UpdateUser");

        /// <summary>更新地址</summary>
        public static readonly Field UpdateIP = FindByName("UpdateIP");

        /// <summary>更新时间</summary>
        public static readonly Field UpdateTime = FindByName("UpdateTime");

        static Field FindByName(String name) => Meta.Table.FindByName(name);
    }

    /// <summary>取得数据工坊AI建议字段名称的快捷方式</summary>
    public partial class __
    {
        /// <summary>编号</summary>
        public const String Id = "Id";

        /// <summary>类型。metadata/sql/ddl/html</summary>
        public const String Kind = "Kind";

        /// <summary>目标编号。根据类型指向表、页面或连接</summary>
        public const String TargetId = "TargetId";

        /// <summary>目标名称</summary>
        public const String TargetName = "TargetName";

        /// <summary>提示或需求</summary>
        public const String Prompt = "Prompt";

        /// <summary>AI 返回 JSON</summary>
        public const String ResultJson = "ResultJson";

        /// <summary>状态。Pending/Accepted/Rejected/Executed/Failed</summary>
        public const String Status = "Status";

        /// <summary>模型</summary>
        public const String Model = "Model";

        /// <summary>提示摘要哈希</summary>
        public const String PromptHash = "PromptHash";

        /// <summary>审核人</summary>
        public const String ReviewedBy = "ReviewedBy";

        /// <summary>审核时间</summary>
        public const String ReviewedTime = "ReviewedTime";

        /// <summary>审核意见</summary>
        public const String ReviewRemark = "ReviewRemark";

        /// <summary>执行人</summary>
        public const String ExecutedBy = "ExecutedBy";

        /// <summary>执行时间</summary>
        public const String ExecutedTime = "ExecutedTime";

        /// <summary>备份位置</summary>
        public const String BackupPath = "BackupPath";

        /// <summary>备注</summary>
        public const String Remark = "Remark";

        /// <summary>创建者</summary>
        public const String CreateUserId = "CreateUserId";

        /// <summary>创建人</summary>
        public const String CreateUser = "CreateUser";

        /// <summary>创建地址</summary>
        public const String CreateIP = "CreateIP";

        /// <summary>创建时间</summary>
        public const String CreateTime = "CreateTime";

        /// <summary>更新者</summary>
        public const String UpdateUserId = "UpdateUserId";

        /// <summary>更新人</summary>
        public const String UpdateUser = "UpdateUser";

        /// <summary>更新地址</summary>
        public const String UpdateIP = "UpdateIP";

        /// <summary>更新时间</summary>
        public const String UpdateTime = "UpdateTime";
    }
    #endregion
}
