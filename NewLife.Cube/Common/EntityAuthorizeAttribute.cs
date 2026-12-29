using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Cube.Membership;
using NewLife.Log;
using NewLife.Model;
using NewLife.Reflection;
using NewLife.Serialization;
using XCode;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>实体授权特性</summary>
public class EntityAuthorizeAttribute : Attribute, IAuthorizationFilter
{
    #region 属性
    /// <summary>授权项。多授权项时取第一个，用于菜单权限项展示</summary>
    public PermissionFlags Permission { get; }

    /// <summary>授权项集合。多个授权项之间是“或”的关系；全部为 None 时表示只需登录</summary>
    public PermissionFlags[] Permissions { get; } = [PermissionFlags.None];

    /// <summary>权限校验使用的菜单地址。为空时按控制器与请求地址解析；同一控制器的辅助接口归属另一页面时显式指定</summary>
    public String MenuUrl { get; set; }
    #endregion

    #region 构造
    static EntityAuthorizeAttribute() => XTrace.WriteLine(L.TLog("Register filter: {0}", typeof(EntityAuthorizeAttribute).FullName));

    /// <summary>实例化实体授权特性。只需登录，不校验具体权限位</summary>
    public EntityAuthorizeAttribute() { }

    /// <summary>实例化实体授权特性</summary>
    /// <param name="permission"></param>
    public EntityAuthorizeAttribute(PermissionFlags permission)
    {
        // None 表示只需登录，All(-1) 为合法的全权限组合；仅拒绝未知负值
        if (permission < PermissionFlags.None && permission != PermissionFlags.All) throw new ArgumentNullException(nameof(permission));

        Permission = permission;
        Permissions = [permission];
    }

    /// <summary>实例化实体授权特性。多个授权项之间是“或”的关系</summary>
    /// <param name="permissions"></param>
    public EntityAuthorizeAttribute(params PermissionFlags[] permissions)
    {
        if (permissions == null || permissions.Length == 0) throw new ArgumentNullException(nameof(permissions));

        Permissions = permissions;
        Permission = permissions[0];
    }
    #endregion

    #region 方法
    /// <summary>授权发生时触发</summary>
    /// <param name="filterContext"></param>
    public void OnAuthorization(AuthorizationFilterContext filterContext)
    {
        /*
         * 验证范围：
         * 1，魔方区域下的所有控制器
         * 2，所有带有EntityAuthorize特性的控制器或动作
         */
        var act = filterContext.ActionDescriptor;
        var ctrl = (ControllerActionDescriptor)act;

        // 允许匿名访问时，直接跳过检查
        if (
            ctrl.MethodInfo.IsDefined(typeof(AllowAnonymousAttribute)) ||
            ctrl.ControllerTypeInfo.IsDefined(typeof(AllowAnonymousAttribute))) return;

        // 如果控制器或者Action放有该特性，则跳过全局
        var hasAtt =
            ctrl.MethodInfo.IsDefined(typeof(EntityAuthorizeAttribute), true) ||
            ctrl.ControllerTypeInfo.IsDefined(typeof(EntityAuthorizeAttribute));

        // 只验证管辖范围
        var create = false;
        if (!AreaBase.Contains(ctrl))
        {
            if (!hasAtt) return;

            // 区域外控制器只有显式声明权限位时才需要菜单承载授权；仅登录不建菜单
            create = MenuHelper.NeedPermissionMenu(ctrl.ControllerTypeInfo);

            // 仅登录的区域外控制器不需要查菜单；菜单只用于承载细粒度权限
            if (!create)
            {
                if (AuthorizeCore(filterContext.HttpContext, null, out var loginUser)) return;

                HandleUnauthorizedRequest(filterContext, null, loginUser);
                return;
            }
        }

        //using var span = DefaultTracer.Instance?.NewSpan(nameof(OnAuthorization));
        var span = DefaultSpan.Current;

        // 没有权限项时只需验证登录，不解析菜单，也不校验角色权限，避免轮询反复访问菜单与角色缓存
        var loginOnly = Permissions.All(e => e == PermissionFlags.None);
        IMenu menu = null;
        if (!loginOnly)
        {
            // 根据控制器定位资源菜单
            menu = !MenuUrl.IsNullOrEmpty()
                ? ResolveMenuByUrl(filterContext.HttpContext, MenuUrl)
                : ResolveMenu(filterContext, create);
            span?.AppendTag($"menu: {menu}");
        }

        // 如果已经处理过，就不处理了
        if (filterContext.Result != null) return;

        if (!AuthorizeCore(filterContext.HttpContext, menu, out var user))
        {
            HandleUnauthorizedRequest(filterContext, menu, user);
            return;
        }

        // 多租户模式隔离：租户模式禁止访问纯Admin菜单，管理后台禁止访问纯Tenant菜单
        var set = CubeSetting.Current;
        if (set.EnableTenant && (menu != null || loginOnly) && TenantContext.Current.GetTenantMode() != TenantMode.None)
        {
            var isTenant = TenantContext.Current.GetTenantMode() == TenantMode.Tenant;
            if (!MenuHelper.CheckVisible(ctrl.ControllerTypeInfo, isTenant))
                HandleUnauthorizedRequest(filterContext, menu, user);
        }
    }

