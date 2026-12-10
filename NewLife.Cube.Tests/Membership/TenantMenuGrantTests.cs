using System;
using System.Collections.Generic;
using NewLife.Cube;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>租户管理员默认菜单授权：只补缺失权限，不删已有授权，不碰系统管理菜单</summary>
public class TenantMenuGrantTests
{
    [Fact]
    public void Plan_grants_missing_flags_for_default_urls()
    {
        var menus = new List<(Int32, String?)>
        {
            (1, "/Admin/Tenant"),
            (2, "/Admin/Role"),
            (3, "/Admin/Department"),
            (4, "/Admin/TenantUser"),
            (5, "/Admin/User"),
        };

        var plans = TenantMenuGrant.Plan(menus, TenantMenuGrant.DefaultUrls, null);

        Assert.Equal(4, plans.Count);
        Assert.All(plans, e => Assert.Equal(TenantMenuGrant.GrantFlags, e.Flags));
        Assert.DoesNotContain(plans, e => e.MenuId == 5);
    }

    [Fact]
    public void Plan_does_not_duplicate_existing_flags()
    {
        var menus = new List<(Int32, String?)> { (1, "/Admin/Tenant"), (2, "/Admin/Role") };
        var current = new Dictionary<Int32, PermissionFlags>
        {
            [1] = PermissionFlags.Detail | PermissionFlags.Insert | PermissionFlags.Update | PermissionFlags.Delete,
            [2] = PermissionFlags.Detail,
        };

        var plans = TenantMenuGrant.Plan(menus, TenantMenuGrant.DefaultUrls, current);

        Assert.Single(plans);
        Assert.Equal(2, plans[0].MenuId);
        Assert.Equal(PermissionFlags.Insert | PermissionFlags.Update | PermissionFlags.Delete, plans[0].Flags);
    }

    [Fact]
    public void Matches_requires_path_boundary()
    {
        Assert.True(TenantMenuGrant.Matches("/Admin/Tenant", TenantMenuGrant.DefaultUrls));
        Assert.True(TenantMenuGrant.Matches("/Admin/Tenant/Edit", TenantMenuGrant.DefaultUrls));
        Assert.True(TenantMenuGrant.Matches("~/Admin/Role?x=1", TenantMenuGrant.DefaultUrls));
        Assert.False(TenantMenuGrant.Matches("/Admin/TenantUser2", ["/Admin/Tenant"]));
        Assert.False(TenantMenuGrant.Matches("/Admin/User", TenantMenuGrant.DefaultUrls));
        Assert.False(TenantMenuGrant.Matches(null, TenantMenuGrant.DefaultUrls));
    }

    [Fact]
    public void Plan_returns_empty_for_no_menus()
    {
        Assert.Empty(TenantMenuGrant.Plan(null!, TenantMenuGrant.DefaultUrls, null));
        Assert.Empty(TenantMenuGrant.Plan([], TenantMenuGrant.DefaultUrls, null));
    }
}
