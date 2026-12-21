using System.Reflection;
using Microsoft.AspNetCore.Authorization;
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

    /// <summary>判断控制器菜单在指定模式下是否可见。租户模式（isTenant=true）仅放行含Tenant模式的菜单；管理后台仅放行含Admin模式或未声明模式的菜单</summary>
    /// <param name="controllerType">控制器类型</param>
    /// <param name="isTenant">是否租户模式（TenantId&gt;0）</param>
    /// <returns>模式允许访问返回true，否则返回false（需拦截）</returns>
    public static Boolean CheckVisible(Type controllerType, Boolean isTenant)
    {
        var att = controllerType?.GetCustomAttribute<MenuAttribute>();
        if (att == null) return true;

        // 租户模式：必须声明Tenant模式才可见
        if (isTenant) return att.Mode.Has(MenuModes.Tenant);

        // 管理后台：含Admin模式，或未声明任何模式（默认仅管理后台可见）才可见
        return att.Mode.Has(MenuModes.Admin) || !att.Mode.Has(MenuModes.Tenant);
    }

    /// <summary>判断菜单是否租户相关。用于未开启多租户时隐藏租户菜单（对齐 MVC FixTenantMenu 的 Name 含 Tenant 规则）：
    /// 1) 菜单名包含 "Tenant"（租户管理/租户成员等）；2) 或控制器仅声明 <see cref="MenuModes.Tenant"/> 模式（无 Admin）。
    /// 注意：同时声明 Admin|Tenant 的通用菜单（如用户管理）不视为租户菜单，多租户关闭时仍显示</summary>
    /// <param name="menu">菜单实体</param>
    /// <returns>租户相关菜单返回true</returns>
    public static Boolean IsTenantMenu(IMenu menu)
    {
        if (menu == null) return false;

        // 菜单名含 Tenant（对齐 MVC FixTenantMenu）
        if (!menu.Name.IsNullOrEmpty() && menu.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase)) return true;

        // 控制器仅声明 Tenant 模式（无 Admin）也算租户菜单
        return IsTenantMenu(menu.FullName);
    }

    /// <summary>判断是否文件管理菜单</summary>
    /// <param name="menu">菜单项</param>
    /// <returns>文件管理菜单返回 true</returns>
    public static Boolean IsFileManagerMenu(IMenu menu)
    {
        if (menu == null) return false;

        // 控制器名 File → 菜单名 File，全名以 .FileController 结尾
        if (!menu.FullName.IsNullOrEmpty() && menu.FullName.EndsWith("FileController", StringComparison.OrdinalIgnoreCase)) return true;

        return !menu.Name.IsNullOrEmpty() && menu.Name.EqualIgnoreCase("File");
    }
    /// <summary>判断控制器全名（FullName）是否租户相关。菜单名由控制器名派生（去 Controller 后缀，见 ScanController），
    /// 因此：1) 类型名含 "Tenant"；2) 或仅声明 <see cref="MenuModes.Tenant"/> 而无 <see cref="MenuModes.Admin"/></summary>
    /// <param name="fullName">菜单 FullName，通常为控制器类型全名</param>
    /// <returns>租户相关返回true</returns>
    public static Boolean IsTenantMenu(String fullName)
    {
        if (fullName.IsNullOrEmpty()) return false;

        var type = fullName.GetTypeEx();
        if (type == null) return false;

        // 类型名含 Tenant（对应菜单名含 Tenant）
        if (type.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase)) return true;

        var att = type.GetCustomAttribute<MenuAttribute>();
        if (att == null) return false;

        return att.Mode.Has(MenuModes.Tenant) && !att.Mode.Has(MenuModes.Admin);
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

        // 所有控制器。除区域所在程序集外，还扫描已加载的其它程序集，支持皮肤包扩展共享区域（如 Admin/Cube）
        var controllerTypes = GetAreaControllerTypes(areaType, nameSpace);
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
            }
        }

        // 区域根菜单：显示名为空时才写入区域显示名，已有值保持不动
        FillDisplayName(root, areaType.GetDisplayName() ?? rootName);

        var des = areaType.GetDescription();
        if (root.Remark.IsNullOrEmpty() && !des.IsNullOrEmpty()) root.Remark = des;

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
            // 菜单URL统一为前端路由，去掉开头的 /api（WebAPI版实体路由固定 /api 前缀）
            var url = NewLife.Web.WebHelper.TrimApiPrefix(root.Url + "/" + name);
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

                // 小于该更新时间的菜单设置将被覆盖
                if ((controller.UpdateTime < att.LastUpdate.ToDateTime() || attArea != null && controller.UpdateTime < attArea.LastUpdate.ToDateTime()) &&
                    (!controller.Visible || !controller.Necessary))
                {
                    controller.Sort = att.Order;
                    controller.Visible = att.Visible;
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
                XTrace.WriteLine("New menus were added; permissions need to be checked.");
                //var fact = typeof(Role).AsFactory();
                //fact.EntityType.Invoke("CheckRole");
                Role.CheckRole();
            }, TaskCreationOptions.LongRunning);
            task.Wait(5_000);
        }

        return list;
    }

    /// <summary>获取区域控制器类型。包含区域所在程序集与已加载其它程序集中的同命名空间控制器</summary>
    /// <param name="areaType">区域类型</param>
    /// <param name="nameSpace">控制器命名空间</param>
    /// <returns>控制器类型列表</returns>
    internal static IList<Type> GetAreaControllerTypes(Type areaType, String nameSpace)
    {
        var list = new List<Type>();
        var seen = new HashSet<String>(StringComparer.Ordinal);
        var areaAssembly = areaType.Assembly;

        void AddAssembly(Assembly assembly)
        {
            if (assembly == null || assembly.IsDynamic) return;

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(e => e != null).ToArray()!;
            }
            catch
            {
                return;
            }

            foreach (var type in types)
            {
                if (type == null || type.Namespace != nameSpace || !type.Name.EndsWith("Controller")) continue;
                if (type.IsAbstract || type.IsGenericTypeDefinition) continue;
                if (seen.Add(type.FullName ?? type.Name)) list.Add(type);
            }
        }

        // 区域自身程序集优先，再补其它程序集；按加载顺序去重，保持菜单生成顺序稳定
        AddAssembly(areaAssembly);
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly != areaAssembly) AddAssembly(assembly);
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

            // 取消判断返回值类型，避免各种不同的返回值的方法生成不了权限项
            //if (!method.ReturnType.As<ActionResult>() && !method.ReturnType.As<Task<ActionResult>>()) continue;

            //if (method.GetCustomAttribute<HttpPostAttribute>() != null) continue;
            if (method.GetCustomAttribute<AllowAnonymousAttribute>() != null) continue;

            var attAuth = method.GetCustomAttribute<EntityAuthorizeAttribute>();

            // 添加菜单
            var attMenu = method.GetCustomAttribute<MenuAttribute>();
            if (attMenu != null)
            {
                // 添加系统信息菜单
                var name = method.Name;
                var m2 = menu.Parent.Childs.FirstOrDefault(_ => _.Name == name);
                var m2Key = $"{controllerType.FullName}.{name}";
                var m2Name = method.GetDisplayName() ?? name;
                if (m2 == null) m2 = menu.Parent.Add(name, m2Name, m2Key, NewLife.Web.WebHelper.TrimApiPrefix($"{menu.Url}/{name}"));

                // 显示名只在为空时填充，管理员改过的名字保持不动
                FillDisplayName(m2, m2Name);
                if (m2.Sort == 0) m2.Sort = attMenu.Order;
                if (m2.Icon.IsNullOrEmpty()) m2.Icon = attMenu.Icon;
                if (m2.FullName.IsNullOrEmpty()) m2.FullName = m2Key;
                if (attAuth != null) m2.Permissions[(Int32)attAuth.Permission] = attAuth.Permission.GetDescription();
                if (m2 is IEntity entity) entity.Update();
            }
            else
            {
                //var attAuth = method.GetCustomAttribute<EntityAuthorizeAttribute>();
                // 多授权项（或关系）不单独登记权限子项，避免覆盖它已包含的 Insert/Update 等显示名
                if (attAuth != null && attAuth.Permissions.Length == 1 && attAuth.Permission > PermissionFlags.None)
                    dic.Add(method, (Int32)attAuth.Permission);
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
}
