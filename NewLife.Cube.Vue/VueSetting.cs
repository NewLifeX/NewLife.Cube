using System.ComponentModel;
using NewLife.Configuration;

namespace NewLife.Cube.Vue;

/// <summary>Vue 皮肤设置</summary>
[DisplayName("Vue skin settings")]
[Config("Vue")]
public class VueSetting : Config<VueSetting>
{
    /// <summary>宽屏登录页左栏背景图。支持 HTTPS 地址或本应用的图片地址，留空显示内置品牌图形。</summary>
    [Description("Login background. HTTPS or site image URL; empty keeps the built-in brand graphic. Shown on the left only on wide screens.")]
    [Category("Login")]
    public String LoginBackground { get; set; }
}
