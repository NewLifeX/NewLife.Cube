using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.AI;
using NewLife.Cube.ViewModels;
using Xunit;
using AdminCubeController = NewLife.Cube.Areas.Admin.Controllers.CubeController;

namespace NewLife.Cube.Tests.Common;

/// <summary>API 版魔方设置的地图服务商与浏览器端密钥测试</summary>
[Collection("ConfigLocalization")]
public class CubeSettingMapTests
{
    private sealed class TestableCubeController : AdminCubeController
    {
        public TestableCubeController(CubeSkinManager skinManager) : base(skinManager) { }

        public String Serialize(Object data) => OnJsonSerialize(data);
    }

    private static TestableCubeController CreateController()
    {
        var http = new DefaultHttpContext();
        http.Request.Scheme = "http";
        http.Request.Host = new HostString("localhost");

        return new TestableCubeController(new CubeSkinManager())
        {
            ControllerContext = new ControllerContext { HttpContext = http, RouteData = new RouteData() },
        };
    }

    private static IEnumerable<JsonElement> MapFieldsOf(String metaJson)
    {
        using var document = JsonDocument.Parse(metaJson);
        return document.RootElement.GetProperty("form").EnumerateArray()
            .Where(e => e.GetProperty("name").GetString() is nameof(CubeSetting.MapProvider) or nameof(CubeSetting.BaiduMapKey) or nameof(CubeSetting.TiandituMapKey))
            .Select(e => e.Clone())
            .ToArray();
    }

    [Fact(DisplayName = "地图设置 - API 版默认使用离线地图且不依赖任何密钥")]
    public void Default_MapProvider_IsOffline()
    {
        var setting = new CubeSetting();

        Assert.Equal("Offline", setting.MapProvider);
        Assert.True(setting.BaiduMapKey.IsNullOrEmpty());
        Assert.True(setting.TiandituMapKey.IsNullOrEmpty());
    }

    [Fact(DisplayName = "地图设置 - 旧配置的空服务商加载后回落离线地图")]
    public void OnLoaded_EmptyMapProvider_FallsBackOffline()
    {
        var setting = new CubeSetting { MapProvider = "" };
        var method = typeof(CubeSetting).GetMethod("OnLoaded", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        method!.Invoke(setting, null);

        Assert.Equal("Offline", setting.MapProvider);
    }

    [Fact(DisplayName = "地图设置 - 服务商为字符串，完整表单 JSON 可保存并读回两家密钥")]
    public void MapSettings_JsonRoundTrip_KeepsProviderAndBothKeys()
    {
        const String json = """{"mapProvider":"Baidu","baiduMapKey":"baidu-test-key","tiandituMapKey":"tianditu-test-key"}""";
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var setting = JsonSerializer.Deserialize<CubeSetting>(json, options);
        Assert.NotNull(setting);
        Assert.Equal("Baidu", setting!.MapProvider);
        Assert.Equal("baidu-test-key", setting.BaiduMapKey);
        Assert.Equal("tianditu-test-key", setting.TiandituMapKey);

        var serialized = JsonSerializer.Serialize(setting, options);
        using var document = JsonDocument.Parse(serialized);
        Assert.Equal("Baidu", document.RootElement.GetProperty("mapProvider").GetString());
        Assert.Equal("baidu-test-key", document.RootElement.GetProperty("baiduMapKey").GetString());
        Assert.Equal("tianditu-test-key", document.RootElement.GetProperty("tiandituMapKey").GetString());
    }

    [Fact(DisplayName = "地图设置 - 服务商下拉提供离线、百度、天地图三项并随语言本地化")]
    public void SettingFields_MapProvider_OffersAllProviders()
    {
        var previous = Localization.Culture;
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("zh-CN");
            var field = new DataField { Name = nameof(CubeSetting.MapProvider) };
            CubeSettingFields.Apply([field]);
            Assert.Equal("singleSelect", field.ItemType);

            var ds = field.DataSource(null!);
            Assert.NotNull(ds);
            Assert.Equal(["Offline", "Baidu", "Tianditu"], ds.Keys.Cast<Object>().Select(e => e + "").ToArray());
            Assert.Equal("离线地图", ds["Offline"]);
            Assert.Equal("百度地图", ds["Baidu"]);
            Assert.Equal("天地图", ds["Tianditu"]);

            Localization.Culture = CultureInfo.GetCultureInfo("en-US");
            var english = field.DataSource(null!);
            Assert.NotNull(english);
            Assert.Equal("Offline map", english["Offline"]);
            Assert.Equal("Baidu Map", english["Baidu"]);
            Assert.Equal("Tianditu", english["Tianditu"]);
        }
        finally
        {
            Localization.Culture = previous;
        }
    }

