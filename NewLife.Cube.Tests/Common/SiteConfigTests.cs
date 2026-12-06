using System;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube.Controllers;
using NewLife.Cube.Models;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>站点配置接口测试</summary>
[Collection("ConfigLocalization")]
public class SiteConfigTests
{
    [Fact]
    [DisplayName("站点配置接口应允许匿名访问且路由为 Cube/Site")]
    public void SiteEndpoint_Should_Be_Anonymous()
    {
        var routes = typeof(CubeController).GetCustomAttributes<RouteAttribute>(inherit: false);
        Assert.Contains(routes, e => e.Template == "[controller]/[action]");

        var action = typeof(CubeController).GetMethod(nameof(CubeController.Site));
        Assert.NotNull(action);
        Assert.NotNull(action.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.NotNull(action.GetCustomAttribute<HttpGetAttribute>());
    }

    [Fact]
    [DisplayName("站点配置应返回语言选项与 AI 开关")]
    public void SiteConfig_Should_Expose_Language_And_Features()
    {
        var model = new SiteConfigModel(null!);

        Assert.False(model.Name.IsNullOrEmpty());
        Assert.NotEmpty(model.Language.Options);
        Assert.Contains(model.Language.Options, e => e.Name == "zh-CN");
        Assert.NotNull(model.Features.Ai);
    }

    [Fact]
    [DisplayName("站点配置的菜单搜索开关跟随魔方设置")]
    public void SiteConfig_Should_Expose_MenuSearch_Switch()
    {
        var set = CubeSetting.Current;
        var old = set.EnableMenuSearch;
        try
        {
            set.EnableMenuSearch = false;
            Assert.False(new SiteConfigModel(null!).Features.MenuSearch);

            set.EnableMenuSearch = true;
            Assert.True(new SiteConfigModel(null!).Features.MenuSearch);
        }
        finally
        {
            set.EnableMenuSearch = old;
        }
    }

    [Fact]
    [DisplayName("站点配置的语言切换开关跟随魔方设置")]
    public void SiteConfig_Should_Expose_LanguageSwitch_Switch()
    {
        var set = CubeSetting.Current;
        var old = set.EnableLanguageSwitch;
        try
        {
            set.EnableLanguageSwitch = true;
            Assert.True(new SiteConfigModel(null!).Language.AllowSwitch);

            set.EnableLanguageSwitch = false;
            Assert.False(new SiteConfigModel(null!).Language.AllowSwitch);
        }
        finally
        {
            set.EnableLanguageSwitch = old;
        }
    }

    [Fact]
    [DisplayName("站点配置应合并租户品牌字段")]
    public void SiteConfig_Should_Merge_Tenant_Brand()
    {
        var tenant = new Tenant
        {
            Code = "acme",
            Name = "Acme",
            Logo = "/logo.png",
        };

        var model = new SiteConfigModel(tenant);

        Assert.Equal("Acme", model.Name);
        Assert.Equal("acme", model.TenantCode);
        Assert.Equal("/logo.png", model.Logo);
    }

    [Fact]
    [DisplayName("站点配置皮肤标识独立于系统名")]
    public void SiteConfig_Skin_Should_Be_Independent()
    {
        var model = new SiteConfigModel(null!, "React");

        Assert.Equal("React", model.Skin);
        Assert.DoesNotContain("React", model.Name);
    }

    [Fact]
    [DisplayName("站点配置应写入公共缓存头并支持 304")]
    public void SiteEndpoint_Should_Emit_Cache_Headers_And_304()
    {
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        var controller = new CubeController(null!, null!, [])
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        var result = controller.Site();
        Assert.IsType<ContentResult>(result);

        var etag = http.Response.Headers.ETag.ToString();
        Assert.False(etag.IsNullOrEmpty());
        Assert.Equal("public, max-age=60", http.Response.Headers["Cache-Control"].ToString());
        Assert.Contains("X-Tenant", http.Response.Headers["Vary"].ToString());
        Assert.Contains("X-App-Id", http.Response.Headers["Vary"].ToString());
        Assert.Contains("Cookie", http.Response.Headers["Vary"].ToString());

        http.Request.Headers.IfNoneMatch = etag;
        var cached = controller.Site();

        Assert.IsType<EmptyResult>(cached);
        Assert.Equal(304, http.Response.StatusCode);
    }

    [Fact]
    [DisplayName("站点配置默认语言来自 DefaultLanguage 且不锁定界面")]
    public void SiteConfig_DefaultLanguage_Should_Not_Lock()
    {
        var cfg = NewLife.Setting.Current;
        var oldLanguage = cfg.Language;
        var oldDefault = cfg.DefaultLanguage;
        var oldCulture = Localization.Culture;
        var oldLog = Localization.LogCulture;
        try
        {
            cfg.Language = "";
            cfg.DefaultLanguage = "zh-CN";
            cfg.ApplyLanguage();

            var model = new SiteConfigModel(null!);
            Assert.Equal("zh-CN", model.Language.Default);
            Assert.False(model.Language.Locked);
        }
        finally
        {
            cfg.Language = oldLanguage;
            cfg.DefaultLanguage = oldDefault;
            cfg.ApplyLanguage();
            Localization.Culture = oldCulture;
            Localization.LogCulture = oldLog;
        }
    }

    [Fact]
    [DisplayName("站点配置系统名英文取系统名、中文取显示名")]
    public void SiteConfig_SystemName_Should_Localize()
    {
        var sys = NewLife.Common.SysConfig.Current;
        var oldName = sys.Name;
        var oldDisplay = sys.DisplayName;
        var oldCulture = Localization.Culture;
        try
        {
            sys.Name = "CubePlatform";
            sys.DisplayName = "魔方平台";

            Localization.Culture = new System.Globalization.CultureInfo("en-US");
            Assert.Equal("CubePlatform", new SiteConfigModel(null!).Name);

            Localization.Culture = new System.Globalization.CultureInfo("zh-CN");
            Assert.Equal("魔方平台", new SiteConfigModel(null!).Name);

            // 系统名为空时，英文界面回退显示名词表
            sys.Name = "";
            Localization.Culture = new System.Globalization.CultureInfo("en-US");
            Assert.Equal("Cube platform", new SiteConfigModel(null!).Name);
        }
        finally
        {
            sys.Name = oldName;
            sys.DisplayName = oldDisplay;
            Localization.Culture = oldCulture;
        }
    }

    [Fact]
    [DisplayName("站点配置语言选项应复用 Core LanguageInfo 字段")]
    public void SiteConfig_Language_Options_Should_Serialize_Core_Fields()
    {
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        var controller = new CubeController(null!, null!, [])
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        var result = Assert.IsType<ContentResult>(controller.Site());

        Assert.Contains("\"options\":[{\"name\":", result.Content);
        Assert.Contains("\"nativeName\":", result.Content);
        Assert.Contains("\"englishName\":", result.Content);
        Assert.Contains("\"allowSwitch\":", result.Content);
        Assert.DoesNotContain("\"rtl\":", result.Content);
    }
}

