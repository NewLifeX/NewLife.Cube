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

namespace NewLife.Cube.SmartPage.Entity;

/// <summary>数据列。魔方智页数据表的字段和显示、搜索、表单配置</summary>
[Serializable]
[DataObject]
[Description("数据列。魔方智页数据表的字段和显示、搜索、表单配置")]
[BindIndex("IU_SmartPageColumn_TableId_Name", true, "TableId,Name")]
[BindIndex("IX_SmartPageColumn_Sort", false, "Sort")]
[BindTable("SmartPageColumn", Description = "数据列。魔方智页数据表的字段和显示、搜索、表单配置", ConnName = "Cube", DbType = DatabaseType.None)]
public partial class ModelColumn : IEntity<ModelColumnModel>
{
    #region 属性
    private Int32 _Id;
    /// <summary>编号</summary>
    [DisplayName("编号")]
    [Description("编号")]
    [DataObjectField(true, true, false, 0)]
    [BindColumn("Id", "编号", "")]
    public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

    private Int32 _TableId;
    /// <summary>数据表</summary>
    [DisplayName("数据表")]
    [Description("数据表")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("TableId", "数据表", "")]
    public Int32 TableId { get => _TableId; set { if (OnPropertyChanging("TableId", value)) { _TableId = value; OnPropertyChanged("TableId"); } } }

    private String _Name;
    /// <summary>字段名</summary>
    [DisplayName("字段名")]
    [Description("字段名")]
    [DataObjectField(false, false, false, 100)]
    [BindColumn("Name", "字段名", "", Master = true)]
    public String Name { get => _Name; set { if (OnPropertyChanging("Name", value)) { _Name = value; OnPropertyChanged("Name"); } } }

    private String _DisplayName;
    /// <summary>显示名</summary>
    [DisplayName("显示名")]
    [Description("显示名")]
    [DataObjectField(false, false, true, 100)]
    [BindColumn("DisplayName", "显示名", "")]
    public String DisplayName { get => _DisplayName; set { if (OnPropertyChanging("DisplayName", value)) { _DisplayName = value; OnPropertyChanged("DisplayName"); } } }

    private String _DataType;
    /// <summary>数据类型</summary>
    [DisplayName("数据类型")]
    [Description("数据类型")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("DataType", "数据类型", "")]
    public String DataType { get => _DataType; set { if (OnPropertyChanging("DataType", value)) { _DataType = value; OnPropertyChanged("DataType"); } } }

    private String _ItemType;
    /// <summary>元素类型</summary>
    [DisplayName("元素类型")]
    [Description("元素类型")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("ItemType", "元素类型", "")]
    public String ItemType { get => _ItemType; set { if (OnPropertyChanging("ItemType", value)) { _ItemType = value; OnPropertyChanged("ItemType"); } } }

