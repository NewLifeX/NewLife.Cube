using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.ViewModels;
using Xunit;

namespace NewLife.Cube.Tests.Controllers;

/// <summary>用户列表搜索字段回归测试</summary>
public class UserControllerSearchTests
{
    private sealed class ProbeUserController() : UserController(null!, null!, null!, null!)
    {
        public FieldCollection GetSearchFields() => OnGetFields(ViewKinds.Search, null!);
    }

    private sealed class ProbeUserTokenController : UserTokenController
    {
        public FieldCollection GetSearchFields() => OnGetFields(ViewKinds.Search, null!);
        public FieldCollection GetListFields() => OnGetFields(ViewKinds.List, null!);
    }

    [Fact(DisplayName = "用户令牌列表_令牌列宽限制在300到360像素")]
    public void UserTokenList_TokenColumn_HasWidthRange()
    {
        RuntimeHelpers.RunClassConstructor(typeof(UserTokenController).TypeHandle);
        var controller = new ProbeUserTokenController();

        var field = Assert.IsType<ListField>(controller.GetListFields().GetField("Token"));

        Assert.Equal(300, field.MinWidth);
        Assert.Equal(360, field.MaxWidth);
    }

    [Fact(DisplayName = "用户列表不再出现自指的用户搜索项，且已登录时保留关键字")]
    public void UserSearch_RemovesSelfUserFilter_AndKeepsKeyword()
    {
        RuntimeHelpers.RunClassConstructor(typeof(UserController).TypeHandle);

        var http = new DefaultHttpContext();
        http.Items["userId"] = 1;
        var controller = new ProbeUserController
        {
            ControllerContext = new ControllerContext { HttpContext = http, RouteData = new RouteData() },
        };

        var fields = controller.GetSearchFields();

        Assert.Null(fields.GetField("UserId"));
        var keyword = Assert.IsType<SearchField>(fields.GetField("Q"));
        Assert.Equal("Q", keyword.Name);
    }

    [Fact(DisplayName = "真实用户关联搜索仍保留用户选择器，且已登录时保留关键字")]
    public void UserRelationSearch_KeepsUserPicker_AndKeyword()
    {
        var http = new DefaultHttpContext();
        http.Items["userId"] = 1;
        var controller = new ProbeUserTokenController
        {
            ControllerContext = new ControllerContext { HttpContext = http, RouteData = new RouteData() },
        };

        var fields = controller.GetSearchFields();

        var user = Assert.IsType<SearchField>(fields.GetField("UserId"));
        Assert.Equal("user", user.ItemType);
        var keyword = Assert.IsType<SearchField>(fields.GetField("Q"));
        Assert.Equal("Q", keyword.Name);
    }
}
