using System;
using Microsoft.AspNetCore.Http;
using NewLife.Common;
using NewLife.Cube;
using NewLife.Cube.Entity;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>
/// 滑动续期来源测试：只有令牌确实来自 Cookie 时，TryLogin 才可以续发 Cookie。
/// Bearer 令牌由前端持有，服务端换 Cookie 不能更新它；若误触发并吊销旧令牌，SPA 会立即被踢下线。
/// </summary>
[Collection("TenantAuth")]
public class SlidingRefreshSourceTests
{
    private readonly TenantAuthFixture _fx;

    public SlidingRefreshSourceTests(TenantAuthFixture fixture) => _fx = fixture;

    private static String CookieName => $"token-{SysConfig.Current.Name}";

    [Fact(DisplayName = "Bearer 请求临近过期时不触发 Cookie 滑动续期")]
    public void HeaderTokenNearExpiry_DoesNotRotate()
    {
        var oldCookie = CubeSetting.Current.TokenCookie;
        var oldThreshold = CubeSetting.Current.TokenRefreshThreshold;
        var oldSession = CubeSetting.Current.SessionTimeout;
        var oldTenant = CubeSetting.Current.EnableTenant;
        UserToken? created = null;
        try
        {
            CubeSetting.Current.TokenCookie = true;
            CubeSetting.Current.TokenRefreshThreshold = 900;
            CubeSetting.Current.SessionTimeout = 43200;
            CubeSetting.Current.EnableTenant = false;

            var loginCtx = _fx.CreateContext();
            var tokenModel = loginCtx.IssueLoginToken(_fx.BoundUser, TimeSpan.FromSeconds(60));
            var refreshToken = tokenModel.RefreshToken;
            Assert.False(String.IsNullOrEmpty(refreshToken));
            created = UserToken.FindByToken(refreshToken!);
            Assert.NotNull(created);

            var ctx = _fx.CreateContext();
            ctx.Request.Headers.Authorization = "Bearer " + tokenModel.AccessToken;
            ctx.Request.Headers.Cookie = $"{CookieName}={tokenModel.AccessToken}";

            Assert.Equal(tokenModel.AccessToken, ctx.LoadToken(out var source));
            Assert.Equal("Header", source);

            var user = _fx.Provider.TryLogin(ctx);

            Assert.NotNull(user);
            Assert.Equal(_fx.BoundUser.Id, user.Id);
            Assert.True(UserToken.FindByIdNoCache(created.Id).Enable, "Bearer 来源不得吊销当前访问令牌");
            Assert.Null(ctx.Items["jwtToken"]);
            Assert.True(String.IsNullOrEmpty(ctx.Response.Headers.SetCookie.ToString()));
        }
        finally
        {
            if (created != null && UserToken.FindById(created.Id) != null) created.Delete();
            CubeSetting.Current.TokenCookie = oldCookie;
            CubeSetting.Current.TokenRefreshThreshold = oldThreshold;
            CubeSetting.Current.SessionTimeout = oldSession;
            CubeSetting.Current.EnableTenant = oldTenant;
        }
    }

    [Fact(DisplayName = "仅 Cookie 请求临近过期时仍按阈值滑动续期")]
    public void CookieOnlyTokenNearExpiry_Rotates()
    {
        var oldCookie = CubeSetting.Current.TokenCookie;
        var oldThreshold = CubeSetting.Current.TokenRefreshThreshold;
        var oldSession = CubeSetting.Current.SessionTimeout;
        var oldTenant = CubeSetting.Current.EnableTenant;
        Int32 oldId = 0;
        Int32 newId = 0;
        try
        {
            CubeSetting.Current.TokenCookie = true;
            CubeSetting.Current.TokenRefreshThreshold = 900;
            CubeSetting.Current.SessionTimeout = 43200;
            CubeSetting.Current.EnableTenant = false;

            var loginCtx = _fx.CreateContext();
            var tokenModel = loginCtx.IssueLoginToken(_fx.BoundUser, TimeSpan.FromSeconds(60));
            var refreshToken = tokenModel.RefreshToken;
            Assert.False(String.IsNullOrEmpty(refreshToken));
            var oldUt = UserToken.FindByToken(refreshToken!);
            Assert.NotNull(oldUt);
            oldId = oldUt.Id;

            var ctx = _fx.CreateContext();
            ctx.Request.Headers.Cookie = $"{CookieName}={tokenModel.AccessToken}";

            Assert.Equal(tokenModel.AccessToken, ctx.LoadToken(out var source));
            Assert.Equal("Cookie", source);

            var user = _fx.Provider.TryLogin(ctx);

            Assert.NotNull(user);
            var newToken = ctx.Items["jwtToken"] as String;
            Assert.False(String.IsNullOrEmpty(newToken));
            Assert.NotEqual(tokenModel.AccessToken, newToken);
            Assert.Contains(CookieName + "=", ctx.Response.Headers.SetCookie.ToString());

            var jwt = ManagerProviderHelper.GetJwt();
            Assert.True(jwt.TryDecode(newToken, out _));
            newId = jwt.Id.ToInt();
            Assert.NotEqual(oldId, newId);
            Assert.NotNull(UserToken.FindByIdNoCache(newId));
        }
        finally
        {
            foreach (var id in new[] { oldId, newId })
            {
                if (id > 0)
                {
                    var ut = UserToken.FindById(id);
                    if (ut != null) ut.Delete();
                }
            }
            CubeSetting.Current.TokenCookie = oldCookie;
            CubeSetting.Current.TokenRefreshThreshold = oldThreshold;
            CubeSetting.Current.SessionTimeout = oldSession;
            CubeSetting.Current.EnableTenant = oldTenant;
        }
    }
}
