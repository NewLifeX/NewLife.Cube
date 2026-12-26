using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.AI;
using NewLife.Cube.ViewModels;
using Xunit;

namespace XUnitTest;

/// <summary>地区地图服务商、密钥配置与离线资源测试</summary>
public class AreaMapTests
{
    [Fact(DisplayName = "地图设置 - 默认使用离线地图且不依赖任何密钥")]
    public void Default_IsOffline()
    {
        var setting = new CubeSetting();

        Assert.Equal(MapProviders.Offline, setting.MapProvider);
        Assert.True(setting.BaiduMapKey.IsNullOrEmpty());
        Assert.True(setting.TiandituMapKey.IsNullOrEmpty());

        var rs = MapProviderHelper.Resolve(setting);
        Assert.Equal(MapProviders.Offline, rs.Provider);
        Assert.Null(rs.Key);
        Assert.Null(rs.FallbackFrom);
        Assert.False(rs.IsFallback);
    }

    [Theory(DisplayName = "地图设置 - 按所选服务商读取对应密钥并去除首尾空白")]
    [InlineData(MapProviders.Baidu, "  baidu-test-key  ", "tianditu-other-key", "baidu-test-key")]
    [InlineData(MapProviders.Tianditu, "baidu-other-key", "  tianditu-test-key  ", "tianditu-test-key")]
    public void Resolve_ConfiguredProvider_UsesMatchingKey(MapProviders provider, String baiduKey, String tiandituKey, String expectedKey)
    {
        var setting = new CubeSetting
        {
            MapProvider = provider,
            BaiduMapKey = baiduKey,
            TiandituMapKey = tiandituKey,
        };

        var rs = MapProviderHelper.Resolve(setting);

        Assert.Equal(provider, rs.Provider);
        Assert.Equal(expectedKey, rs.Key);
        Assert.Null(rs.FallbackFrom);
        Assert.False(rs.IsFallback);
    }

    [Theory(DisplayName = "地图设置 - 在线服务商缺少自己的密钥时回退离线地图")]
    [InlineData(MapProviders.Baidu, null, "tianditu-other-key")]
    [InlineData(MapProviders.Baidu, "   ", null)]
    [InlineData(MapProviders.Tianditu, "baidu-other-key", null)]
    [InlineData(MapProviders.Tianditu, null, "  ")]
    public void Resolve_MissingOwnKey_FallsBackOffline(MapProviders provider, String baiduKey, String tiandituKey)
    {
        var setting = new CubeSetting
        {
            MapProvider = provider,
            BaiduMapKey = baiduKey,
            TiandituMapKey = tiandituKey,
        };

        var rs = MapProviderHelper.Resolve(setting);

        Assert.Equal(MapProviders.Offline, rs.Provider);
        Assert.Null(rs.Key);
        Assert.Equal(provider, rs.FallbackFrom);
        Assert.True(rs.IsFallback);
    }

    [Fact(DisplayName = "地图设置 - 未知服务商或空设置按离线地图处理")]
    public void Resolve_UnknownProviderOrNull_IsOffline()
    {
        var setting = new CubeSetting
        {
            MapProvider = (MapProviders)999,
            BaiduMapKey = "baidu-test-key",
        };

        var rs = MapProviderHelper.Resolve(setting);

        Assert.Equal(MapProviders.Offline, rs.Provider);
        Assert.Null(rs.Key);
        Assert.Null(rs.FallbackFrom);
        Assert.False(rs.IsFallback);

        var empty = MapProviderHelper.Resolve(null);
        Assert.Equal(MapProviders.Offline, empty.Provider);
        Assert.Null(empty.FallbackFrom);
    }

    [Fact(DisplayName = "地图设置 - 服务商下拉提供离线、百度、天地图三项")]
    public void SettingFields_MapProvider_OffersAllProviders()
    {
        var field = new DataField { Name = nameof(CubeSetting.MapProvider) };

        CubeSettingFields.Apply([field]);

        Assert.Equal("singleSelect", field.ItemType);
        var ds = field.DataSource(null);
        Assert.NotNull(ds);
        Assert.Equal(["Offline", "Baidu", "Tianditu"], ds.Keys.Cast<Object>().Select(e => e + "").ToArray());
    }

