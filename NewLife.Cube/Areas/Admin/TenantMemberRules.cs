using System;
using System.Collections.Generic;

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

    /// <summary>角色超出租户允许范围时的原因。租户没有限制角色时允许任意正整数角色</summary>
    /// <param name="submitted">提交的角色编号，逗号分隔</param>
    /// <param name="allowed">租户 RoleIds。空表示不限制</param>
    /// <returns>拒绝原因；允许时为 null</returns>
    public static String? RoleScopeReason(String? submitted, String? allowed)
    {
        if (!TryReadRoleIds(submitted, out var ids)) return "The role is not allowed for this tenant";

        // 允许列表为空才是不限制。解析失败不能当成空：坏 token 在开头时收集到的编号是空的。
        if (allowed.IsNullOrWhiteSpace()) return null;
        if (!TryReadRoleIds(allowed, out var allowList))
            return ids.Count == 0 ? null : "The role is not allowed for this tenant";
        if (allowList.Count == 0) return null;

        var allow = new HashSet<Int32>(allowList);
        foreach (var id in ids)
        {
            if (!allow.Contains(id)) return "The role is not allowed for this tenant";
        }
        return null;
    }

    /// <summary>租户默认角色名称。新建租户或历史租户角色组为空时，使用这三个全局角色作为可用角色</summary>
    public static readonly String[] DefaultRoleNames = ["普通用户", "高级用户", "租户管理员"];

    /// <summary>解析租户可用角色编号。角色组为空时以默认三角色兜底，保证成员授权下拉与校验口径一致</summary>
    /// <param name="configuredRoleIds">租户 RoleIds 配置</param>
    /// <param name="resolveRole">按名称解析角色编号，未找到返回 0</param>
    /// <returns>可用角色编号；无任何可用角色时返回空列表</returns>
    public static IList<Int32> ResolveAllowedRoleIds(String? configuredRoleIds, Func<String, Int32> resolveRole)
    {
        // 配置有效时以配置为准，不再叠加默认角色，避免管理员收窄范围后又被兜底放大
        if (TryReadRoleIds(configuredRoleIds, out var ids) && ids.Count > 0) return ids;

        var list = new List<Int32>();
        if (resolveRole == null) return list;

        foreach (var name in DefaultRoleNames)
        {
            var id = resolveRole(name);
            if (id > 0 && !list.Contains(id)) list.Add(id);
        }

        return list;
    }

    /// <summary>把角色编号过滤为租户可用的全局角色。历史数据里可能混入租户自有角色，这些不作为租户可用角色</summary>
    /// <param name="roleIds">候选角色编号</param>
    /// <param name="isGlobalRole">判断角色是否属于全局角色（TenantId 为 0）</param>
    /// <returns>只包含全局角色的编号列表</returns>
    public static IList<Int32> FilterGlobalRoles(IEnumerable<Int32> roleIds, Func<Int32, Boolean> isGlobalRole)
    {
        var list = new List<Int32>();
        if (roleIds == null || isGlobalRole == null) return list;

        foreach (var id in roleIds)
        {
            if (id > 0 && isGlobalRole(id) && !list.Contains(id)) list.Add(id);
        }

        return list;
    }

    /// <summary>把提交的角色编号收成逗号分隔的正整数。非法内容返回 null</summary>
    /// <param name="submitted">提交的角色编号</param>
    /// <returns>规范化后的角色组；没有角色时为 null</returns>
    public static String? NormalizeRoleIds(String? submitted)
    {
        if (!TryReadRoleIds(submitted, out var ids) || ids.Count == 0) return null;
        return String.Join(",", ids);
    }

    static Boolean TryReadRoleIds(String? raw, out List<Int32> ids)
    {
        ids = [];
        if (raw.IsNullOrWhiteSpace()) return true;

        foreach (var part in raw.Split([',', '，', ';', '；'], StringSplitOptions.RemoveEmptyEntries))
        {
            var text = part.Trim();
            if (text.Length == 0) continue;
            if (!Int32.TryParse(text, out var id) || id <= 0) return false;
            if (!ids.Contains(id)) ids.Add(id);
        }
        return true;
    }
}
