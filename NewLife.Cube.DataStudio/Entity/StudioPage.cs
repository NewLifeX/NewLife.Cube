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

/// <summary>数据页面。数据工坊的查询页或看板页面</summary>
[Serializable]
[DataObject]
[Description("数据页面。数据工坊的查询页或看板页面")]
[BindIndex("IU_StudioPage_Code", true, "Code")]
[BindTable("StudioPage", Description = "数据页面。数据工坊的查询页或看板页面", ConnName = "Cube", DbType = DatabaseType.None)]
public partial class StudioPage : IEntity<StudioPageModel>
{
    #region 属性
    private Int32 _Id;
    /// <summary>编号</summary>
    [DisplayName("编号")]
    [Description("编号")]
    [DataObjectField(true, true, false, 0)]
    [BindColumn("Id", "编号", "")]
    public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

    private String _Code;
    /// <summary>页面编码</summary>
    [DisplayName("页面编码")]
    [Description("页面编码")]
    [DataObjectField(false, false, false, 50)]
    [BindColumn("Code", "页面编码", "", Master = true)]
    public String Code { get => _Code; set { if (OnPropertyChanging("Code", value)) { _Code = value; OnPropertyChanged("Code"); } } }

    private String _Name;
    /// <summary>名称</summary>
    [DisplayName("名称")]
    [Description("名称")]
    [DataObjectField(false, false, true, 100)]
    [BindColumn("Name", "名称", "")]
    public String Name { get => _Name; set { if (OnPropertyChanging("Name", value)) { _Name = value; OnPropertyChanged("Name"); } } }

    private String _DisplayName;
    /// <summary>显示名</summary>
    [DisplayName("显示名")]
    [Description("显示名")]
    [DataObjectField(false, false, true, 100)]
    [BindColumn("DisplayName", "显示名", "")]
    public String DisplayName { get => _DisplayName; set { if (OnPropertyChanging("DisplayName", value)) { _DisplayName = value; OnPropertyChanged("DisplayName"); } } }

    private String _Kind;
    /// <summary>类型。query/dashboard/custom</summary>
    [DisplayName("类型")]
    [Description("类型。query/dashboard/custom")]
    [DataObjectField(false, false, true, 20)]
    [BindColumn("Kind", "类型。query/dashboard/custom", "")]
    public String Kind { get => _Kind; set { if (OnPropertyChanging("Kind", value)) { _Kind = value; OnPropertyChanged("Kind"); } } }

    private String _Route;
    /// <summary>路由</summary>
    [DisplayName("路由")]
    [Description("路由")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("Route", "路由", "")]
    public String Route { get => _Route; set { if (OnPropertyChanging("Route", value)) { _Route = value; OnPropertyChanged("Route"); } } }

    private String _Layout;
    /// <summary>布局 JSON</summary>
    [DisplayName("布局JSON")]
    [Description("布局 JSON")]
    [DataObjectField(false, false, true, -1)]
    [BindColumn("Layout", "布局 JSON", "")]
    public String Layout { get => _Layout; set { if (OnPropertyChanging("Layout", value)) { _Layout = value; OnPropertyChanged("Layout"); } } }

    private Int32 _PublishedVersionId;
    /// <summary>已发布版本编号。自定义 HTML 页面使用</summary>
    [DisplayName("已发布版本编号")]
    [Description("已发布版本编号。自定义 HTML 页面使用")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("PublishedVersionId", "已发布版本编号。自定义 HTML 页面使用", "")]
    public Int32 PublishedVersionId { get => _PublishedVersionId; set { if (OnPropertyChanging("PublishedVersionId", value)) { _PublishedVersionId = value; OnPropertyChanged("PublishedVersionId"); } } }

    private Int32 _PublishedVersion;
    /// <summary>已发布版本号</summary>
    [DisplayName("已发布版本号")]
    [Description("已发布版本号")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("PublishedVersion", "已发布版本号", "")]
    public Int32 PublishedVersion { get => _PublishedVersion; set { if (OnPropertyChanging("PublishedVersion", value)) { _PublishedVersion = value; OnPropertyChanged("PublishedVersion"); } } }

