using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NewLife;
using XCode.Membership;

namespace NewLife.Cube.Membership;

/// <summary>菜单可用性。判断落库菜单指向的控制器是否部署在当前站点</summary>
/// <remarks>
/// 多个宿主（WebAPI/SPA 与 MVC、不同业务应用）可能共用同一个 Membership 数据库，各自扫描控制器生成的菜单会互相可见，
/// 表现为“菜单能看到、点击打不开页面”。菜单 FullName 记录控制器类型全名（或控制器全名加方法名），
/// 当前进程加载不到该类型时说明页面不存在，应从导航中过滤。菜单行仍需保留在数据库中，权限校验依赖它。
/// </remarks>
public static partial class MenuHelper
{
    #region 可用性
    static readonly ConcurrentDictionary<String, Type> _types = [];
    static readonly ConcurrentDictionary<String, Boolean> _available = [];
    static readonly ConcurrentDictionary<String, Boolean> _searchable = [];

    /// <summary>判断菜单是否参与菜单搜索。控制器声明 <see cref="MenuAttribute.Searchable"/> = false 时不参与</summary>
    /// <param name="menu">菜单</param>
    /// <returns>参与搜索返回 true</returns>
    public static Boolean IsSearchable(this IMenu menu) => menu != null && IsSearchable(menu.FullName);

    /// <summary>判断菜单全名对应的控制器是否参与菜单搜索</summary>
    /// <param name="fullName">菜单全名。控制器类型全名，或控制器全名加方法名</param>
    /// <returns>参与搜索返回 true</returns>
    public static Boolean IsSearchable(String fullName)
    {
        if (fullName.IsNullOrEmpty()) return true;
        if (_searchable.TryGetValue(fullName, out var searchable)) return searchable;

        var type = ResolveMenuType(fullName);
        if (type == null) return true;

        var att = type.GetCustomAttribute<MenuAttribute>();
        return _searchable[fullName] = att?.Searchable ?? true;
    }

    /// <summary>判断菜单在当前站点是否可用。菜单指向的控制器类型未部署时不可用</summary>
    /// <param name="menu">菜单</param>
    /// <returns>可用返回 true</returns>
    public static Boolean IsMenuAvailable(this IMenu menu) => menu != null && IsMenuAvailable(menu.FullName);

    /// <summary>判断菜单全名在当前站点是否可用</summary>
    /// <param name="fullName">菜单全名。控制器类型全名，或控制器全名加方法名</param>
    /// <returns>可用返回 true</returns>
    public static Boolean IsMenuAvailable(String fullName)
    {
        if (fullName.IsNullOrEmpty()) return true;

        // 不含命名空间分隔符，不是类路径，不校验
        if (!fullName.Contains('.')) return true;

        if (_available.TryGetValue(fullName, out var available)) return available;

        // 控制器类型全名
        if (ResolveMenuType(fullName) != null)
            available = true;
        // 区域根节点保存命名空间，是否可用由子菜单决定
        else if (fullName.EndsWith(".Controllers"))
            available = true;
        // 其余都是方法级菜单：ResolveMenuType 已按“控制器存在且方法存在”解析，
        // 解析不到就说明方法已被删除/改名，不能再退回只看控制器（否则点开就是 404）
        else
            available = false;

        return _available[fullName] = available;
    }

    /// <summary>过滤当前站点不可用的菜单</summary>
    /// <param name="menus">菜单集合</param>
    /// <returns>可用菜单集合，永不返回 null</returns>
    public static IList<IMenu> FilterAvailable(this IList<IMenu> menus)
    {
        if (menus == null || menus.Count == 0) return [];

        var list = new List<IMenu>(menus.Count);
        foreach (var item in menus)
        {
            if (!item.IsMenuAvailable()) continue;

            // 功能开关门禁：开关关闭的菜单隐藏入口（接口访问由各自的 Authorize 过滤器兜底）
            if (!IsFeatureMenuVisible(item)) continue;

            // 区域根节点下没有任何可用子菜单时一并隐藏，避免出现空分组
            if (item.FullName != null && item.FullName.EndsWith(".Controllers"))
            {
                var childs = item.Childs;
                if (childs != null && childs.Count > 0 && !childs.Any(e => e.IsMenuAvailable())) continue;
            }

            list.Add(item);
        }

        return list;
    }

