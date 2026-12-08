using System;
using System.Collections.Generic;
using NewLife.Cube;
using NewLife.Cube.Entity;
using NewLife.Cube.Tests.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>列表分享范围：查询条件保留，登录令牌不进入链接</summary>
public class ListShareUrlTests
{
    [Fact(DisplayName = "分享范围保留查询条件并丢弃凭据")]
    public void BuildScopeUrl_DropsCredentials()
    {
        var query = new Dictionary<String, String>
        {
            ["q"] = "泵",
            ["token"] = "jwt",
            ["access_token"] = "abc",
            ["share"] = "old",
            ["_query"] = "hidden",
            ["Name"] = "",
        };

        var scope = ListShare.BuildScopeUrl("Admin", "User", query);

        Assert.Equal("/Admin/User?q=" + Uri.EscapeDataString("泵"), scope);
        Assert.DoesNotContain("jwt", scope);
        Assert.DoesNotContain("token", scope, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "分享页面链接带 token 参数且能被范围校验接住")]
    public void BuildPageLink_MatchesSameController()
    {
        var link = ListShare.BuildPageLink("/Admin/User?q=abc", "tok en");
        Assert.StartsWith("/Admin/User?q=abc&token=", link);
        Assert.Contains(Uri.EscapeDataString("tok en"), link);
        Assert.True(ListShare.Matches(link, "Admin", "User"));
        Assert.False(ListShare.Matches(link, "Admin", "Role"));

        var query = ListShare.ParseQuery(link);
        Assert.Equal("abc", query["q"]);
        Assert.False(query.ContainsKey("token"));
    }

    [Fact(DisplayName = "分享范围记录租户，但租户不进入列表筛选")]
    public void AppendTenant_IsNotAListFilter()
    {
        var scope = ListShare.AppendTenant("/Admin/User?q=abc", 5);
        Assert.Contains("shareTenant=5", scope);
        Assert.True(ListShare.TryReadTenant(scope, out var tenantId));
        Assert.Equal(5, tenantId);

        var query = ListShare.ParseQuery(scope);
        Assert.Equal("abc", query["q"]);
        Assert.False(query.ContainsKey("shareTenant"));
        Assert.False(ListShare.TryReadTenant("/Admin/User?q=abc", out _));
    }

    [Fact(DisplayName = "分享链接不带租户标记，租户只留在令牌里")]
    public void BuildPageLink_DropsTenant()
    {
        var scope = ListShare.AppendTenant("/Admin/User?q=abc", 5);
        Assert.True(ListShare.TryReadTenant(scope, out var tenantId));
        Assert.Equal(5, tenantId);

        var link = ListShare.BuildPageLink(scope, "tok");
        Assert.Equal("/Admin/User?q=abc&token=tok", link);
        Assert.DoesNotContain("shareTenant", link);

        var bare = ListShare.BuildPageLink(ListShare.AppendTenant("/Admin/UserStat", 0), "tok");
        Assert.Equal("/Admin/UserStat?token=tok", bare);
    }

    [Fact(DisplayName = "没有租户上下文时不能把 0 当成管理后台锁进去")]
    public void TryFreezeTenant_RequiresKnownTenant()
    {
        Assert.True(ListShare.TryFreezeTenant(true, 5, out var tenantId));
        Assert.Equal(5, tenantId);
        Assert.True(ListShare.TryFreezeTenant(true, 0, out tenantId));
        Assert.Equal(0, tenantId);
        Assert.False(ListShare.TryFreezeTenant(false, 0, out _));
        Assert.False(ListShare.TryFreezeTenant(false, -1, out _));
        Assert.False(ListShare.TryFreezeTenant(true, -1, out _));
    }

    [Fact(DisplayName = "空地址的登录令牌不是分享令牌")]
    public void IsShareToken_RejectsLoginToken()
    {
        Assert.False(ListShare.IsShareToken(null!));
        Assert.False(ListShare.IsShareToken(new UserToken { Url = "" }));
        Assert.True(ListShare.IsShareToken(new UserToken { Url = "/Admin/User?q=abc" }));
    }
}

/// <summary>分享令牌的创建与撤销。依赖会员库里的 UserToken 表</summary>
[Collection("TenantAuth")]
public class ListShareTokenTests
{
    readonly TenantAuthFixture _fx;

    public ListShareTokenTests(TenantAuthFixture fixture) => _fx = fixture;

    [Fact(DisplayName = "同一范围复用令牌，撤销后别人不能再停用它")]
    public void UpsertAndRevoke_OnlyOwnToken()
    {
        var owner = _fx.AdminUser;

        var first = ListShare.Upsert(owner.Id, "/Admin/User?q=share-test", 60);
        var second = ListShare.Upsert(owner.Id, "/Admin/User?q=share-test", 60);
        Assert.Equal(first.Id, second.Id);
        Assert.True(second.Enable);
        Assert.DoesNotContain("token=", second.Url, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("share=", second.Url, StringComparison.OrdinalIgnoreCase);

        Assert.True(ListShare.Revoke(owner.Id, second.Token));
        var saved = UserToken.FindByToken(second.Token);
        Assert.NotNull(saved);
        Assert.False(saved.Enable);
        Assert.False(ListShare.Revoke(_fx.LegacyUser.Id, second.Token));
    }

    [Fact(DisplayName = "撤销分享不会停用没有页面地址的登录令牌")]
    public void Revoke_LeavesLoginTokenEnabled()
    {
        var owner = _fx.AdminUser;
        var login = new UserToken
        {
            UserId = owner.Id,
            Token = "login-" + Guid.NewGuid().ToString("N"),
            Enable = true,
            Expire = DateTime.Now.AddDays(1),
        };
        login.Insert();

        Assert.False(ListShare.Revoke(owner.Id, login.Token));
        Assert.True(UserToken.FindByToken(login.Token)!.Enable);
    }
}
