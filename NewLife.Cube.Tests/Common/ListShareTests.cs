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

    [Fact(DisplayName = "分享页面链接带 share 参数且能被范围校验接住")]
    public void BuildPageLink_MatchesSameController()
    {
        var link = ListShare.BuildPageLink("/Admin/User?q=abc", "tok en");
        Assert.StartsWith("/Admin/User?q=abc&share=", link);
        Assert.Contains(Uri.EscapeDataString("tok en"), link);
        Assert.True(ListShare.Matches(link, "Admin", "User"));
        Assert.False(ListShare.Matches(link, "Admin", "Role"));

        var query = ListShare.ParseQuery(link);
        Assert.Equal("abc", query["q"]);
        Assert.False(query.ContainsKey("share"));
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

        Assert.True(ListShare.Revoke(owner.Id, second.Token));
        var saved = UserToken.FindByToken(second.Token);
        Assert.NotNull(saved);
        Assert.False(saved.Enable);
        Assert.False(ListShare.Revoke(_fx.LegacyUser.Id, second.Token));
    }
}
