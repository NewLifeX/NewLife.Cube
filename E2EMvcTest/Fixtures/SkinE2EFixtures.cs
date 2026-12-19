using System;
using System.Threading.Tasks;
using Xunit;

namespace E2EMvcTest.Fixtures;

/// <summary>按皮肤切换一次、整类用例共用，避免每个 Fact 都重启被测站点</summary>
public abstract class SkinE2EFixture : IAsyncLifetime
{
    /// <summary>全局 E2E 夹具</summary>
    protected AppFixture Fixture { get; }

    /// <summary>要测试的皮肤名称</summary>
    public abstract String SkinName { get; }

    /// <summary>实例化皮肤夹具</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    protected SkinE2EFixture(AppFixture fixture) => Fixture = fixture;

    /// <summary>切到目标皮肤并重启站点</summary>
    public async Task InitializeAsync()
    {
        DatabaseHelper.SetSkin(SkinName);
        await Fixture.RestartServerAsync();
    }

    /// <summary>恢复默认皮肤与公共配置，避免污染其它测试类</summary>
    public async Task DisposeAsync()
    {
        DatabaseHelper.ResetTableStyle();
        DatabaseHelper.SetLanguageSwitch(true);
        DatabaseHelper.SetTenantUi(false, false);
        DatabaseHelper.SetSkin("");
        await Fixture.RestartServerAsync();
    }
}

/// <summary>Tabler 皮肤测试夹具</summary>
public sealed class TablerSkinFixture : SkinE2EFixture
{
    /// <summary>实例化夹具</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public TablerSkinFixture(AppFixture fixture) : base(fixture) { }

    /// <summary>目标皮肤</summary>
    public override String SkinName => "Tabler";
}

/// <summary>layui 皮肤测试夹具</summary>
public sealed class LayuiSkinFixture : SkinE2EFixture
{
    /// <summary>实例化夹具</summary>
    /// <param name="fixture">全局 E2E 夹具</param>
    public LayuiSkinFixture(AppFixture fixture) : base(fixture) { }

    /// <summary>目标皮肤</summary>
    public override String SkinName => "layui";
}
