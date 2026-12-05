using Microsoft.AspNetCore.Http;

namespace NewLife.Cube;

/// <summary>客户端信息。来自 X-App-Id / X-App-Version / X-App-Platform 请求头</summary>
/// <param name="AppId">客户端应用标识</param>
/// <param name="Version">客户端版本</param>
/// <param name="Platform">客户端平台</param>
public readonly record struct AppClient(String AppId, String Version, String Platform);

/// <summary>客户端信息扩展</summary>
public static class AppClientExtensions
{
    /// <summary>从请求头读取客户端信息。仅用于展示与排障，不得用于鉴权判断</summary>
    /// <param name="context">HTTP上下文</param>
    /// <returns>客户端信息；没有对应请求头时为空</returns>
    public static AppClient GetAppClient(this HttpContext context)
    {
        if (context == null) return default;

        var headers = context.Request.Headers;

        return new AppClient(
            Cut(headers["X-App-Id"] + "", 50),
            Cut(headers["X-App-Version"] + "", 50),
            Cut(headers["X-App-Platform"] + "", 20));
    }

    private static String Cut(String value, Int32 length)
    {
        if (value.IsNullOrEmpty()) return null;

        value = value.Trim();

        return value.Length <= length ? value : value[..length];
    }
}
