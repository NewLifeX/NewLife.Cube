using System;
using System.Collections.Generic;
using System.Linq;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>租户管理员默认菜单授权。开启多租户时，启动阶段给「租户管理员」补齐租户、角色、部门、成员的增删改查权限</summary>
/// <remarks>
/// 只补不删：已有授权保持不动，避免管理员手工收紧后被反复放大。租户管理员只拿这一份固定权限，
/// 权限面板在租户内不可见，因此不存在越权勾选的问题。本类保持纯函数，便于单测。
/// </remarks>
public static class TenantMenuGrant
{
    /// <summary>需要授予租户管理员的控制器地址前缀</summary>
    public static readonly String[] DefaultUrls = ["/Admin/Tenant", "/Admin/Role", "/Admin/Department", "/Admin/TenantUser"];

    /// <summary>租户管理员角色名</summary>
    public const String RoleName = "租户管理员";

    /// <summary>授给租户管理员的权限位</summary>
    public const PermissionFlags GrantFlags = PermissionFlags.Detail | PermissionFlags.Insert | PermissionFlags.Update | PermissionFlags.Delete;

    /// <summary>计算需要补齐的菜单权限。仅返回当前角色缺少权限位的菜单，已有权限位不重复授权</summary>
    /// <param name="menus">菜单的编号与地址</param>
    /// <param name="urls">需要授权的菜单地址前缀</param>
    /// <param name="current">角色当前权限，资源编号到权限位的映射；可为 null</param>
    /// <returns>需要补授权的菜单编号与权限位列表</returns>
    public static IList<(Int32 MenuId, PermissionFlags Flags)> Plan(IEnumerable<(Int32 Id, String? Url)> menus, IEnumerable<String> urls, IDictionary<Int32, PermissionFlags> current)
    {
        var list = new List<(Int32, PermissionFlags)>();
        if (menus == null) return list;

        var prefixes = (urls ?? DefaultUrls).Where(e => !e.IsNullOrEmpty()).ToArray();
        if (prefixes.Length == 0) return list;

        foreach (var (id, url) in menus)
        {
            if (id <= 0) continue;
            if (!Matches(url, prefixes)) continue;

            var has = current != null && current.TryGetValue(id, out var pf) ? pf : PermissionFlags.None;
            var missing = GrantFlags & ~has;
            if (missing != PermissionFlags.None) list.Add((id, missing));
        }

        return list;
    }

    /// <summary>判断菜单地址是否命中授权前缀。作为前缀匹配但要求边界，避免 /Admin/User 命中 /Admin/UserId</summary>
    /// <param name="url">菜单地址</param>
    /// <param name="prefixes">前缀列表</param>
    /// <returns></returns>
    public static Boolean Matches(String? url, IEnumerable<String>? prefixes)
    {
        if (url.IsNullOrEmpty() || prefixes == null) return false;

        var path = url;
        var p = path.IndexOfAny(['?', '#']);
        if (p >= 0) path = path[..p];
        if (path.StartsWith("~/", StringComparison.Ordinal)) path = path[1..];
        path = path.TrimEnd('/');

        foreach (var prefix in prefixes)
        {
            if (prefix.IsNullOrEmpty()) continue;

            var pre = prefix.TrimEnd('/');
            if (path.Equals(pre, StringComparison.OrdinalIgnoreCase)) return true;
            if (path.Length > pre.Length && path.StartsWith(pre, StringComparison.OrdinalIgnoreCase) && path[pre.Length] == '/') return true;
        }

        return false;
    }
}
