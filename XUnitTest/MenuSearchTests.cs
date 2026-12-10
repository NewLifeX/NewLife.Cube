using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using NewLife.Cube.Membership;
using NewLife.Cube.ViewModels;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>菜单搜索数据构建测试</summary>
public class MenuSearchTests
{
    #region 辅助

    /// <summary>用固定树结构构造搜索数据</summary>
    private static IList<MenuSearchItem> Build(IList<IMenu> menus, IDictionary<Int32, IList<IMenu>> children, IDictionary<String, String> modules)
    {
        return MenuHelper.BuildSearchMenus(
            menus,
            m => children != null && children.TryGetValue(m.Id, out var list) ? list : [],
            modules,
            url => url.Replace("~/", "/"));
    }

    private static IMenu Menu(Int32 id, String name, String displayName, String url = null, Boolean visible = true, Boolean newWindow = false)
    {
        return new Menu
        {
            Id = id,
            Name = name,
            DisplayName = displayName,
            Url = url,
            Visible = visible,
            NewWindow = newWindow,
        };
    }

    #endregion

    [Fact]
    [DisplayName("菜单图标名映射为 FontAwesome 类名")]
    public void GetFontAwesomeIcon_MapsElementPlusNames()
    {
        Assert.Equal("fa-desktop", MenuHelper.GetFontAwesomeIcon("Monitor"));
        Assert.Equal("fa-user", MenuHelper.GetFontAwesomeIcon("UserFilled"));
        Assert.Equal("fa-tachometer", MenuHelper.GetFontAwesomeIcon("Odometer"));
        Assert.Equal("fa-th-large", MenuHelper.GetFontAwesomeIcon("fa-th-large"));
        Assert.Null(MenuHelper.GetFontAwesomeIcon(null));
        Assert.Equal("fa-circle-o", MenuHelper.GetFontAwesomeIcon("UnknownIcon", "fa-circle-o"));

        // 内置菜单按地址纠正语义：租户不能继续显示人像，角色不能继续显示加号圆圈
        Assert.Equal("fa-building-o", MenuHelper.GetMenuIcon("Avatar", "/Admin/Tenant"));
        Assert.Equal("fa-users", MenuHelper.GetMenuIcon("CirclePlus", "/Admin/Role"));
        Assert.Equal("fa-sitemap", MenuHelper.GetMenuIcon("UserFilled", "~/Admin/Department?x=1"));
    }

    [Fact]
    [DisplayName("声明不参与搜索的菜单（Searchable=false）不出现在搜索中")]
    public void BuildSearchMenus_SkipsNonSearchableMenus()
    {
        Assert.False(MenuHelper.IsSearchable(typeof(NonSearchableTestController).FullName));
        Assert.True(MenuHelper.IsSearchable(typeof(SearchableTestController).FullName));
        Assert.True(MenuHelper.IsSearchable((String)null));

        var admin = Menu(1, "Admin", "系统管理");
        var tenantUser = Menu(2, "TenantUser", "租户关系", "~/Admin/TenantUser", visible: false);
        tenantUser.FullName = typeof(NonSearchableTestController).FullName;
        var user = Menu(3, "User", "用户管理", "~/Admin/User");
        user.FullName = typeof(NewLife.Cube.Areas.Admin.Controllers.UserController).FullName;

        var children = new Dictionary<Int32, IList<IMenu>>
        {
            [1] = [tenantUser, user],
        };

        var list = Build([admin], children, null);

        Assert.DoesNotContain(list, e => e.Id == 2);
        Assert.Contains(list, e => e.Id == 3);
    }

    /// <summary>不参与菜单搜索的控制器。控制器类在本程序集里声明 Searchable=false</summary>
    [NewLife.Cube.Menu(0, false, Searchable = false)]
    private sealed class NonSearchableTestController { }

    /// <summary>参与菜单搜索的控制器（默认）</summary>
    [NewLife.Cube.Menu(0, false)]
    private sealed class SearchableTestController { }

    [Fact]
    [DisplayName("空菜单返回空列表")]
    public void BuildSearchMenus_Empty_ReturnsEmpty()
    {
        Assert.Empty(MenuHelper.BuildSearchMenus(null, null, null, null));
        Assert.Empty(MenuHelper.BuildSearchMenus([], null, null, null));
    }

