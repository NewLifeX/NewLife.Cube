using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using System.Xml.Serialization;
using NewLife.Cube.ViewModels;
using NewLife.Data;
using NewLife.Reflection;
using XCode;
using XCode.Code;
using XCode.Configuration;

namespace NewLife.Cube;

/// <summary>获取数据委托</summary>
/// <param name="model"></param>
/// <returns></returns>
public delegate String GetValueDelegate(IModel model);

/// <summary>分组可见委托</summary>
/// <param name="model"></param>
/// <param name="group"></param>
/// <returns></returns>
public delegate Boolean GroupVisibleDelegate(IModel model, String group);

/// <summary>字段集合</summary>
public class FieldCollection : List<DataField>
{
    #region 属性
    /// <summary>类型</summary>
    public ViewKinds Kind { get; set; }

    /// <summary>工厂</summary>
    [XmlIgnore, IgnoreDataMember, JsonIgnore]
    public IEntityFactory Factory { get; set; }

    /// <summary>需要隐藏的分组名</summary>
    [XmlIgnore, IgnoreDataMember, JsonIgnore]
    public ICollection<String> HiddenGroups { get; } = new HashSet<String>();

    /// <summary>获取样式委托。可用于自定义列表页单元格的样式</summary>
    [XmlIgnore, IgnoreDataMember, JsonIgnore]
    public GetValueDelegate GetRowClass { get; set; }

    /// <summary>是否显示分组</summary>
    [XmlIgnore, IgnoreDataMember, JsonIgnore]
    public GroupVisibleDelegate GroupVisible { get; set; }
    #endregion

    #region 构造
    /// <summary>实例化一个字段集合</summary>
    /// <param name="kind"></param>
    public FieldCollection(ViewKinds kind) => Kind = kind;

    /// <summary>使用工厂实例化一个字段集合</summary>
    /// <param name="factory"></param>
    /// <param name="kind"></param>
    public FieldCollection(IEntityFactory factory, ViewKinds kind)
    {
        Kind = kind;
        Factory = factory;

        if (factory == null) return;

        foreach (var item in factory.Fields)
        {
            if (!item.Field.ShowIn.IsNullOrEmpty())
            {
                var showin = ShowInOption.Parse(item.Field.ShowIn);
                var flag = kind switch
                {
                    ViewKinds.List => showin.List != TriState.Hide,
                    ViewKinds.Detail => showin.Detail != TriState.Hide,
                    ViewKinds.AddForm => showin.AddForm != TriState.Hide,
                    ViewKinds.EditForm => showin.EditForm != TriState.Hide,
                    ViewKinds.Search => showin.Search != TriState.Hide,
                    _ => true,
                };
                if (!flag) continue;
            }
            Add(item);
        }

        switch (kind)
        {
            case ViewKinds.List:
                SetRelation(false);
                // 列表默认隐藏扩展与审计定位字段，表单/详情不受影响；需要时控制器可显式 AddField 加回
                RemoveAuditFields();
                break;
            case ViewKinds.Detail:
                SetRelation(true);
                break;
            case ViewKinds.AddForm:
                SetRelation(true);
                //RemoveCreateField();
                RemoveUpdateField();
                break;
            case ViewKinds.EditForm:
                SetRelation(true);
                break;
            case ViewKinds.Search:
                // 有索引的字段
                var builder = new SearchBuilder(factory.Table.DataTable);

                Clear();

                // 默认关键字查询项；不需要关键字搜索的页面可在控制器 SearchFields.RemoveField("Q") 关闭
                Add(new SearchField { Name = "Q", DisplayName = L.T("Keyword"), Type = typeof(String) });

                foreach (var dc in builder.GetColumns())
                {
                    var field = factory.Table.FindByName(dc.Name);
                    // 索引列在实体中无对应字段时跳过该列，避免静默截断后续搜索字段
                    if (field is null) continue;

                    var sf = Create(field) as SearchField;

                    // Flags枚举，支持多选
                    if (field.Type != null && field.Type.IsEnum && field.Type.GetCustomAttributes<FlagsAttribute>().Any())
                    {
                        sf.Multiple = true;
                    }

                    Add(sf);
                }
                break;
            default:
                SetRelation(false);
                break;
        }
    }
    #endregion

    #region 方法
    /// <summary>为指定字段创建数据字段，可以为空</summary>
    /// <param name="field"></param>
    /// <returns></returns>
    public DataField Create(FieldItem field)
    {
        DataField df = Kind switch
        {
            ViewKinds.List => new ListField(),
            ViewKinds.Detail or ViewKinds.AddForm or ViewKinds.EditForm => new FormField(),
            ViewKinds.Search => new SearchField(),
            _ => throw new NotImplementedException(),
        };
        //df.Sort = Count + 1;
        //df.Sort = Count == 0 ? 1 : (this[Count - 1].Sort + 1);
        if (field != null) df.Fill(field);

        return df;
    }

    /// <summary>为指定字段创建数据字段</summary>
    /// <param name="field"></param>
    /// <returns></returns>
    public DataField Add(FieldItem field)
    {
        var df = Create(field);

        Add(df);

        return df;
    }