    [Fact(DisplayName = "地图设置 - 地图密钥不向 AI 暴露")]
    public void MapKeys_AreSensitiveFields()
    {
        Assert.True(AiFormHelper.IsSensitiveField(nameof(CubeSetting.BaiduMapKey)));
        Assert.True(AiFormHelper.IsSensitiveField(nameof(CubeSetting.TiandituMapKey)));
        Assert.False(AiFormHelper.IsSensitiveField(nameof(CubeSetting.MapProvider)));
    }

    [Fact(DisplayName = "地图设置 - 中文界面下分类、字段与下拉项均有译文")]
    public void SettingFields_AreLocalizedInChinese()
    {
        var prev = Localization.Culture;
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("zh-CN");

            var type = typeof(CubeSetting);
            foreach (var name in new[] { nameof(CubeSetting.MapProvider), nameof(CubeSetting.BaiduMapKey), nameof(CubeSetting.TiandituMapKey) })
            {
                var property = type.GetProperty(name);
                Assert.NotNull(property);
                var category = property!.GetCustomAttribute<CategoryAttribute>()?.Category;
                Assert.NotNull(category);
                Assert.Equal("地图", CubeLocalization.T(category!));

                var description = property.GetCustomAttribute<DescriptionAttribute>()?.Description;
                Assert.False(description.IsNullOrEmpty());
                var source = new DataField { Name = name, DisplayName = description, SourceDescription = description };
                var localized = Assert.Single(DataField.Localize([source]));
                Assert.Contains("浏览器端", localized.DisplayName + localized.Description);
                Assert.DoesNotContain("Offline map uses", localized.Description ?? "");
            }

            var field = new DataField { Name = nameof(CubeSetting.MapProvider) };
            CubeSettingFields.Apply([field]);
            var ds = field.DataSource(null);
            Assert.Equal("离线地图", ds["Offline"]);
            Assert.Equal("百度地图", ds["Baidu"]);
            Assert.Equal("天地图", ds["Tianditu"]);

            var message = CubeLocalization.T("No {0} key has been configured. Showing the offline map instead. Configure the map provider and key in Cube settings.");
            Assert.Equal("未配置天地图密钥，已改为显示离线地图。请在魔方设置中配置地图服务商和密钥。", String.Format(message, CubeLocalization.T("Tianditu")));
        }
        finally
        {
            Localization.Culture = prev;
        }
    }

    [Fact(DisplayName = "地区地图视图 - 不写死任何地图 AppKey，密钥只来自设置")]
    public void MapView_HasNoHardcodedAppKey()
    {
        var root = FindRepoRoot();
        var view = File.ReadAllText(Path.Combine(root, "NewLife.CubeNC", "Areas", "Cube", "Views", "Area", "Map.cshtml"));
        var script = File.ReadAllText(Path.Combine(root, "NewLife.CubeNC", "wwwroot", "Content", "js", "area-map.js"));

        // 不允许任何 ak=/tk= 后面直接跟着字面量密钥（旧的公共 AK 已在本次改造中移除）
        Assert.DoesNotMatch(new Regex(@"[?&]ak=[A-Za-z0-9_\-]{8,}"), view);
        Assert.DoesNotMatch(new Regex(@"[?&]tk=[A-Za-z0-9_\-]{8,}"), view);
        Assert.DoesNotMatch(new Regex(@"[?&]ak=[A-Za-z0-9_\-]{8,}"), script);
        Assert.DoesNotMatch(new Regex(@"[?&]tk=[A-Za-z0-9_\-]{8,}"), script);

        // 服务商与密钥只通过设置解析，页面只负责把解析结果拼入厂商脚本地址
        Assert.Contains("MapProviderHelper.Resolve(set)", view);
        Assert.Contains("Uri.EscapeDataString(mapKey)", view);
        Assert.Contains("area-map.js", view);
        Assert.Contains("https://api.map.baidu.com/api?v=2.0&ak=", view);
        Assert.Contains("https://api.tianditu.gov.cn/api?v=4.0&tk=", view);
    }

    [Fact(DisplayName = "离线地图资源 - 随包提供中国边界数据并由前端脚本加载")]
    public void OfflineMapAsset_IsBundled()
    {
        var root = FindRepoRoot();
        var jsonPath = Path.Combine(root, "NewLife.CubeNC", "wwwroot", "Content", "echarts", "china.json");
        Assert.True(File.Exists(jsonPath));

        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        Assert.Equal("FeatureCollection", doc.RootElement.GetProperty("type").GetString());
        Assert.True(doc.RootElement.GetProperty("features").GetArrayLength() >= 30);

        var script = File.ReadAllText(Path.Combine(root, "NewLife.CubeNC", "wwwroot", "Content", "js", "area-map.js"));
        Assert.Contains("echarts.registerMap('china', geo)", script);
        Assert.Contains("offlineMapUrl", script);

        // 两个静态资源均随程序集嵌入，部署时不需要外部拷贝
        var resources = typeof(CubeSetting).Assembly.GetManifestResourceNames();
        Assert.Contains(resources, e => e.EndsWith("wwwroot.Content.echarts.china.json", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(resources, e => e.EndsWith("wwwroot.Content.js.area-map.js", StringComparison.OrdinalIgnoreCase));
    }

    [Fact(DisplayName = "地图设置表单 - 各 MVC 主题按所选服务商显示对应密钥且不禁用隐藏输入")]
    public void SettingForms_ShowOnlySelectedProviderKey()
    {
        var root = FindRepoRoot();
        var forms = new[]
        {
            "NewLife.CubeNC/Views/Shared/ObjectForm.cshtml",
            "NewLife.CubeNC/Views/Tabler/ObjectForm.cshtml",
            "NewLife.CubeNC/Views/layui/ObjectForm.cshtml",
            "NewLife.Cube.LayuiAdmin/Views/LayuiAdmin/ObjectForm.cshtml",
            "NewLife.Cube.Metronic/Views/Metronic3/ObjectForm.cshtml",
            "NewLife.Cube.Metronic8/Views/Metronic8/ObjectForm.cshtml",
        };
        foreach (var form in forms)
        {
            var view = File.ReadAllText(Path.Combine(root, form));
            Assert.Contains("_Object_MapSetting", view);
            Assert.Contains("CubeSetting.MapProvider", view);
        }

        var partial = File.ReadAllText(Path.Combine(root, "NewLife.CubeNC/Views/Shared/_Object_MapSetting.cshtml"));
        Assert.Contains("BaiduMapKey", partial);
        Assert.Contains("TiandituMapKey", partial);
        Assert.Contains("'Baidu'", partial);
        Assert.Contains("'Tianditu'", partial);
        Assert.Contains("style.setProperty('display', 'none', 'important')", partial);
        // 只隐藏行不禁用控件，表单才能继续提交被隐藏一方的密钥
        Assert.DoesNotContain("disabled", partial);
        Assert.DoesNotContain("removeAttribute('value')", partial);

        var element = File.ReadAllText(Path.Combine(root, "NewLife.Cube.ElementUI/Views/ElementUI/ObjectForm.cshtml"));
        Assert.Contains("v-show", element);
        Assert.Contains("modelForm.MapProvider === 'Baidu'", element);
        Assert.Contains("modelForm.MapProvider === 'Tianditu'", element);
    }

    private static String FindRepoRoot()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var dir = new DirectoryInfo(start);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "魔方.slnx"))) return dir.FullName;
                dir = dir.Parent;
            }
        }
        throw new DirectoryNotFoundException("未找到仓库根目录");
    }
}
