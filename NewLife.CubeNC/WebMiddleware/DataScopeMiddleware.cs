using System.Text.Json;
using NewLife.Common;
using XCode.Membership;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;

namespace NewLife.Cube.WebMiddleware;

/// <summary>上下文中间件。设置租户上下文，并声明宿主数据权限策略（实体层以系统身份运行）</summary>
/// <param name="next"></param>
/// <param name="tenantContext">租户上下文（无状态门面，注册为 Singleton，内部读 AsyncLocal）</param>
public class DataScopeMiddleware(RequestDelegate next, ITenantContext tenantContext)
{
    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));
    private readonly ITenantContext _tenantContext = tenantContext;

    /// <summary>调用</summary>
    /// <param name="ctx"></param>
    /// <returns></returns>
    public async Task Invoke(HttpContext ctx)
    {
        // 找到租户，并设置上下文。该上下文将全局影响魔方和XCode
        // 保存进入时的租户上下文，finally 无条件恢复，防止 AsyncLocal 跨请求/后台任务泄漏
        var oldTenant = TenantContext.Current;

        try
        {
            // 1. 设置租户上下文
            var set = CubeSetting.Current;
            if (set.EnableTenant && _tenantContext.Mode == TenantMode.None)
            {
                var tenantId = ctx.GetTenantId();
                if (tenantId.GetTenantMode() != TenantMode.None)
                {
                    // 中间件只做"租户上下文解析"（三段式之②），不做成员授权（③）。
                    // 成员授权统一由认证后的 ValidateTenant（TenantAccessPolicy）负责——
                    // 中间件不依赖 ManageProvider.User 的加载时机，消除"新令牌刚签发首请求"的时序抖动。
                    ctx.SetTenant(tenantId);
                }
                else if (HasExplicitTenant(ctx))
                {
                    // 显式提供了租户信息但解析无效（不存在/已禁用），拒绝请求，防止伪造租户绕过数据隔离
                    await WriteError(ctx, 400, -1, "租户不存在或已禁用");
                    return;
                }
                // 无租户标识：不在此拦截，交由认证层 ValidateTenant 处理——
                // 管理员本身不属任何租户、无需租户标识（进管理后台），普通用户缺标识才被拒。
                // 中间件若在此拦截会依赖 ManageProvider.User 加载时机，误拒刚登录的管理员。
            }

            // 1.1 未解析出租户标识时进入"宿主"（TenantId=0）：管理后台与匿名请求可见全部租户数据。
            // 否则未解析到租户标识的请求会停留在无租户上下文，与"进入宿主"语义不一致，也让审计字段无归属。
            if (set.EnableTenant && TenantContext.Current == null) ctx.SetTenant(0);

            // 请求内快照租户信息。TenantContext 是 AsyncLocal，finally 会还原；
            // 外层埋点等中间件在请求结束后只能读 HttpContext.Items。
            if (set.EnableTenant && _tenantContext.Mode != TenantMode.None)
            {
                ctx.Items["TenantId"] = _tenantContext.TenantId;
                var tenant = _tenantContext.Tenant;
                if (tenant != null) ctx.Items["TenantName"] = tenant.Name;
            }

            // 2. 显式开启过滤作用域。租户过滤与数据权限过滤只在 Web 请求边界生效，
            // 后台任务/服务默认不进入作用域，全量可见；需要按租户处理时显式 FilterScope.EnterTenant。
            // 这里租户身份已由上一步写入上下文，只用 EnterTenantFilter 打开开关，避免重复覆盖身份；
            // 数据权限统一由接口层控制器特性（DataPermissionAttribute）执行，实体层以系统身份运行。
            using var tenantScope = FilterScope.EnterTenantFilter();
            using var dataScope = FilterScope.EnterDataScope(CreateHostScope(ManageProvider.User));

            await _next.Invoke(ctx);
        }
        finally
        {
            // 无条件恢复租户上下文（无论本请求是否设置过），防止 AsyncLocal 值泄漏到下一个请求/后台任务。
            // 作用域由 using 自动还原；这里再兜底一次，避免异常路径遗留
            TenantContext.Current = oldTenant;
        }
    }

    /// <summary>创建宿主数据权限上下文。魔方宿主中实体层以系统身份运行，不参与行级数据过滤</summary>
    /// <remarks>
    /// 返回系统态上下文（<see cref="DataScopes.全部"/>），使 XCode 数据权限拦截器在魔方宿主内休眠；
    /// 同时保留用户编号与部门编号，供实体拦截器在新增数据时自动填充审计字段。
    /// 行级数据权限统一由接口层控制器特性（DataPermissionAttribute）经查询管道显式执行。
    /// </remarks>
    /// <param name="user">当前登录用户，可为空</param>
    /// <returns>宿主数据权限上下文</returns>
    public static DataScopeContext CreateHostScope(IUser user) => new()
    {
        UserId = user?.Id ?? 0,
        DepartmentId = user?.DepartmentId ?? 0,
        DataScope = DataScopes.全部,
    };

    /// <summary>是否显式提供了有效的租户标识（请求头/Cookie/查询串）</summary>
    /// <param name="ctx">HTTP上下文</param>
    /// <returns>带了租户标识但解析不到有效租户时返回 true，用于以 400 拒绝而不是静默忽略</returns>
    /// <remarks>
    /// 查询串 tenantId 必须参与判定：<see cref="GetTenantId"/> 会读它，若这里不算，
    /// 一个伪造/已停用的 ?tenantId= 会被 GetTenantId 返回 -1 后静默走"无租户标识"分支，
    /// 既没有按文档拒绝，也让调用方误以为租户已生效。
    /// 但列表搜索区也用同名参数做筛选，所以这里只认"看起来像租户编号"的值（正整数）：
    /// 搜关键词时传 tenantId=abc 这类赋值不触发拒绝，避免把搜索误判成伪造租户。
    /// </remarks>
    private static Boolean HasExplicitTenant(HttpContext ctx)
    {
        if (!ctx.Request.Headers["X-Tenant"].ToString().IsNullOrEmpty()) return true;
        if (!ctx.Request.Headers["X-Tenant-Id"].ToString().IsNullOrEmpty()) return true;
        if (!ctx.Request.Cookies[$"TenantId-{SysConfig.Current.Name}"].IsNullOrEmpty()) return true;

        var query = ctx.Request.Query["tenantId"].ToString();
        return !query.IsNullOrEmpty() && query.Trim().ToInt(-1) >= 0;
    }

    /// <summary>以统一 ApiResponse JSON 形式写出租户错误，避免纯文本与前端 unwrap 契约不一致（P1-3）</summary>
    private static async Task WriteError(HttpContext ctx, Int32 statusCode, Int32 code, String message)
    {
        ctx.Response.StatusCode = statusCode;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        var json = JsonSerializer.Serialize(new
        {
            code,
            message,
            data = (Object)null,
            traceId = (String)null,
            fieldErrors = (Object)null,
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        await ctx.Response.WriteAsync(json);
    }
}
