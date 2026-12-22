using System.Net;
using System.Security.Cryptography;
using System.Text;
using NewLife;
using NewLife.Collections;
using NewLife.Data;
using NewLife.IO;
using NewLife.Log;

namespace NewLife.Cube.Services;

/// <summary>S3兼容对象存储。基于AWS SigV4签名，对接阿里云OSS、腾讯云COS、七牛Kodo</summary>
/// <remarks>
/// 三家云厂商均支持S3兼容协议，通过端点与区域配置切换，无需引入各家SDK。
/// <code>
/// // 阿里云OSS
/// Server = "oss-cn-beijing.aliyuncs.com", Bucket = "mybucket", Region = "cn-beijing"
/// // 腾讯云COS
/// Server = "cos.ap-beijing.myqcloud.com", Bucket = "mybucket-1250000000", Region = "ap-beijing"
/// // 七牛Kodo
/// Server = "s3-cn-east-1.qiniucs.com", Bucket = "mybucket", Region = "cn-east-1"
/// </code>
/// 上传使用UNSIGNED-PAYLOAD流式传输，避免大文件整体缓冲。
/// 阿里云OSS的二级域名端点只接受虚拟主机风格，故默认使用 <see cref="UseVirtualHost"/> 为真的虚拟主机风格（https://Bucket.Server/Key），
/// S3兼容端点或自建MinIO等场景可显式置为 false 使用路径风格（https://Server/Bucket/Key）。
/// </remarks>
public class S3ObjectStorage : IObjectStorage, ILogFeature, ITracerFeature, IDisposable
{
    #region 属性
    /// <summary>服务端地址。S3兼容端点，如 oss-cn-beijing.aliyuncs.com，可带http(s)前缀</summary>
    public String Server { get; set; }

    /// <summary>应用标识。AccessKeyId</summary>
    public String AppId { get; set; }

    /// <summary>应用密钥。AccessKeySecret</summary>
    public String Secret { get; set; }

    /// <summary>存储桶</summary>
    public String Bucket { get; set; }

    /// <summary>区域。用于签名作用域，如 cn-beijing / ap-beijing / cn-east-1</summary>
    public String Region { get; set; } = "cn-north-1";

    /// <summary>对象键前缀。桶内目录前缀，如 idp/test/windows/important，为空表示直接放在桶根</summary>
    /// <remarks>读写删除与预签名共用同一前缀，保证同一附件的写入键与读取键一致；首尾斜杠会自动规范化</remarks>
    public String Prefix { get; set; }
  
    /// <summary>是否使用虚拟主机风格。为真时Url为 https://Bucket.Server/Key；为假时 https://Server/Bucket/Key</summary>
    /// <remarks>阿里云OSS的二级域名端点强制虚拟主机风格，置为 false 会被拒绝（SecondLevelDomainForbidden）</remarks>
    public Boolean UseVirtualHost { get; set; } = true;

    /// <summary>预签名Url有效期。默认3600秒</summary>
    public Int32 ExpireSeconds { get; set; } = 3600;

    /// <summary>是否支持获取文件直接访问Url</summary>
    public Boolean CanGetUrl => true;

    /// <summary>是否支持删除</summary>
    public Boolean CanDelete => true;

    /// <summary>是否支持搜索</summary>
    public Boolean CanSearch => false;

    /// <summary>是否支持复制</summary>
    public Boolean CanCopy => false;

    /// <summary>追踪器</summary>
    public ITracer Tracer { get; set; }

    /// <summary>日志</summary>
    public ILog Log { get; set; } = Logger.Null;

    private HttpClient _client;
    private String _emptyHash = Sha256Hex("");
    #endregion

    #region 基础方法
    /// <summary>获取HttpClient</summary>
    /// <returns></returns>
    protected virtual HttpClient GetClient() => _client ??= new HttpClient { Timeout = TimeSpan.FromMinutes(5) };

    /// <summary>获取对象</summary>
    /// <param name="id">对象文件名，支持斜杠目录结构</param>
    /// <returns>文件对象信息，不存在时返回null</returns>
    public async Task<IObjectInfo?> GetAsync(String id)
    {
        if (id.IsNullOrEmpty()) throw new ArgumentNullException(nameof(id));

        using var span = Tracer?.NewSpan("S3-Get", id);

        var (url, host, amzDate, auth) = BuildRequest("GET", id, null);
        using var req = CreateRequest(HttpMethod.Get, url, host, amzDate, _emptyHash, auth);

        var rs = await GetClient().SendAsync(req);
        if (!rs.IsSuccessStatusCode) return null;

        var buf = await rs.Content.ReadAsByteArrayAsync();
        return new ObjectInfo { Name = id, Length = buf.Length, Data = new ArrayPacket(buf) };
    }

