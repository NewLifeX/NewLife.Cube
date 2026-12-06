using System;
using System.Text.Json;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Tests.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Services;

/// <summary>个人数据导出只包含指定用户，密码和完整令牌不出现</summary>
[Collection("TenantAuth")]
public class PersonalDataExportTests
{
    readonly TenantAuthFixture _fx;

    public PersonalDataExportTests(TenantAuthFixture fixture) => _fx = fixture;

    [Fact(DisplayName = "导出个人数据不包含密码、完整令牌和其他用户")]
    public void Build_ContainsOnlyThatUser()
    {
        var owner = _fx.AdminUser;
        var other = _fx.LegacyUser;

        var secret = "SECRET-TOKEN-VALUE-123456";
        var token = new UserToken
        {
            UserId = owner.Id,
            Token = secret,
            Enable = true,
            Expire = DateTime.Now.AddHours(1),
        };
        token.Insert();

        var json = JsonSerializer.Serialize(PersonalDataExport.Build(owner));

        Assert.Contains(owner.Name, json);
        Assert.DoesNotContain(other.Name, json);
        Assert.DoesNotContain(secret, json);
        Assert.DoesNotContain(owner.Password ?? "no-password", json);
        Assert.Contains(PersonalDataExport.MaskToken(secret), json);
    }
}
