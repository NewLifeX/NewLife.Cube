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

/// <summary>数据查询。数据工坊的只读 SQL 查询模板</summary>
[Serializable]
[DataObject]
[Description("数据查询。数据工坊的只读 SQL 查询模板")]
[BindIndex("IU_StudioQuery_PageId_Name", true, "PageId,Name")]
[BindIndex("IX_StudioQuery_DatabaseId", false, "DatabaseId")]
[BindTable("StudioQuery", Description = "数据查询。数据工坊的只读 SQL 查询模板", ConnName = "Cube", DbType = DatabaseType.None)]
public partial class StudioQuery : IEntity<StudioQueryModel>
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

    private Int32 _DatabaseId;
    /// <summary>数据连接</summary>
    [DisplayName("数据连接")]
    [Description("数据连接")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("DatabaseId", "数据连接", "")]
    public Int32 DatabaseId { get => _DatabaseId; set { if (OnPropertyChanging("DatabaseId", value)) { _DatabaseId = value; OnPropertyChanged("DatabaseId"); } } }

    private Int32 _TableId;
    /// <summary>数据表。可选</summary>
    [DisplayName("数据表")]
    [Description("数据表。可选")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("TableId", "数据表。可选", "")]
    public Int32 TableId { get => _TableId; set { if (OnPropertyChanging("TableId", value)) { _TableId = value; OnPropertyChanged("TableId"); } } }

    private String _Name;
    /// <summary>查询编码</summary>
    [DisplayName("查询编码")]
    [Description("查询编码")]
    [DataObjectField(false, false, false, 100)]
    [BindColumn("Name", "查询编码", "", Master = true)]
    public String Name { get => _Name; set { if (OnPropertyChanging("Name", value)) { _Name = value; OnPropertyChanged("Name"); } } }

    private String _DisplayName;
    /// <summary>显示名</summary>
    [DisplayName("显示名")]
    [Description("显示名")]
    [DataObjectField(false, false, true, 100)]
    [BindColumn("DisplayName", "显示名", "")]
    public String DisplayName { get => _DisplayName; set { if (OnPropertyChanging("DisplayName", value)) { _DisplayName = value; OnPropertyChanged("DisplayName"); } } }

    private String _Sql;
    /// <summary>SQL 模板。只读查询，@name 参数</summary>
    [DisplayName("SQL模板")]
    [Description("SQL 模板。只读查询，@name 参数")]
    [DataObjectField(false, false, true, -1)]
    [BindColumn("Sql", "SQL 模板。只读查询，@name 参数", "")]
    public String Sql { get => _Sql; set { if (OnPropertyChanging("Sql", value)) { _Sql = value; OnPropertyChanged("Sql"); } } }

    private String _Parameters;
    /// <summary>参数定义 JSON</summary>
    [DisplayName("参数定义JSON")]
    [Description("参数定义 JSON")]
    [DataObjectField(false, false, true, -1)]
    [BindColumn("Parameters", "参数定义 JSON", "")]
    public String Parameters { get => _Parameters; set { if (OnPropertyChanging("Parameters", value)) { _Parameters = value; OnPropertyChanged("Parameters"); } } }

    private String _Fields;
    /// <summary>结果字段 JSON</summary>
    [DisplayName("结果字段JSON")]
    [Description("结果字段 JSON")]
    [DataObjectField(false, false, true, -1)]
    [BindColumn("Fields", "结果字段 JSON", "")]
    public String Fields { get => _Fields; set { if (OnPropertyChanging("Fields", value)) { _Fields = value; OnPropertyChanged("Fields"); } } }

    private Int32 _Timeout;
    /// <summary>超时秒数</summary>
    [DisplayName("超时秒数")]
    [Description("超时秒数")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Timeout", "超时秒数", "")]
    public Int32 Timeout { get => _Timeout; set { if (OnPropertyChanging("Timeout", value)) { _Timeout = value; OnPropertyChanged("Timeout"); } } }

    private Int32 _MaxRows;
    /// <summary>最大行数</summary>
    [DisplayName("最大行数")]
    [Description("最大行数")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("MaxRows", "最大行数", "")]
    public Int32 MaxRows { get => _MaxRows; set { if (OnPropertyChanging("MaxRows", value)) { _MaxRows = value; OnPropertyChanged("MaxRows"); } } }

    private Int32 _CacheSeconds;
    /// <summary>缓存秒数</summary>
    [DisplayName("缓存秒数")]
    [Description("缓存秒数")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("CacheSeconds", "缓存秒数", "")]
    public Int32 CacheSeconds { get => _CacheSeconds; set { if (OnPropertyChanging("CacheSeconds", value)) { _CacheSeconds = value; OnPropertyChanged("CacheSeconds"); } } }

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
            "DatabaseId" => _DatabaseId,
            "TableId" => _TableId,
            "Name" => _Name,
            "DisplayName" => _DisplayName,
            "Sql" => _Sql,
            "Parameters" => _Parameters,
            "Fields" => _Fields,
            "Timeout" => _Timeout,
            "MaxRows" => _MaxRows,
            "CacheSeconds" => _CacheSeconds,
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
                case "PageId": _PageId = value.ToInt(); break;
                case "DatabaseId": _DatabaseId = value.ToInt(); break;
                case "TableId": _TableId = value.ToInt(); break;
                case "Name": _Name = value?.ToString() ?? ""; break;
                case "DisplayName": _DisplayName = value?.ToString() ?? ""; break;
                case "Sql": _Sql = value?.ToString() ?? ""; break;
                case "Parameters": _Parameters = value?.ToString() ?? ""; break;
                case "Fields": _Fields = value?.ToString() ?? ""; break;
                case "Timeout": _Timeout = value.ToInt(); break;
                case "MaxRows": _MaxRows = value.ToInt(); break;
                case "CacheSeconds": _CacheSeconds = value.ToInt(); break;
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
    public static StudioQuery FindById(Int32 id)
    {
        if (id < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据页面、查询编码查找</summary>
    /// <param name="pageId">页面</param>
    /// <param name="name">查询编码</param>
    /// <returns>实体对象</returns>
    public static StudioQuery FindByPageIdAndName(Int32 pageId, String name)
    {
        if (pageId < 0) return null;
        if (name.IsNullOrEmpty()) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.PageId == pageId && e.Name.EqualIgnoreCase(name));

        return Find(_.PageId == pageId & _.Name == name);
    }

    /// <summary>根据页面查找</summary>
    /// <param name="pageId">页面</param>
    /// <returns>实体列表</returns>
    public static IList<StudioQuery> FindAllByPageId(Int32 pageId)
    {
        if (pageId < 0) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.PageId == pageId);

        return FindAll(_.PageId == pageId);
    }

    /// <summary>根据数据连接查找</summary>
    /// <param name="databaseId">数据连接</param>
    /// <returns>实体列表</returns>
    public static IList<StudioQuery> FindAllByDatabaseId(Int32 databaseId)
    {
        if (databaseId < 0) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.DatabaseId == databaseId);

        return FindAll(_.DatabaseId == databaseId);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="pageId">页面</param>
    /// <param name="databaseId">数据连接</param>
    /// <param name="enable">启用</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<StudioQuery> Search(Int32 pageId, Int32 databaseId, Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (pageId >= 0) exp &= _.PageId == pageId;
        if (databaseId >= 0) exp &= _.DatabaseId == databaseId;
        if (enable != null) exp &= _.Enable == enable;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);

        return FindAll(exp, page);
    }
    #endregion

    #region 字段名
    /// <summary>取得数据查询字段信息的快捷方式</summary>
    public partial class _
    {
        /// <summary>编号</summary>
        public static readonly Field Id = FindByName("Id");

        /// <summary>页面</summary>
        public static readonly Field PageId = FindByName("PageId");

        /// <summary>数据连接</summary>
        public static readonly Field DatabaseId = FindByName("DatabaseId");

        /// <summary>数据表。可选</summary>
        public static readonly Field TableId = FindByName("TableId");

        /// <summary>查询编码</summary>
        public static readonly Field Name = FindByName("Name");

        /// <summary>显示名</summary>
        public static readonly Field DisplayName = FindByName("DisplayName");

        /// <summary>SQL 模板。只读查询，@name 参数</summary>
        public static readonly Field Sql = FindByName("Sql");

        /// <summary>参数定义 JSON</summary>
        public static readonly Field Parameters = FindByName("Parameters");

        /// <summary>结果字段 JSON</summary>
        public static readonly Field Fields = FindByName("Fields");

        /// <summary>超时秒数</summary>
        public static readonly Field Timeout = FindByName("Timeout");

        /// <summary>最大行数</summary>
        public static readonly Field MaxRows = FindByName("MaxRows");

        /// <summary>缓存秒数</summary>
        public static readonly Field CacheSeconds = FindByName("CacheSeconds");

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

    /// <summary>取得数据查询字段名称的快捷方式</summary>
    public partial class __
    {
        /// <summary>编号</summary>
        public const String Id = "Id";

        /// <summary>页面</summary>
        public const String PageId = "PageId";

        /// <summary>数据连接</summary>
        public const String DatabaseId = "DatabaseId";

        /// <summary>数据表。可选</summary>
        public const String TableId = "TableId";

        /// <summary>查询编码</summary>
        public const String Name = "Name";

        /// <summary>显示名</summary>
        public const String DisplayName = "DisplayName";

        /// <summary>SQL 模板。只读查询，@name 参数</summary>
        public const String Sql = "Sql";

        /// <summary>参数定义 JSON</summary>
        public const String Parameters = "Parameters";

        /// <summary>结果字段 JSON</summary>
        public const String Fields = "Fields";

        /// <summary>超时秒数</summary>
        public const String Timeout = "Timeout";

        /// <summary>最大行数</summary>
        public const String MaxRows = "MaxRows";

        /// <summary>缓存秒数</summary>
        public const String CacheSeconds = "CacheSeconds";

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
