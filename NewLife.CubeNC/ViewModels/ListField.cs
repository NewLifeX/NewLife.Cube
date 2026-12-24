using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Web;
using System.Xml.Serialization;
using NewLife.Collections;
using NewLife.Data;
using NewLife.Reflection;
using NewLife.Web;
using XCode.Configuration;

namespace NewLife.Cube.ViewModels;

///// <summary>获取数据委托</summary>
///// <param name="entity"></param>
///// <returns></returns>
//public delegate String GetValueDelegate(Object entity);

/// <summary>列表字段</summary>
public class ListField : DataField
{
    #region 属性
    /// <summary>单元格文字</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String Text { get; set; }

    /// <summary>单元格标题。数据单元格上的提示文字</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String Title { get; set; }

    /// <summary>单元格链接。数据单元格的链接</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String Url { get; set; }

    ///// <summary>单元格图标。数据单元格前端显示时的图标或图片</summary>
    //public String Icon { get; set; }

    /// <summary>链接目标。参考：TargetEnum _blank/_self/_parent/_top，默认 null 根据皮肤自动判断</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String Target { get; set; }

    /// <summary>头部文字</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String Header { get; set; }

    /// <summary>头部标题。数据移上去后显示的文字</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String HeaderTitle { get; set; }

    /// <summary>文本对齐方式</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public TextAligns TextAlign { get; set; }

    /// <summary>单元格样式</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String Class { get; set; }

    /// <summary>列最大宽度（像素）。超过该宽度后由容器宽度决定省略，避免超长文本把表格撑宽</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Int32 MaxWidth { get; set; }

    ///// <summary>头部链接。一般是排序</summary>
    //public String HeaderUrl { get; set; }

    /// <summary>数据动作。null 作为普通 url 操作；action 走 ajax 请求</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String DataAction { get; set; }

    /// <summary>单元格渲染器名。MVC 为分部视图名，API 为前端注册的渲染器名</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public String View { get; set; }

    /// <summary>获取数据委托。可用于自定义列表页单元格数值的显示</summary>
    [XmlIgnore, IgnoreDataMember, JsonIgnore]
    public GetValueDelegate GetValue { get; set; }

    /// <summary>获取样式委托。可用于自定义列表页单元格的样式</summary>
    [XmlIgnore, IgnoreDataMember, JsonIgnore]
    public GetValueDelegate GetClass { get; set; }
    #endregion

    #region 方法
    /// <summary>填充</summary>
    /// <param name="field"></param>
    public override void Fill(FieldItem field)
    {
        base.Fill(field);

        Header = field.DisplayName;
    }

    /// <summary>按当前语言本地化列头。基类只翻译 DisplayName/Description，列头需要额外处理</summary>
    public override void Localize()
    {
        // 列头仍取字段默认显示名时，控制器可能已把 DisplayName 改作单元格文字模板（如 {Name}），
        // 此时不能跟随 DisplayName，否则列头会显示模板原文
        var isDefaultHeader = !Header.IsNullOrEmpty() && Field != null && Header == Field.DisplayName;

        base.Localize();

        // 默认列头取字段默认显示名的译文；控制器自定义列头单独翻译
        if (isDefaultHeader)
            Header = IsDefaultDisplayName ? DisplayName : GetDefaultDisplayName();
        else if (!Header.IsNullOrEmpty())
            Header = L.T(Header);

        if (!HeaderTitle.IsNullOrEmpty()) HeaderTitle = L.T(HeaderTitle);
    }

    /// <summary>获取字段默认显示名的译文。DisplayName 被控制器改作单元格模板时，列头仍取字段默认显示名</summary>
    private String GetDefaultDisplayName()
    {
        if (Field == null) return Header;

        var field = new DataField(Field);
        field.Localize();

        return field.DisplayName;
    }

    ///// <summary>克隆</summary>
    ///// <returns></returns>
    //public override DataField Clone()
    //{
    //    var df = base.Clone();
    //    if (df is ListField field)
    //    {
    //        field.Text = Text;
    //        field.Title = Title;
    //        field.Url = Url;
    //        //field.Icon = Icon;
    //        field.Target = Target;
    //        field.Header = Header;
    //        field.HeaderTitle = HeaderTitle;
    //        field.DataAction = DataAction;
    //        field.GetValue = GetValue;
    //    }

    //    return df;
    //}
    #endregion

    #region 数据格式化
    private static readonly Regex _reg = new(@"{(\w+(?:\.\w+)*)}", RegexOptions.Compiled);
    private static readonly Regex _reg2 = new(@"{page:(\w+)}", RegexOptions.Compiled);
    private static readonly Regex _reg3 = new(@"{page:(\$?\w+)\(([\w,\s]*)\)}", RegexOptions.Compiled);

    enum EnumModes
    {
        Default = 0,
        String = 1,
        DisplayName = 2,
        Int = 3,
    }

