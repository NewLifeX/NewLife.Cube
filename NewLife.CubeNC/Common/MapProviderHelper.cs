using NewLife;

namespace NewLife.Cube;

/// <summary>地图服务商解析结果</summary>
public sealed class MapProviderResult
{
    /// <summary>实际使用的地图服务商</summary>
    public MapProviders Provider { get; init; }

    /// <summary>当前服务商的浏览器端密钥。离线地图为空</summary>
    public String Key { get; init; }

    /// <summary>已选择在线服务商但缺少密钥时，记录原服务商并回退离线地图</summary>
    public MapProviders? FallbackFrom { get; init; }

    /// <summary>是否因缺少密钥而回退离线地图</summary>
    public Boolean IsFallback => FallbackFrom != null;
}

/// <summary>地图显示配置助手。统一解析地图服务商与浏览器端密钥，保证缺密钥时始终回退到离线地图</summary>
public static class MapProviderHelper
{
    /// <summary>解析当前地图服务商与密钥。未配置、未知值或缺少对应密钥时回退离线地图</summary>
    /// <param name="setting">魔方设置</param>
    /// <returns>实际使用的地图服务商与浏览器端密钥</returns>
    public static MapProviderResult Resolve(CubeSetting setting)
    {
        var provider = setting?.MapProvider ?? MapProviders.Offline;
        if (provider is not (MapProviders.Offline or MapProviders.Baidu or MapProviders.Tianditu)) provider = MapProviders.Offline;
        if (provider == MapProviders.Offline) return new MapProviderResult { Provider = MapProviders.Offline };

        var key = provider switch
        {
            MapProviders.Baidu => setting?.BaiduMapKey?.Trim(),
            MapProviders.Tianditu => setting?.TiandituMapKey?.Trim(),
            _ => null,
        };

        if (key.IsNullOrEmpty()) return new MapProviderResult { Provider = MapProviders.Offline, FallbackFrom = provider };

        return new MapProviderResult { Provider = provider, Key = key };
    }
}