    /// <summary>获取对象直接访问Url（预签名）</summary>
    /// <param name="id">对象文件名，支持斜杠目录结构</param>
    /// <returns>可直接访问的Url地址</returns>
    public Task<String?> GetUrlAsync(String id)
    {
        if (id.IsNullOrEmpty()) throw new ArgumentNullException(nameof(id));

        var (url, _, _, _) = BuildRequest("GET", id, null, ExpireSeconds);
        return Task.FromResult<String?>(url);
    }

    /// <summary>检查对象是否存在</summary>
    /// <param name="id">对象文件名，支持斜杠目录结构</param>
    /// <returns>存在返回true，不存在返回false</returns>
    public async Task<Boolean> ExistsAsync(String id)
    {
        if (id.IsNullOrEmpty()) throw new ArgumentNullException(nameof(id));

        using var span = Tracer?.NewSpan("S3-Exists", id);

        var (url, host, amzDate, auth) = BuildRequest("HEAD", id, null);
        using var req = CreateRequest(HttpMethod.Head, url, host, amzDate, _emptyHash, auth);

        var rs = await GetClient().SendAsync(req);
        return rs.IsSuccessStatusCode;
    }

    /// <summary>上传对象</summary>
    /// <param name="id">对象文件名，支持斜杠目录结构</param>
    /// <param name="data">数据内容</param>
    /// <returns>文件对象信息</returns>
    public async Task<IObjectInfo?> PutAsync(String id, IPacket data)
    {
        if (id.IsNullOrEmpty()) throw new ArgumentNullException(nameof(id));
        if (data == null) throw new ArgumentNullException(nameof(data));

        using var span = Tracer?.NewSpan("S3-Put", id);

        var (url, host, amzDate, auth) = BuildRequest("PUT", id, "UNSIGNED-PAYLOAD");
        using var req = CreateRequest(HttpMethod.Put, url, host, amzDate, "UNSIGNED-PAYLOAD", auth);

        // 流式上传，避免大文件整体缓冲
        var stream = data.GetStream();
        req.Content = new StreamContent(stream);
        if (data.Length > 0) req.Content.Headers.ContentLength = data.Length;

        var rs = await GetClient().SendAsync(req);
        if (!rs.IsSuccessStatusCode)
        {
            var msg = await rs.Content.ReadAsStringAsync();
            throw new InvalidOperationException(L.T("Failed to upload object [{0}]: {1} {2} {3}", id, (Int32)rs.StatusCode, rs.ReasonPhrase, msg));
        }

        return new ObjectInfo { Name = id, Length = data.Length, Data = data };
    }

    /// <summary>删除对象</summary>
    /// <param name="id">对象文件名，支持斜杠目录结构</param>
    /// <returns>删除成功的数量</returns>
    public async Task<Int32> DeleteAsync(String id)
    {
        if (id.IsNullOrEmpty()) throw new ArgumentNullException(nameof(id));

        using var span = Tracer?.NewSpan("S3-Delete", id);

        var (url, host, amzDate, auth) = BuildRequest("DELETE", id, null);
        using var req = CreateRequest(HttpMethod.Delete, url, host, amzDate, _emptyHash, auth);

        var rs = await GetClient().SendAsync(req);
        return rs.IsSuccessStatusCode ? 1 : 0;
    }

    /// <summary>批量删除对象</summary>
    /// <param name="ids">对象文件名列表</param>
    /// <returns>删除成功的数量</returns>
    public async Task<Int32> DeleteAsync(String[] ids)
    {
        if (ids == null || ids.Length == 0) return 0;

        var count = 0;
        foreach (var id in ids)
            count += await DeleteAsync(id);

        return count;
    }

    /// <summary>复制对象。S3兼容存储暂不支持</summary>
    /// <param name="sourceId">源对象文件名</param>
    /// <param name="destId">目标对象文件名</param>
    /// <returns></returns>
    public Task<IObjectInfo?> CopyAsync(String sourceId, String destId) => throw new NotSupportedException(L.T("Copy is not supported by the S3-compatible object storage."));

