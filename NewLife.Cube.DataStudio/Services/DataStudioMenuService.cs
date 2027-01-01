using NewLife.Cube.DataStudio.Entity;
using NewLife.Log;
using NewLife.Model;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊资源菜单同步。每个标准数据表和页面登记一个菜单节点，动作权限复用魔方角色授权</summary>
public static class DataStudioMenuService
{
    /// <summary>标准数据页菜单 URL 前缀</summary>
    public const String DataUrlPrefix = "/DataStudio/Data/";

    /// <summary>查询看板页菜单 URL 前缀</summary>
    public const String PageUrlPrefix = "/DataStudio/Page/";

    /// <summary>查询权限菜单 URL 前缀。仅供权限承载，不对应前端路由</summary>
    public const String QueryUrlPrefix = "/DataStudio/Query/";

    /// <summary>AI 建议菜单 URL</summary>
    public const String AiUrl = "/DataStudio/Ai";

    /// <summary>获取或创建数据工坊区域根菜单</summary>
    /// <returns>根菜单；菜单工厂不可用时返回 null</returns>
    public static IMenu? GetOrCreateRoot()
    {
        var mf = ManageProvider.Menu;
        if (mf == null || mf.Root == null) return null;

        var root = mf.Root?.FindByPath("DataStudio") ?? mf.FindByFullName("NewLife.Cube.DataStudio.Areas.DataStudio.Controllers");
        if (root != null)
        {
            if (root.Url.IsNullOrEmpty()) root.Url = "/DataStudio";
            if (root.FullName.IsNullOrEmpty()) root.FullName = "NewLife.Cube.DataStudio.Areas.DataStudio.Controllers";
            if (root.DisplayName.IsNullOrEmpty()) root.DisplayName = "数据工坊";
            return root;
        }

        root = mf.Root.Add("DataStudio", "数据工坊", "NewLife.Cube.DataStudio.Areas.DataStudio.Controllers", "/DataStudio");
        if (root is IEntity entity)
        {
            root.Sort = 58;
            root.Visible = true;
            root.Icon = "DataBoard";
            root.Necessary = true;
            entity.Save();
        }
        return root;
    }

    /// <summary>同步标准数据表菜单</summary>
    /// <param name="table">数据表元数据</param>
    /// <returns>资源菜单</returns>
    public static IMenu? SyncTable(StudioTable table)
    {
        if (table == null || table.Name.IsNullOrEmpty()) return null;
        var root = GetOrCreateRoot();
        if (root == null) return null;

        var url = DataUrlPrefix + table.Name;
        // 自定义资源的全名留空：菜单可用性过滤放行，且显示名使用库中配置（不按控制器类型名派生）
        String? fullName = null;
        var menu = EnsureMenu(root, "Data_" + table.Name, table.DisplayName ?? table.Name, fullName, url);
        if (menu == null) return null;

        // 数据表资源页由「数据表」管理视图进入，不占用「数据工坊」一级导航；菜单仍保留用于权限授权
        menu.Visible = false;
        menu.Sort = table.Sort;
        menu.Icon = "Grid";
        var changed = ApplyPermissions(menu, PermissionFlags.Detail, PermissionFlags.Insert, PermissionFlags.Update, PermissionFlags.Delete);
        SaveMenu(menu, changed);

        return menu;
    }

    /// <summary>同步页面及其查询权限菜单</summary>
    /// <param name="page">页面元数据</param>
    /// <returns>页面菜单</returns>
    public static IMenu? SyncPage(StudioPage page)
    {
        if (page == null || page.Code.IsNullOrEmpty()) return null;
        var root = GetOrCreateRoot();
        if (root == null) return null;

        var url = PageUrlPrefix + page.Code;
        String? fullName = null;
        var menu = EnsureMenu(root, "Page_" + page.Code, page.DisplayName ?? page.Name ?? page.Code, fullName, url);
        if (menu == null) return null;

        // 页面资源由「查询与看板」管理视图进入，不占用「数据工坊」一级导航；菜单仍保留用于权限授权
        menu.Visible = false;
        menu.Sort = page.Sort;
        menu.Icon = string.Equals(page.Kind, "custom", StringComparison.OrdinalIgnoreCase) ? "Monitor" : "DataLine";
        var changed = ApplyPermissions(menu, PermissionFlags.Detail);
        SaveMenu(menu, changed);

        // 查询权限菜单只作为权限承载，不显示在导航中
        var queries = StudioQuery.FindAllByPageId(page.Id);
        foreach (var query in queries)
        {
            if (query.Name.IsNullOrEmpty()) continue;

            var qUrl = QueryUrlPrefix + page.Code + "/" + query.Name;
            String? qFullName = null;
            var qMenu = EnsureMenu(menu, "Query_" + query.Name, query.DisplayName ?? query.Name, qFullName, qUrl);
            if (qMenu == null) continue;

            qMenu.Visible = false;
            qMenu.Sort = query.Sort;
            var qChanged = ApplyPermissions(qMenu, PermissionFlags.Detail);
            SaveMenu(qMenu, qChanged);
        }

        return menu;
    }

