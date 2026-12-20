using System;
using NewLife.Cube.Controllers;
using NewLife.Web;
using Xunit;

namespace NewLife.Cube.Tests.Services;

/// <summary>SSO 前端回跳地址测试：认证片段必须带上自动续期所需的刷新令牌与用户名。</summary>
public class SsoLoginFragmentTests
{
    [Fact(DisplayName = "SSO 前端回跳片段携带刷新令牌与 URL 编码后的用户名")]
    public void AppendFrontEndLoginFragment_WithRefreshToken_AppendsEncodedCredentials()
    {
        var token = new TokenModel
        {
            AccessToken = "access.token",
            RefreshToken = "refresh.token_1",
            ExpireIn = 7200,
        };

        var url = SsoController.AppendFrontEndLoginFragment("https://app.example.com/callback?x=1", token, "stone/team 1");

        Assert.Equal("https://app.example.com/callback?x=1#token=access.token&refresh_token=refresh.token_1&u=stone%2Fteam%201", url);
    }

    [Fact(DisplayName = "SSO 前端回跳没有刷新令牌时只携带访问令牌")]
    public void AppendFrontEndLoginFragment_WithoutRefreshToken_OnlyAppendsAccessToken()
    {
        var token = new TokenModel { AccessToken = "access.token" };

        var url = SsoController.AppendFrontEndLoginFragment("https://app.example.com/", token, "stone");

        Assert.Equal("https://app.example.com/#token=access.token", url);
    }

    [Fact(DisplayName = "SSO 前端回跳没有访问令牌时保持原地址")]
    public void AppendFrontEndLoginFragment_WithoutAccessToken_ReturnsOriginalUrl()
    {
        var url = "https://app.example.com/";

        Assert.Equal(url, SsoController.AppendFrontEndLoginFragment(url, new TokenModel(), "stone"));
        Assert.Equal(url, SsoController.AppendFrontEndLoginFragment(url, null!, "stone"));
        Assert.Equal(url, SsoController.AppendFrontEndLoginFragment(url, null!, null!));
    }
}