    private Boolean AuthorizeCore(Microsoft.AspNetCore.Http.HttpContext httpContext, IMenu menu, out IManageUser user)
    {
        var prv = ManageProvider.Provider;
        var ctx = httpContext;

        // 判断当前登录用户
        user = ManagerProviderHelper.TryLogin(prv, httpContext);
        if (user == null) return false;

        // 未指定权限位时，只需登录即可
        if (Permissions.All(e => e == PermissionFlags.None)) return true;

        // 判断权限（多个授权项之间是“或”的关系）
        if (menu != null)
        {
            if (user is IUser user2) return user2.Has(menu, Permissions);

            var msg = L.T("Unable to verify permission of user [{1}] when accessing resource [{0}].", menu, user);
            LogProvider.Provider.WriteLog(L.T("Access"), L.T("Denied"), false, msg, ip: ctx.GetUserHost());
            DefaultSpan.Current?.AppendTag(msg);
        }
        else
        {
            LogProvider.Provider.WriteLog(L.T("Access"), L.T("Denied"), false, L.T("Menu not found"), ip: ctx.GetUserHost());
        }

        return false;
    }

    private void HandleUnauthorizedRequest(AuthorizationFilterContext filterContext, IMenu menu, IManageUser user)
    {
        // 来到这里，有可能没登录，有可能没权限
        var prv = ManageProvider.Provider;
        if (prv?.Current == null)
        {
            // 已认证但租户校验失败（token 有效、租户不匹配）：属授权失败，返回 403；
            // 与"未认证(401)"区分——租户问题刷新/重登无解（凭证本就有效），
            // 若返回 401 会诱导客户端把租户拒绝误判为 token 过期而触发无意义刷新（死循环、refresh_token 轮换耗尽）
            if (filterContext.HttpContext.Items[ManagerProviderHelper.TenantCheckFailedUserIdKey] is Int32 failedUserId)
            {
                var failedUser = filterContext.HttpContext.Items[ManagerProviderHelper.TenantCheckFailedKey] as String ?? "";
                // 按失败原因输出差异化文案（F4）：显式标识无效 / 缺租户标识 / 非租户成员
                var msg = (filterContext.HttpContext.Items[ManagerProviderHelper.TenantCheckFailedReasonKey] as String) switch
                {
                    "InvalidIdentifier" => L.T("The tenant identifier carried by user [{0}] is invalid or unavailable. Check the tenant settings and try again.", failedUser),
                    "MissingIdentifier" => L.T("User [{0}] did not carry a tenant identifier, so the tenant cannot be determined. Include the tenant information and try again.", failedUser),
                    _ => L.T("User [{0}] is not allowed to access the data of the current tenant. Switch tenant and try again.", failedUser),
                };
                // 落库审计日志到 Log 表（CreateLog + SaveAsync：一次失败事件一行审计记录，
                // 供管理后台审计日志查询；写入失败不影响主流程）
                try
                {
                    var log = LogProvider.Provider.CreateLog(L.T("Tenant"), L.T("Denied"), false, msg, failedUserId, failedUser, filterContext.HttpContext.GetUserHost());
                    log?.SaveAsync();
                }
                catch (Exception ex)
                {
                    XTrace.WriteLine("Failed to write the tenant denial audit log: {0}", ex.Message);
                }
                filterContext.HttpContext.Response.StatusCode = 403;
                filterContext.Result = new JsonResult(new { code = 403, message = msg });
                return;
            }

            filterContext.HttpContext.Response.StatusCode = 401;
            filterContext.Result = new JsonResult(new { code = 401, message = L.T("Not signed in or the session has expired!") });
        }
        else
        {
            filterContext.Result = NoPermission(filterContext, menu, Permission, user);
        }
    }

    /// <summary>无权访问</summary>
    /// <param name="filterContext"></param>
    /// <param name="menu"></param>
    /// <param name="permission"></param>
    /// <param name="user"></param>
    /// <returns></returns>
    public static ActionResult NoPermission(AuthorizationFilterContext filterContext, IMenu menu, PermissionFlags permission, IManageUser user)
    {
        var act = (ControllerActionDescriptor)filterContext.ActionDescriptor;
        var ctrl = act;

        var ctx = filterContext.HttpContext;

        var res = $"[{ctrl.ControllerName}/{act.ActionName}]";
        var msg = L.T("User {0} accessing resource {1} requires {2} permission.", user, res, L.T(permission.GetDescription()));

        // 租户模式下补充当前租户：用户看到"无权限"时能判断是权限不足还是进错了租户
        var tenantName = GetTenantTipName(ctx);
        if (!tenantName.IsNullOrEmpty()) msg += L.T(" (Current tenant: {0})", tenantName);

        LogProvider.Provider.WriteLog(L.T("Access"), L.T("Denied"), false, msg, ip: ctx.GetUserHost());
        DefaultSpan.Current?.AppendTag(msg);

        filterContext.HttpContext.Response.StatusCode = 403;
        return new JsonResult(new { code = 403, message = msg });
    }