    /// <summary>隐藏数据表菜单</summary>
    /// <param name="table">数据表元数据</param>
    public static void HideTable(StudioTable table)
    {
        if (table == null || table.Name.IsNullOrEmpty()) return;
        var menu = FindMenu(DataUrlPrefix + table.Name);
        if (menu == null) return;

        menu.Visible = false;
        SaveMenu(menu, false);
    }

    /// <summary>隐藏页面菜单及其查询菜单</summary>
    /// <param name="page">页面元数据</param>
    public static void HidePage(StudioPage page)
    {
        if (page == null || page.Code.IsNullOrEmpty()) return;
        var menu = FindMenu(PageUrlPrefix + page.Code);
        if (menu == null) return;

        menu.Visible = false;
        SaveMenu(menu, false);
        var childs = (menu as Menu)?.Childs;
        if (childs == null) return;
        foreach (var child in childs)
        {
            if (child.Url != null && child.Url.StartsWith(QueryUrlPrefix + page.Code + "/", StringComparison.OrdinalIgnoreCase))
            {
                child.Visible = false;
                SaveMenu(child, false);
            }
        }
    }

    /// <summary>隐藏已删除查询的权限菜单</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="queryName">查询编码</param>
    public static void HideQuery(StudioPage page, String queryName)
    {
        if (page == null || page.Code.IsNullOrEmpty() || queryName.IsNullOrEmpty()) return;

        var menu = FindMenu(QueryUrlPrefix + page.Code + "/" + queryName);
        if (menu == null) return;

        menu.Visible = false;
        SaveMenu(menu, false);
    }

    /// <summary>查找资源菜单</summary>
    /// <param name="url">菜单地址</param>
    /// <returns>菜单；不存在返回 null</returns>
    public static IMenu? FindMenu(String url)
    {
        if (url.IsNullOrEmpty()) return null;
        var mf = ManageProvider.Menu;
        if (mf == null) return null;

        return mf.FindByUrl(url);
    }

    /// <summary>确保数据表资源菜单存在并返回</summary>
    /// <param name="table">数据表元数据</param>
    /// <returns>资源菜单</returns>
    public static IMenu? EnsureTableMenu(StudioTable table)
    {
        var menu = FindMenu(DataUrlPrefix + table?.Name);
        if (menu != null) return menu;

        menu = SyncTable(table!);
        if (menu != null) Role.CheckRole();
        return menu ?? FindMenu(DataUrlPrefix + table?.Name);
    }

    /// <summary>确保页面资源菜单存在并返回</summary>
    /// <param name="page">页面元数据</param>
    /// <returns>资源菜单</returns>
    public static IMenu? EnsurePageMenu(StudioPage page)
    {
        var menu = FindMenu(PageUrlPrefix + page?.Code);
        if (menu != null) return menu;

        menu = SyncPage(page!);
        if (menu != null) Role.CheckRole();
        return menu ?? FindMenu(PageUrlPrefix + page?.Code);
    }

    /// <summary>确保查询权限菜单存在并返回</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="query">查询元数据</param>
    /// <returns>查询菜单；无法创建时返回 null</returns>
    public static IMenu? EnsureQueryMenu(StudioPage page, StudioQuery query)
    {
        if (page == null || query == null) return null;

        var qUrl = QueryUrlPrefix + page.Code + "/" + query.Name;
        var menu = FindMenu(qUrl);
        if (menu != null) return menu;

        SyncPage(page);
        Role.CheckRole();
        return FindMenu(qUrl);
    }

    /// <summary>同步 AI 助手菜单</summary>
    /// <returns>菜单</returns>
    public static IMenu? SyncAiMenu()
    {
        var root = GetOrCreateRoot();
        if (root == null) return null;

        var menu = EnsureMenu(root, "Ai", "AI 建议", null, AiUrl);
        if (menu == null) return null;

        menu.Visible = true;
        menu.Sort = 82;
        menu.Icon = "MagicStick";
        if (menu.DisplayName.IsNullOrEmpty() || menu.DisplayName.EqualIgnoreCase("Ai") || menu.DisplayName == "AI 助手" || menu.DisplayName == "数据工坊工作台")
            menu.DisplayName = "AI 建议";
        var changed = ApplyPermissions(menu, PermissionFlags.Detail, PermissionFlags.Insert, PermissionFlags.Update, PermissionFlags.Delete);
        SaveMenu(menu, changed);
        return menu;
    }

    /// <summary>确保 AI 助手菜单存在</summary>
    /// <returns>菜单</returns>
    public static IMenu? EnsureAiMenu()
    {
        var menu = FindMenu(AiUrl);
        if (menu != null) return menu;

        menu = SyncAiMenu();
        if (menu != null) Role.CheckRole();
        return FindMenu(AiUrl);
    }