    /// <summary>按角色资源过滤菜单，并保留存在可见后代菜单的目录节点</summary>
    /// <param name="menus">待过滤的菜单集合</param>
    /// <param name="user">当前用户</param>
    /// <param name="predicate">额外门禁，如租户模式、功能开关、本站点可用性</param>
    /// <returns>过滤后的菜单集合；目录节点只要自身可见或存在可见后代就保留</returns>
    public static IList<IMenu> FilterByPermission(IList<IMenu> menus, IUser user, Func<IMenu, Boolean>? predicate = null)
    {
        var allowedIds = user?.Roles?.SelectMany(r => r.Resources).ToArray() ?? [];
        var permissionedIds = Role.FindAll().SelectMany(r => r.Resources).ToArray();

        return FilterByPermission(menus, allowedIds, permissionedIds, predicate);
    }

    /// <summary>按指定允许资源与已声明权限资源过滤菜单，并保留存在可见后代菜单的目录节点</summary>
    /// <param name="menus">待过滤的菜单集合</param>
    /// <param name="allowedIds">当前主体允许访问的菜单编号</param>
    /// <param name="permissionedIds">已声明需要权限的菜单编号</param>
    /// <param name="predicate">额外门禁</param>
    /// <returns>过滤后的菜单集合</returns>
    public static IList<IMenu> FilterByPermission(IList<IMenu> menus, IEnumerable<Int32> allowedIds, IEnumerable<Int32> permissionedIds, Func<IMenu, Boolean>? predicate = null)
    {
        if (menus == null || menus.Count == 0) return [];

        var allowed = allowedIds?.ToHashSet() ?? [];
        var permissioned = permissionedIds?.ToHashSet() ?? [];

        Boolean IsVisible(IMenu menu)
        {
            if (menu == null || predicate?.Invoke(menu) == false) return false;

            // 菜单自身被当前角色授权，或未声明需要权限时默认开放
            if (allowed.Contains(menu.Id) || !permissioned.Contains(menu.Id)) return true;

            // 目录自身未授权，但至少有一个后代可见时仍保留目录
            var childs = menu.Childs;
            return childs != null && childs.Any(IsVisible);
        }

        return menus.Where(IsVisible).ToList();
    }

    /// <summary>判断功能开关控制的菜单是否应显示。返回 false 表示隐藏入口</summary>
    /// <param name="menu">菜单</param>
    /// <returns>应显示返回 true</returns>
    static Boolean IsFeatureMenuVisible(IMenu menu)
    {
        if (menu == null) return true;

        var url = menu.Url;
        if (!url.IsNullOrEmpty())
        {
            var p = url.IndexOfAny(['?', '#']);
            if (p >= 0) url = url[..p];
            if (url.StartsWith("~/", StringComparison.Ordinal)) url = url[1..];
            if (url.EqualIgnoreCase("/Admin/File")) return CubeSetting.Current.EnableFileManager;
        }

        return true;
    }

    /// <summary>按 FullName 解析菜单对应类型（含跨程序集回退与方法级菜单）</summary>
    /// <param name="fullName">类型全名，或控制器全名加方法名</param>
    /// <returns>解析到的类型，未找到返回 null</returns>
    internal static Type ResolveMenuType(String fullName)
    {
        if (fullName.IsNullOrEmpty()) return null;
        if (_types.TryGetValue(fullName, out var type)) return type;

        type = Type.GetType(fullName);
        if (type == null)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(fullName);
                if (type != null) break;
            }
        }

        // 方法级菜单：去掉方法名后解析控制器，方法本身必须存在
        if (type == null)
        {
            var p = fullName.LastIndexOf('.');
            if (p > 0)
            {
                var method = fullName[(p + 1)..];
                var controller = ResolveMenuType(fullName[..p]);
                if (controller != null && FindPublicInstanceMethod(controller, method) != null) type = controller;
            }
        }

        // 只缓存解析成功的结果，程序集延迟加载后仍可重新查找
        if (type != null) _types[fullName] = type;

        return type;
    }

    /// <summary>按名称查找 public 实例 Action（含重载；优先带 DisplayName 的方法，避免 GetMethod 抛 AmbiguousMatchException）</summary>
    /// <param name="controller">控制器类型</param>
    /// <param name="methodName">Action 方法名</param>
    /// <returns>匹配的方法，未找到返回 null</returns>
    internal static MethodInfo? FindPublicInstanceMethod(Type controller, String methodName)
    {
        if (controller == null || methodName.IsNullOrEmpty()) return null;

        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
        MethodInfo? fallback = null;
        foreach (var method in controller.GetMethods(flags))
        {
            if (method.Name != methodName) continue;

            if (fallback == null) fallback = method;

            var name = method.GetDisplayName();
            if (!name.IsNullOrEmpty()) return method;
        }

        return fallback;
    }
    #endregion
}
