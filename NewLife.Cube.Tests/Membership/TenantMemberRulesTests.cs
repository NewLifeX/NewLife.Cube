using System;
using System.Collections.Generic;
using NewLife.Cube.Areas.Admin;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>租户成员保护规则：管理员与本人不能被移除，管理员不能被停用</summary>
public class TenantMemberRulesTests
{
    [Fact]
    public void Remove_blocks_administrator_and_self()
    {
        Assert.Equal("Cannot remove the tenant administrator", TenantMemberRules.RemoveBlockReason(7, 7, 3));
        Assert.Equal("Cannot remove yourself", TenantMemberRules.RemoveBlockReason(7, 3, 3));
        Assert.Null(TenantMemberRules.RemoveBlockReason(7, 9, 3));
    }

    [Fact]
    public void Disable_blocks_only_administrator()
    {
        Assert.Equal("Cannot disable the tenant administrator", TenantMemberRules.DisableBlockReason(7, 7));
        Assert.Null(TenantMemberRules.DisableBlockReason(7, 9));
        Assert.Null(TenantMemberRules.DisableBlockReason(0, 7));
    }

    [Fact]
    public void Cross_tenant_blocks_only_a_different_tenant_context()
    {
        Assert.Equal("No permission to operate members of other tenants", TenantMemberRules.CrossTenantReason(3, 8));
        Assert.Null(TenantMemberRules.CrossTenantReason(3, 3));
        Assert.Null(TenantMemberRules.CrossTenantReason(0, 8));
    }

    [Fact]
    public void Role_scope_rejects_roles_outside_the_tenant_allow_list()
    {
        Assert.Equal("The role is not allowed for this tenant", TenantMemberRules.RoleScopeReason("2,9", "2"));
        Assert.Equal("The role is not allowed for this tenant", TenantMemberRules.RoleScopeReason("2,abc", "2"));
        Assert.Null(TenantMemberRules.RoleScopeReason("2", "2，4"));
        Assert.Null(TenantMemberRules.RoleScopeReason("9", ""));
        Assert.Equal("The role is not allowed for this tenant", TenantMemberRules.RoleScopeReason("9", "abc"));
        Assert.Equal("The role is not allowed for this tenant", TenantMemberRules.RoleScopeReason("2", "0,2"));
        Assert.Equal("The role is not allowed for this tenant", TenantMemberRules.RoleScopeReason("2", "abc,2"));
        Assert.Null(TenantMemberRules.RoleScopeReason("", "abc"));
        Assert.Equal("2,4", TenantMemberRules.NormalizeRoleIds("2, 4,2"));
        Assert.Null(TenantMemberRules.NormalizeRoleIds(""));
    }

    [Fact]
    public void Allowed_roles_fall_back_to_default_trio_when_tenant_has_none()
    {
        // 普通用户=3、高级用户=2、租户管理员=8，按 DefaultRoleNames 顺序返回
        var map = new Dictionary<String, Int32> { ["普通用户"] = 3, ["高级用户"] = 2, ["租户管理员"] = 8 };
        var ids = TenantMemberRules.ResolveAllowedRoleIds(null, name => map.TryGetValue(name, out var id) ? id : 0);

        Assert.Equal([3, 2, 8], ids);

        // 空白字符串同样视为未配置
        Assert.Equal([3, 2, 8], TenantMemberRules.ResolveAllowedRoleIds("  ", name => map[name]));
    }

    [Fact]
    public void Allowed_roles_keep_configured_scope_instead_of_falling_back()
    {
        // 管理员收窄到单一角色后，不能再被默认三角色兜底放大
        var ids = TenantMemberRules.ResolveAllowedRoleIds("3,4", _ => 0);

        Assert.Equal([3, 4], ids);
    }

    [Fact]
    public void Allowed_roles_skip_unresolvable_default_roles()
    {
        // 角色不存在时跳过，不抛错；结果为空则说明该租户没有任何可用角色
        var ids = TenantMemberRules.ResolveAllowedRoleIds("", name => name == "高级用户" ? 2 : 0);

        Assert.Equal([2], ids);
        Assert.Empty(TenantMemberRules.ResolveAllowedRoleIds(null, _ => 0));
    }

    [Fact]
    public void Saving_a_tenant_without_roles_persists_the_default_trio()
    {
        // 保存时用解析结果回写 RoleIds，历史空值租户因此获得默认三角色
        var map = new Dictionary<String, Int32> { ["普通用户"] = 3, ["高级用户"] = 2, ["租户管理员"] = 8 };
        Int32 Resolve(String name) => map.TryGetValue(name, out var id) ? id : 0;

        Assert.Equal("3,2,8", String.Join(",", TenantMemberRules.ResolveAllowedRoleIds(null, Resolve)));
        Assert.Equal("4", String.Join(",", TenantMemberRules.ResolveAllowedRoleIds("4", Resolve)));
    }

    [Fact]
    public void Global_role_filter_drops_tenant_owned_roles()
    {
        // 历史租户 RoleIds 里混入了租户自有角色(9/10)时，只能在全局角色(2/3/8)里选
        var globals = new HashSet<Int32> { 2, 3, 8 };
        var ids = TenantMemberRules.FilterGlobalRoles([9, 10, 3, 2], id => globals.Contains(id));

        Assert.Equal([3, 2], ids);
        Assert.Empty(TenantMemberRules.FilterGlobalRoles(null!, id => true));
    }
}
