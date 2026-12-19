using NewLife;

namespace NewLife.Cube;

/// <summary>主题解析辅助</summary>
/// <remarks>
/// 内容页主题（Theme）与外壳皮肤（Skin）可以分别配置。统一在这里解析优先级，
/// 避免各视图和视图启动页各自兜底导致“只切换皮肤时内容页仍是 ACE”的偏差：
/// Theme 优先，为空时跟随 Skin，仍为空则回退默认主题。
/// </remarks>
public static class ThemeHelper
{
    /// <summary>获取生效的外壳皮肤</summary>
    /// <returns>皮肤名，空值表示沿用默认 ACE</returns>
    public static String GetSkin()
    {
        var set = CubeSetting.Current;

        // Tabler 是整页导航皮肤，内容页布局自带侧栏与顶栏，不能塞进 ACE/layui 的 iframe 内容区。
        // 只配置 Theme=Tabler 或 Skin=Tabler（另一项仍为 Ace/空）时，统一提升为 Tabler 整页皮肤，
        // 避免完整 HTML 嵌套导致 Bootstrap/jQuery 重复加载、菜单和弹层失效。
        if (set.Skin.EqualIgnoreCase("Tabler") || set.Theme.EqualIgnoreCase("Tabler")) return "Tabler";

        return set.Skin;
    }

    /// <summary>获取生效的内容页主题</summary>
    /// <returns>主题名，非空</returns>
    public static String GetTheme()
    {
        var set = CubeSetting.Current;

        // Tabler 的内容页布局与外壳必须一致，任一配置为 Tabler 都按整页 Tabler 渲染
        if (set.Skin.EqualIgnoreCase("Tabler") || set.Theme.EqualIgnoreCase("Tabler")) return "Tabler";

        var theme = set.Theme;
        if (theme.IsNullOrEmpty()) theme = set.Skin;

        return theme.IsNullOrEmpty() ? ViewLocationHelper.DefaultTheme : theme;
    }
}
