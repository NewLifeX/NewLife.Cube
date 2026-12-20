using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewLife.Common;
using NewLife.Cube.ViewModels;
using NewLife.Log;
using NewLife.Reflection;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Membership;

/// <summary>
/// 菜单助手
/// </summary>
public static partial class MenuHelper
{
    /// <summary>菜单图标映射。三代魔方使用 Element Plus 图标名，MVC 皮肤只加载 FontAwesome 4.7，渲染前需归一化</summary>
    private static readonly Dictionary<String, String> _iconMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Monitor"] = "fa-desktop",
        ["Odometer"] = "fa-tachometer",
        ["Star"] = "fa-star",
        ["User"] = "fa-user",
        ["UserFilled"] = "fa-user",
        ["Avatar"] = "fa-user-circle",
        ["DataLine"] = "fa-line-chart",
        ["DataBoard"] = "fa-database",
        ["TrendCharts"] = "fa-line-chart",
        ["PieChart"] = "fa-pie-chart",
        ["Histogram"] = "fa-bar-chart",
        ["Grid"] = "fa-th",
        ["List"] = "fa-list",
        ["Clock"] = "fa-clock-o",
        ["Timer"] = "fa-clock-o",
        ["Calendar"] = "fa-calendar",
        ["Document"] = "fa-file-text",
        ["Files"] = "fa-files-o",
        ["Folder"] = "fa-folder",
        ["Setting"] = "fa-cog",
        ["Tools"] = "fa-wrench",
        ["Management"] = "fa-cogs",
        ["Home"] = "fa-home",
        ["HomeFilled"] = "fa-home",
        ["House"] = "fa-home",
        ["Operation"] = "fa-sliders",
        ["Menu"] = "fa-bars",
        ["CirclePlus"] = "fa-plus-circle",
        ["Plus"] = "fa-plus",
        ["Bell"] = "fa-bell",
        ["Notification"] = "fa-bell",
        ["Message"] = "fa-envelope",
        ["ChatDotRound"] = "fa-comments",
        ["Lock"] = "fa-lock",
        ["Key"] = "fa-key",
        ["Search"] = "fa-search",
        ["Edit"] = "fa-pencil",
        ["EditPen"] = "fa-pencil",
        ["Delete"] = "fa-trash",
        ["Refresh"] = "fa-refresh",
        ["Download"] = "fa-download",
        ["Upload"] = "fa-upload",
        ["Picture"] = "fa-picture-o",
        ["PictureFilled"] = "fa-picture-o",
        ["Camera"] = "fa-camera",
        ["Location"] = "fa-map-marker",
        ["LocationFilled"] = "fa-map-marker",
        ["Phone"] = "fa-phone",
        ["PhoneFilled"] = "fa-phone",
        ["ShoppingCart"] = "fa-shopping-cart",
        ["Goods"] = "fa-cube",
        ["Box"] = "fa-cube",
        ["Connection"] = "fa-link",
        ["Link"] = "fa-link",
        ["Promotion"] = "fa-bullhorn",
        ["Ticket"] = "fa-ticket",
        ["Money"] = "fa-money",
        ["Coin"] = "fa-money",
        ["Wallet"] = "fa-credit-card",
        ["OfficeBuilding"] = "fa-building",
        ["School"] = "fa-graduation-cap",
        ["Service"] = "fa-headphones",
        ["Cpu"] = "fa-microchip",
        ["Platform"] = "fa-server",
        ["Flag"] = "fa-flag",
        ["Compass"] = "fa-compass",
        ["Discount"] = "fa-tag",
        ["PriceTag"] = "fa-tags",
        ["Stamp"] = "fa-certificate",
        ["Trophy"] = "fa-trophy",
        ["Medal"] = "fa-trophy",
        ["Present"] = "fa-gift",
        ["Van"] = "fa-truck",
        ["Ship"] = "fa-ship",
        ["Switch"] = "fa-toggle-on",
        ["Rank"] = "fa-signal",
    };

    /// <summary>标准魔方菜单的图标覆盖。库中部分 Element Plus 图标名语义不准（如 Avatar 用于租户），按地址纠正</summary>
    private static readonly Dictionary<String, String> _menuIconMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/Admin"] = "fa-desktop",
        ["/Cube"] = "fa-tachometer",
        ["/Admin/User"] = "fa-user",
        ["/Admin/Department"] = "fa-sitemap",
        ["/Admin/Role"] = "fa-users",
        ["/Admin/Menu"] = "fa-bars",
        ["/Admin/Tenant"] = "fa-building-o",
        ["/Admin/TenantUser"] = "fa-user-plus",
        ["/Admin/Log"] = "fa-history",
        ["/Admin/Cube"] = "fa-cog",
        ["/Admin/Db"] = "fa-database",
        ["/Admin/Index/Dashboard"] = "fa-home",
        ["/Admin/Index/Main"] = "fa-server",
        ["/Admin/NotificationRecord"] = "fa-bell-o",
        ["/Admin/NotificationSend"] = "fa-paper-plane",
        ["/Admin/UserOnline"] = "fa-signal",
        ["/Admin/UserStat"] = "fa-bar-chart",
        ["/Admin/UserToken"] = "fa-key",
        ["/Admin/UserConnect"] = "fa-link",
        ["/Admin/OAuthLog"] = "fa-key",
        ["/Admin/OAuthConfig"] = "fa-key",
        ["/Admin/MailConfig"] = "fa-envelope-o",
        ["/Admin/SmsConfig"] = "fa-mobile",
        ["/Admin/AccessRule"] = "fa-shield",
        ["/Admin/Lov"] = "fa-list-ol",
        ["/Admin/Parameter"] = "fa-sliders",
        ["/Admin/File"] = "fa-folder-open-o",
        ["/Admin/Core"] = "fa-cog",
        ["/Admin/Sys"] = "fa-cog",
        ["/Admin/Star"] = "fa-star-o",
        ["/Admin/XCode"] = "fa-database",
        ["/Cube/Widget"] = "fa-th-large",
        ["/Cube/Area"] = "fa-globe",
        ["/Cube/App"] = "fa-cubes",
        ["/Cube/AppModule"] = "fa-puzzle-piece",
        ["/Cube/AppLog"] = "fa-file-text-o",
        ["/Cube/Attachment"] = "fa-paperclip",
        ["/Cube/CronJob"] = "fa-clock-o",
        ["/Cube/PrincipalAgent"] = "fa-user-secret",
        ["/Cube/ViewTrace"] = "fa-search",
    };

    /// <summary>获取菜单图标。优先按菜单地址纠正内置菜单的图标，其次按图标名映射</summary>
    /// <param name="icon">菜单库中的图标名</param>
    /// <param name="url">菜单地址，用于内置菜单的语义化图标覆盖</param>
    /// <param name="fallback">无法识别时使用的 FontAwesome 类名；传 null 表示不兜底</param>
    /// <returns>FontAwesome 类名</returns>
    public static String? GetMenuIcon(String? icon, String? url, String? fallback = null)
    {
        if (!url.IsNullOrEmpty())
        {
            var path = url;
            var index = path.IndexOfAny(['?', '#']);
            if (index >= 0) path = path[..index];
            if (path.StartsWith("~/", StringComparison.Ordinal)) path = path[1..];
            path = path.TrimEnd('/');

            if (_menuIconMap.TryGetValue(path, out var fa)) return fa;
        }

        return GetFontAwesomeIcon(icon, fallback);
    }

    /// <summary>把菜单库中的图标名归一化为 FontAwesome 类名</summary>
    /// <param name="icon">菜单图标名。支持 fa-xxx、fa fa-xxx、Element Plus 名称或空值</param>
    /// <param name="fallback">无法识别时使用的 FontAwesome 类名；传 null 表示不兜底</param>
    /// <returns>FontAwesome 类名；空图标且未指定兜底时返回 null</returns>
    public static String? GetFontAwesomeIcon(String? icon, String? fallback = null)
    {
        if (icon.IsNullOrEmpty()) return fallback;

        var name = icon.Trim();
        if (name.IsNullOrEmpty()) return fallback;

        // 已经是 FontAwesome 类名或完整类名列表，直接使用
        if (name.StartsWith("fa-", StringComparison.OrdinalIgnoreCase) || name.Contains(' ')) return name;

        if (name.StartsWith("el-icon-", StringComparison.OrdinalIgnoreCase))
        {
            name = name[8..];
            // 旧版 Element UI 的 el-icon-s-tools 这类样式前缀
            if (name.StartsWith("s-", StringComparison.OrdinalIgnoreCase)) name = name[2..];
        }

        return _iconMap.TryGetValue(name, out var fa) ? fa : fallback;
    }

    /// <summary>获取权限子项显示名。标准权限位从枚举取源文，自定义动作保留 {type} 模板</summary>
    /// <param name="menu">菜单</param>
    /// <param name="key">权限位</param>
    /// <param name="value">落库的权限名称</param>
    /// <returns>本地化权限名称</returns>
    public static String? GetPermissionName(IMenu menu, Int32 key, String? value)
    {
        var flag = (PermissionFlags)(UInt32)key;
        if (key > 0 && key <= (Int32)PermissionFlags.Delete && Enum.IsDefined(typeof(PermissionFlags), flag))
            return L.T(flag.GetDescription());

        var text = L.T(value);
        if (!text.IsNullOrEmpty() && text.Contains("{type}")) text = text.Replace("{type}", GetDisplayName(menu));

        return text;
    }

    /// <summary>获取当前语言下的权限子项字典</summary>
    /// <param name="menu">菜单</param>
    /// <returns>权限位到本地化名称的映射</returns>
    public static Dictionary<Int32, String> GetPermissions(IMenu menu)
    {
        var dic = new Dictionary<Int32, String>();
        if (menu?.Permissions == null) return dic;

        foreach (var item in menu.Permissions) dic[item.Key] = GetPermissionName(menu, item.Key, item.Value);

        return dic;
    }

    /// <summary>扫描命名空间下的控制器并添加为菜单</summary>
    /// <param name="menuFactory">菜单工厂</param>
    /// <param name="rootName">根菜单名称，所有菜单附属在其下</param>
    /// <param name="areaType">区域类型</param>
    /// <returns></returns>
    public static IList<IMenu> ScanController(this IMenuFactory menuFactory, String rootName, Type areaType)
    {
        var nameSpace = areaType.Namespace.EnsureEnd(".Controllers");
        using var span = DefaultTracer.Instance?.NewSpan(nameof(ScanController), rootName);

        var list = new List<IMenu>();

        // 搜索所有控制器，找到本区域所属控制器，优先属性其次命名空间
        //var types = areaType.Assembly.GetTypes();
        //var controllerTypes = types.Where(e => e.Name.EndsWith("Controller") && e.Namespace == nameSpace).ToList();
        var controllerTypes = new List<Type>();
        var target = areaType.Assembly.GetName().Name;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (asm != areaType.Assembly && !asm.GetReferencedAssemblies().Any(e => e.Name == target)) continue;

            foreach (var item in asm.GetTypes())
            {
                if (!item.Name.EndsWith("Controller")) continue;

                // 优先使用特性
                var atts = item.GetCustomAttributes();
                if (atts.Any(e => e.GetType() == areaType))
                {
                    controllerTypes.Add(item);
                }
                else if (item.Namespace == nameSpace && !atts.Any(e => e is AreaAttribute))
                {
                    controllerTypes.Add(item);
                }
            }
        }
        if (controllerTypes.Count == 0) return list;

        var attArea = areaType.GetCustomAttribute<MenuAttribute>();

        // 如果根菜单不存在，则添加
        var r = menuFactory.Root;
        var root = menuFactory.FindByFullName(nameSpace);
        root ??= r.FindByPath(rootName);
        //if (root == null) root = r.Childs.FirstOrDefault(e => e.Name.EqualIgnoreCase(rootName));
        //if (root == null) root = r.Childs.FirstOrDefault(e => e.Url.EqualIgnoreCase("~/" + rootName));
        if (root == null)
        {
            root = r.Add(rootName, null, nameSpace, "/" + rootName);
            list.Add(root);

            if (attArea != null && (!root.Visible || !root.Necessary))
            {
                root.Sort = attArea.Order;
                root.Visible = attArea.Visible;
                root.Icon = attArea.Icon;
                root.Ex4 = attArea.HelpUrl;
            }
        }

        // 区域根菜单：显示名为空时才写入区域显示名，已有值保持不动
        FillDisplayName(root, areaType.GetDisplayName() ?? rootName);

        if (root.FullName != nameSpace) root.FullName = nameSpace;
        (root as IEntity).Save();

        // 菜单迁移 Admin->Cube
        IMenu adminRoot = null;
        if (rootName == "Cube") adminRoot = r.FindByPath("Admin");

        var ms = new List<IMenu>();

        // 遍历该程序集所有类型
        foreach (var type in controllerTypes)
        {
            var name = type.Name.TrimSuffix("Controller");
            var url = root.Url + "/" + name;
            var node = root;

            // 添加Controller
            var controller = node.FindByPath(name);
            // 旧菜单迁移到新菜单
            if (adminRoot != null)
            {
                if (controller == null)
                {
                    controller = adminRoot.FindByPath(name);
                    if (controller != null)
                    {
                        controller.ParentId = root.Id;
                        controller.Url = url;
                    }
                }
                else
                {
                    var controller2 = adminRoot.FindByPath(name);
                    if (controller2 is IEntity entity) entity.Delete();
                }
            }
            var entityType = GetEntityType(type);
            var friendly = type.GetDisplayName() ?? GetEntityDisplayName(entityType) ?? name;

            if (controller == null)
            {
                controller = menuFactory.FindByUrl(url);
                // 新菜单直接带上控制器全名与显示名，后续扫描只在显示名为空时补齐
                controller ??= node.Add(name, friendly, type.FullName, url);
            }

            // 显示名只在为空时填充，已有值（开发者语言或管理员修改）保持不动
            FillDisplayName(controller, friendly);
            controller.Url = url;
            controller.FullName = type.FullName;
            if (controller.Remark.IsNullOrEmpty()) controller.Remark = type.GetDescription();

            ms.Add(controller);
            list.Add(controller);

            // 注册实体类型到页面的映射，供外键跳转链接使用
            if (entityType != null)
            {
                var factory = EntityFactory.CreateFactory(entityType);
                var pk = factory?.Unique?.Name ?? "Id";
                EntityPageRegistry.Register(entityType, url, pk);
            }

            // 获取动作
            var acts = ScanActionMenu(type, controller);
            if (acts != null && acts.Count > 0)
            {
                // 可选权限子项
                controller.Permissions.Clear();

                // 添加该类型下的所有Action作为可选权限子项
                foreach (var item in acts)
                {
                    var method = item.Key;

                    // 保留 {type} 模板，渲染期按当前语言翻译后再替换
                    var dn = method.GetDisplayName();

                    var pmName = !dn.IsNullOrEmpty() ? dn : method.Name;
                    if (item.Value <= (Int32)PermissionFlags.Delete) pmName = ((PermissionFlags)item.Value).GetDescription();
                    controller.Permissions[item.Value] = pmName;
                }
            }

            // 反射调用控制器的方法来获取动作。作为过渡，将来取消
            var func = type.GetMethodEx("ScanActionMenu");
            if (func != null)
            {
                // 由于控制器使用IOC，无法直接实例化控制器，需要给各个参数传入空
                var ctor = type.GetConstructors()?.FirstOrDefault();
                if (ctor != null)
                {
                    var ctrl = ctor.Invoke(new Object[ctor.GetParameters().Length]);
                    //var ctrl = type.CreateInstance();

                    acts = func.As<Func<IMenu, IDictionary<MethodInfo, Int32>>>(ctrl).Invoke(controller);
                    if (acts != null && acts.Count > 0)
                    {
                        // 可选权限子项
                        controller.Permissions.Clear();

                        // 添加该类型下的所有Action作为可选权限子项
                        foreach (var item in acts)
                        {
                            var method = item.Key;

                            // 保留 {type} 模板，渲染期按当前语言翻译后再替换
                            var dn = method.GetDisplayName();

                            var pmName = !dn.IsNullOrEmpty() ? dn : method.Name;
                            if (item.Value <= (Int32)PermissionFlags.Delete) pmName = ((PermissionFlags)item.Value).GetDescription();
                            controller.Permissions[item.Value] = pmName;
                        }
                    }
                }
            }

            var att = type.GetCustomAttribute<MenuAttribute>();
            if (att != null)
            {
                if (controller.Icon.IsNullOrEmpty()) controller.Icon = att.Icon;
                if (controller.Ex4.IsNullOrEmpty()) controller.Ex4 = att.HelpUrl;

                // 小于该更新时间的菜单设置将被覆盖
                if ((controller.UpdateTime < att.LastUpdate.ToDateTime() || attArea != null && controller.UpdateTime < attArea.LastUpdate.ToDateTime()) &&
                    (!controller.Visible || !controller.Necessary))
                {
                    controller.Sort = att.Order;
                    controller.Visible = att.Visible;

                    if (!att.Icon.IsNullOrEmpty()) controller.Icon = att.Icon;
                    if (!att.HelpUrl.IsNullOrEmpty()) controller.Ex4 = att.HelpUrl;
                }
            }

            // 排序
            if (controller.Sort == 0)
            {
                if (att != null)
                {
                    if (!controller.Visible || !controller.Necessary)
                    {
                        controller.Sort = att.Order;
                        controller.Visible = att.Visible;
                    }
                }
            }
        }

        var rs = 0;
        for (var i = 0; i < ms.Count; i++)
        {
            rs += (ms[i] as IEntity).Save();
        }

        // 如果新增了菜单，需要检查权限
        if (rs > 0)
        {
            var task = Task.Factory.StartNew(() =>
            {
                XTrace.WriteLine(L.TLog("New menus added, permission check required"));
                //var fact = typeof(Role).AsFactory();
                //fact.EntityType.Invoke("CheckRole");
                Role.CheckRole();
            }, TaskCreationOptions.LongRunning);
            task.Wait(5_000);
        }

        return list;
    }

    /// <summary>判断区域外控制器是否需要权限菜单。仅当控制器或动作显式声明权限位时需要</summary>
    /// <param name="controllerType">控制器类型</param>
    /// <returns>需要权限菜单返回true</returns>
    internal static Boolean NeedPermissionMenu(Type controllerType)
    {
        if (controllerType == null) return false;

        var att = controllerType.GetCustomAttribute<EntityAuthorizeAttribute>();
        if (att != null && att.Permissions.Any(e => e > PermissionFlags.None)) return true;

        foreach (var method in controllerType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            if (method.IsStatic) continue;
            if (method.GetCustomAttribute<AllowAnonymousAttribute>() != null) continue;

            var mat = method.GetCustomAttribute<EntityAuthorizeAttribute>();
            if (mat != null && mat.Permissions.Any(e => e > PermissionFlags.None)) return true;
        }

        return false;
    }

    /// <summary>确保区域外控制器拥有一个不可见的权限菜单，供管理员配置角色权限</summary>
    /// <param name="controllerType">控制器类型</param>
    /// <returns>权限菜单</returns>
    /// <remarks>只登记控制器自身的动作权限项，不扫描同命名空间的其它控制器。</remarks>
    public static IMenu EnsurePermissionMenu(Type controllerType)
    {
        if (controllerType == null) throw new ArgumentNullException(nameof(controllerType));

        var name = controllerType.Name.TrimSuffix("Controller");
        var entityType = GetEntityType(controllerType);
        var friendly = controllerType.GetDisplayName() ?? GetEntityDisplayName(entityType) ?? name;
        var description = controllerType.GetDescription();

        var created = false;
        var menu = Menu.FindByFullName(controllerType.FullName);
        if (menu == null)
        {
            menu = new Menu
            {
                Name = name,
                DisplayName = friendly,
                FullName = controllerType.FullName,
                ParentId = 0,
                Url = "",
                Visible = false,
                Type = MenuTypes.功能,
                Remark = description,
            };
            menu.Insert();
            created = true;
        }
        else
        {
            var changed = false;
            if (menu.DisplayName.IsNullOrEmpty() && !friendly.IsNullOrEmpty()) { menu.DisplayName = friendly; changed = true; }
            if (menu.ParentId != 0) { menu.ParentId = 0; changed = true; }
            if (menu.Visible) { menu.Visible = false; changed = true; }
            if (menu.Type != MenuTypes.功能) { menu.Type = MenuTypes.功能; changed = true; }
            if (!menu.Url.IsNullOrEmpty()) { menu.Url = ""; changed = true; }
            if (menu.Remark.IsNullOrEmpty() && !description.IsNullOrEmpty()) { menu.Remark = description; changed = true; }
            if (changed) menu.Update();
        }

        // 只登记该控制器的动作权限项
        menu.Permissions.Clear();
        foreach (var method in controllerType.GetMethods())
        {
            if (method.IsStatic || !method.IsPublic) continue;
            if (method.GetCustomAttribute<AllowAnonymousAttribute>() != null) continue;

            var att = method.GetCustomAttribute<EntityAuthorizeAttribute>();
            if (att == null || att.Permissions.Length != 1 || att.Permission <= PermissionFlags.None) continue;

            var dn = method.GetDisplayName();
            var pmName = !dn.IsNullOrEmpty() ? dn : method.Name;
            if (att.Permission <= PermissionFlags.Delete) pmName = att.Permission.GetDescription();
            menu.Permissions[(Int32)att.Permission] = pmName;
        }
        menu.Save();

        Menu.Meta.Session.ClearCache(nameof(EnsurePermissionMenu), true);

        // 新菜单还没有被任何角色授权，交由系统角色兜底，避免首次访问因无权限被拒
        if (created)
        {
            var task = Task.Factory.StartNew(Role.CheckRole, TaskCreationOptions.LongRunning);
            task.Wait(5_000);
        }

        return menu;
    }

    /// <summary>清理历史版本把区域外控制器扫描成菜单留下的数据</summary>
    /// <param name="namespaces">要清理的控制器命名空间</param>
    /// <returns>处理数量</returns>
    /// <remarks>
    /// 没有显式权限位的控制器菜单删除；有显式权限位的控制器菜单保留并置为不可见，供管理员继续配置权限。
    /// 动作级菜单一律删除，新规则只保留控制器级权限菜单。技术根节点没有子菜单时删除。
    /// </remarks>
    public static Int32 CleanupNonAreaMenus(params String[] namespaces)
    {
        if (namespaces == null || namespaces.Length == 0) return 0;

        var nsList = namespaces.Where(e => !e.IsNullOrEmpty()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (nsList.Length == 0) return 0;

        Menu.Meta.Session.ClearCache(nameof(CleanupNonAreaMenus), true);

        var count = 0;
        var all = Menu.FindAll();
        var deleted = new HashSet<Int32>();
        var roots = new List<Menu>();

        foreach (var menu in all)
        {
            var fullName = menu.FullName;
            if (fullName.IsNullOrEmpty()) continue;

            var ns = MatchNamespace(fullName, nsList);
            if (ns == null) continue;

            // 技术根节点单独处理
            if (fullName.EqualIgnoreCase(ns))
            {
                roots.Add(menu);
                continue;
            }

            var type = ResolveMenuType(fullName);
            // 动作级菜单一律删除；新规则只保留控制器级权限菜单
            if (type == null || !fullName.EqualIgnoreCase(type.FullName))
            {
                menu.Delete();
                deleted.Add(menu.Id);
                count++;
                continue;
            }

            if (NeedPermissionMenu(type))
            {
                var changed = false;
                if (menu.ParentId != 0) { menu.ParentId = 0; changed = true; }
                if (menu.Visible) { menu.Visible = false; changed = true; }
                if (menu.Type != MenuTypes.功能) { menu.Type = MenuTypes.功能; changed = true; }
                if (!menu.Url.IsNullOrEmpty()) { menu.Url = ""; changed = true; }
                if (changed) { menu.Update(); count++; }
            }
            else
            {
                menu.Delete();
                deleted.Add(menu.Id);
                count++;
            }
        }

        // 技术根节点下已没有子菜单时删除；保留手工挂载的其它菜单
        foreach (var root in roots)
        {
            var hasChild = all.Any(e => e.ParentId == root.Id && !deleted.Contains(e.Id));
            if (!hasChild)
            {
                root.Delete();
                count++;
            }
        }

        if (count > 0)
        {
            Menu.Meta.Session.ClearCache(nameof(CleanupNonAreaMenus), true);
            XTrace.WriteLine("Cleaned up {0} legacy non-area controller menus.", count);
        }

        return count;
    }

    private static String MatchNamespace(String fullName, String[] namespaces)
    {
        foreach (var ns in namespaces)
        {
            if (fullName.EqualIgnoreCase(ns) || fullName.StartsWith(ns + ".", StringComparison.OrdinalIgnoreCase)) return ns;
        }

        return null;
    }

    /// <summary>获取可用于生成权限菜单的Action集合</summary>
    /// <param name="controllerType">控制器类型</param>
    /// <param name="menu">该控制器所在菜单</param>
    /// <returns></returns>
    private static IDictionary<MethodInfo, Int32> ScanActionMenu(Type controllerType, IMenu menu)
    {
        var dic = new Dictionary<MethodInfo, Int32>();

        //var factory = type.GetProperty("Factory", BindingFlags.Static | BindingFlags.Public | BindingFlags.GetProperty) as IEntityFactory;
        var pi = controllerType.GetPropertyEx("Factory");
        var factory = pi?.GetValue(null, null) as IEntityFactory;
        //if (factory == null) return dic;

        // 添加该类型下的所有Action
        foreach (var method in controllerType.GetMethods())
        {
            if (method.IsStatic || !method.IsPublic) continue;

            if (!method.ReturnType.As<ActionResult>() && !method.ReturnType.As<Task<ActionResult>>()) continue;

            //if (method.GetCustomAttribute<HttpPostAttribute>() != null) continue;
            if (method.GetCustomAttribute<AllowAnonymousAttribute>() != null) continue;

            var attAuth = method.GetCustomAttribute<EntityAuthorizeAttribute>();

            // 添加菜单
            var attMenu = method.GetCustomAttribute<MenuAttribute>();
            if (attMenu != null)
            {
                // 添加系统信息菜单
                var name = method.Name;
                var m2Key = $"{controllerType.FullName}.{name}";
                var m2Name = method.GetDisplayName() ?? name;
                var siblings = menu.Parent.Childs;
                var m2 = siblings.FirstOrDefault(_ => _.Name == name && IsActionMenuItem(_, controllerType, name, m2Key) && (_.Childs == null || _.Childs.Count == 0));
                // 同名菜单不是本动作生成的（如管理员自建的分组），不覆盖，避免误改其它菜单及其子级
                if (m2 == null && siblings.Any(_ => _.Name == name)) continue;

                if (m2 == null) m2 = menu.Parent.Add(name, m2Name, m2Key, $"{menu.Url}/{name}");

                // 动作菜单的全名与地址由控制器动作决定。旧独立控制器并入动作后留下的菜单行也在此同步，
                // 沿用原菜单 ID 以保留角色权限配置，同时恢复菜单可用性判断
                m2.FullName = m2Key;
                m2.Url = $"{menu.Url}/{name}";

                // 显示名只在为空时填充，管理员改过的名字保持不动
                FillDisplayName(m2, m2Name);
                if (m2.Sort == 0) m2.Sort = attMenu.Order;
                if (m2.Icon.IsNullOrEmpty()) m2.Icon = attMenu.Icon;
                if (m2.Ex4.IsNullOrEmpty()) m2.Ex4 = attMenu.HelpUrl;
                if (attAuth != null) m2.Permissions[(Int32)attAuth.Permission] = attAuth.Permission.GetDescription();
                if (m2 is IEntity entity) entity.Update();
            }
            else
            {
                //var attAuth = method.GetCustomAttribute<EntityAuthorizeAttribute>();
                if (attAuth != null && attAuth.Permission > PermissionFlags.None) dic.Add(method, (Int32)attAuth.Permission);
            }
        }

        // 只写实体类过滤掉添删改权限
        if (factory != null && factory.Table.DataTable.InsertOnly)
        {
            var arr = new[] { PermissionFlags.Insert, PermissionFlags.Update, PermissionFlags.Delete }.Select(e => (Int32)e).ToArray();
            dic = dic.Where(e => !arr.Contains(e.Value)).ToDictionary(e => e.Key, e => e.Value);
        }

        return dic;
    }

    /// <summary>判断同级菜单是否为本控制器动作生成的菜单项</summary>
    /// <param name="menu">候选菜单</param>
    /// <param name="controllerType">动作所属控制器类型</param>
    /// <param name="actionName">动作名</param>
    /// <param name="actionKey">动作菜单全名</param>
    /// <returns>候选菜单属于该动作时返回 true</returns>
    private static Boolean IsActionMenuItem(IMenu menu, Type controllerType, String actionName, String actionKey)
    {
        var fullName = menu.FullName;
        if (fullName.IsNullOrEmpty()) return true;
        if (fullName.EqualIgnoreCase(actionKey)) return true;

        // 兼容历史：原独立控制器（如 DashboardController）并入控制器动作后，旧菜单行仍保存控制器全名
        return fullName.EqualIgnoreCase($"{controllerType.Namespace}.{actionName}Controller");
    }

    /// <summary>根据租户隔离菜单</summary>
    /// <param name="menus">菜单树；可为 null（空菜单时 GetMenuTree 返回 null），此时返回空列表</param>
    /// <param name="isTenant">当前是否租户模式</param>
    /// <returns>过滤后的菜单列表，永不返回 null</returns>
    public static IList<MenuTree> FilterByTenant(IList<MenuTree> menus, Boolean isTenant)
    {
        var list = new List<MenuTree>();
        // GetMenuTree 在无可用菜单时返回 null；租户↔管理后台切换后偶发空树，必须容错避免 NRE
        if (menus == null || menus.Count == 0) return list;

        foreach (var item in menus)
        {
            if (item == null || item.FullName.IsNullOrEmpty()) continue;

            // 控制器菜单是否支持租户显示
            if (CheckVisibleInTenant(item))
            {
                // 支持租户显示，且当前是租户，则显示
                if (isTenant)
                    list.Add(item);
                // 同时支持租户和管理员显示
                else if (CheckVisibleInAdmin(item))
                    list.Add(item);
            }
            else
            {
                // 不支持租户显示，且不是租户，则显示
                if (!isTenant)
                    list.Add(item);
                else
                {
                    // 虽然当前大菜单不支持租户显示，但是子菜单支持，则显示。
                    // Children 为懒加载，getter 可能因子源为 null 失败，需兜底避免切换账号时首页崩溃。
                    IList<MenuTree> children = null;
                    try { children = item.Children; } catch { /* 忽略懒加载失败 */ }
                    if (children != null && children.Any(e => e != null && CheckVisibleInTenant(e)))
                        list.Add(item);
                }
            }
        }

        return list;
    }

    static ConcurrentDictionary<String, Boolean> _tenants = [];
    static Boolean CheckVisibleInTenant(MenuTree menu)
    {
        var key = menu.FullName;
        if (key.IsNullOrEmpty()) return false;
        if (_tenants.TryGetValue(key, out var rs)) return rs;

        var type = ResolveMenuType(key);
        var att = type?.GetCustomAttribute<MenuAttribute>();
        if (att != null && att.Mode.Has(MenuModes.Tenant))
        {
            return _tenants[key] = true;
        }

        return _tenants[key] = false;
    }

    static ConcurrentDictionary<String, Boolean> _admins = [];
    static Boolean CheckVisibleInAdmin(MenuTree menu)
    {
        var key = menu.FullName;
        if (key.IsNullOrEmpty()) return false;
        if (_admins.TryGetValue(key, out var rs)) return rs;

        // 与 CheckVisibleInTenant 一致：跨程序集解析控制器类型，避免双模式菜单在管理后台被误隐藏
        var type = ResolveMenuType(key);
        var att = type?.GetCustomAttribute<MenuAttribute>();
        if (att != null && att.Mode.Has(MenuModes.Admin))
        {
            return _admins[key] = true;
        }

        return _admins[key] = false;
    }

    #region 搜索
    /// <summary>判断菜单在指定租户模式下是否可见。仅按菜单 FullName 解析控制器的 MenuAttribute.Mode</summary>
    /// <param name="menu">菜单</param>
    /// <param name="isTenant">是否租户模式（TenantId&gt;0）</param>
    /// <returns>可见返回 true；无 FullName 或解析不到控制器时按可见处理</returns>
    public static Boolean CheckVisible(IMenu menu, Boolean isTenant)
    {
        if (menu == null) return false;
        if (menu.FullName.IsNullOrEmpty()) return true;

        var type = ResolveMenuType(menu.FullName);
        return CheckVisible(type, isTenant);
    }

    /// <summary>判断控制器菜单在指定租户模式下是否可见。供未解析菜单的高频接口直接按控制器类型判断</summary>
    /// <param name="controllerType">控制器类型</param>
    /// <param name="isTenant">是否租户模式（TenantId&gt;0）</param>
    /// <returns>可见返回 true；无 MenuAttribute 时按可见处理</returns>
    public static Boolean CheckVisible(Type controllerType, Boolean isTenant)
    {
        if (controllerType == null) return true;

        var att = controllerType.GetCustomAttribute<MenuAttribute>();
        if (att == null) return true;

        // 租户模式仅放行含Tenant模式的菜单；管理后台排除纯租户菜单
        if (isTenant) return att.Mode.Has(MenuModes.Tenant);
        return att.Mode.Has(MenuModes.Admin) || !att.Mode.Has(MenuModes.Tenant);
    }

    /// <summary>构建菜单搜索数据。遍历权限过滤后的菜单树，收集带链接的菜单项</summary>
    /// <remarks>隐藏菜单（Visible=false，如设置页、内部页）同样参与搜索，它们不显示在导航里但页面真实存在且可被链接打开</remarks>
    /// <param name="menus">顶层菜单，已按权限与租户过滤</param>
    /// <param name="getChildren">获取子菜单，已按权限与租户过滤；返回空表示无子菜单</param>
    /// <param name="modules">用户模块字典，键为顶层菜单名；不在字典中的顶层菜单归入 base</param>
    /// <param name="resolveUrl">链接归一化，通常为 Url.Content</param>
    /// <returns>可搜索菜单列表，永不返回 null</returns>
    public static IList<MenuSearchItem> BuildSearchMenus(IList<IMenu> menus, Func<IMenu, IList<IMenu>> getChildren, IDictionary<String, String> modules, Func<String, String> resolveUrl)
    {
        var list = new List<MenuSearchItem>();
        if (menus == null || menus.Count == 0) return list;

        var visited = new HashSet<Int32>();
        void Walk(IEnumerable<IMenu> items, String module, String parentPath, String parentSourcePath)
        {
            foreach (var menu in items)
            {
                if (menu == null) continue;
                if (menu.Id > 0 && !visited.Add(menu.Id)) continue;

                var name = GetDisplayName(menu) ?? menu.Name;
                var path = parentPath.IsNullOrEmpty() ? name : $"{parentPath} / {name}";

                // 拼音按库中源文显示名计算，英文界面下也能用中文拼音搜索
                var source = menu.DisplayName.IsNullOrEmpty() ? menu.Name : menu.DisplayName;
                var sourcePath = parentSourcePath.IsNullOrEmpty() ? source : $"{parentSourcePath} {source}";

                var url = menu.Url;
                if (menu.IsSearchable() && !url.IsNullOrEmpty() && !url.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
                {
                    var resolved = resolveUrl != null ? resolveUrl(url) : url;
                    if (!resolved.IsNullOrEmpty() && resolved != "#")
                    {
                        var pinyin = PinYin.Get(source);
                        var initials = PinYin.GetFirst(source);
                        var pathPinyin = PinYin.Get(sourcePath);
                        var pathInitials = PinYin.GetFirst(sourcePath);

                        list.Add(new MenuSearchItem
                        {
                            Id = menu.Id,
                            Name = menu.Name,
                            DisplayName = name,
                            Url = resolved,
                            Icon = GetMenuIcon(menu.Icon, resolved, "fa-circle-o"),
                            NewWindow = menu.NewWindow,
                            Module = module,
                            Path = path,
                            PinYin = pinyin,
                            Initials = initials,
                            PathPinYin = pathPinyin,
                            PathInitials = pathInitials,
                        });
                    }
                }

                var childs = getChildren?.Invoke(menu);
                if (childs != null && childs.Count > 0) Walk(childs, module, path, sourcePath);
            }
        }

        foreach (var menu in menus)
        {
            if (menu == null) continue;

            var module = modules != null && modules.ContainsKey(menu.Name) ? menu.Name : "base";
            Walk([menu], module, null, null);
        }

        return list;
    }
    #endregion
}