    /// <summary>取提示用的租户名称。未开启提示开关或不在租户上下文时返回 null</summary>
    /// <param name="ctx">HTTP上下文</param>
    /// <returns>租户名称；不该提示时返回 null</returns>
    private static String GetTenantTipName(Microsoft.AspNetCore.Http.HttpContext ctx)
    {
        if (!CubeSetting.Current.TenantDeniedTip) return null;

        // 租户上下文由 DataScopeMiddleware 设置，请求内有效；中间件未启用或上下文缺失时退回中间件写入的 Items
        var tenantId = TenantContext.CurrentId;
        if (tenantId <= 0 && ctx?.Items["TenantId"] is Int32 id) tenantId = id;

        return tenantId > 0 ? Tenant.FindById(tenantId)?.Name : null;
    }

    /// <summary>按控制器和请求地址查找当前菜单。只在真正需要菜单时调用，不触发权限校验</summary>
    /// <param name="act">控制器动作描述符，可为空</param>
    /// <param name="ctx">HTTP上下文</param>
    /// <returns>菜单，未找到返回空</returns>
    internal static IMenu ResolveMenuCore(ControllerActionDescriptor act, Microsoft.AspNetCore.Http.HttpContext ctx)
    {
        var menu = ManageProvider.CurrentMenu;
        menu ??= ctx.Items["CurrentMenu"] as IMenu;
        if (menu != null || act == null) return menu;

        var type = act.ControllerTypeInfo;
        var fullName = type.FullName + "." + act.ActionName;
        // WebAPI版实体/后台控制器路由固定 /api 前缀，菜单存前端路由，查找前去掉 /api
        var url = NewLife.Web.WebHelper.TrimApiPrefix(ctx.Request.Path + "");

        var mf = ManageProvider.Menu;
        if (mf == null) return null;

        menu = mf.FindByFullName(fullName) ?? mf.FindByFullName(type.FullName) ?? mf.FindByUrl(url) ?? mf.FindByUrl("~" + url);

        // 缩短Url后再次尝试
        if (menu == null)
        {
            var url2 = "/" + url.Split("/").Take(3).Join("/");
            menu = mf.FindByUrl(url2);
        }

        if (menu != null)
        {
            ManageProvider.CurrentMenu = menu;

            // 兼容旧版本视图权限
            ctx.Items["CurrentMenu"] = menu;
        }

        return menu;
    }

    private IMenu ResolveMenu(AuthorizationFilterContext filterContext, Boolean create)
    {
        var act = (ControllerActionDescriptor)filterContext.ActionDescriptor;
        //var ctrl = act.ControllerDescriptor;
        var type = act.ControllerTypeInfo;
        var fullName = type.FullName + "." + act.ActionName;
        var menu = ResolveMenuCore(act, filterContext.HttpContext);

        // 创建菜单
        if (create && menu == null)
        {
            CreateMenu(type);
            var mf = ManageProvider.Menu;
            menu = mf?.FindByFullName(type.FullName) ?? mf?.FindByFullName(fullName);
        }

        if (menu == null) XTrace.WriteLine("Design error! Menu [{0}/{1}] was not found during permission validation.", type.FullName, act.ActionName);

        return menu;
    }

    /// <summary>按显式菜单地址定位授权资源，并写入当前请求的菜单上下文</summary>
    private static IMenu ResolveMenuByUrl(Microsoft.AspNetCore.Http.HttpContext ctx, String url)
    {
        var mf = ManageProvider.Menu;
        if (mf == null) return null;

        var menu = mf.FindMenuByUrl(url);
        if (menu != null)
        {
            ManageProvider.CurrentMenu = menu;
            ctx.Items["CurrentMenu"] = menu;
        }
        else
        {
            XTrace.WriteLine("Design error! Menu [{0}] specified by EntityAuthorizeAttribute was not found during permission validation.", url);
        }

        return menu;
    }

    private static readonly ConcurrentDictionary<String, Type> _ss = new ConcurrentDictionary<String, Type>();
    private Boolean CreateMenu(Type type)
    {
        // 按类型全名防重，避免同一命名空间下多个控制器（如 Admin 下的 UserController/ReactController）互相阻塞，导致独立类库控制器菜单被删后无法重建
        if (!_ss.TryAdd(type.FullName, type)) return false;

        using var span = DefaultTracer.Instance?.NewSpan(nameof(CreateMenu), type.FullName);

        // 区域外控制器只登记自身，不再扫描整个命名空间，避免把同命名空间的 AI/SSO 等服务控制器一起建成菜单
        MenuHelper.EnsurePermissionMenu(type);

        return true;
    }
    #endregion 
}