    private Boolean _Enable;
    /// <summary>启用</summary>
    [DisplayName("启用")]
    [Description("启用")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Enable", "启用", "")]
    public Boolean Enable { get => _Enable; set { if (OnPropertyChanging("Enable", value)) { _Enable = value; OnPropertyChanged("Enable"); } } }

    private Int32 _Sort;
    /// <summary>排序</summary>
    [DisplayName("排序")]
    [Description("排序")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Sort", "排序", "")]
    public Int32 Sort { get => _Sort; set { if (OnPropertyChanging("Sort", value)) { _Sort = value; OnPropertyChanged("Sort"); } } }

    private String _Description;
    /// <summary>说明</summary>
    [DisplayName("说明")]
    [Description("说明")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("Description", "说明", "")]
    public String Description { get => _Description; set { if (OnPropertyChanging("Description", value)) { _Description = value; OnPropertyChanged("Description"); } } }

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

    #region 获取/设置 字段值
    /// <summary>获取/设置 字段值</summary>
    /// <param name="name">字段名</param>
    /// <returns></returns>
    public override Object this[String name]
    {
        get => name switch
        {
            "Id" => _Id,
            "Code" => _Code,
            "Name" => _Name,
            "DisplayName" => _DisplayName,
            "Kind" => _Kind,
            "Route" => _Route,
            "Layout" => _Layout,
            "PublishedVersionId" => _PublishedVersionId,
            "PublishedVersion" => _PublishedVersion,
            "Enable" => _Enable,
            "Sort" => _Sort,
            "Description" => _Description,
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
                case "Code": _Code = value?.ToString() ?? ""; break;
                case "Name": _Name = value?.ToString() ?? ""; break;
                case "DisplayName": _DisplayName = value?.ToString() ?? ""; break;
                case "Kind": _Kind = value?.ToString() ?? ""; break;
                case "Route": _Route = value?.ToString() ?? ""; break;
                case "Layout": _Layout = value?.ToString() ?? ""; break;
                case "PublishedVersionId": _PublishedVersionId = value.ToInt(); break;
                case "PublishedVersion": _PublishedVersion = value.ToInt(); break;
                case "Enable": _Enable = value.ToBoolean(); break;
                case "Sort": _Sort = value.ToInt(); break;
                case "Description": _Description = value?.ToString() ?? ""; break;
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
    public static StudioPage FindById(Int32 id)
    {
        if (id < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据页面编码查找</summary>
    /// <param name="code">页面编码</param>
    /// <returns>实体对象</returns>
    public static StudioPage FindByCode(String code)
    {
        if (code.IsNullOrEmpty()) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.Code.EqualIgnoreCase(code));

        // 单对象缓存
        return Meta.SingleCache.GetItemWithSlaveKey(code) as StudioPage;

        //return Find(_.Code == code);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="enable">启用</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<StudioPage> Search(Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (enable != null) exp &= _.Enable == enable;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);

        return FindAll(exp, page);
    }
    #endregion

    #region 字段名
    /// <summary>取得数据页面字段信息的快捷方式</summary>
    public partial class _
    {
        /// <summary>编号</summary>
        public static readonly Field Id = FindByName("Id");

        /// <summary>页面编码</summary>
        public static readonly Field Code = FindByName("Code");

        /// <summary>名称</summary>
        public static readonly Field Name = FindByName("Name");

        /// <summary>显示名</summary>
        public static readonly Field DisplayName = FindByName("DisplayName");

        /// <summary>类型。query/dashboard/custom</summary>
        public static readonly Field Kind = FindByName("Kind");

        /// <summary>路由</summary>
        public static readonly Field Route = FindByName("Route");

        /// <summary>布局 JSON</summary>
        public static readonly Field Layout = FindByName("Layout");

        /// <summary>已发布版本编号。自定义 HTML 页面使用</summary>
        public static readonly Field PublishedVersionId = FindByName("PublishedVersionId");

        /// <summary>已发布版本号</summary>
        public static readonly Field PublishedVersion = FindByName("PublishedVersion");

        /// <summary>启用</summary>
        public static readonly Field Enable = FindByName("Enable");

        /// <summary>排序</summary>
        public static readonly Field Sort = FindByName("Sort");

        /// <summary>说明</summary>
        public static readonly Field Description = FindByName("Description");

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

    /// <summary>取得数据页面字段名称的快捷方式</summary>
    public partial class __
    {
        /// <summary>编号</summary>
        public const String Id = "Id";

        /// <summary>页面编码</summary>
        public const String Code = "Code";

        /// <summary>名称</summary>
        public const String Name = "Name";

        /// <summary>显示名</summary>
        public const String DisplayName = "DisplayName";

        /// <summary>类型。query/dashboard/custom</summary>
        public const String Kind = "Kind";

        /// <summary>路由</summary>
        public const String Route = "Route";

        /// <summary>布局 JSON</summary>
        public const String Layout = "Layout";

        /// <summary>已发布版本编号。自定义 HTML 页面使用</summary>
        public const String PublishedVersionId = "PublishedVersionId";

        /// <summary>已发布版本号</summary>
        public const String PublishedVersion = "PublishedVersion";

        /// <summary>启用</summary>
        public const String Enable = "Enable";

        /// <summary>排序</summary>
        public const String Sort = "Sort";

        /// <summary>说明</summary>
        public const String Description = "Description";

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
