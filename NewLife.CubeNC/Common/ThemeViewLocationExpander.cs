using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Razor;

namespace NewLife.Cube;

/// <summary>基于主题的视图路径搜索扩展</summary>
public class ThemeViewLocationExpander : IViewLocationExpander
{
    /// <summary>控制上下文，不同主题使用不同视图路径。ExpandViewLocations基于上下文不同值有相应缓存</summary>
    /// <param name="context"></param>
    public void PopulateValues(ViewLocationExpanderContext context)
    {
        // 选择视图使用的主题样式，首页的视图特殊处理；为空时跟随皮肤
        var theme = ThemeHelper.GetTheme();
        if (context.AreaName.EqualIgnoreCase("Admin") &&
            context.ControllerName.EqualIgnoreCase("Index") &&
            context.ActionContext.ActionDescriptor is ControllerActionDescriptor act &&
            act.ActionName.EqualIgnoreCase("Index"))
        {
            var skin = CubeSetting.Current.Skin;
            if (!skin.IsNullOrEmpty()) theme = skin;
        }
        context.Values["theme"] = theme;
    }

    /// <summary>扩展搜索路径</summary>
    /// <param name="context"></param>
    /// <param name="viewLocations"></param>
    /// <returns></returns>
    public virtual IEnumerable<String> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<String> viewLocations)
    {
        var theme = context.Values["theme"];
        if (theme.IsNullOrEmpty()) return viewLocations;

        var vs = viewLocations.ToList();
        // 主题路径插入规则与 ViewLocationHelper 共享，保证视图引擎与诊断工具一致
        foreach (var item in ViewLocationHelper.GetThemeInsertRules(theme))
        {
            var p = vs.IndexOf(item.Key);
            if (p >= 0) vs.Insert(p, item.Value);
        }

        return vs;
    }
}