    [Fact(DisplayName = "地图设置 - 中文设置页元数据包含服务商下拉、两个密钥输入与中文说明")]
    public void Meta_MapFields_AreLocalizedInChinese()
    {
        var old = CubeSetting.Current;
        var previous = Localization.Culture;
        CubeSetting.Current = new CubeSetting();
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("zh-CN");
            var controller = CreateController();
            var json = controller.Serialize(controller.Meta().Data);

            var fields = MapFieldsOf(json).ToDictionary(e => e.GetProperty("name").GetString()!);
            Assert.Equal(3, fields.Count);

            var provider = fields[nameof(CubeSetting.MapProvider)];
            Assert.Equal("String", provider.GetProperty("typeName").GetString());
            Assert.Equal("singleSelect", provider.GetProperty("itemType").GetString());
            Assert.Equal("地图服务商", provider.GetProperty("displayName").GetString());
            Assert.Equal("地图", provider.GetProperty("category").GetString());
            Assert.Contains("离线地图使用随包的中国地图数据", provider.GetProperty("description").GetString());
            Assert.False(provider.GetProperty("required").GetBoolean());
            var ds = provider.GetProperty("dataSource");
            Assert.Equal("离线地图", ds.GetProperty("Offline").GetString());
            Assert.Equal("百度地图", ds.GetProperty("Baidu").GetString());
            Assert.Equal("天地图", ds.GetProperty("Tianditu").GetString());

            var baidu = fields[nameof(CubeSetting.BaiduMapKey)];
            Assert.Equal("String", baidu.GetProperty("typeName").GetString());
            Assert.Equal("百度地图浏览器端密钥", baidu.GetProperty("displayName").GetString());
            Assert.Equal("地图", baidu.GetProperty("category").GetString());
            Assert.Contains("百度地图 JavaScript API 使用的 AK", baidu.GetProperty("description").GetString());
            Assert.False(baidu.GetProperty("required").GetBoolean());

            var tianditu = fields[nameof(CubeSetting.TiandituMapKey)];
            Assert.Equal("String", tianditu.GetProperty("typeName").GetString());
            Assert.Equal("天地图浏览器端密钥", tianditu.GetProperty("displayName").GetString());
            Assert.Equal("地图", tianditu.GetProperty("category").GetString());
            Assert.Contains("天地图 JavaScript API 使用的 tk", tianditu.GetProperty("description").GetString());
            Assert.False(tianditu.GetProperty("required").GetBoolean());
        }
        finally
        {
            Localization.Culture = previous;
            CubeSetting.Current = old;
        }
    }

    [Fact(DisplayName = "地图设置 - 英文设置页元数据保留英文源文")]
    public void Meta_MapFields_KeepEnglishSource()
    {
        var old = CubeSetting.Current;
        var previous = Localization.Culture;
        CubeSetting.Current = new CubeSetting();
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("en-US");
            var controller = CreateController();
            var json = controller.Serialize(controller.Meta().Data);

            var fields = MapFieldsOf(json).ToDictionary(e => e.GetProperty("name").GetString()!);
            Assert.Equal(3, fields.Count);

            var provider = fields[nameof(CubeSetting.MapProvider)];
            Assert.Equal("Map provider", provider.GetProperty("displayName").GetString());
            Assert.Equal("Map", provider.GetProperty("category").GetString());
            Assert.StartsWith("Offline map uses the bundled China map data", provider.GetProperty("description").GetString());
            var ds = provider.GetProperty("dataSource");
            Assert.Equal("Offline map", ds.GetProperty("Offline").GetString());
            Assert.Equal("Baidu Map", ds.GetProperty("Baidu").GetString());
            Assert.Equal("Tianditu", ds.GetProperty("Tianditu").GetString());

            Assert.Equal("Baidu Map browser-side key", fields[nameof(CubeSetting.BaiduMapKey)].GetProperty("displayName").GetString());
            Assert.Equal("Tianditu browser-side key", fields[nameof(CubeSetting.TiandituMapKey)].GetProperty("displayName").GetString());
        }
        finally
        {
            Localization.Culture = previous;
            CubeSetting.Current = old;
        }
    }

    [Fact(DisplayName = "地图设置 - 两个地图密钥判定为敏感字段，服务商不是")]
    public void MapKeys_AreSensitiveFields()
    {
        Assert.True(AiFormHelper.IsSensitiveField(nameof(CubeSetting.BaiduMapKey)));
        Assert.True(AiFormHelper.IsSensitiveField(nameof(CubeSetting.TiandituMapKey)));
        Assert.False(AiFormHelper.IsSensitiveField(nameof(CubeSetting.MapProvider)));
    }

    [Fact(DisplayName = "地图设置 - 密钥值与字段名不暴露给 AI 页面上下文和表单结构")]
    public async Task MapKeys_AreHiddenFromAi()
    {
        const String baiduKey = "baidu-secret-sentinel";
        const String tiandituKey = "tianditu-secret-sentinel";
        var old = CubeSetting.Current;
        var previous = Localization.Culture;
        CubeSetting.Current = new CubeSetting
        {
            MapProvider = "Baidu",
            BaiduMapKey = baiduKey,
            TiandituMapKey = tiandituKey,
        };
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("en-US");
            var controller = CreateController();

            var context = await controller.GetPageDataContextAsync();
            Assert.DoesNotContain(nameof(CubeSetting.BaiduMapKey), context);
            Assert.DoesNotContain(nameof(CubeSetting.TiandituMapKey), context);
            Assert.DoesNotContain(baiduKey, context);
            Assert.DoesNotContain(tiandituKey, context);

            using var document = JsonDocument.Parse(context);
            var fields = document.RootElement.GetProperty("fields").EnumerateArray().ToArray();
            var provider = Assert.Single(fields, e => e.GetProperty("name").GetString() == nameof(CubeSetting.MapProvider));
            Assert.Equal("Baidu", provider.GetProperty("value").GetString());
            Assert.DoesNotContain(fields, e => e.GetProperty("name").GetString() is nameof(CubeSetting.BaiduMapKey) or nameof(CubeSetting.TiandituMapKey));

            var schema = controller.GetFormSchema("edit");
            Assert.Contains(nameof(CubeSetting.MapProvider), schema);
            Assert.DoesNotContain(nameof(CubeSetting.BaiduMapKey), schema);
            Assert.DoesNotContain(nameof(CubeSetting.TiandituMapKey), schema);
            Assert.DoesNotContain(baiduKey, schema);
            Assert.DoesNotContain(tiandituKey, schema);
        }
        finally
        {
            Localization.Culture = previous;
            CubeSetting.Current = old;
        }
    }
}
