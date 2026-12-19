using System.ComponentModel;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Extensions;
using NewLife.Cube.ViewModels;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Web;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>对象控制器</summary>
public abstract class ObjectController<TObject> : ControllerBaseX
{
    /// <summary>要展现和修改的对象</summary>
    protected abstract TObject Value { get; set; }

    /// <summary>实例化</summary>
    public ObjectController() => PageSetting.EnableNavbar = false;

    /// <summary>显示对象</summary>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]")]
    public TObject Index() => Value;

    /// <summary>保存对象</summary>
    /// <param name="obj"></param>
    /// <returns></returns>
    //[HttpPost]
    //[DisplayName("修改")]
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPut("/api/[area]/[controller]")]
    public virtual TObject Update([FromBody] TObject obj)
    {
        ValidateEntry(obj);
        WriteLog(obj, UserHost);

        // 反射处理内部复杂成员
        var keys = WebHelper.Params.Keys;
        foreach (var item in obj.GetType().GetProperties(true))
        {
            if (Type.GetTypeCode(item.PropertyType) == TypeCode.Object)
            {
                var pv = obj.GetValue(item);
                foreach (var pi in item.PropertyType.GetProperties(true))
                {
                    if (keys.Contains(pi.Name))
                    {
                        var v = (Object)Request.GetRequestValue(pi.Name);
                        if (pi.PropertyType == typeof(Boolean)) v = GetBool(pi.Name);

                        pv.SetValue(pi, v);
                    }
                }
            }
        }

        Value = obj;

        //return Json(0, "保存成功");
        return obj;
    }

    /// <summary>在保存对象前校验提交值；默认不约束成员。</summary>
    /// <param name="obj">待保存对象。</param>
    protected virtual void ValidateEntry(TObject obj) { }

    /// <summary>获取单对象页面的元数据。entity + setting + form 自描述字段数组</summary>
    /// <remarks>单对象页（配置页、设置页）只有编辑表单，因此只返回 setting 与 form；需要匿名访问时在子类重写并标注 <see cref="AllowAnonymousAttribute"/></remarks>
    /// <returns></returns>
    [EntityAuthorize]
    [HttpGet("/api/[area]/[controller]/meta")]
    public virtual ApiResponse<Object> Meta()
    {
        var setting = new
        {
            PageSetting.NavView,
            PageSetting.EnableNavbar,
            PageSetting.EnableToolbar,
            PageSetting.EnableAdd,
            PageSetting.EnableSelect,
            PageSetting.EnableFooter,
            PageSetting.IsReadOnly,
            PageSetting.EnableTableDoubleClick,
            PageSetting.OrderByKey,
            PageSetting.DoubleDelete,
            menuId = Menu?.Id,
            requiredPermissions = new
            {
                add = (Int32)PermissionFlags.Insert,
                update = (Int32)PermissionFlags.Update,
                delete = (Int32)PermissionFlags.Delete,
            },
        };

        var data = new Dictionary<String, Object>
        {
            ["entity"] = PageMetaBuilder.BuildEntity(typeof(TObject), null),
            ["setting"] = setting,
            // 单对象编辑页同样需要显式下发表单必填标记。
            ["form"] = PageMetaBuilder.BuildFields(DataField.Localize(OnGetFields(ViewKinds.EditForm)), form: true),
        };

        // 预留的页面 UI 扩展键。核心不解释内容，原样下发给前端 preset / 渲染器消费
        var ui = OnGetPageUi();
        if (ui != null && ui.Count > 0) data["ui"] = ui;

        if (CheckNotModified(data)) return null;

        return new ApiResponse<Object>
        {
            Data = data,
            TraceId = DefaultSpan.Current?.TraceId,
        };
    }

    /// <summary>获取页面 UI 扩展。预留键，核心不解释，原样下发给前端</summary>
    /// <returns>UI 扩展字典；无扩展时返回 null</returns>
    [NonAction]
    protected virtual IDictionary<String, Object> OnGetPageUi() => null;

    /// <summary>获取字段信息。支持用户重载并根据上下文定制界面</summary>
    /// <param name="kind">字段类型：1-列表List、2-详情Detail、3-添加AddForm、4-编辑EditForm、5-搜索Search</param>
    /// <returns></returns>
    [NonAction]
    protected virtual IList<DataField> OnGetFields(ViewKinds kind) => GetMembers(Value?.GetType());

    private Boolean GetBool(String name)
    {
        var v = Request.GetRequestValue(name);
        if (v.IsNullOrEmpty()) return false;

        v = v.Split(",")[0];

        if (!v.EqualIgnoreCase("true", "false")) throw new XException("Invalid boolean value in request [{0}]={1}", name, v);

        return v.ToBoolean();
    }

    /// <summary>写日志</summary>
    /// <param name="obj"></param>
    /// <param name="ip"></param>
    protected virtual void WriteLog(TObject obj, String ip = null)
    {
        // 构造修改日志
        var sb = new StringBuilder();
        var cfg = Value;

        // 字段名取表单同款本地化显示名。特性上的显示名是源文（英文），直接写入会让日志永远与界面语言不一致
        var names = new Dictionary<String, String>();
        foreach (var item in DataField.Localize(GetMembers(obj.GetType())))
        {
            if (!item.Name.IsNullOrEmpty()) names[item.Name] = item.DisplayName;
        }

        foreach (var pi in obj.GetType().GetProperties(true))
        {
            if (!pi.CanWrite) continue;

            var v1 = obj.GetValue(pi);
            var v2 = cfg.GetValue(pi);
            if (!Equals(v1, v2) && (pi.PropertyType != typeof(String) || v1 + "" != v2 + ""))
            {
                if (sb.Length > 0) sb.Append(", ");

                if (!names.TryGetValue(pi.Name, out var name) || name.IsNullOrEmpty()) name = pi.GetDisplayName();
                if (name.IsNullOrEmpty()) name = pi.Name;
                sb.AppendFormat("{0}:{1}=>{2}", name, v2, v1);
            }
        }
        WriteLog(L.T("Update"), true, sb.ToString());
    }

    private static readonly Dictionary<Type, IList<DataField>> _cache = new();
    /// <summary>获取指定类型的成员集合（带缓存）</summary>
    /// <param name="type"></param>
    /// <returns></returns>
    public static IList<DataField> GetMembers(Type type)
    {
        if (_cache.TryGetValue(type, out var rs)) return rs;

        var pis = type.GetProperties(true);
        var list = new List<DataField>();
        foreach (var pi in pis)
        {
            var cat = pi.GetCustomAttribute<CategoryAttribute>();
            var category = cat?.Category ?? "";
            var dis = pi.GetDisplayName();
            var des = pi.GetDescription();
            if (dis.IsNullOrEmpty() && !des.IsNullOrEmpty()) { dis = des; des = null; }
            if (!dis.IsNullOrEmpty() && des.IsNullOrEmpty() && dis.Contains("。"))
            {
                des = dis.Substring("。");
                dis = dis.Substring(null, "。");
            }

            var df = new DataField
            {
                Name = pi.Name,
                DisplayName = dis ?? pi.Name,
                Description = des,
                Type = pi.PropertyType,
                //DataType = pi.PropertyType.FullName,
                Category = category,
            };

            list.Add(df);
        }

        _cache[type] = list;

        return list;
    }
}