    private static String Replace(String input, IModel data, EnumModes enumMode)
    {
        return _reg.Replace(input, m =>
        {
            //var val = data[m.Groups[1].Value + ""];
            // 循环解析多层数值
            var names = m.Groups[1].Value.Split('.');
            var val = data[names[0]];
            for (var i = 1; i < names.Length && val != null; i++)
            {
                if (val is IModel model)
                    val = model[names[i]] ?? val.GetValue(names[i]);
                else
                    val = val.GetValue(names[i]);
            }

            // 特殊处理时间
            if (val is DateTime dt) return dt == dt.Date ? dt.ToString("yyyy-MM-dd") : dt.ToFullString();
            if (val != null && val.GetType().IsEnum)
            {
                return enumMode switch
                {
                    EnumModes.Default or EnumModes.String => val + "",
                    EnumModes.DisplayName => L.T((val as Enum)?.GetDescription() ?? val + ""),
                    EnumModes.Int => val.ToInt() + "",
                    _ => val + "",
                };
            }

            return val + "";
        });
    }

    /// <summary>替换模版中的{page:name}标签数据，从page读取</summary>
    /// <param name="input"></param>
    /// <param name="data"></param>
    /// <param name="enumMode"></param>
    /// <returns></returns>
    private static String Replace(String input, IExtend data, EnumModes enumMode)
    {
        input = _reg2.Replace(input, m =>
        {
            var name = m.Groups[1].Value;
            var val = data[name];

            // 特殊处理时间
            if (val is DateTime dt) return dt == dt.Date ? dt.ToString("yyyy-MM-dd") : dt.ToFullString();
            if (val != null && val.GetType().IsEnum)
            {
                return enumMode switch
                {
                    EnumModes.Default or EnumModes.String => val + "",
                    EnumModes.DisplayName => L.T((val as Enum)?.GetDescription() ?? val + ""),
                    EnumModes.Int => val.ToInt() + "",
                    _ => val + "",
                };
            }

            return val + "";
        });

        input = _reg3.Replace(input, m =>
        {
            var name = m.Groups[1].Value;
            var ps = m.Groups[2].Value;
            Object val = null;
            if (name.EqualIgnoreCase("$BaseUrl"))
            {
                // 专属标签{page:$BaseUrl(id,name , kind)}，用于拼接Url中的参数，排除指定标签
                if (data is Pager pager)
                    val = pager.GetBaseUrl(true, false, false, ps?.Split(",").Select(e => e.Trim()).ToArray());
            }

            // 特殊处理时间
            if (val is DateTime dt) return dt == dt.Date ? dt.ToString("yyyy-MM-dd") : dt.ToFullString();

            return val + "";
        });

        return input;
    }

    /// <summary>针对指定实体对象计算DisplayName，替换其中变量</summary>
    /// <param name="data"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public virtual String GetDisplayName(IModel data, IExtend page = null)
    {
        if (DisplayName.IsNullOrEmpty()) return null;

        var rs = Replace(DisplayName, data, EnumModes.DisplayName);
        if (page != null && !rs.IsNullOrEmpty()) rs = Replace(rs, page, EnumModes.DisplayName);

        return rs;
    }

    /// <summary>针对指定实体对象计算单元格文字，替换其中变量</summary>
    /// <param name="data"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public virtual String GetText(IModel data, IExtend page = null)
    {
        var txt = Text;
        if (txt.IsNullOrEmpty()) return null;

        //return _reg.Replace(txt, m => data[m.Groups[1].Value + ""] + "");
        var rs = Replace(txt, data, EnumModes.DisplayName);
        if (page != null && !rs.IsNullOrEmpty()) rs = Replace(rs, page, EnumModes.DisplayName);

        return rs;
    }

    /// <summary>针对指定实体对象计算链接名，替换其中变量</summary>
    /// <param name="data"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public virtual String GetLinkName(IModel data, IExtend page = null)
    {
        // 如果设置了单元格文字，则优先使用。Text>Entity[name]>DisplayName
        var txt = Text;
        if (txt.IsNullOrEmpty())
        {
            // 在数据列中，实体对象取属性值优先于显示名
            if (Field != null && (IsDefaultDisplayName || DisplayName == Field.DisplayName))
            {
                var val = GetValue?.Invoke(data) ?? data[Name];
                if (val is DateTime dt)
                {
                    if (ItemType.EqualIgnoreCase("time"))
                    {
                        val = dt.ToFullString("");
                    }
                    else if (ItemType.StartsWithIgnoreCase("time-"))
                    {
                        var format = ItemType.Substring("time-".Length);
                        val = dt.ToString(format, "");
                    }
                    else if (ItemType.EqualIgnoreCase("Date") || ItemType.IsNullOrEmpty() && Name.EndsWith("Date"))
                    {
                        val = dt.ToString("yyyy-MM-dd", "");
                    }
                    else
                    {
                        val = dt.ToFullString("");
                    }
                }

                return val + "";
            }

            txt = DisplayName;
        }

        if (txt.IsNullOrEmpty()) return null;

        //return _reg.Replace(txt, m => data[m.Groups[1].Value + ""] + "");
        var rs = Replace(txt, data, EnumModes.DisplayName);
        if (page != null && !rs.IsNullOrEmpty()) rs = Replace(rs, page, EnumModes.DisplayName);

        return rs;
    }

