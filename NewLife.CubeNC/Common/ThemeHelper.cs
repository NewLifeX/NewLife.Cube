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
    /// <summary>获取生效的内容页主题</summary>
    /// <returns>主题名，非空</returns>
    public static String GetTheme()
    {
        var set = CubeSetting.Current;

        var theme = set.Theme;
        if (theme.IsNullOrEmpty()) theme = set.Skin;

        return theme.IsNullOrEmpty() ? ViewLocationHelper.DefaultTheme : theme;
    }
}
