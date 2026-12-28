using NewLife.Cube.Entity;
using Xunit;

namespace NewLife.Cube.Tests.Services;

/// <summary>敏感日志写入开关测试。该组测试修改进程级 CubeSetting，归入 TenantAuth 串行集合</summary>
[Collection("TenantAuth")]
public class SensitiveLogSettingsTests
{
    [Fact(DisplayName = "敏感日志开关_默认关闭")]
    public void RecordSensitiveData_DefaultOff()
    {
        Assert.False(new CubeSetting().RecordSensitiveData);
    }

    [Fact(DisplayName = "OAuth日志_访问令牌与刷新令牌按敏感日志开关写入")]
    public void OAuthLog_SetTokens_RespectsSetting()
    {
        var set = CubeSetting.Current;
        var old = set.RecordSensitiveData;
        try
        {
            var log = new OAuthLog();

            set.RecordSensitiveData = false;
            log.SetTokens("access-token", "refresh-token");
            Assert.Null(log.AccessToken);
            Assert.Null(log.RefreshToken);

            set.RecordSensitiveData = true;
            log.SetTokens("access-token", "refresh-token");
            Assert.Equal("access-token", log.AccessToken);
            Assert.Equal("refresh-token", log.RefreshToken);
        }
        finally
        {
            set.RecordSensitiveData = old;
        }
    }
}
