#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.DataStudio.Entity;

/// <summary>数据列。数据工坊数据表的字段和显示、搜索、表单配置</summary>
public partial class StudioColumnModel
{
    #region 属性
    /// <summary>编号</summary>
    public Int32 Id { get; set; }

    /// <summary>数据表</summary>
    public Int32 TableId { get; set; }

    /// <summary>字段名</summary>
    public String Name { get; set; }

    /// <summary>显示名</summary>
    public String DisplayName { get; set; }

    /// <summary>数据类型</summary>
    public String DataType { get; set; }

    /// <summary>元素类型</summary>
    public String ItemType { get; set; }

    /// <summary>长度</summary>
    public Int32 Length { get; set; }

    /// <summary>允许空</summary>
    public Boolean Nullable { get; set; }

    /// <summary>主键</summary>
    public Boolean PrimaryKey { get; set; }

    /// <summary>主字段。代表数据行意义</summary>
    public Boolean Master { get; set; }

    /// <summary>数据字段</summary>
    public Boolean IsDataObjectField { get; set; }

    /// <summary>必填</summary>
    public Boolean IsRequired { get; set; }

    /// <summary>只读</summary>
    public Boolean IsReadOnly { get; set; }

    /// <summary>敏感字段</summary>
    public Boolean Sensitive { get; set; }

    /// <summary>说明</summary>
    public String Description { get; set; }

    /// <summary>列表页显示</summary>
    public Boolean ShowInList { get; set; }

    /// <summary>添加表单页显示</summary>
    public Boolean ShowInAddForm { get; set; }

    /// <summary>编辑表单页显示</summary>
    public Boolean ShowInEditForm { get; set; }

    /// <summary>详情表单页显示</summary>
    public Boolean ShowInDetailForm { get; set; }

    /// <summary>搜索显示</summary>
    public Boolean ShowInSearch { get; set; }

    /// <summary>启用</summary>
    public Boolean Enable { get; set; }

    /// <summary>排序</summary>
    public Int32 Sort { get; set; }

    /// <summary>宽度</summary>
    public String Width { get; set; }

    /// <summary>单元格文字</summary>
    public String CellText { get; set; }

    /// <summary>单元格标题</summary>
    public String CellTitle { get; set; }

    /// <summary>单元格链接</summary>
    public String CellUrl { get; set; }

    /// <summary>头部文字</summary>
    public String HeaderText { get; set; }

    /// <summary>头部标题</summary>
    public String HeaderTitle { get; set; }

    /// <summary>头部链接</summary>
    public String HeaderUrl { get; set; }

    /// <summary>数据动作</summary>
    public String DataAction { get; set; }

    /// <summary>数据源</summary>
    public String DataSource { get; set; }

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
    public void Copy(StudioColumnModel model)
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
}
