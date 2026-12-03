using System.ComponentModel;
using NewLife.Cube;
using Xunit;

namespace XUnitTest;

/// <summary>CubeSetting 多标签配置单元测试</summary>
/// <remarks>
/// 验证 EnableTabs 默认开启且可关闭。ACE 外壳据此决定是否渲染 cube-tabs 与加载 cube-tabs.js；
/// 关闭后完全回到单 iframe 行为。
/// </remarks>
public class CubeSettingTabsTests
{
    [Fact]
    [DisplayName("多标签默认开启")]
    public void EnableTabs_DefaultTrue()
    {
        var set = new CubeSetting();

        Assert.True(set.EnableTabs);
    }

    [Fact]
    [DisplayName("多标签配置可关闭")]
    public void EnableTabs_CanBeDisabled()
    {
        var set = new CubeSetting { EnableTabs = false };

        Assert.False(set.EnableTabs);
    }
}
