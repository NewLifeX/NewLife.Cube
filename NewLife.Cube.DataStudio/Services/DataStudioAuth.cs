using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊当前用户与角色辅助</summary>
public static class DataStudioAuth
{
    /// <summary>获取用户角色集合</summary>
    /// <param name="user">用户</param>
    /// <returns>角色列表</returns>
    public static IList<IRole> GetRoles(IManageUser? user)
    {
        if (user is not IUser u) return [];

        var ids = new HashSet<Int32>();
        if (user is User account)
        {
            // 用户实体按当前租户上下文解析角色组（进入租户后以租户关系角色组替代自有角色组）
            foreach (var id in account.GetRoleIds()) ids.Add(id);
        }
        else
        {
            if (u.RoleId > 0) ids.Add(u.RoleId);
            if (!u.RoleIds.IsNullOrEmpty())
            {
                foreach (var part in u.RoleIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (Int32.TryParse(part, out var id) && id > 0) ids.Add(id);
                }
            }
        }

        return Role.FindAllWithCache().Where(e => ids.Contains(e.Id)).Cast<IRole>().ToList();
    }

    /// <summary>是否允许查看敏感字段</summary>
    /// <param name="user">用户</param>
    /// <returns>是否有权查看明文</returns>
    public static Boolean CanViewSensitive(IManageUser? user) => GetRoles(user).Any(e => e.ViewSensitive);

    /// <summary>是否系统管理员角色</summary>
    /// <param name="user">用户</param>
    /// <returns>是否系统管理员</returns>
    public static Boolean IsSystemAdmin(IManageUser? user) => GetRoles(user).Any(e => e.IsSystem);

    /// <summary>判断用户是否拥有指定资源菜单的权限位</summary>
    /// <param name="user">用户</param>
    /// <param name="menu">资源菜单</param>
    /// <param name="flag">权限位</param>
    /// <returns>是否有权限</returns>
    public static Boolean Has(IManageUser? user, IMenu? menu, PermissionFlags flag)
    {
        if (user == null || menu == null) return false;

        var roles = GetRoles(user);
        if (roles.Count == 0) return false;

        // 直接按角色权限字典判断。菜单实体缓存中的 Permissions 可能尚未从 Permission 字段展开，
        // 而角色权限本身就是按菜单编号存储的，两者等价且更稳健
        return roles.Any(e => e.Has(menu.Id, flag));
    }

    /// <summary>要求用户拥有指定资源菜单的权限位，否则抛出 403</summary>
    /// <param name="user">用户</param>
    /// <param name="menu">资源菜单</param>
    /// <param name="flag">权限位</param>
    public static void Demand(IManageUser? user, IMenu? menu, PermissionFlags flag)
    {
        if (!Has(user, menu, flag))
            throw new ApiException(403, String.Format("User [{0}] has no {1} permission.", user?.Name, flag));
    }
}