    /// <summary>为指定属性创建数据字段</summary>
    /// <param name="property"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    public DataField Add(PropertyInfo property)
    {
        DataField df = Kind switch
        {
            ViewKinds.List => new ListField(),
            ViewKinds.Detail or ViewKinds.AddForm or ViewKinds.EditForm => new FormField(),
            ViewKinds.Search => new SearchField(),
            _ => throw new NotImplementedException(),
        };

        if (property != null) df.Fill(property);

        Add(df);

        return df;
    }

    /// <summary>设置扩展关系</summary>
    /// <param name="isForm">是否表单使用</param>
    /// <returns></returns>
    public FieldCollection SetRelation(Boolean isForm)
    {
        var type = Factory.EntityType;
        // 扩展属性
        foreach (var pi in type.GetProperties())
        {
            // 处理带有Map特性的扩展属性
            var map = pi.GetCustomAttribute<MapAttribute>();
            if (map != null)
            {
                //Replace(map.Name, pi.Name);

                var idx = FindIndex(e => e.Name.EqualIgnoreCase(map.Name));
                if (idx >= 0)
                {
                    var fi = Factory.AllFields.FirstOrDefault(e => e.Name.EqualIgnoreCase(pi.Name));
                    if (fi != null)
                    {
                        var newField = Create(fi);

                        // Map扩展属性使用原来数据字段的Category和ItemType
                        var oldField = this[idx];
                        if (newField.Category.IsNullOrEmpty()) newField.Category = oldField.Category;
                        if (newField.ItemType.IsNullOrEmpty()) newField.ItemType = oldField.ItemType;

                        // 如果本身就存在目标项，则删除
                        var idx2 = FindIndex(e => e.Name.EqualIgnoreCase(fi.Name));
                        if (idx2 >= 0) RemoveAt(idx2);

                        this[idx] = newField;
                    }
                }
            }
        }

        if (!isForm)
        {
            // 长字段和密码字段不显示
            NoPass();
        }

        return this;
    }

    /// <summary>移除扩展与审计定位字段。仅用于列表视图，避免默认把内部排障列铺给业务用户</summary>
    private void RemoveAuditFields()
    {
        RemoveAll(e => e.Name.EqualIgnoreCase(
            "Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6",
            "CreateIP", "UpdateIP", "CreateUserId", "UpdateUserId"));
    }