    /// <summary>搜索对象。S3兼容存储暂不支持</summary>
    /// <param name="pattern">匹配模式</param>
    /// <param name="start">开始序号</param>
    /// <param name="count">最大个数</param>
    /// <returns></returns>
    public Task<IList<IObjectInfo>?> SearchAsync(String? pattern = null, Int32 start = 0, Int32 count = 100) => throw new NotSupportedException(L.T("Search is not supported by the S3-compatible object storage."));

    #region 兼容旧版
    /// <summary>获取对象</summary>
    /// <param name="id">对象文件名</param>
    /// <returns></returns>
    [Obsolete("Use GetAsync instead")]
    public Task<IObjectInfo?> Get(String id) => GetAsync(id);

    /// <summary>获取对象下载Url</summary>
    /// <param name="id">对象文件名</param>
    /// <returns></returns>
    [Obsolete("Use GetUrlAsync instead")]
    public Task<String?> GetUrl(String id) => GetUrlAsync(id);

    /// <summary>上传对象</summary>
    /// <param name="id">对象文件名</param>
    /// <param name="data">数据内容</param>
    /// <returns></returns>
    [Obsolete("Use PutAsync instead")]
    public Task<IObjectInfo?> Put(String id, IPacket data) => PutAsync(id, data);

    /// <summary>删除对象</summary>
    /// <param name="id">对象文件名</param>
    /// <returns></returns>
    [Obsolete("Use DeleteAsync instead")]
    public Task<Int32> Delete(String id) => DeleteAsync(id);

    /// <summary>搜索对象</summary>
    /// <param name="pattern">匹配模式</param>
    /// <param name="start">开始序号</param>
    /// <param name="count">最大个数</param>
    /// <returns></returns>
    [Obsolete("Use SearchAsync instead")]
    public Task<IList<IObjectInfo>?> Search(String? pattern = null, Int32 start = 0, Int32 count = 100) => SearchAsync(pattern, start, count);
    #endregion