    /// <summary>同步全部启用的数据表和页面</summary>
    /// <returns>同步的节点数量</returns>
    public static Int32 SyncAll()
    {
        if (ManageProvider.Menu == null) return 0;

        var count = CleanupLegacyMenus();
        var validUrls = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in StudioTable.FindAll())
        {
            if (!table.Name.IsNullOrEmpty()) validUrls.Add(DataUrlPrefix + table.Name);
            if (SyncTable(table) != null) count++;
        }
        foreach (var page in StudioPage.FindAll())
        {
            if (!page.Code.IsNullOrEmpty())
            {
                validUrls.Add(PageUrlPrefix + page.Code);
                foreach (var query in StudioQuery.FindAllByPageId(page.Id))
                {
                    if (!query.Name.IsNullOrEmpty()) validUrls.Add(QueryUrlPrefix + page.Code + "/" + query.Name);
                }
            }
            if (SyncPage(page) != null) count++;
        }
        if (SyncAiMenu() != null) count++;

        // 表或页面改名、删除，以及历史版本误登记的资源菜单，都会残留为指向不存在资源的入口。
        // 这里只隐藏数据工坊前缀下的过期节点，保留角色授权记录，避免管理员误删后权限丢失。
        var root = GetOrCreateRoot();
        if (root != null) count += HideStaleMenus(root, validUrls);

        if (count > 0)
        {
            // 新菜单无人拥有查看权限时，给首个系统角色补齐全部权限
            Role.CheckRole();
        }
        return count;
    }

    /// <summary>清理旧版“魔方智页”遗留菜单。产品已全面改名，不保留旧入口与角色授权</summary>
    /// <returns>删除的菜单数量</returns>
    public static Int32 CleanupLegacyMenus()
    {
        var menus = XCode.Membership.Menu.FindAll()
            .Where(e => e.Url == "/SmartPage" || (e.Url != null && e.Url.StartsWith("/SmartPage/", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(e => e.Id)
            .ToList();
        var count = 0;
        foreach (var menu in menus)
        {
            menu.Delete();
            count++;
        }
        return count;
    }

    /// <summary>隐藏不再对应有效数据表、页面或查询的资源菜单</summary>
    /// <param name="parent">父菜单</param>
    /// <param name="validUrls">当前仍然有效的资源地址集合</param>
    /// <returns>隐藏的菜单数量</returns>
    public static Int32 HideStaleMenus(IMenu parent, ISet<String> validUrls)
    {
        if (parent == null || validUrls == null) return 0;

        var count = 0;
        foreach (var child in parent.Childs)
        {
            count += HideStaleMenus(child, validUrls);

            var url = child.Url;
            if (url.IsNullOrEmpty() || validUrls.Contains(url) || !IsResourceUrl(url)) continue;
            if (!child.Visible) continue;

            child.Visible = false;
            if (child is IEntity entity)
            {
                entity.Save();
                count++;
            }
        }
        return count;
    }

    private static Boolean IsResourceUrl(String url) =>
        url.StartsWith(DataUrlPrefix, StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith(PageUrlPrefix, StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith(QueryUrlPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>在后台任务中尝试同步，不影响主流程</summary>
    /// <returns>同步数量</returns>
    public static Int32 TrySyncAll()
    {
        try
        {
            return SyncAll();
        }
        catch (Exception ex)
        {
            XTrace.WriteLine("[DataStudio] Sync menus failed: {0}", ex.GetTrue().Message);
            return 0;
        }
    }

    private static IMenu? EnsureMenu(IMenu root, String name, String displayName, String? fullName, String url)
    {
        var mf = ManageProvider.Menu;
        if (mf == null) return null;

        var menu = mf.FindByUrl(url);
        if (menu == null)
        {
            menu = root.Add(name, displayName, fullName, url);
        }
        else
        {
            if (menu.FullName != fullName) menu.FullName = fullName;
            if (menu.Url != url) menu.Url = url;
            if (menu.DisplayName.IsNullOrEmpty()) menu.DisplayName = displayName;
            if (menu.ParentId != root.Id) menu.ParentId = root.Id;
        }

        return menu;
    }

    private static Boolean ApplyPermissions(IMenu menu, params PermissionFlags[] flags)
    {
        if (menu is not Menu entity) return false;

        var changed = false;
        foreach (var flag in flags)
        {
            var key = (Int32)flag;
            if (!entity.Permissions.ContainsKey(key))
            {
                entity.Permissions[key] = flag.GetDescription() ?? flag.ToString();
                changed = true;
            }
        }
        return changed;
    }

    private static void SaveMenu(IMenu menu, Boolean permissionChanged)
    {
        if (menu is not IEntity entity) return;

        // 权限集合变化不会自动让权限字段变脏，需显式保存一次
        if (permissionChanged || entity.HasDirty) entity.Save();
    }
}
