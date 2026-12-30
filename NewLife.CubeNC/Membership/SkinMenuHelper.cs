using NewLife.Cube.ViewModels;
using XCode.Membership;

namespace NewLife.Cube.Membership;

/// <summary>整页皮肤外壳共用的菜单树与菜单搜索构造</summary>
/// <remarks>
/// ACE 的外壳只在 /Admin 渲染一次菜单，Tabler 每次整页导航都要在内容页重新渲染侧栏和菜单搜索。
/// 这里把 IndexController 的权限过滤、租户过滤与菜单树转换收敛为同一份实现，防止整页皮肤退回未过滤菜单。
/// </remarks>
public static class SkinMenuHelper
{
    /// <summary>构建指定模块的菜单树（ACE/layui 外壳页使用）</summary>
    /// <param name="user">当前用户，可为空</param>
    /// <param name="module">模块名，空表示默认视图</param>
    /// <returns>菜单树</returns>
    public static IList<MenuTree> BuildMenus(IUser user, String module)
    {
        var fact = ManageProvider.Menu;
        var menus = MenuHelper.FilterAvailable(fact.Root.Childs);
        if (user != null)
            menus = MenuHelper.FilterByPermission(menus, user);

        // 根据模块过滤菜单
        if (module.EqualIgnoreCase("base"))
        {
            var ms = menus.FirstOrDefault(e => e.Name.EqualIgnoreCase("base"))?.Childs ?? [];
            foreach (var item in menus)
            {
                if (!item.Name.EqualIgnoreCase("base") && item.Childs.All(e => e.Childs.Count == 0))
                    ms.Add(item);
            }
            menus = ms;
        }
        else if (!module.IsNullOrEmpty())
        {
            menus = menus.FirstOrDefault(e => e.Name.EqualIgnoreCase(module))?.Childs ?? [];
        }
        else
        {
            // 去掉三级菜单，仅显示二级菜单；没有可用菜单时取第一个有可访问子菜单的模块
            var ms = menus.Where(e => e.Childs.All(x => x.Childs.Count == 0)).ToList() as IList<IMenu>;
            if (ms.Count == 0)
            {
                foreach (var item in menus)
                {
                    ms = MenuHelper.FilterAvailable(fact.GetMySubMenus(item.Id, user, true));
                    if (ms.Count > 0) break;
                }
            }

            menus = ms;
        }

        // 跨宿主共享菜单数据时，过滤本站点未部署控制器的菜单
        menus = MenuHelper.FilterAvailable(menus);

        // 如果顶级只有一层，并且至少有三级目录，则提升一级
        if (menus.Count == 1 && menus[0].Childs.All(m => m.Childs.Count > 0)) menus = menus[0].Childs;

        var menuTree = ToMenuTrees(menus, user);
        if (CubeSetting.Current.EnableTenant)
            menuTree = MenuHelper.FilterByTenant(menuTree, TenantContext.Current.GetTenantMode() == TenantMode.Tenant);

        return menuTree ?? [];
    }

    /// <summary>构建完整菜单树（Tabler 整页导航侧栏使用）</summary>
    /// <param name="user">当前用户，可为空</param>
    /// <returns>按角色和租户过滤后的完整菜单树</returns>
    public static IList<MenuTree> BuildFullMenus(IUser user)
    {
        var fact = ManageProvider.Menu;
        var menus = MenuHelper.FilterAvailable(fact.Root.Childs);
        if (user != null)
            menus = MenuHelper.FilterByPermission(menus, user);
        else
            menus = MenuHelper.FilterAvailable(menus);

        var menuTree = ToMenuTrees(menus, user);
        if (CubeSetting.Current.EnableTenant)
            menuTree = MenuHelper.FilterByTenant(menuTree, TenantContext.Current.GetTenantMode() == TenantMode.Tenant);

        return menuTree ?? [];
    }

    /// <summary>构建菜单搜索数据（与侧栏同源过滤）</summary>
    /// <param name="user">当前用户，可为空</param>
    /// <param name="resolveUrl">把菜单地址转换为站点内地址</param>
    /// <returns>可搜索菜单列表，永不返回 null</returns>
    public static IList<MenuSearchItem> BuildMenuSearch(IUser user, Func<String, String> resolveUrl)
    {
        var fact = ManageProvider.Menu;
        var set = CubeSetting.Current;
        var isTenant = TenantContext.CurrentId > 0;

        IList<IMenu> GetMenus(Int32 parentId)
        {
            IList<IMenu> menus;
            if (parentId > 0)
                menus = fact.FindByID(parentId)?.Childs;
            else
                menus = fact.Root.Childs;

            if (user != null)
                menus = MenuHelper.FilterByPermission(menus, user);
            else
                menus = MenuHelper.FilterAvailable(menus);
            if (set.EnableTenant) menus = menus.Where(e => MenuHelper.CheckVisible(e, isTenant)).ToList();

            return menus;
        }

        var list = GetMenus(fact.Root.Id);
        var modules = user.GetModules();

        return MenuHelper.BuildSearchMenus(list, m => GetMenus(m.Id), modules, resolveUrl);
    }

    private static IList<MenuTree> ToMenuTrees(IList<IMenu> menus, IUser user)
    {
        var fact = ManageProvider.Menu;

        return MenuTree.GetMenuTree(m =>
        {
            var childs = fact.FindByID(m.Id)?.Childs;
            if (user != null)
                return MenuHelper.FilterAvailable(MenuHelper.FilterByPermission(childs, user));
            return MenuHelper.FilterAvailable(childs);
        }, list =>
        {
            // GetMySubMenus 在极端情况下可能返回 null，LINQ from 会 NRE；统一按空集合处理
            if (list == null) return null;

            var menuList = (from menu in list
                            // where m.Visible
                            select new MenuTree
                            {
                                Id = menu.Id,
                                Name = menu.Name,
                                DisplayName = MenuHelper.GetDisplayName(menu),
                                Remark = menu.Remark,
                                FullName = menu.FullName,
                                Url = MenuTree.NormalizeUrl(menu.Url),
                                Icon = menu.Icon,
                                Visible = menu.Visible,
                                Searchable = menu.IsSearchable(),
                                NewWindow = menu.NewWindow,
                                ParentId = menu.ParentId,
                                Permissions = MenuHelper.GetPermissions(menu)
                            }).ToList();
            return menuList.Count > 0 ? menuList : null;
        }, menus);
    }
}
