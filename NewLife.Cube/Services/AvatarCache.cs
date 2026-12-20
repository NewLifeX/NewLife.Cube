using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using NewLife;

namespace NewLife.Cube.Services;

/// <summary>头像响应的浏览器条件缓存辅助。内容哈希生成强 ETag，过期后必须回源校验</summary>
/// <remarks>
/// 头像地址没有版本号，用户随时可能更换头像，因此不能设置 immutable 或长期 max-age。
/// 策略为 private, max-age=300, must-revalidate：5 分钟内同一浏览器直接使用磁盘缓存；
/// 过期后必须回源，内容未变返回 304 不重传图片，内容变化则立即取到新头像。
/// 上传或换头像后，已缓存旧图的浏览器最多再显示 5 分钟旧头像；需要立即生效时由调用方在 URL 上追加版本参数。
/// </remarks>
internal static class AvatarCache
{
    /// <summary>缓存时间（秒）。5 分钟，在减少重复请求与换头像后尽快可见之间折中</summary>
    public const Int32 MaxAgeSeconds = 300;

    /// <summary>头像成功响应的缓存头。仅允许用户浏览器私有缓存，过期后必须回源重新校验</summary>
    public const String CacheControl = "private, max-age=300, must-revalidate";

    /// <summary>远程跳转、失败等临时响应的缓存头，禁止浏览器缓存</summary>
    public const String NoStore = "no-store";

    #region ETag
    /// <summary>按内容字节生成强 ETag。相同内容得到相同标签，内容变化后标签随之变化</summary>
    /// <param name="content">响应正文</param>
    /// <returns>带双引号的 ETag；内容为空时返回 null</returns>
    public static String GetETag(Byte[] content)
    {
        if (content == null) return null;

        // 仅用于缓存校验，不用于安全签名；与 ControllerBaseX 的元数据 ETag 使用同一算法，便于排查
        return "\"" + content.MD5().ToHex() + "\"";
    }

    /// <summary>按文本内容生成强 ETag。按 UTF-8 编码计算，与响应正文字节一致</summary>
    /// <param name="content">响应文本</param>
    /// <returns>带双引号的 ETag；内容为空时返回 null</returns>
    public static String GetETag(String content)
    {
        if (content == null) return null;

        return "\"" + content.MD5() + "\"";
    }
    #endregion

    #region 条件请求
    /// <summary>写头像缓存响应头，并在条件请求命中时设置 304</summary>
    /// <param name="context">当前请求上下文</param>
    /// <param name="etag">当前内容 ETag</param>
    /// <param name="lastModified">内容最后修改时间；文字头像等无文件时间的响应可为空</param>
    /// <returns>是否命中条件缓存。命中时调用方应返回 null（不输出正文）</returns>
    public static Boolean TryCheckNotModified(HttpContext context, String etag, DateTimeOffset? lastModified = null)
    {
        if (context == null) return false;

        var response = context.Response;
        response.Headers["Cache-Control"] = CacheControl;
        if (etag.IsNullOrEmpty()) return false;

        response.Headers["ETag"] = etag;
        if (lastModified != null)
            response.Headers["Last-Modified"] = lastModified.Value.ToUniversalTime().ToString("R", CultureInfo.InvariantCulture);

        if (!IsNotModified(context.Request, etag, lastModified)) return false;

        // 304 不输出正文，但必须保留 ETag/Cache-Control/Last-Modified，浏览器才会更新缓存条目的校验时间
        response.StatusCode = StatusCodes.Status304NotModified;
        return true;
    }

    /// <summary>按 HTTP 条件请求规则判断内容是否未修改。If-None-Match 优先于 If-Modified-Since</summary>
    /// <param name="request">请求</param>
    /// <param name="etag">当前内容 ETag</param>
    /// <param name="lastModified">当前内容最后修改时间</param>
    /// <returns>是否未修改</returns>
    public static Boolean IsNotModified(HttpRequest request, String etag, DateTimeOffset? lastModified)
    {
        if (request == null) return false;

        var ifNoneMatch = request.Headers["If-None-Match"];
        if (!StringValues.IsNullOrEmpty(ifNoneMatch)) return IsETagMatch(ifNoneMatch, etag);

        var ifModifiedSince = request.Headers["If-Modified-Since"];
        if (lastModified == null || StringValues.IsNullOrEmpty(ifModifiedSince)) return false;

        if (!DateTimeOffset.TryParse(ifModifiedSince.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal, out var since)) return false;

        // HTTP 日期只有秒精度；把内容时间截断到秒再比较，避免带毫秒的 Last-Modified 永远大于 If-Modified-Since 导致无法命中 304
        var modified = lastModified.Value.ToUniversalTime();
        var modifiedSeconds = new DateTimeOffset(modified.Ticks - modified.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero);
        return modifiedSeconds <= since.ToUniversalTime();
    }

    /// <summary>判断 If-None-Match 是否命中。支持弱标签、逗号分隔多标签与通配符</summary>
    private static Boolean IsETagMatch(StringValues ifNoneMatch, String etag)
    {
        if (etag.IsNullOrEmpty()) return false;

        foreach (var item in ifNoneMatch)
        {
            if (item.IsNullOrEmpty()) continue;

            foreach (var part in item.Split(','))
            {
                var tag = part.Trim();
                // If-None-Match 使用弱比较（RFC 9110），当前 ETag 为强标签，只需兼容请求侧的 W/ 前缀
                if (tag == "*" || tag == etag || tag == "W/" + etag) return true;
            }
        }

        return false;
    }
    #endregion

    #region 临时响应
    /// <summary>禁止缓存临时响应。头像未命中本地文件时的远程跳转、失败响应不能缓存，否则后续拿到旧地址或旧错误</summary>
    /// <param name="context">当前请求上下文</param>
    public static void SetNoStore(HttpContext context)
    {
        if (context == null) return;

        context.Response.Headers["Cache-Control"] = NoStore;
    }
    #endregion
}