    private Int32 _Length;
    /// <summary>长度</summary>
    [DisplayName("长度")]
    [Description("长度")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Length", "长度", "")]
    public Int32 Length { get => _Length; set { if (OnPropertyChanging("Length", value)) { _Length = value; OnPropertyChanged("Length"); } } }

    private Boolean _Nullable;
    /// <summary>允许空</summary>
    [DisplayName("允许空")]
    [Description("允许空")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Nullable", "允许空", "")]
    public Boolean Nullable { get => _Nullable; set { if (OnPropertyChanging("Nullable", value)) { _Nullable = value; OnPropertyChanged("Nullable"); } } }

    private Boolean _PrimaryKey;
    /// <summary>主键</summary>
    [DisplayName("主键")]
    [Description("主键")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("PrimaryKey", "主键", "")]
    public Boolean PrimaryKey { get => _PrimaryKey; set { if (OnPropertyChanging("PrimaryKey", value)) { _PrimaryKey = value; OnPropertyChanged("PrimaryKey"); } } }

    private Boolean _Master;
    /// <summary>主字段。代表数据行意义</summary>
    [DisplayName("主字段")]
    [Description("主字段。代表数据行意义")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Master", "主字段。代表数据行意义", "")]
    public Boolean Master { get => _Master; set { if (OnPropertyChanging("Master", value)) { _Master = value; OnPropertyChanged("Master"); } } }

    private Boolean _IsDataObjectField;
    /// <summary>数据字段</summary>
    [DisplayName("数据字段")]
    [Description("数据字段")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("IsDataObjectField", "数据字段", "")]
    public Boolean IsDataObjectField { get => _IsDataObjectField; set { if (OnPropertyChanging("IsDataObjectField", value)) { _IsDataObjectField = value; OnPropertyChanged("IsDataObjectField"); } } }

    private Boolean _IsRequired;
    /// <summary>必填</summary>
    [DisplayName("必填")]
    [Description("必填")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("IsRequired", "必填", "")]
    public Boolean IsRequired { get => _IsRequired; set { if (OnPropertyChanging("IsRequired", value)) { _IsRequired = value; OnPropertyChanged("IsRequired"); } } }

    private Boolean _IsReadOnly;
    /// <summary>只读</summary>
    [DisplayName("只读")]
    [Description("只读")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("IsReadOnly", "只读", "")]
    public Boolean IsReadOnly { get => _IsReadOnly; set { if (OnPropertyChanging("IsReadOnly", value)) { _IsReadOnly = value; OnPropertyChanged("IsReadOnly"); } } }

    private Boolean _Sensitive;
    /// <summary>敏感字段</summary>
    [DisplayName("敏感字段")]
    [Description("敏感字段")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Sensitive", "敏感字段", "")]
    public Boolean Sensitive { get => _Sensitive; set { if (OnPropertyChanging("Sensitive", value)) { _Sensitive = value; OnPropertyChanged("Sensitive"); } } }

    private String _Description;
    /// <summary>说明</summary>
    [DisplayName("说明")]
    [Description("说明")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("Description", "说明", "")]
    public String Description { get => _Description; set { if (OnPropertyChanging("Description", value)) { _Description = value; OnPropertyChanged("Description"); } } }

    private Boolean _ShowInList;
    /// <summary>列表页显示</summary>
    [DisplayName("列表页显示")]
    [Description("列表页显示")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("ShowInList", "列表页显示", "")]
    public Boolean ShowInList { get => _ShowInList; set { if (OnPropertyChanging("ShowInList", value)) { _ShowInList = value; OnPropertyChanged("ShowInList"); } } }

    private Boolean _ShowInAddForm;
    /// <summary>添加表单页显示</summary>
    [DisplayName("添加表单页显示")]
    [Description("添加表单页显示")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("ShowInAddForm", "添加表单页显示", "")]
    public Boolean ShowInAddForm { get => _ShowInAddForm; set { if (OnPropertyChanging("ShowInAddForm", value)) { _ShowInAddForm = value; OnPropertyChanged("ShowInAddForm"); } } }

    private Boolean _ShowInEditForm;
    /// <summary>编辑表单页显示</summary>
    [DisplayName("编辑表单页显示")]
    [Description("编辑表单页显示")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("ShowInEditForm", "编辑表单页显示", "")]
    public Boolean ShowInEditForm { get => _ShowInEditForm; set { if (OnPropertyChanging("ShowInEditForm", value)) { _ShowInEditForm = value; OnPropertyChanged("ShowInEditForm"); } } }

    private Boolean _ShowInDetailForm;
    /// <summary>详情表单页显示</summary>
    [DisplayName("详情表单页显示")]
    [Description("详情表单页显示")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("ShowInDetailForm", "详情表单页显示", "")]
    public Boolean ShowInDetailForm { get => _ShowInDetailForm; set { if (OnPropertyChanging("ShowInDetailForm", value)) { _ShowInDetailForm = value; OnPropertyChanged("ShowInDetailForm"); } } }

    private Boolean _ShowInSearch;
    /// <summary>搜索显示</summary>
    [DisplayName("搜索显示")]
    [Description("搜索显示")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("ShowInSearch", "搜索显示", "")]
    public Boolean ShowInSearch { get => _ShowInSearch; set { if (OnPropertyChanging("ShowInSearch", value)) { _ShowInSearch = value; OnPropertyChanged("ShowInSearch"); } } }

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

    private String _Width;
    /// <summary>宽度</summary>
    [DisplayName("宽度")]
    [Description("宽度")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("Width", "宽度", "")]
    public String Width { get => _Width; set { if (OnPropertyChanging("Width", value)) { _Width = value; OnPropertyChanged("Width"); } } }

    private String _CellText;
    /// <summary>单元格文字</summary>
    [DisplayName("单元格文字")]
    [Description("单元格文字")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("CellText", "单元格文字", "")]
    public String CellText { get => _CellText; set { if (OnPropertyChanging("CellText", value)) { _CellText = value; OnPropertyChanged("CellText"); } } }

    private String _CellTitle;
    /// <summary>单元格标题</summary>
    [DisplayName("单元格标题")]
    [Description("单元格标题")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("CellTitle", "单元格标题", "")]
    public String CellTitle { get => _CellTitle; set { if (OnPropertyChanging("CellTitle", value)) { _CellTitle = value; OnPropertyChanged("CellTitle"); } } }

    private String _CellUrl;
    /// <summary>单元格链接</summary>
    [DisplayName("单元格链接")]
    [Description("单元格链接")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("CellUrl", "单元格链接", "")]
    public String CellUrl { get => _CellUrl; set { if (OnPropertyChanging("CellUrl", value)) { _CellUrl = value; OnPropertyChanged("CellUrl"); } } }

    private String _HeaderText;
    /// <summary>头部文字</summary>
    [DisplayName("头部文字")]
    [Description("头部文字")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("HeaderText", "头部文字", "")]
    public String HeaderText { get => _HeaderText; set { if (OnPropertyChanging("HeaderText", value)) { _HeaderText = value; OnPropertyChanged("HeaderText"); } } }

    private String _HeaderTitle;
    /// <summary>头部标题</summary>
    [DisplayName("头部标题")]
    [Description("头部标题")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("HeaderTitle", "头部标题", "")]
    public String HeaderTitle { get => _HeaderTitle; set { if (OnPropertyChanging("HeaderTitle", value)) { _HeaderTitle = value; OnPropertyChanged("HeaderTitle"); } } }

    private String _HeaderUrl;
    /// <summary>头部链接</summary>
    [DisplayName("头部链接")]
    [Description("头部链接")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("HeaderUrl", "头部链接", "")]
    public String HeaderUrl { get => _HeaderUrl; set { if (OnPropertyChanging("HeaderUrl", value)) { _HeaderUrl = value; OnPropertyChanged("HeaderUrl"); } } }

    private String _DataAction;
    /// <summary>数据动作</summary>
    [DisplayName("数据动作")]
    [Description("数据动作")]
    [DataObjectField(false, false, true, 100)]
    [BindColumn("DataAction", "数据动作", "")]
    public String DataAction { get => _DataAction; set { if (OnPropertyChanging("DataAction", value)) { _DataAction = value; OnPropertyChanged("DataAction"); } } }

    private String _DataSource;
    /// <summary>数据源</summary>
    [DisplayName("数据源")]
    [Description("数据源")]
    [DataObjectField(false, false, true, 1000)]
    [BindColumn("DataSource", "数据源", "")]
    public String DataSource { get => _DataSource; set { if (OnPropertyChanging("DataSource", value)) { _DataSource = value; OnPropertyChanged("DataSource"); } } }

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
    public void Copy(ModelColumnModel model)
    {
        Id = model.Id;
        TableId = model.TableId;
        Name = model.Name;
        DisplayName = model.DisplayName;
        DataType = model.DataType;
        ItemType = model.ItemType;
        Length = model.Length;
        Nullable = model.Nullable;
        PrimaryKey = model.PrimaryKey;
        Master = model.Master;
        IsDataObjectField = model.IsDataObjectField;
        IsRequired = model.IsRequired;
        IsReadOnly = model.IsReadOnly;
        Sensitive = model.Sensitive;
        Description = model.Description;
        ShowInList = model.ShowInList;
        ShowInAddForm = model.ShowInAddForm;
        ShowInEditForm = model.ShowInEditForm;
        ShowInDetailForm = model.ShowInDetailForm;
        ShowInSearch = model.ShowInSearch;
        Enable = model.Enable;
        Sort = model.Sort;
        Width = model.Width;
        CellText = model.CellText;
        CellTitle = model.CellTitle;
        CellUrl = model.CellUrl;
        HeaderText = model.HeaderText;
        HeaderTitle = model.HeaderTitle;
        HeaderUrl = model.HeaderUrl;
        DataAction = model.DataAction;
        DataSource = model.DataSource;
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
            "TableId" => _TableId,
            "Name" => _Name,
            "DisplayName" => _DisplayName,
            "DataType" => _DataType,
            "ItemType" => _ItemType,
            "Length" => _Length,
            "Nullable" => _Nullable,
            "PrimaryKey" => _PrimaryKey,
            "Master" => _Master,
            "IsDataObjectField" => _IsDataObjectField,
            "IsRequired" => _IsRequired,
            "IsReadOnly" => _IsReadOnly,
            "Sensitive" => _Sensitive,
            "Description" => _Description,
            "ShowInList" => _ShowInList,
            "ShowInAddForm" => _ShowInAddForm,
            "ShowInEditForm" => _ShowInEditForm,
            "ShowInDetailForm" => _ShowInDetailForm,
            "ShowInSearch" => _ShowInSearch,
            "Enable" => _Enable,
            "Sort" => _Sort,
            "Width" => _Width,
            "CellText" => _CellText,
            "CellTitle" => _CellTitle,
            "CellUrl" => _CellUrl,
            "HeaderText" => _HeaderText,
            "HeaderTitle" => _HeaderTitle,
            "HeaderUrl" => _HeaderUrl,
            "DataAction" => _DataAction,
            "DataSource" => _DataSource,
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
                case "TableId": _TableId = value.ToInt(); break;
                case "Name": _Name = value?.ToString() ?? ""; break;
                case "DisplayName": _DisplayName = value?.ToString() ?? ""; break;
                case "DataType": _DataType = value?.ToString() ?? ""; break;
                case "ItemType": _ItemType = value?.ToString() ?? ""; break;
                case "Length": _Length = value.ToInt(); break;
                case "Nullable": _Nullable = value.ToBoolean(); break;
                case "PrimaryKey": _PrimaryKey = value.ToBoolean(); break;
                case "Master": _Master = value.ToBoolean(); break;
                case "IsDataObjectField": _IsDataObjectField = value.ToBoolean(); break;
                case "IsRequired": _IsRequired = value.ToBoolean(); break;
                case "IsReadOnly": _IsReadOnly = value.ToBoolean(); break;
                case "Sensitive": _Sensitive = value.ToBoolean(); break;
                case "Description": _Description = value?.ToString() ?? ""; break;
                case "ShowInList": _ShowInList = value.ToBoolean(); break;
                case "ShowInAddForm": _ShowInAddForm = value.ToBoolean(); break;
                case "ShowInEditForm": _ShowInEditForm = value.ToBoolean(); break;
                case "ShowInDetailForm": _ShowInDetailForm = value.ToBoolean(); break;
                case "ShowInSearch": _ShowInSearch = value.ToBoolean(); break;
                case "Enable": _Enable = value.ToBoolean(); break;
                case "Sort": _Sort = value.ToInt(); break;
                case "Width": _Width = value?.ToString() ?? ""; break;
                case "CellText": _CellText = value?.ToString() ?? ""; break;
                case "CellTitle": _CellTitle = value?.ToString() ?? ""; break;
                case "CellUrl": _CellUrl = value?.ToString() ?? ""; break;
                case "HeaderText": _HeaderText = value?.ToString() ?? ""; break;
                case "HeaderTitle": _HeaderTitle = value?.ToString() ?? ""; break;
                case "HeaderUrl": _HeaderUrl = value?.ToString() ?? ""; break;
                case "DataAction": _DataAction = value?.ToString() ?? ""; break;
                case "DataSource": _DataSource = value?.ToString() ?? ""; break;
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
    public static ModelColumn FindById(Int32 id)
    {
        if (id < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据数据表、字段名查找</summary>
    /// <param name="tableId">数据表</param>
    /// <param name="name">字段名</param>
    /// <returns>实体对象</returns>
    public static ModelColumn FindByTableIdAndName(Int32 tableId, String name)
    {
        if (tableId < 0) return null;
        if (name.IsNullOrEmpty()) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.TableId == tableId && e.Name.EqualIgnoreCase(name));

        return Find(_.TableId == tableId & _.Name == name);
    }

    /// <summary>根据数据表查找</summary>
    /// <param name="tableId">数据表</param>
    /// <returns>实体列表</returns>
    public static IList<ModelColumn> FindAllByTableId(Int32 tableId)
    {
        if (tableId < 0) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.TableId == tableId);

        return FindAll(_.TableId == tableId);
    }

    /// <summary>根据排序查找</summary>
    /// <param name="sort">排序</param>
    /// <returns>实体列表</returns>
    public static IList<ModelColumn> FindAllBySort(Int32 sort)
    {
        if (sort < 0) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.Sort == sort);

        return FindAll(_.Sort == sort);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="tableId">数据表</param>
    /// <param name="sort">排序</param>
    /// <param name="nullable">允许空</param>
    /// <param name="primaryKey">主键</param>
    /// <param name="master">主字段。代表数据行意义</param>
    /// <param name="isDataObjectField">数据字段</param>
    /// <param name="isRequired">必填</param>
    /// <param name="isReadOnly">只读</param>
    /// <param name="sensitive">敏感字段</param>
    /// <param name="showInList">列表页显示</param>
    /// <param name="showInAddForm">添加表单页显示</param>
    /// <param name="showInEditForm">编辑表单页显示</param>
    /// <param name="showInDetailForm">详情表单页显示</param>
    /// <param name="showInSearch">搜索显示</param>
    /// <param name="enable">启用</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<ModelColumn> Search(Int32 tableId, Int32 sort, Boolean? nullable, Boolean? primaryKey, Boolean? master, Boolean? isDataObjectField, Boolean? isRequired, Boolean? isReadOnly, Boolean? sensitive, Boolean? showInList, Boolean? showInAddForm, Boolean? showInEditForm, Boolean? showInDetailForm, Boolean? showInSearch, Boolean? enable, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (tableId >= 0) exp &= _.TableId == tableId;
        if (sort >= 0) exp &= _.Sort == sort;
        if (nullable != null) exp &= _.Nullable == nullable;
        if (primaryKey != null) exp &= _.PrimaryKey == primaryKey;
        if (master != null) exp &= _.Master == master;
        if (isDataObjectField != null) exp &= _.IsDataObjectField == isDataObjectField;
        if (isRequired != null) exp &= _.IsRequired == isRequired;
        if (isReadOnly != null) exp &= _.IsReadOnly == isReadOnly;
        if (sensitive != null) exp &= _.Sensitive == sensitive;
        if (showInList != null) exp &= _.ShowInList == showInList;
        if (showInAddForm != null) exp &= _.ShowInAddForm == showInAddForm;
        if (showInEditForm != null) exp &= _.ShowInEditForm == showInEditForm;
        if (showInDetailForm != null) exp &= _.ShowInDetailForm == showInDetailForm;
        if (showInSearch != null) exp &= _.ShowInSearch == showInSearch;
        if (enable != null) exp &= _.Enable == enable;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);

        return FindAll(exp, page);
    }
    #endregion

    #region 字段名
    /// <summary>取得数据列字段信息的快捷方式</summary>
    public partial class _
    {
        /// <summary>编号</summary>
        public static readonly Field Id = FindByName("Id");

        /// <summary>数据表</summary>
        public static readonly Field TableId = FindByName("TableId");

        /// <summary>字段名</summary>
        public static readonly Field Name = FindByName("Name");

        /// <summary>显示名</summary>
        public static readonly Field DisplayName = FindByName("DisplayName");

        /// <summary>数据类型</summary>
        public static readonly Field DataType = FindByName("DataType");

        /// <summary>元素类型</summary>
        public static readonly Field ItemType = FindByName("ItemType");

        /// <summary>长度</summary>
        public static readonly Field Length = FindByName("Length");

        /// <summary>允许空</summary>
        public static readonly Field Nullable = FindByName("Nullable");

        /// <summary>主键</summary>
        public static readonly Field PrimaryKey = FindByName("PrimaryKey");

        /// <summary>主字段。代表数据行意义</summary>
        public static readonly Field Master = FindByName("Master");

        /// <summary>数据字段</summary>
        public static readonly Field IsDataObjectField = FindByName("IsDataObjectField");

        /// <summary>必填</summary>
        public static readonly Field IsRequired = FindByName("IsRequired");

        /// <summary>只读</summary>
        public static readonly Field IsReadOnly = FindByName("IsReadOnly");

        /// <summary>敏感字段</summary>
        public static readonly Field Sensitive = FindByName("Sensitive");

        /// <summary>说明</summary>
        public static readonly Field Description = FindByName("Description");

        /// <summary>列表页显示</summary>
        public static readonly Field ShowInList = FindByName("ShowInList");

        /// <summary>添加表单页显示</summary>
        public static readonly Field ShowInAddForm = FindByName("ShowInAddForm");

        /// <summary>编辑表单页显示</summary>
        public static readonly Field ShowInEditForm = FindByName("ShowInEditForm");

        /// <summary>详情表单页显示</summary>
        public static readonly Field ShowInDetailForm = FindByName("ShowInDetailForm");

        /// <summary>搜索显示</summary>
        public static readonly Field ShowInSearch = FindByName("ShowInSearch");

        /// <summary>启用</summary>
        public static readonly Field Enable = FindByName("Enable");

        /// <summary>排序</summary>
        public static readonly Field Sort = FindByName("Sort");

        /// <summary>宽度</summary>
        public static readonly Field Width = FindByName("Width");

        /// <summary>单元格文字</summary>
        public static readonly Field CellText = FindByName("CellText");

        /// <summary>单元格标题</summary>
        public static readonly Field CellTitle = FindByName("CellTitle");

        /// <summary>单元格链接</summary>
        public static readonly Field CellUrl = FindByName("CellUrl");

        /// <summary>头部文字</summary>
        public static readonly Field HeaderText = FindByName("HeaderText");

        /// <summary>头部标题</summary>
        public static readonly Field HeaderTitle = FindByName("HeaderTitle");

        /// <summary>头部链接</summary>
        public static readonly Field HeaderUrl = FindByName("HeaderUrl");

        /// <summary>数据动作</summary>
        public static readonly Field DataAction = FindByName("DataAction");

        /// <summary>数据源</summary>
        public static readonly Field DataSource = FindByName("DataSource");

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

    /// <summary>取得数据列字段名称的快捷方式</summary>
    public partial class __
    {
        /// <summary>编号</summary>
        public const String Id = "Id";

        /// <summary>数据表</summary>
        public const String TableId = "TableId";

        /// <summary>字段名</summary>
        public const String Name = "Name";

        /// <summary>显示名</summary>
        public const String DisplayName = "DisplayName";

        /// <summary>数据类型</summary>
        public const String DataType = "DataType";

        /// <summary>元素类型</summary>
        public const String ItemType = "ItemType";

        /// <summary>长度</summary>
        public const String Length = "Length";

        /// <summary>允许空</summary>
        public const String Nullable = "Nullable";

        /// <summary>主键</summary>
        public const String PrimaryKey = "PrimaryKey";

        /// <summary>主字段。代表数据行意义</summary>
        public const String Master = "Master";

        /// <summary>数据字段</summary>
        public const String IsDataObjectField = "IsDataObjectField";

        /// <summary>必填</summary>
        public const String IsRequired = "IsRequired";

        /// <summary>只读</summary>
        public const String IsReadOnly = "IsReadOnly";

        /// <summary>敏感字段</summary>
        public const String Sensitive = "Sensitive";

        /// <summary>说明</summary>
        public const String Description = "Description";

        /// <summary>列表页显示</summary>
        public const String ShowInList = "ShowInList";

        /// <summary>添加表单页显示</summary>
        public const String ShowInAddForm = "ShowInAddForm";

        /// <summary>编辑表单页显示</summary>
        public const String ShowInEditForm = "ShowInEditForm";

        /// <summary>详情表单页显示</summary>
        public const String ShowInDetailForm = "ShowInDetailForm";

        /// <summary>搜索显示</summary>
        public const String ShowInSearch = "ShowInSearch";

        /// <summary>启用</summary>
        public const String Enable = "Enable";

        /// <summary>排序</summary>
        public const String Sort = "Sort";

        /// <summary>宽度</summary>
        public const String Width = "Width";

        /// <summary>单元格文字</summary>
        public const String CellText = "CellText";

        /// <summary>单元格标题</summary>
        public const String CellTitle = "CellTitle";

        /// <summary>单元格链接</summary>
        public const String CellUrl = "CellUrl";

        /// <summary>头部文字</summary>
        public const String HeaderText = "HeaderText";

        /// <summary>头部标题</summary>
        public const String HeaderTitle = "HeaderTitle";

        /// <summary>头部链接</summary>
        public const String HeaderUrl = "HeaderUrl";

        /// <summary>数据动作</summary>
        public const String DataAction = "DataAction";

        /// <summary>数据源</summary>
        public const String DataSource = "DataSource";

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
