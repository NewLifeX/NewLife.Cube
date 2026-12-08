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

    [Fact(DisplayName = "机器标识与连接串不脱敏：运维排障需要看到原值")]
    public void Mask_KeepsMachineIdentity()
    {
        Assert.Equal("3f2a-9c11", SensitiveText.Mask("machineId", "3f2a-9c11"));
        Assert.Equal("Data Source=.;Database=Membership", SensitiveText.Mask("connectionString", "Data Source=.;Database=Membership"));
    }
}
