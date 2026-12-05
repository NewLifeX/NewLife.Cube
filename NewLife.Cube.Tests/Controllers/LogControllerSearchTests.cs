using System;
using System.Reflection;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.ViewModels;
using Xunit;

namespace NewLife.Cube.Tests.Controllers;

/// <summary>日志搜索字段契约测试</summary>
public class LogControllerSearchTests
{
    [Fact(DisplayName = "日志搜索：类别/操作为下拉，用户字段走大基数模糊选择")]
    public void SearchFields_ExposeDropdownsAndUserPicker()
    {
        // 字段配置写在控制器静态构造中；反射读取基类静态属性不会触发子类静态构造，先显式执行
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(LogController).TypeHandle);

        var prop = typeof(LogController).GetProperty(
            "SearchFields",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.NotNull(prop);

        var fields = Assert.IsType<FieldCollection>(prop!.GetValue(null));

        var category = Assert.IsType<SearchField>(fields.GetField("Category"));
        Assert.NotNull(category.DataSource);

        var action = Assert.IsType<SearchField>(fields.GetField("Action"));
        Assert.NotNull(action.DataSource);

        var user = Assert.IsType<SearchField>(fields.GetField("UserId"));
        Assert.Equal("user", user.ItemType);
        Assert.Equal("User", user.DisplayName);
        Assert.Equal("user", user.ToDictionary()["itemType"]);

        var keyword = Assert.IsType<SearchField>(fields.GetField("Q"));
        Assert.Equal("Q", keyword.Name);
    }
}