    /// <summary>针对指定实体对象计算超链接HTML，替换其中变量，支持ILinkExtend</summary>
    /// <param name="data"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public virtual String GetLink(IModel data, IExtend page = null)
    {
        var svc = GetService<ILinkExtend>();
        if (svc != null) return svc.Resolve(this, data);

        var linkName = GetLinkName(data, page);
        //if (linkName.IsNullOrEmpty()) linkName = GetDisplayName(data);

        var url = GetUrl(data, page);
        if (url.IsNullOrEmpty()) return null;

        var title = GetTitle(data, page);
        var target = Target;
        var action = DataAction;

        var sb = Pool.StringBuilder.Get();
        sb.AppendFormat("<a href=\"{0}\"", url);
        if (!target.IsNullOrEmpty()) sb.AppendFormat(" target=\"{0}\"", target);
        if (!action.IsNullOrEmpty()) sb.AppendFormat(" data-action=\"{0}\"", action);
        if (!title.IsNullOrEmpty()) sb.AppendFormat(" title=\"{0}\"", HttpUtility.HtmlEncode(title));
        sb.Append('>');
        sb.Append(HttpUtility.HtmlEncode(linkName));
        sb.Append("</a>");

        var link = sb.Return(true);

        return Replace(link, data, EnumModes.String);
    }

    /// <summary>针对指定实体对象计算url，替换其中变量。当 Url 为空且存在 MapProvider 时，自动从 EntityPageRegistry 构造含 Area 前缀的跳转路径</summary>
    /// <param name="data"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public virtual String GetUrl(IModel data, IExtend page = null)
    {
        var svc = GetService<IUrlExtend>();
        if (svc != null) return svc.Resolve(this, data);

        // 当 Url 为空但存在 MapProvider 时，尝试从注册表自动构造跳转 URL
        var urlTemplate = Url;
        if (urlTemplate.IsNullOrEmpty() && MapProvider != null && !MapField.IsNullOrEmpty())
        {
            var info = EntityPageRegistry.Get(MapProvider.EntityType);
            if (info != null)
            {
                urlTemplate = info.GetUrlTemplate(MapField);
            }
            else
            {
                // 注册表中无记录时回退到不含 Area 前缀的路径（兼容旧行为）
                urlTemplate = $"/{MapProvider.EntityType.Name}?{MapProvider.Key}={{{MapField}}}";
            }
        }

        if (urlTemplate.IsNullOrEmpty()) return null;

        //return _reg.Replace(Url, m => data[m.Groups[1].Value + ""] + "");
        var rs = Replace(urlTemplate, data, EnumModes.Int);
        if (page != null && !rs.IsNullOrEmpty()) rs = Replace(rs, page, EnumModes.Int);

        return rs;
    }

    /// <summary>针对指定实体对象计算title，替换其中变量</summary>
    /// <param name="data"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public virtual String GetTitle(IModel data, IExtend page = null)
    {
        if (Title.IsNullOrEmpty()) return null;

        //return _reg.Replace(Title, m => data[m.Groups[1].Value + ""] + "");
        var rs = Replace(Title, data, EnumModes.DisplayName);
        if (page != null && !rs.IsNullOrEmpty()) rs = Replace(rs, page, EnumModes.DisplayName);

        return rs;
    }

    /// <summary>获取文本样式</summary>
    /// <returns></returns>
    public String GetTextClass(IModel data)
    {
        if (GetClass != null && data != null) return GetClass(data);

        // 文本对齐方式。Nowrap 的省略由 MaxWidth 限定的容器宽度决定
        var maxWidth = MaxWidth > 0 ? $";max-width:{MaxWidth}px" : "";
        var tdClass = TextAlign switch
        {
            TextAligns.Default => "",
            TextAligns.Left => "text-left",
            TextAligns.Center => "text-center",
            TextAligns.Right => "text-right",
            TextAligns.Justify => "text-justify",
            TextAligns.Nowrap => $"text-nowrap;overflow:hidden;white-space:nowrap;text-overflow:ellipsis{maxWidth};",
            _ => "",
        };
        // 叠加样式
        if (!Class.IsNullOrEmpty())
        {
            if (tdClass.IsNullOrEmpty() || Class.Contains("text-"))
                tdClass = Class;
            else
                tdClass += ";" + Class;
        }
        if (tdClass.IsNullOrEmpty()) tdClass = null;

        return tdClass;
    }

    /// <summary>计算单元格文本容器的最大宽度样式</summary>
    /// <param name="bigText">是否大文本列；大文本与 Nowrap 列未显式配置 MaxWidth 时沿用 600px 上限</param>
    /// <returns>内联样式；无需限宽时返回 null</returns>
    public String GetCellClipStyle(Boolean bigText = false)
    {
        // 自动表格布局会把 td 上的 max-width 当成软约束，宽屏下仍会被分摊拉伸；
        // 上限必须落在单元格内部的文本容器上，才能让省略号在 MaxWidth 处生效。
        var maxWidth = MaxWidth > 0 ? MaxWidth : (bigText || TextAlign == TextAligns.Nowrap ? 600 : 0);

        return maxWidth > 0 ? $"max-width:{maxWidth}px;" : null;
    }
    #endregion
}