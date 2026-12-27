using System;
using System.ComponentModel;
using System.Linq;
using Microsoft.AspNetCore.Http;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube.Entity;
using NewLife.Web;
using XCode.Membership;
using Xunit;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;

namespace NewLife.Cube.Tests.Membership;

/// <summary>用户令牌生命周期测试：类型、记录有效期、停用后的缓存失效</summary>
[Collection("TenantAuth")]
public class UserTokenLifecycleTests
{
    private const String Password = TenantAuthFixture.Password;
    private const String JwtSecret = "CubeTenantReproTestSecret";

    private readonly TenantAuthFixture _fx;

    /// <summary>实例化</summary>
    /// <param name="fixture">多租户认证夹具</param>
    public UserTokenLifecycleTests(TenantAuthFixture fixture) => _fx = fixture;

    #region 辅助
    private HttpContext Login(User user, Boolean remember)
    {
        var ctx = _fx.CreateContext();
        var rs = _fx.UserService.Login(new LoginModel { Username = user.Name, Password = Password, Remember = remember }, ctx);
        Assert.True(rs.IsSuccess, rs.Message);

        return ctx;
    }

    private static JwtBuilder Decode(HttpContext ctx)
    {
        var token = ctx.Items["jwtToken"] as String;
        Assert.False(token.IsNullOrEmpty());

        var jwt = new JwtBuilder { Algorithm = "HS256", Secret = JwtSecret };
        Assert.True(jwt.TryDecode(token, out var message), message);

        return jwt;
    }

    private sealed class ProbeUserTokenController : UserTokenController
    {
        public Boolean CheckPermission(UserToken entity, DataObjectMethodType type) => ValidPermission(entity, type, false);
    }
    #endregion

    #region 有效期与类型
    [Fact(DisplayName = "令牌生命周期_记住登录的记录有效期覆盖365天访问令牌")]
    public void RememberLogin_RecordExpire_CoversAccessToken()
    {
        var oldExpire = CubeSetting.Current.TokenExpire;
        CubeSetting.Current.TokenExpire = 7200;
        try
        {
            var ctx = Login(_fx.BoundUser, true);
            var jwt = Decode(ctx);
            var token = UserToken.FindByIdNoCache(jwt.Id.ToInt());

            Assert.NotNull(token);
            Assert.Equal(UserTokenTypes.Login, token.TokenType);
            Assert.InRange((token.Expire - DateTime.Now).TotalDays, 364, 366);
            Assert.True(jwt.Expire <= token.Expire.AddSeconds(2));
        }
        finally
        {
            CubeSetting.Current.TokenExpire = oldExpire;
        }
    }

    [Fact(DisplayName = "令牌生命周期_普通登录的记录有效期取刷新令牌7天")]
    public void NormalLogin_RecordExpire_CoversRefreshToken()
    {
        var oldExpire = CubeSetting.Current.TokenExpire;
        CubeSetting.Current.TokenExpire = 7200;
        try
        {
            var ctx = Login(_fx.BoundUser, false);
            var jwt = Decode(ctx);
            var token = UserToken.FindByIdNoCache(jwt.Id.ToInt());

            Assert.NotNull(token);
            Assert.Equal(UserTokenTypes.Login, token.TokenType);
            Assert.InRange((token.Expire - DateTime.Now).TotalDays, 6.9, 7.1);
            Assert.True(jwt.Expire < token.Expire);
        }
        finally
        {
            CubeSetting.Current.TokenExpire = oldExpire;
        }
    }

    [Fact(DisplayName = "令牌生命周期_记录过期后即使JWT未到exp也拒绝访问")]
    public void AccessToken_Rejected_WhenRecordExpired()
    {
        var ctx = Login(_fx.BoundUser, true);
        var jwt = Decode(ctx);
        var token = UserToken.FindByIdNoCache(jwt.Id.ToInt());
        Assert.NotNull(token);
        Assert.True(jwt.Expire > DateTime.Now.AddDays(300));

        // 模拟旧数据：JWT 仍是长期有效，但记录只到短有效期
        token.Expire = DateTime.Now.AddMinutes(-1);
        token.Update();

        using var _ = FilterScope.EnterTenant(0);
        var check = _fx.CreateContext();
        check.Request.Headers["Authorization"] = "Bearer " + (ctx.Items["jwtToken"] as String);
        Assert.Null(_fx.Provider.TryLogin(check));
    }

