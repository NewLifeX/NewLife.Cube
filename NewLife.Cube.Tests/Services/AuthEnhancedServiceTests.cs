using System;
using NewLife.Cube.Services;
using NewLife.Cube.Tests.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Services;

/// <summary>增强认证服务测试：验证码重置密码等（API版/用户中心能力）</summary>
public class AuthEnhancedServiceTests
{
    private readonly AuthEnhancedService _svc;
    private readonly TestCacheProvider _provider;
    private NewLife.Caching.ICache _cache => _provider.Cache;

    public AuthEnhancedServiceTests()
    {
        var provider = new TestCacheProvider();
        _provider = provider;
        var userService = new UserService(new PasswordService(), provider, null!, null!, null!, new TenantContextService(), null!);
        var verifyCode = new VerifyCodeService(null!, null!, provider, null!, userService, new TenantContextService());
        var accountActivate = new AccountActivateService(userService, verifyCode, provider, null!);
        _svc = new AuthEnhancedService(userService, verifyCode, provider, new PasswordService(), null!, new TenantContextService(), accountActivate);
    }

    [Fact(DisplayName = "ResetPassword：challengeId 无效（过期/伪造）时返回明确错误，不把密文当明文新密码")]
    public void ResetPassword_InvalidChallenge_ReturnsExplicitError()
    {
        var result = _svc.ResetPassword(
            "13800138000",          // account
            "123456",               // code
            "NewPass123",           // newPassword（假设为密文）
            "NewPass123",           // confirmPassword
            "expired-challenge-id", // challengeId 无效（缓存中不存在）
            "127.0.0.1");

        Assert.False(result.IsSuccess);
        Assert.Equal("登录挑战已过期或无效，请重新获取公钥后重试", result.Message);
    }
    [Fact(DisplayName = "DecryptChangePassword：未携带挑战时原样返回，兼容旧客户端明文")]
    public void DecryptChangePassword_NoChallenge_ReturnsPlain()
    {
        var result = _svc.DecryptChangePassword(null, "OldPass1!", "NewPass1!", "NewPass1!");

        Assert.True(result.IsSuccess);
        Assert.Equal("OldPass1!", result.Data.Item1);
        Assert.Equal("NewPass1!", result.Data.Item2);
        Assert.Equal("NewPass1!", result.Data.Item3);
    }

    [Fact(DisplayName = "DecryptChangePassword：挑战无效时明确报错，禁止把密文当明文落库")]
    public void DecryptChangePassword_InvalidChallenge_ReturnsExplicitError()
    {
        var result = _svc.DecryptChangePassword("expired-challenge-id", "OldPass1!", "NewPass1!", "NewPass1!");

        Assert.False(result.IsSuccess);
        Assert.Equal("登录挑战已过期或无效，请重新获取公钥后重试", result.Message);
    }

    [Fact(DisplayName = "DecryptChangePassword：SSO 登录可省略旧密码")]
    public void DecryptChangePassword_NoOldPassword_Allowed()
    {
        var result = _svc.DecryptChangePassword(null, null, "NewPass1!", "NewPass1!");

        Assert.True(result.IsSuccess);
        Assert.Null(result.Data.Item1);
        Assert.Equal("NewPass1!", result.Data.Item2);
    }
    [Fact(DisplayName = "DecryptChangePassword：合法挑战下三个字段都能解出原文（改密不生效的根因回归）")]
    public void DecryptChangePassword_ValidChallenge_DecryptsAllFields()
    {
        // GetPublicKey 把 (公钥XML, 私钥XML) 存进缓存，这里复现同一结构
        var ks = NewLife.Security.RSAHelper.GenerateKey();
        var challengeId = Guid.NewGuid().ToString("N");
        _cache.Set(challengeId, Tuple.Create(ks[1], ks[0]), 300);

        var pub = System.Security.Cryptography.RSA.Create();
        pub.FromXmlString(ks[1]);
        String Enc(String text) => Convert.ToBase64String(pub.Encrypt(
            System.Text.Encoding.UTF8.GetBytes(text),
            System.Security.Cryptography.RSAEncryptionPadding.OaepSHA256));

        var result = _svc.DecryptChangePassword(challengeId, Enc("OldPass1!"), Enc("NewPass1!"), Enc("NewPass1!"));

        Assert.True(result.IsSuccess);
        Assert.Equal("OldPass1!", result.Data.Item1);
        Assert.Equal("NewPass1!", result.Data.Item2);
        Assert.Equal("NewPass1!", result.Data.Item3);

        // 挑战一次性使用，解完即失效，防止重放
        Assert.Null(_cache.Get<Tuple<String, String>>(challengeId));
    }
}