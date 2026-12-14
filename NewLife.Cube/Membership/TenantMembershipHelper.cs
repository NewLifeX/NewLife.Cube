using NewLife;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Membership;

/// <summary>租户成员关系读取助手。统一放开租户过滤，保证当前用户能看到自己在所有租户下的绑定</summary>
public static class TenantMembershipHelper
{
    /// <summary>读取指定用户的全部租户成员关系。包含停用关系与停用租户，供个人中心展示状态</summary>
    /// <param name="userId">用户编号</param>
    /// <returns>按当前租户、可切换、名称排序的成员关系列表</returns>
    public static IList<TenantMembership> GetMemberships(Int32 userId)
    {
        var list = new List<TenantMembership>();
        if (userId <= 0) return list;

        // TenantUser/Tenant/Role 均实现 ITenantScope；在租户上下文中直接查询会被裁剪成当前租户，
        // 这里显式放开，确保“我的租户”能看到全部绑定。作用域仅限本次读取。
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);

        var current = TenantContext.CurrentId;
        var isSystem = User.FindById(userId)?.Roles?.Any(e => e.IsSystem) == true;
        foreach (var tu in TenantUser.FindAllByUserId(userId, true))
        {
            var tenant = Tenant.FindById(tu.TenantId);
            if (tenant == null) continue;

            var roleNames = tu.Roles?.Select(e => e.Name).Where(e => !e.IsNullOrEmpty()).Join();

            list.Add(new TenantMembership
            {
                TenantId = tu.TenantId,
                Code = tenant.Code,
                Name = tenant.Name,
                Enable = tu.Enable,
                TenantEnable = tenant.Enable,
                RoleNames = roleNames,
                JoinTime = tu.CreateTime,
                IsCurrent = tu.TenantId == current,
                CanSwitch = tenant.Enable && (isSystem || tu.Enable),
            });
        }

        return list
            .OrderByDescending(e => e.IsCurrent)
            .ThenByDescending(e => e.CanSwitch)
            .ThenBy(e => e.Name)
            .ToList();
    }

    /// <summary>读取指定用户可切换的租户。只保留成员与租户均启用的关系</summary>
    /// <param name="userId">用户编号</param>
    /// <returns>可切换租户列表</returns>
    public static IList<TenantMembership> GetSwitchable(Int32 userId) => GetMemberships(userId).Where(e => e.CanSwitch).ToList();
}
