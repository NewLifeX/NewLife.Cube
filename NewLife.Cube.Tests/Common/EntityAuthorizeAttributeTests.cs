using System;
using System.Reflection;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>实体授权特性构造与权限位测试</summary>
public class EntityAuthorizeAttributeTests
{
    [Fact(DisplayName = "无参构造表示只需登录")]
    public void Default_Means_LoginOnly()
    {
        var attribute = new EntityAuthorizeAttribute();

        Assert.Single(attribute.Permissions);
        Assert.Equal(PermissionFlags.None, attribute.Permissions[0]);
    }

    [Fact(DisplayName = "None 权限位表示只需登录，构造不抛异常")]
    public void None_Is_Valid()
    {
        var attribute = new EntityAuthorizeAttribute(PermissionFlags.None);

        Assert.Equal(PermissionFlags.None, attribute.Permission);
        Assert.Single(attribute.Permissions);
        Assert.Equal(PermissionFlags.None, attribute.Permissions[0]);
    }

    [Fact(DisplayName = "All 权限位为合法的全权限组合，构造不抛异常")]
    public void All_Is_Valid()
    {
        var attribute = new EntityAuthorizeAttribute(PermissionFlags.All);

        Assert.Equal(PermissionFlags.All, attribute.Permission);
        Assert.Single(attribute.Permissions);
        Assert.Equal(PermissionFlags.All, attribute.Permissions[0]);
    }

    [Fact(DisplayName = "多个授权项按或语义完整保存")]
    public void Multiple_Permissions_Are_Kept()
    {
        var attribute = new EntityAuthorizeAttribute(PermissionFlags.Insert, PermissionFlags.Update);

        Assert.Equal(2, attribute.Permissions.Length);
        Assert.Equal(PermissionFlags.Insert, attribute.Permissions[0]);
        Assert.Equal(PermissionFlags.Update, attribute.Permissions[1]);
        Assert.Equal(PermissionFlags.Insert, attribute.Permission);
    }

    [Fact(DisplayName = "空授权项数组视为参数错误")]
    public void Empty_Permissions_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new EntityAuthorizeAttribute([]));
    }

    [Fact(DisplayName = "工作台监控数据只需登录")]
    public void MonitorData_Is_LoginOnly()
    {
        var method = typeof(IndexController).GetMethod(nameof(IndexController.MonitorData));
        Assert.NotNull(method);

        var attribute = method.GetCustomAttribute<EntityAuthorizeAttribute>();
        Assert.NotNull(attribute);
        Assert.Equal([PermissionFlags.None], attribute.Permissions);
    }

    [Theory(DisplayName = "服务器信息辅助接口按 Main 菜单授权")]
    [InlineData(nameof(IndexController.ServerVarList))]
    [InlineData(nameof(IndexController.ProcessList))]
    [InlineData(nameof(IndexController.SessionList))]
    [InlineData(nameof(IndexController.CacheList))]
    [InlineData(nameof(IndexController.AssemblyList))]
    [InlineData(nameof(IndexController.VisualMeta))]
    [InlineData(nameof(IndexController.VisualStats))]
    [InlineData(nameof(IndexController.VisualChart))]
    public void ServerInfoHelpers_BindToMainMenu(String actionName)
    {
        var method = typeof(IndexController).GetMethod(actionName);
        Assert.NotNull(method);

        var attribute = method.GetCustomAttribute<EntityAuthorizeAttribute>();
        Assert.NotNull(attribute);
        Assert.Equal(PermissionFlags.Detail, attribute.Permission);
        Assert.Equal("/Admin/Index/Main", attribute.MenuUrl);
    }
}
