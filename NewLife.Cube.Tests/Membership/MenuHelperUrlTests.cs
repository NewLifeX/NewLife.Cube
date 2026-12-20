using System;
using System.Collections.Generic;
using NewLife.Cube.Membership;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>覆盖 <see cref="MenuHelper.FindMenuByUrl"/> 对历史 ~/ 菜单地址的兼容查找。</summary>
public class MenuHelperUrlTests
{
    private sealed class StubMenuFactory : IMenuFactory
    {
        private readonly Dictionary<String, IMenu> _menus = new(StringComparer.OrdinalIgnoreCase);

        public StubMenuFactory(params IMenu[] menus)
        {
            foreach (var menu in menus)
                if (menu.Url != null) _menus[menu.Url] = menu;
        }

        public IMenu Root => null!;

        public IMenu FindByID(Int32 id) => null!;

        public IMenu FindByFullName(String fullName) => null!;

        public IMenu FindByUrl(String url) => _menus.TryGetValue(url, out var menu) ? menu : null!;

        public IList<IMenu> GetMySubMenus(Int32 menuid, IUser user, Boolean inclInvisible) => [];
    }

    [Fact(DisplayName = "菜单查找：规范化路径可命中带 ~/ 前缀的历史菜单")]
    public void FindMenuByUrl_NormalizedPath_MatchesLegacyMenu()
    {
        var menu = new Menu { Name = "Log", Url = "~/Admin/Log" };
        var factory = new StubMenuFactory(menu);

        Assert.Same(menu, factory.FindMenuByUrl("/Admin/Log"));
        Assert.Same(menu, factory.FindMenuByUrl("~/Admin/Log"));
    }

    [Fact(DisplayName = "菜单查找：带 ~/ 前缀的旧地址可命中已规范化菜单")]
    public void FindMenuByUrl_LegacyPath_MatchesNormalizedMenu()
    {
        var menu = new Menu { Name = "User", Url = "/Admin/User" };
        var factory = new StubMenuFactory(menu);

        Assert.Same(menu, factory.FindMenuByUrl("~/Admin/User"));
        Assert.Same(menu, factory.FindMenuByUrl("/Admin/User"));
    }

    [Fact(DisplayName = "菜单查找：空参数与未命中返回空")]
    public void FindMenuByUrl_MissingOrInvalid_ReturnsNull()
    {
        var factory = new StubMenuFactory(new Menu { Name = "User", Url = "~/Admin/User" });

        Assert.Null(factory.FindMenuByUrl("/Admin/Log"));
        Assert.Null(factory.FindMenuByUrl(""));
        Assert.Null(((IMenuFactory?)null).FindMenuByUrl("/Admin/User"));
    }
}
