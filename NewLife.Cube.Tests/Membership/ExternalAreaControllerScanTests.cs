using System;
using System.Linq;
using NewLife.Cube.Areas.Admin;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>覆盖共享区域控制器扫描：独立皮肤程序集中的控制器也要进入菜单。</summary>
public class ExternalAreaControllerScanTests
{
    [Fact(DisplayName = "区域控制器扫描 - 包含外部程序集中的共享区域控制器")]
    public void GetAreaControllerTypes_IncludesExternalAssemblyControllers()
    {
        var nameSpace = typeof(AdminArea).Namespace + ".Controllers";
        var types = MenuHelper.GetAreaControllerTypes(typeof(AdminArea), nameSpace);

        Assert.Contains(typeof(CubeController), types);
        Assert.Contains(typeof(ExternalAreaScanTestController), types);
        Assert.DoesNotContain(types, e => e.Namespace != nameSpace);
        Assert.Equal(types.Count, types.Distinct().Count());
    }
}
