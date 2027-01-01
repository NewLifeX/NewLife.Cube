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

/// <summary>数据页面版本。自定义 HTML 页面的不可变版本与审批记录</summary>
[Serializable]
[DataObject]
[Description("数据页面版本。自定义 HTML 页面的不可变版本与审批记录")]
[BindIndex("IU_StudioPageVersion_PageId_Version", true, "PageId,Version")]
[BindIndex("IX_StudioPageVersion_PageId", false, "PageId")]
[BindTable("StudioPageVersion", Description = "数据页面版本。自定义 HTML 页面的不可变版本与审批记录", ConnName = "Cube", DbType = DatabaseType.None)]
public partial class StudioPageVersion : IEntity<StudioPageVersionModel>
{
    #region 属性
    private Int32 _Id;
    /// <summary>编号</summary>
    [DisplayName("编号")]
    [Description("编号")]
    [DataObjectField(true, true, false, 0)]
    [BindColumn("Id", "编号", "")]
    public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

    private Int32 _PageId;
    /// <summary>页面</summary>
    [DisplayName("页面")]
    [Description("页面")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("PageId", "页面", "")]
    public Int32 PageId { get => _PageId; set { if (OnPropertyChanging("PageId", value)) { _PageId = value; OnPropertyChanged("PageId"); } } }

    private Int32 _Version;
    /// <summary>版本号</summary>
    [DisplayName("版本号")]
    [Description("版本号")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Version", "版本号", "")]
    public Int32 Version { get => _Version; set { if (OnPropertyChanging("Version", value)) { _Version = value; OnPropertyChanged("Version"); } } }

    private String _Content;
    /// <summary>HTML 内容</summary>
    [DisplayName("HTML内容")]
    [Description("HTML 内容")]
    [DataObjectField(false, false, true, -1)]
    [BindColumn("Content", "HTML 内容", "")]
    public String Content { get => _Content; set { if (OnPropertyChanging("Content", value)) { _Content = value; OnPropertyChanged("Content"); } } }

    private String _ActionAllowList;
    /// <summary>动作白名单 JSON</summary>
    [DisplayName("动作白名单JSON")]
    [Description("动作白名单 JSON")]
    [DataObjectField(false, false, true, 2000)]
    [BindColumn("ActionAllowList", "动作白名单 JSON", "")]
    public String ActionAllowList { get => _ActionAllowList; set { if (OnPropertyChanging("ActionAllowList", value)) { _ActionAllowList = value; OnPropertyChanged("ActionAllowList"); } } }

    private String _Status;
    /// <summary>状态。Draft/Approved/Rejected</summary>
    [DisplayName("状态")]
    [Description("状态。Draft/Approved/Rejected")]
    [DataObjectField(false, false, true, 20)]
    [BindColumn("Status", "状态。Draft/Approved/Rejected", "")]
    public String Status { get => _Status; set { if (OnPropertyChanging("Status", value)) { _Status = value; OnPropertyChanged("Status"); } } }

    private String _ApprovedBy;
    /// <summary>审批人</summary>
    [DisplayName("审批人")]
    [Description("审批人")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("ApprovedBy", "审批人", "")]
    public String ApprovedBy { get => _ApprovedBy; set { if (OnPropertyChanging("ApprovedBy", value)) { _ApprovedBy = value; OnPropertyChanged("ApprovedBy"); } } }

    private DateTime _ApprovedTime;
    /// <summary>审批时间</summary>
    [DisplayName("审批时间")]
    [Description("审批时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("ApprovedTime", "审批时间", "")]
    public DateTime ApprovedTime { get => _ApprovedTime; set { if (OnPropertyChanging("ApprovedTime", value)) { _ApprovedTime = value; OnPropertyChanged("ApprovedTime"); } } }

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

    #region 获取/设置 字段值
    /// <summary>获取/设置 字段值</summary>
    /// <param name="name">字段名</param>
    /// <returns></returns>
    public override Object this[String name]
    {
        get => name switch
        {
            "Id" => _Id,
            "PageId" => _PageId,
            "Version" => _Version,
            "Content" => _Content,
            "ActionAllowList" => _ActionAllowList,
            "Status" => _Status,
            "ApprovedBy" => _ApprovedBy,
            "ApprovedTime" => _ApprovedTime,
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
                case "PageId": _PageId = value.ToInt(); break;
                case "Version": _Version = value.ToInt(); break;
                case "Content": _Content = value?.ToString() ?? ""; break;
                case "ActionAllowList": _ActionAllowList = value?.ToString() ?? ""; break;
                case "Status": _Status = value?.ToString() ?? ""; break;
                case "ApprovedBy": _ApprovedBy = value?.ToString() ?? ""; break;
                case "ApprovedTime": _ApprovedTime = value.ToDateTime(); break;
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
    public static StudioPageVersion FindById(Int32 id)
    {
        if (id < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据页面、版本号查找</summary>
    /// <param name="pageId">页面</param>
    /// <param name="version">版本号</param>
    /// <returns>实体对象</returns>
    public static StudioPageVersion FindByPageIdAndVersion(Int32 pageId, Int32 version)
    {
        if (pageId < 0) return null;
        if (version < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.PageId == pageId && e.Version == version);

        return Find(_.PageId == pageId & _.Version == version);
    }

    /// <summary>根据页面查找</summary>
    /// <param name="pageId">页面</param>
    /// <returns>实体列表</returns>
    public static IList<StudioPageVersion> FindAllByPageId(Int32 pageId)
    {
        if (pageId < 0) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.PageId == pageId);

        return FindAll(_.PageId == pageId);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="pageId">页面</param>
    /// <param name="version">版本号</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<StudioPageVersion> Search(Int32 pageId, Int32 version, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (pageId >= 0) exp &= _.PageId == pageId;
        if (version >= 0) exp &= _.Version == version;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);

        return FindAll(exp, page);
    }
    #endregion

    #region 字段名
    /// <summary>取得数据页面版本字段信息的快捷方式</summary>
    public partial class _
    {
        /// <summary>编号</summary>
        public static readonly Field Id = FindByName("Id");

        /// <summary>页面</summary>
        public static readonly Field PageId = FindByName("PageId");

        /// <summary>版本号</summary>
        public static readonly Field Version = FindByName("Version");

        /// <summary>HTML 内容</summary>
        public static readonly Field Content = FindByName("Content");

        /// <summary>动作白名单 JSON</summary>
        public static readonly Field ActionAllowList = FindByName("ActionAllowList");

        /// <summary>状态。Draft/Approved/Rejected</summary>
        public static readonly Field Status = FindByName("Status");

        /// <summary>审批人</summary>
        public static readonly Field ApprovedBy = FindByName("ApprovedBy");

        /// <summary>审批时间</summary>
        public static readonly Field ApprovedTime = FindByName("ApprovedTime");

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

    /// <summary>取得数据页面版本字段名称的快捷方式</summary>
    public partial class __
    {
        /// <summary>编号</summary>
        public const String Id = "Id";

        /// <summary>页面</summary>
        public const String PageId = "PageId";

        /// <summary>版本号</summary>
        public const String Version = "Version";

        /// <summary>HTML 内容</summary>
        public const String Content = "Content";

        /// <summary>动作白名单 JSON</summary>
        public const String ActionAllowList = "ActionAllowList";

        /// <summary>状态。Draft/Approved/Rejected</summary>
        public const String Status = "Status";

        /// <summary>审批人</summary>
        public const String ApprovedBy = "ApprovedBy";

        /// <summary>审批时间</summary>
        public const String ApprovedTime = "ApprovedTime";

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