    [Fact(DisplayName = "令牌生命周期_各签发入口写入来源类型且旧记录保持未知")]
    public void TokenCreation_MarksSourceType()
    {
        var owner = _fx.BoundUser;
        var scope = "/Admin/User?q=token-type-" + Guid.NewGuid().ToString("N");
        var share = ListShare.Upsert(owner.Id, scope, 60);
        Assert.Equal(UserTokenTypes.ListShare, share.TokenType);
        Assert.Equal(UserTokenTypes.ListShare, UserToken.FindByIdNoCache(share.Id).TokenType);
        Assert.True(share.IsShareToken());

        var legacy = new UserToken
        {
            UserId = owner.Id,
            Token = "legacy-" + Guid.NewGuid().ToString("N"),
            Url = scope + "-legacy",
            Enable = true,
            Expire = DateTime.Now.AddHours(1),
        };
        legacy.Insert();
        Assert.Equal(UserTokenTypes.Unknown, legacy.TokenType);
        var upgraded = ListShare.Upsert(owner.Id, legacy.Url, 60);
        Assert.Equal(legacy.Id, upgraded.Id);
        Assert.Equal(UserTokenTypes.ListShare, upgraded.TokenType);

        var attachmentId = 800000 + Random.Shared.Next(100000);
        var link = ViewHelper.GetAttachmentShareUrl(new Attachment { Id = attachmentId, Extension = ".txt" }, owner.Id);
        Assert.Contains("token=", link);
        var attachment = UserToken.FindAllByUserId(owner.Id).FirstOrDefault(e => e.Url == $"attachment:{attachmentId}");
        Assert.NotNull(attachment);
        Assert.Equal(UserTokenTypes.AttachmentShare, attachment.TokenType);
        Assert.False(attachment.IsShareToken());

        _fx.CreateContext();
        _fx.Provider.SetCurrent(_fx.AdminUser);
        var manual = new UserToken();
        Assert.True(new ProbeUserTokenController().CheckPermission(manual, DataObjectMethodType.Insert));
        Assert.Equal(UserTokenTypes.Api, manual.TokenType);
    }
    #endregion

    #region 吊销与缓存
    [Fact(DisplayName = "令牌生命周期_注销停用当前令牌后实体和单对象缓存都从数据库重载")]
    public void Logout_RevokesCurrentToken_AndClearsBothCaches()
    {
        var oldMulti = CubeSetting.Current.EnableMultiDeviceLogin;
        CubeSetting.Current.EnableMultiDeviceLogin = true;
        try
        {
            var ctx = Login(_fx.BoundUser, false);
            var jwt = Decode(ctx);
            var id = jwt.Id.ToInt();
            var token = UserToken.FindByIdNoCache(id);
            Assert.NotNull(token);

            // 分别预热实体缓存与单对象缓存
            var cached = UserToken.FindByToken(token.Token);
            var cachedSingle = UserToken.Meta.SingleCache[id] as UserToken;
            Assert.NotNull(cached);
            Assert.NotNull(cachedSingle);
            Assert.True(cached.Enable);
            Assert.True(cachedSingle.Enable);

            var logout = _fx.CreateContext();
            logout.Request.Headers["Authorization"] = "Bearer " + (ctx.Items["jwtToken"] as String);
            _fx.Provider.SetCurrent(_fx.BoundUser);
            _fx.Provider.Logout();

            var reloaded = UserToken.FindByIdNoCache(id);
            Assert.NotNull(reloaded);
            Assert.False(reloaded.Enable);
            Assert.NotSame(cached, reloaded);

            var reloadedSingle = UserToken.Meta.SingleCache[id] as UserToken;
            Assert.NotNull(reloadedSingle);
            Assert.False(reloadedSingle.Enable);
            Assert.NotSame(cachedSingle, reloadedSingle);
        }
        finally
        {
            CubeSetting.Current.EnableMultiDeviceLogin = oldMulti;
        }
    }
    #endregion
}
