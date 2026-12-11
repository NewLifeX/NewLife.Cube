using System;
using System.Linq;
using System.Reflection;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Areas.Cube.Controllers;
using NewLife.Cube.Membership;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>
/// 租户模式菜单可见性回归测试。
/// 租户上下文（TenantId&gt;0）下，<see cref="MenuHelper.CheckVisible"/> 只放行声明了 <see cref="MenuModes.Tenant"/> 的控制器；
/// 遗漏该声明会让整个页面在租户里 403（表现为「需要无权限权限」），因此这几页必须固定带上 Tenant 模式。
/// </summary>
public class MenuModeTenantTests
{
    /// <summary>取控制器的菜单特性</summary>
    /// <param name="type">控制器类型</param>
    /// <returns>菜单特性；未声明返回 null</returns>
    private static MenuAttribute GetMenu(Type type) => type.GetCustomAttribute<MenuAttribute>();

    [Theory(DisplayName = "列表页在租户模式下可见")]
    [InlineData(typeof(AreaController))]
    [InlineData(typeof(CronJobController))]
    [InlineData(typeof(AppLogController))]
    [InlineData(typeof(UserStatController))]
    [InlineData(typeof(UserController))]
    [InlineData(typeof(LogController))]
    public void Controllers_AreVisibleInTenantMode(Type controllerType)
    {
        var menu = GetMenu(controllerType);
        Assert.NotNull(menu);

        // 租户模式：必须声明 Tenant
        Assert.True(MenuHelper.CheckVisible(controllerType, true), $"{controllerType.Name} 在租户模式下不可见，会在租户里 403");

        // 管理后台：同时保留 Admin，避免进入租户后管理后台反而看不到
        Assert.True(MenuHelper.CheckVisible(controllerType, false), $"{controllerType.Name} 在管理后台不可见");
    }

    [Fact(DisplayName = "未声明 Tenant 模式的控制器在租户模式下返回不可见，证明该断言有效")]
    public void MenuWithoutTenantMode_IsHiddenInTenantMode()
    {
        // MenuAttribute 同时是控制器的元数据，可直接放进 GetCustomAttribute 的探测里构造负例
        var type = typeof(NoTenantModeController);
        var att = GetMenu(type);

        Assert.NotNull(att);
        Assert.False(att!.Mode.Has(MenuModes.Tenant));
        Assert.False(MenuHelper.CheckVisible(type, true));
        Assert.True(MenuHelper.CheckVisible(type, false));
    }

    /// <summary>反例：只声明默认（仅管理后台）模式的控制器</summary>
    [Menu(999, false)]
    private class NoTenantModeController { }
}