    [Fact]
    [DisplayName("收集带链接的菜单（含隐藏菜单），保留层级路径与模块")]
    public void BuildSearchMenus_CollectsUrls_WithModuleAndPath()
    {
        var system = Menu(1, "ZxSystem", "ZxSystem");
        var user = Menu(2, "ZxUser", "ZxUsers", "~/Admin/User");
        var detail = Menu(3, "ZxDetail", "ZxUserDetail", "/Admin/User/Detail");
        var hidden = Menu(4, "ZxSecret", "ZxSecret", "/Admin/Secret", visible: false);
        var category = Menu(5, "ZxGroup", "ZxGroup");
        var child = Menu(6, "ZxChild", "ZxChildPage", "/Admin/Child");
        var tools = Menu(7, "ZxTools", "ZxTools");
        var log = Menu(8, "ZxLog", "ZxAuditLog", "/Admin/Log", newWindow: true);

        var children = new Dictionary<Int32, IList<IMenu>>
        {
            [1] = [user, category],
            [2] = [detail, hidden],
            [5] = [child],
            [7] = [log],
        };
        var modules = new Dictionary<String, String> { ["ZxSystem"] = "ZxSystem" };

        var list = Build([system, tools], children, modules);

        Assert.Equal(5, list.Count);
        Assert.Contains(list, e => e.Id == 4);
        Assert.DoesNotContain(list, e => e.Id == 5);

        var userItem = list.First(e => e.Id == 2);
        Assert.Equal("ZxSystem", userItem.Module);
        Assert.Equal("ZxSystem / ZxUsers", userItem.Path);
        Assert.Equal("/Admin/User", userItem.Url);

        var detailItem = list.First(e => e.Id == 3);
        Assert.Equal("ZxSystem / ZxUsers / ZxUserDetail", detailItem.Path);

        var childItem = list.First(e => e.Id == 6);
        Assert.Equal("ZxSystem / ZxGroup / ZxChildPage", childItem.Path);

        var logItem = list.First(e => e.Id == 8);
        Assert.Equal("base", logItem.Module);
        Assert.True(logItem.NewWindow);
    }

    [Fact]
    [DisplayName("隐藏菜单（如星尘设置）参与搜索并可直达页面")]
    public void BuildSearchMenus_IncludesHiddenMenus()
    {
        var admin = Menu(1, "Admin", "系统管理");
        var star = Menu(2, "Star", "星尘设置", "/Admin/Star", visible: false);

        var children = new Dictionary<Int32, IList<IMenu>>
        {
            [1] = [star],
        };

        var list = Build([admin], children, null);

        var item = Assert.Single(list);
        Assert.Equal("/Admin/Star", item.Url);
        Assert.Equal("系统管理 / 星尘设置", item.Path);
    }

    [Fact]
    [DisplayName("拼音全拼与首字母按库中源文显示名计算")]
    public void BuildSearchMenus_ComputesPinyinFromStoredName()
    {
        var system = Menu(1, "System", "系统管理");
        var user = Menu(2, "User", "用户管理", "/Admin/User");

        var children = new Dictionary<Int32, IList<IMenu>>
        {
            [1] = [user],
        };

        var list = Build([system], children, null);

        var item = list.First(e => e.Id == 2);
        Assert.Equal("YongHuGuanLi", item.PinYin);
        Assert.Equal("YHGL", item.Initials);
        Assert.Contains("YongHuGuanLi", item.PathPinYin);
        Assert.Contains("YHGL", item.PathInitials);
    }

    [Fact]
    [DisplayName("忽略无链接、井号链接与重复菜单")]
    public void BuildSearchMenus_SkipsInvalidUrls_AndDuplicates()
    {
        var root = Menu(1, "Root", "Root");
        var noUrl = Menu(2, "NoUrl", "Group");
        var hash = Menu(3, "Hash", "Hash", "#");
        var ok = Menu(4, "Ok", "Ok page", "/Admin/Ok");
        var duplicate = Menu(4, "Ok", "Ok page", "/Admin/Ok");

        var children = new Dictionary<Int32, IList<IMenu>>
        {
            [1] = [noUrl, hash, ok, duplicate],
        };

        var list = Build([root], children, null);

        Assert.Single(list);
        Assert.Equal(4, list[0].Id);
    }

    [Fact]
    [DisplayName("空显示名回退菜单名")]
    public void BuildSearchMenus_EmptyDisplayName_FallsBackToName()
    {
        var root = Menu(1, "Root", null, "/Admin/Root");

        var list = Build([root], null, null);

        Assert.Single(list);
        Assert.Equal("Root", list[0].DisplayName);
        Assert.Equal("Root", list[0].Path);
    }
}

