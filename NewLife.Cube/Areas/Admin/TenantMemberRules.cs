namespace NewLife.Cube.Areas.Admin;

/// <summary>租户成员操作的保护规则。租户管理员与当前用户本人不能被错误移除或停用</summary>
public static class TenantMemberRules
{
    /// <summary>移除成员被拒绝时的原因。允许时返回 null</summary>
    /// <param name="managerId">租户管理员用户编号</param>
    /// <param name="memberUserId">被操作成员的用户编号</param>
    /// <param name="currentUserId">当前登录用户编号</param>
    /// <returns>拒绝原因；允许移除时为 null</returns>
    public static String? RemoveBlockReason(Int32 managerId, Int32 memberUserId, Int32 currentUserId)
    {
        if (managerId > 0 && managerId == memberUserId) return "Cannot remove the tenant administrator";
        if (currentUserId > 0 && currentUserId == memberUserId) return "Cannot remove yourself";
        return null;
    }

    /// <summary>停用成员被拒绝时的原因。允许时返回 null</summary>
    /// <param name="managerId">租户管理员用户编号</param>
    /// <param name="memberUserId">被操作成员的用户编号</param>
    /// <returns>拒绝原因；允许停用时为 null</returns>
    public static String? DisableBlockReason(Int32 managerId, Int32 memberUserId)
    {
        if (managerId > 0 && managerId == memberUserId) return "Cannot disable the tenant administrator";
        return null;
    }

    /// <summary>跨租户操作被拒绝时的原因。平台上下文允许操作任意租户</summary>
    /// <param name="contextTenantId">当前租户上下文。小于等于 0 表示平台管理员</param>
    /// <param name="memberTenantId">成员所属租户</param>
    /// <returns>拒绝原因；允许操作时为 null</returns>
    public static String? CrossTenantReason(Int32 contextTenantId, Int32 memberTenantId)
    {
        if (contextTenantId > 0 && memberTenantId > 0 && memberTenantId != contextTenantId)
            return "No permission to operate members of other tenants";
        return null;
    }
}
