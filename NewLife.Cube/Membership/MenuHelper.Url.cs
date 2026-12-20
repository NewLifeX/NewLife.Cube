using NewLife;
using NewLife.Cube.ViewModels;
using XCode.Membership;

namespace NewLife.Cube.Membership;

/// <summary>菜单地址查找</summary>
public static partial class MenuHelper
{
    /// <summary>按菜单地址查找菜单，兼容历史数据中的 ~/ 前缀</summary>
    /// <param name="factory">菜单工厂</param>
    /// <param name="url">菜单地址，可为规范化路径或带 ~/ 的历史地址</param>
    /// <returns>匹配的菜单；找不到返回空</returns>
    public static IMenu? FindMenuByUrl(this IMenuFactory? factory, String url)
    {
        if (factory == null || url.IsNullOrEmpty()) return null;

        var menu = factory.FindByUrl(url);
        if (menu != null) return menu;

        var normalized = MenuTree.NormalizeUrl(url);
        if (!normalized.EqualIgnoreCase(url))
        {
            menu = factory.FindByUrl(normalized);
            if (menu != null) return menu;
        }

        return normalized.StartsWith("/", StringComparison.Ordinal) ? factory.FindByUrl("~" + normalized) : null;
    }
}