    private void NoPass()
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            var fi = this[i];
            if (fi.Type == typeof(String) && fi.MapField.IsNullOrEmpty())
            {
                if (fi.Length <= 0 || fi.Length > 1000 ||
                    fi.Name.EqualIgnoreCase("password", "pass", "pwd", "Secret"))
                {
                    RemoveAt(i);
                }
            }
        }
    }
    #endregion

    #region 添加删除替换
    /// <summary>查找指定字段</summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public Int32 FindIndex(String name) => FindIndex(e => e.Name.EqualIgnoreCase(name));

    /// <summary>从AllFields中添加字段，可以是扩展属性</summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public FieldCollection AddField(String name)
    {
        var fi = Factory.AllFields.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
        if (fi != null) Add(fi);

        return this;
    }

    /// <summary>删除字段</summary>
    /// <param name="names">要删除的字段名称，支持*模糊匹配</param>
    /// <returns></returns>
    public FieldCollection RemoveField(params String[] names)
    {
        foreach (var item in names)
        {
            if (!item.IsNullOrEmpty())
            {
                // 模糊匹配
                if (item.Contains('*'))
                    RemoveAll(e => item.IsMatch(e.Name));
                else
                    RemoveAll(e => e.Name.EqualIgnoreCase(item));
            }
        }

        return this;
    }

    /// <summary>删除从指定字段开始的所有字段</summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public FieldCollection RemoveBegin(String name)
    {
        if (!name.IsNullOrEmpty())
        {
            for (var i = 0; i < Count; i++)
            {
                var str = this[i].Name;
                if (name.Contains('*') && str.IsMatch(name) || str.EqualIgnoreCase(name))
                {
                    RemoveRange(i, Count - i);
                    break;
                }
            }
        }

        return this;
    }

    /// <summary>操作字段列表，把旧项换成新项</summary>
    /// <param name="oriName"></param>
    /// <param name="newName"></param>
    /// <returns></returns>
    public FieldCollection Replace(String oriName, String newName)
    {
        var idx = FindIndex(e => e.Name.EqualIgnoreCase(oriName));
        if (idx < 0) return this;

        var fi = Factory.AllFields.FirstOrDefault(e => e.Name.EqualIgnoreCase(newName));
        if (fi == null) return this;

        // 如果本身就存在目标项，则删除
        var idx2 = FindIndex(e => e.Name.EqualIgnoreCase(fi.Name));
        if (idx2 >= 0) RemoveAt(idx2);

        this[idx] = Create(fi);

        return this;
    }
    #endregion

    #region 创建信息/更新信息
    /// <summary>判断字段是否属于 Cube 约定的创建或更新审计信息</summary>
    /// <param name="name">字段名</param>
    /// <returns>是否为审计字段</returns>
    internal static Boolean IsAuditField(String name) => IsCreateField(name) || IsUpdateField(name);

    // 审计字段按完整名称匹配，忽略大小写。字段移除和 meta 默认必填规则共用同一清单。
    /// <summary>判断是否为创建信息字段</summary>
    /// <param name="name">字段名</param>
    /// <returns>是否为创建信息</returns>
    private static Boolean IsCreateField(String name) =>
        name.EqualIgnoreCase("CreateUserId", "CreateUser", "CreateUserName", "CreateTime", "CreateIP");

    /// <summary>判断是否为更新信息字段</summary>
    /// <param name="name">字段名</param>
    /// <returns>是否为更新信息</returns>
    private static Boolean IsUpdateField(String name) =>
        name.EqualIgnoreCase("UpdateUserId", "UpdateUser", "UpdateUserName", "UpdateTime", "UpdateIP");

    /// <summary>设置是否显示创建信息</summary>
    /// <returns></returns>
    public FieldCollection RemoveCreateField()
    {
        RemoveAll(e => IsCreateField(e.Name));

        return this;
    }

    /// <summary>设置是否显示更新信息</summary>
    /// <returns></returns>
    public FieldCollection RemoveUpdateField()
    {
        RemoveAll(e => IsUpdateField(e.Name));

        return this;
    }

    /// <summary>设置是否显示备注信息</summary>
    /// <returns></returns>
    public FieldCollection RemoveRemarkField()
    {
        RemoveAll(e => e.Name.EqualIgnoreCase("Remark", "Description"));

        return this;
    }
    #endregion

    #region 自定义字段
    /// <summary>添加定制字段，插入指定列前后</summary>
    /// <param name="name"></param>
    /// <param name="beforeName"></param>
    /// <param name="afterName"></param>
    /// <returns></returns>
    public DataField AddDataField(String name, String? beforeName = null, String? afterName = null)
    {
        if (name.IsNullOrEmpty()) throw new ArgumentNullException(nameof(name));

        // 同名定制字段复用已有项，避免默认 Q 搜索项被控制器重复添加
        var existing = Find(e => e.Name.EqualIgnoreCase(name));
        if (existing != null) return existing;

        var fi = Factory.AllFields.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
        // 有可能fi为空，创建一个所有字段都为空的field
        var field = Create(fi);
        if (field.Name.IsNullOrEmpty()) field.Name = name;

        if (!beforeName.IsNullOrEmpty())
        {
            var idx = FindIndex(beforeName);
            if (idx >= 0)
                Insert(idx, field);
            else
                Add(field);
        }
        else if (!afterName.IsNullOrEmpty())
        {
            var idx = FindIndex(afterName);
            if (idx >= 0)
                Insert(idx + 1, field);
            else
                Add(field);
        }
        else
            Add(field);

        return field;
    }

    /// <summary>添加定制字段，插入指定列前后</summary>
    /// <param name="name"></param>
    /// <param name="beforeName"></param>
    /// <param name="afterName"></param>
    /// <returns></returns>
    public ListField AddListField(String name, String? beforeName = null, String? afterName = null) => AddDataField(name, beforeName, afterName) as ListField;

    /// <summary>获取指定名称的定制字段</summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public DataField GetField(String name) => this.FirstOrDefault(e => name.EqualIgnoreCase(e.Name, e.MapField));

    /// <summary>设置列表字段的头部文字</summary>
    /// <remarks>在数据型列表页可能需要频繁设置</remarks>
    /// <param name="name"></param>
    /// <param name="header"></param>
    /// <returns></returns>
    public ListField SetHeader(String name, String header)
    {
        var df = GetField(name) as ListField;
        if (df != null) df.Header = header;
        return df;
    }
    #endregion

    #region 分组
    /// <summary>按类别分组获取字段列表</summary>
    /// <param name="entity">实体对象</param>
    /// <returns></returns>
    public IDictionary<String, IList<DataField>> GroupByCategory(IEntity entity)
    {
        var dic = new Dictionary<String, IList<DataField>>();
        // 未分类字段归入「默认」组并置首，其余分组保持首次出现顺序（OrderBy 稳定排序）
        var groupFields = this.GroupBy(e => e.Category + "").OrderBy(e => e.Key.IsNullOrEmpty() ? 0 : 1).ToList();
        foreach (var item in groupFields)
        {
            var key = item.Key.IsNullOrEmpty() ? "默认" : item.Key;
            if (HiddenGroups.Contains(key)) continue;

            if (GroupVisible != null && !GroupVisible(entity, key)) continue;

            if (!dic.TryGetValue(key, out var list))
                dic[key] = list = new List<DataField>();

            //(list as List<DataField>).AddRange(item);
            foreach (var elm in item)
            {
                list.Add(elm);
            }
        }

        return dic;
    }
    #endregion

    #region 克隆
    /// <summary>克隆集合</summary>
    /// <returns></returns>
    public FieldCollection Clone()
    {
        var fs = new FieldCollection(Kind);

        foreach (var item in this)
        {
            fs.Add(item.Clone());
        }

        return fs;
    }
    #endregion
}
