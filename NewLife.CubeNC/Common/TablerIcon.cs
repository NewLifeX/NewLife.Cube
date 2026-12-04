using System;
using System.Collections.Generic;
using NewLife;
using NewLife.Cube.Membership;

namespace NewLife.Cube;

/// <summary>Tabler 图标助手。把菜单库中的 Element Plus / FontAwesome 图标名归一化为 Tabler Icons 类名</summary>
/// <remarks>
/// 菜单库历史数据以 <c>fa-*</c> 或 Element Plus 名称存储，Tabler 皮肤使用 <c>ti-*</c> 线性图标。
/// 先复用 <see cref="MenuHelper.GetMenuIcon"/> 完成 Element Plus → FontAwesome 归一化，再查本表映射到 Tabler 图标。
/// </remarks>
public static class TablerIcon
{
    #region 属性
    private static readonly Dictionary<String, String> _map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fa-home"] = "ti-home",
        ["fa-desktop"] = "ti-device-desktop",
        ["fa-tachometer"] = "ti-gauge",
        ["fa-star"] = "ti-star",
        ["fa-star-o"] = "ti-star",
        ["fa-user"] = "ti-user",
        ["fa-user-o"] = "ti-user",
        ["fa-user-circle"] = "ti-user-circle",
        ["fa-user-plus"] = "ti-user-plus",
        ["fa-user-secret"] = "ti-user-shield",
        ["fa-users"] = "ti-users",
        ["fa-sitemap"] = "ti-sitemap",
        ["fa-line-chart"] = "ti-chart-line",
        ["fa-pie-chart"] = "ti-chart-pie",
        ["fa-bar-chart"] = "ti-chart-bar",
        ["fa-th"] = "ti-layout-grid",
        ["fa-th-large"] = "ti-layout-grid",
        ["fa-list"] = "ti-list",
        ["fa-list-alt"] = "ti-list-details",
        ["fa-list-ol"] = "ti-list-numbers",
        ["fa-clock-o"] = "ti-clock",
        ["fa-calendar"] = "ti-calendar",
        ["fa-file-text"] = "ti-file-text",
        ["fa-file-text-o"] = "ti-file-text",
        ["fa-file-o"] = "ti-file",
        ["fa-files-o"] = "ti-files",
        ["fa-folder"] = "ti-folder",
        ["fa-folder-open-o"] = "ti-folder-open",
        ["fa-cog"] = "ti-settings",
        ["fa-cogs"] = "ti-settings",
        ["fa-sliders"] = "ti-adjustments",
        ["fa-wrench"] = "ti-tool",
        ["fa-plus"] = "ti-plus",
        ["fa-plus-circle"] = "ti-circle-plus",
        ["fa-bell"] = "ti-bell",
        ["fa-bell-o"] = "ti-bell",
        ["fa-envelope"] = "ti-mail",
        ["fa-envelope-o"] = "ti-mail",
        ["fa-comments"] = "ti-messages",
        ["fa-lock"] = "ti-lock",
        ["fa-key"] = "ti-key",
        ["fa-search"] = "ti-search",
        ["fa-pencil"] = "ti-pencil",
        ["fa-trash"] = "ti-trash",
        ["fa-refresh"] = "ti-refresh",
        ["fa-download"] = "ti-download",
        ["fa-upload"] = "ti-upload",
        ["fa-picture-o"] = "ti-photo",
        ["fa-camera"] = "ti-camera",
        ["fa-map-marker"] = "ti-map-pin",
        ["fa-phone"] = "ti-phone",
        ["fa-mobile"] = "ti-device-mobile",
        ["fa-shopping-cart"] = "ti-shopping-cart",
        ["fa-cube"] = "ti-cube",
        ["fa-cubes"] = "ti-boxes",
        ["fa-link"] = "ti-link",
        ["fa-bullhorn"] = "ti-speakerphone",
        ["fa-ticket"] = "ti-ticket",
        ["fa-money"] = "ti-cash",
        ["fa-credit-card"] = "ti-credit-card",
        ["fa-building"] = "ti-building",
        ["fa-building-o"] = "ti-building",
        ["fa-graduation-cap"] = "ti-school",
        ["fa-headphones"] = "ti-headphones",
        ["fa-microchip"] = "ti-cpu",
        ["fa-server"] = "ti-server",
        ["fa-flag"] = "ti-flag",
        ["fa-compass"] = "ti-compass",
        ["fa-tag"] = "ti-tag",
        ["fa-tags"] = "ti-tags",
        ["fa-certificate"] = "ti-certificate",
        ["fa-trophy"] = "ti-trophy",
        ["fa-gift"] = "ti-gift",
        ["fa-truck"] = "ti-truck-delivery",
        ["fa-ship"] = "ti-ship",
        ["fa-toggle-on"] = "ti-toggle-right",
        ["fa-signal"] = "ti-activity",
        ["fa-bars"] = "ti-menu-2",
        ["fa-history"] = "ti-history",
        ["fa-database"] = "ti-database",
        ["fa-paper-plane"] = "ti-send",
        ["fa-shield"] = "ti-shield",
        ["fa-globe"] = "ti-world",
        ["fa-puzzle-piece"] = "ti-puzzle",
        ["fa-paperclip"] = "ti-paperclip",
        ["fa-inbox"] = "ti-inbox",
    };
    #endregion

    #region 方法
    /// <summary>获取 Tabler 图标类名</summary>
    /// <param name="icon">菜单库中的图标名，支持 Element Plus、<c>fa-*</c>、<c>ti-*</c> 或空值</param>
    /// <param name="url">菜单地址，用于内置菜单的语义化图标纠正</param>
    /// <param name="fallback">无法识别时的兜底图标（不含 <c>ti </c> 前缀），默认 <c>ti-square</c></param>
    /// <returns>形如 <c>ti ti-user</c> 的完整类名</returns>
    public static String GetIcon(String? icon, String? url, String? fallback = "ti-square")
    {
        if (!icon.IsNullOrEmpty() && icon.TrimStart().StartsWith("ti-", StringComparison.OrdinalIgnoreCase))
            return "ti " + icon.Trim();

        var fa = MenuHelper.GetMenuIcon(icon, url);
        if (!fa.IsNullOrEmpty())
        {
            foreach (var item in fa.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (_map.TryGetValue(item, out var ti)) return "ti " + ti;
            }
        }

        return "ti " + (fallback.IsNullOrEmpty() ? "ti-square" : fallback);
    }
    #endregion
}
