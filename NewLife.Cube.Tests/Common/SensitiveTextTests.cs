using NewLife.Cube;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>服务器信息脱敏</summary>
public class SensitiveTextTests
{
    [Fact(DisplayName = "凭据和机器标识被脱敏，普通字段保持原样")]
    public void Mask_HidesSecretsOnly()
    {
        Assert.Equal("ab****yz", SensitiveText.Mask("Authorization", "abcdefghijkyz"));
        Assert.Equal("****", SensitiveText.Mask("token", "abcd"));
        Assert.Equal("plain", SensitiveText.Mask("Host", "plain"));
        Assert.Equal("", SensitiveText.Mask("Cookie", ""));
    }
}
