using System;
using NewLife.Cube.WebMiddleware;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>过滤作用域单元测试。租户/数据权限过滤只在显式作用域内生效，后台任务默认不过滤</summary>
public class FilterScopeTests
{
    [Fact(DisplayName = "默认_未进入作用域_两种过滤均不生效")]
    public void Default_NoScope_AllInactive()
    {
        Assert.False(FilterScope.IsAnyActive);
        Assert.False(FilterScope.IsTenantActive);
        Assert.False(FilterScope.IsDataScopeActive);
    }

    [Fact(DisplayName = "进入租户作用域_仅租户过滤生效_退出后恢复")]
    public void EnterTenant_OnlyTenantActive_Released()
    {
        using (FilterScope.EnterTenant(7))
        {
            Assert.True(FilterScope.IsTenantActive);
            Assert.False(FilterScope.IsDataScopeActive);
            Assert.Equal(7, TenantContext.CurrentId);
        }

        Assert.False(FilterScope.IsTenantActive);
    }

    [Fact(DisplayName = "嵌套作用域_合并种类_逐层释放后恢复")]
    public void Nested_MergesKinds_RestoresOnRelease()
    {
        using (FilterScope.EnterTenant(7))
        {
            using (FilterScope.EnterDataScope(new DataScopeContext { UserId = 1, DataScope = DataScopes.仅本人 }))
            {
                Assert.True(FilterScope.IsTenantActive);
                Assert.True(FilterScope.IsDataScopeActive);
                Assert.Equal(7, TenantContext.CurrentId);
                Assert.Equal(1, DataScopeContext.Current!.UserId);
            }

            Assert.True(FilterScope.IsTenantActive);
            Assert.False(FilterScope.IsDataScopeActive);
        }

        Assert.False(FilterScope.IsAnyActive);
    }

    [Fact(DisplayName = "进入全部作用域_并切换身份_退出后恢复")]
    public void EnterAll_SwitchesIdentity_AndRestores()
    {
        using (FilterScope.EnterAll(7, new DataScopeContext { DataScope = DataScopes.全部 }))
        {
            Assert.True(FilterScope.IsTenantActive);
            Assert.True(FilterScope.IsDataScopeActive);
            Assert.Equal(7, TenantContext.CurrentId);
        }

        Assert.False(FilterScope.IsAnyActive);
    }

    [Fact(DisplayName = "退出作用域_精确关闭_释放后恢复")]
    public void Exit_OnlyTargetKind()
    {
        using var all = FilterScope.EnterAll(7, new DataScopeContext { DataScope = DataScopes.全部 });
        Assert.True(FilterScope.IsTenantActive);

        using (FilterScope.Exit(FilterKinds.Tenant))
        {
            Assert.False(FilterScope.IsTenantActive);
            Assert.True(FilterScope.IsDataScopeActive);
        }

        Assert.True(FilterScope.IsTenantActive);
    }

    [Fact(DisplayName = "零租户_进入宿主_覆盖外层租户后恢复")]
    public void EnterTenant_Zero_IsHostScope()
    {
        using var outer = FilterScope.EnterTenant(41);

        using (FilterScope.EnterTenant(0))
        {
            Assert.Equal(0, TenantContext.CurrentId);
            Assert.True(FilterScope.IsTenantActive);
        }

        Assert.Equal(41, TenantContext.CurrentId);
    }

    [Fact(DisplayName = "只打开租户过滤_沿用已有身份")]
    public void EnterTenantFilter_KeepsIdentity()
    {
        using var outer = FilterScope.EnterTenant(41);

        using (FilterScope.EnterTenantFilter())
        {
            Assert.Equal(41, TenantContext.CurrentId);
            Assert.True(FilterScope.IsTenantActive);
        }
    }

    [Fact(DisplayName = "负数租户_直接报错")]
    public void EnterTenant_Negative_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FilterScope.EnterTenant(-1));

    [Fact(DisplayName = "残留租户上下文_未进入作用域_过滤器仍不生效")]
    public void StaleTenantContext_WithoutScope_NotFiltered()
    {
        var old = TenantContext.Current;
        try
        {
            // 模拟后台线程复用时残留的租户上下文
            TenantContext.Current = new TenantContext { TenantId = 7 };

            Assert.False(FilterScope.IsTenantActive);
        }
        finally
        {
            TenantContext.Current = old;
        }
    }

    [Fact(DisplayName = "探针_描述当前作用域状态")]
    public void Probe_DescribesState()
    {
        var off = FilterScopeProbe.Describe();
        Assert.Contains("Scope=OUT", off);
        Assert.Contains("Tenant=OFF", off);

        using var scope = FilterScope.EnterTenant(7);
        var on = FilterScopeProbe.Describe();
        Assert.Contains("Scope=IN", on);
        Assert.Contains("Tenant=ON(7)", on);
    }
}
