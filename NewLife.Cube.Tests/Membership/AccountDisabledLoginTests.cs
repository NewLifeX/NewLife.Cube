using System;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Models;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>
/// 账号禁用时各登录入口必须返回明确「用户已禁用」文案，不能吞成笼统密码错误或误报未激活。
/// </summary>
[Collection("TenantAuth")]
public class AccountDisabledLoginTests
{
    private readonly TenantAuthFixture _fx;

    public AccountDisabledLoginTests(TenantAuthFixture fixture) => _fx = fixture;

    /// <summary>已验证过联系方式的启用账号被停用后，密码登录应提示已禁用，而非未激活</summary>
    [Fact(DisplayName = "密码登录：已禁用账号返回「用户已禁用」，不提示未激活")]
    public void PasswordLogin_DisabledUser_ReturnsDisabledMessage()
    {
        var user = _fx.BoundUser;
        var prevEnable = user.Enable;
        var prevMail = user.MailVerified;
        var prevMobile = user.MobileVerified;
        var prevRequireMail = CubeSetting.Current.RequireMailVerify;
        var prevRequireMobile = CubeSetting.Current.RequireMobileVerify;
        try
        {
            // 模拟管理员停用：联系方式已验证，排除「注册待激活」分支
            user.Enable = false;
            user.MailVerified = true;
            user.Update();
            CubeSetting.Current.RequireMailVerify = false;
            CubeSetting.Current.RequireMobileVerify = false;

            var ctx = _fx.CreateContext();
            var model = new LoginModel { Username = user.Name, Password = TenantAuthFixture.Password };
            var result = _fx.UserService.Login(model, ctx);

            Assert.False(result.IsSuccess);
            Assert.True(result.AccountDisabled);
            Assert.Contains("禁用", result.Message);
            Assert.DoesNotContain("未激活", result.Message);
        }
        finally
        {
            user.Enable = prevEnable;
            user.MailVerified = prevMail;
            user.MobileVerified = prevMobile;
            user.Update();
            CubeSetting.Current.RequireMailVerify = prevRequireMail;
            CubeSetting.Current.RequireMobileVerify = prevRequireMobile;
        }
    }

    /// <summary>开启邮箱/手机验证且联系方式均未验证时，Enable=false 仍按待激活提示</summary>
    [Fact(DisplayName = "密码登录：待激活账号仍提示未激活（可重发激活）")]
    public void PasswordLogin_PendingActivation_ReturnsNotActivatedMessage()
    {
        var user = _fx.LegacyUser2;
        var prevEnable = user.Enable;
        var prevMail = user.MailVerified;
        var prevMobile = user.MobileVerified;
        var prevRequireMail = CubeSetting.Current.RequireMailVerify;
        var prevRequireMobile = CubeSetting.Current.RequireMobileVerify;
        try
        {
            user.Enable = false;
            user.MailVerified = false;
            user.MobileVerified = false;
            user.Update();
            CubeSetting.Current.RequireMailVerify = true;
            CubeSetting.Current.RequireMobileVerify = false;

            var ctx = _fx.CreateContext();
            var model = new LoginModel { Username = user.Name, Password = TenantAuthFixture.Password };
            var result = _fx.UserService.Login(model, ctx);

            Assert.False(result.IsSuccess);
            Assert.False(result.AccountDisabled);
            Assert.Contains("未激活", result.Message);
        }
        finally
        {
            user.Enable = prevEnable;
            user.MailVerified = prevMail;
            user.MobileVerified = prevMobile;
            user.Update();
            CubeSetting.Current.RequireMailVerify = prevRequireMail;
            CubeSetting.Current.RequireMobileVerify = prevRequireMobile;
        }
    }
}
