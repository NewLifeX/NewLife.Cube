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
}
