namespace NewLife.Cube;

/// <summary>地图服务商</summary>
public enum MapProviders
{
    /// <summary>离线地图。使用随包中国地图数据，不请求第三方地图服务</summary>
    Offline,

    /// <summary>百度地图。使用浏览器端 AK 加载百度地图 JavaScript API</summary>
    Baidu,

    /// <summary>天地图。使用浏览器端 tk 加载天地图 JavaScript API</summary>
    Tianditu,
}
