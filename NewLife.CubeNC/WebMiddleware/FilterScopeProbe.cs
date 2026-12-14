using XCode.Membership;

namespace NewLife.Cube.WebMiddleware;

/// <summary>过滤作用域探针。用于排查"这次查询为什么没数据/为什么看到了别人的数据"</summary>
/// <remarks>
/// 租户过滤与数据权限过滤只在显式作用域内生效：Web 请求由 <see cref="DataScopeMiddleware"/> 统一进入，
/// 后台任务/服务默认不进入（全量可见）。任意位置调用 <see cref="Describe"/> 可查询当前状态。
/// </remarks>
public static class FilterScopeProbe
{
    /// <summary>描述当前过滤作用域状态，可直接写入日志</summary>
    /// <returns>形如 Scope=IN, Tenant=ON(7), DataScope=ON(仅本人,1) 的文本</returns>
    /// <remarks>
    /// 刻意把"是否在作用域内"与"当前身份是什么"分开输出：
    /// 有租户上下文但没进入作用域时，过滤器不生效，只看 ON/OFF 会误以为正在按租户过滤。
    /// </remarks>
    public static String Describe()
    {
        var tenantId = TenantContext.CurrentId;
        var tenant = FilterScope.IsTenantActive ? $"ON({tenantId})" : $"OFF(ctx={tenantId})";

        var user = DataScopeContext.Current;
        var dataScope = FilterScope.IsDataScopeActive
            ? user == null ? "ON(no-context)" : $"ON({user.DataScope},{user.UserId})"
            : user == null ? "OFF(no-context)" : $"OFF(ctx={user.DataScope},{user.UserId})";

        return $"Scope={(FilterScope.IsAnyActive ? "IN" : "OUT")}, Tenant={tenant}, DataScope={dataScope}";
    }
}