    private HttpRequestMessage CreateRequest(HttpMethod method, String url, String host, String amzDate, String payloadHash, String auth)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Host = host;
        req.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
        req.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);
        req.Headers.TryAddWithoutValidation("Authorization", auth);
        return req;
    }
    #endregion

    #region SigV4签名
    /// <summary>构建请求Url与签名头。expires大于0时生成预签名Url</summary>
    /// <param name="method">HTTP方法</param>
    /// <param name="id">对象文件名</param>
    /// <param name="payloadHash">负载哈希。null时使用空负载哈希</param>
    /// <param name="expires">预签名有效期（秒），大于0时生成预签名Url</param>
    /// <returns>Url、Host、时间戳、Authorization头或签名值</returns>
    private (String url, String host, String amzDate, String auth) BuildRequest(String method, String id, String payloadHash, Int32 expires = 0)
    {
        var now = DateTime.UtcNow;
        var amzDate = now.ToString("yyyyMMddTHHmmssZ");
        var dateStamp = now.ToString("yyyyMMdd");
        var scope = $"{dateStamp}/{Region}/s3/aws4_request";

        if (AppId.IsNullOrEmpty()) throw new ArgumentNullException(nameof(AppId), L.T("Object storage AccessKeyId is required."));
        if (Secret.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Secret), L.T("Object storage AccessKeySecret is required."));

        var server = Server;
        if (server.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Server), L.T("Object storage server address is required."));
        if (!server.StartsWithIgnoreCase("http://", "https://")) server = "https://" + server;
        server = server.TrimEnd('/');

        // 对象键先去首尾斜杠，再拼目录前缀，避免出现双斜杠或前缀被截断
        var objectKey = (id ?? String.Empty).TrimStart('/');
        var prefix = (Prefix ?? String.Empty).Trim('/');
        if (!prefix.IsNullOrEmpty()) objectKey = prefix + "/" + objectKey;
      
        // 虚拟主机风格：/Key 挂在 Bucket.Server 上；路径风格：/Bucket/Key
        // 阿里云OSS二级域名端点只接受虚拟主机风格，路径风格会返回 SecondLevelDomainForbidden
        String baseUrl;
        String canonicalUri;
        if (UseVirtualHost)
        {
            var scheme = server[..(server.IndexOf("://", StringComparison.Ordinal) + 3)];
            var hostPart = server[scheme.Length..];
            baseUrl = scheme + Bucket + "." + hostPart;
            canonicalUri = EncodePath("/" + objectKey);
        }
        else
        {
            baseUrl = server;
            canonicalUri = EncodePath("/" + Bucket + "/" + objectKey);
        }

        // 预签名：查询参数包含X-Amz-*，签名后追加X-Amz-Signature
        String canonicalQuery;
        var presign = expires > 0;
        if (presign)
        {
            var query = new SortedDictionary<String, String>(StringComparer.Ordinal)
            {
                ["X-Amz-Algorithm"] = "AWS4-HMAC-SHA256",
                ["X-Amz-Credential"] = $"{AppId}/{scope}",
                ["X-Amz-Date"] = amzDate,
                ["X-Amz-Expires"] = expires + "",
                ["X-Amz-SignedHeaders"] = "host",
            };
            canonicalQuery = String.Join("&", query.Select(e => UriEncode(e.Key, true) + "=" + UriEncode(e.Value, true)));
        }
        else
            canonicalQuery = "";

        var uri = new Uri(baseUrl + canonicalUri);
        var host = uri.Authority;

        // SigV4 canonicalRequest：canonicalHeaders 之后必须留一个空行，再接 signedHeaders。
        // 缺少该空行会让服务端算出的 hash 与本地不同（SignatureDoesNotMatch）。
        // 预签名只签 host（与 X-Amz-SignedHeaders=host 对齐）；普通请求签 host + 两个 x-amz-* 头。
        String canonicalRequest;
        String payload;
        if (presign)
        {
            payload = "UNSIGNED-PAYLOAD";
            canonicalRequest = $"{method}\n{canonicalUri}\n{canonicalQuery}\n" +
                $"host:{host}\n" +
                $"\n" +
                $"host\n{payload}";
        }
        else
        {
            payload = payloadHash ?? _emptyHash;
            canonicalRequest = $"{method}\n{canonicalUri}\n{canonicalQuery}\n" +
                $"host:{host}\nx-amz-content-sha256:{payload}\nx-amz-date:{amzDate}\n" +
                $"\n" +
                $"host;x-amz-content-sha256;x-amz-date\n{payload}";
        }

        var sts = $"AWS4-HMAC-SHA256\n{amzDate}\n{scope}\n{Sha256Hex(canonicalRequest)}";

        var key = HmacSha256(Encoding.UTF8.GetBytes("AWS4" + Secret), dateStamp);
        key = HmacSha256(key, Region);
        key = HmacSha256(key, "s3");
        key = HmacSha256(key, "aws4_request");
        // SigV4 规范要求十六进制哈希与签名一律小写；大写会导致服务端算出的签名不匹配
        var signature = Convert.ToHexString(HmacSha256(key, sts)).ToLowerInvariant();

        var url = uri.AbsoluteUri;
        if (presign)
            return (url + "?" + canonicalQuery + "&X-Amz-Signature=" + signature, host, amzDate, signature);

        var auth = $"AWS4-HMAC-SHA256 Credential={AppId}/{scope}, SignedHeaders=host;x-amz-content-sha256;x-amz-date, Signature={signature}";
        return (url, host, amzDate, auth);
    }

    private static String Sha256Hex(String data)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(data));
        // SigV4 要求小写十六进制
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static Byte[] HmacSha256(Byte[] key, String data)
    {
        using var hmac = new HMACSHA256(key);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
    }

    /// <summary>URI编码。按RFC3986编码，保留安全字符</summary>
    /// <param name="value">待编码字符串</param>
    /// <param name="encodeSlash">是否编码斜杠。为真时斜杠编码为 %2F，为假时原样保留（用于路径分段拼接）</param>
    /// <returns></returns>
    private static String UriEncode(String value, Boolean encodeSlash)
    {
        var sb = Pool.StringBuilder.Get();
        foreach (var b in Encoding.UTF8.GetBytes(value))
        {
            var c = (Char)b;
            if (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' ||
                c == '-' || c == '_' || c == '.' || c == '~' || c == '/' && !encodeSlash)
                sb.Append(c);
            else
                sb.Append('%').Append(b.ToString("X2"));
        }
        return sb.Return(true);
    }

    /// <summary>编码路径。逐段编码，保留斜杠分隔符</summary>
    /// <param name="path">路径</param>
    /// <returns></returns>
    private static String EncodePath(String path)
    {
        var parts = path.Split('/');
        for (var i = 0; i < parts.Length; i++)
            parts[i] = UriEncode(parts[i], false);

        return String.Join("/", parts);
    }
    #endregion

    #region 日志
    /// <summary>写日志</summary>
    /// <param name="format">格式化字符串</param>
    /// <param name="args">参数</param>
    public void WriteLog(String format, params Object?[] args) => Log?.Info(format, args);

    /// <summary>销毁</summary>
    public void Dispose() => _client?.Dispose();
    #endregion
}
