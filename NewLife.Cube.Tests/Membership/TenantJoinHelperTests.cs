using System;
using NewLife.Cube;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>租户成员加入：手机号/邮箱规范化识别与加入模式判定</summary>
public class TenantJoinHelperTests
{
    [Theory]
    [InlineData("user@Example.COM", "user@example.com")]
    [InlineData("  foo@bar.cn  ", "foo@bar.cn")]
    [InlineData("13800138000", "13800138000")]
    [InlineData("+86 138-0013-8000", "8613800138000")]
    [InlineData("(010) 8888 6666", "01088886666")]
    public void Normalize_recognizes_email_and_mobile(String input, String expected)
    {
        Assert.Equal(expected, TenantJoinHelper.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("@nodomain")]
    [InlineData("a@b@c")]
    [InlineData("12a34")]
    public void Normalize_rejects_invalid_input(String input)
    {
        Assert.Null(TenantJoinHelper.Normalize(input));
    }

    [Fact]
    public void IsEmail_distinguishes_key_shape()
    {
        Assert.True(TenantJoinHelper.IsEmail("user@example.com"));
        Assert.False(TenantJoinHelper.IsEmail("13800138000"));
        Assert.False(TenantJoinHelper.IsEmail(null));
    }
}
