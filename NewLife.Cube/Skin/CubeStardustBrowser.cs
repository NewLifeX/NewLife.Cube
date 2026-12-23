using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using NewLife.Log;
using Stardust;
using Stardust.Monitors;

namespace NewLife.Cube;

/// <summary>星尘浏览器埋点辅助。解析配置、向 SPA 入口页注入 loader 与链路 meta，并处理中转上报</summary>
internal static class CubeStardustBrowser
{
    #region 常量与字段
    private const String DefaultReportPath = "/stardust/collect";
    private static readonly Regex _traceparentRegex = new("^00-[0-9a-f]{32}-[0-9a-f]{16}-[0-9a-f]{2}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex _traceparentMetaRegex = new(@"<meta[^>]*\bname\s*=\s*[""']?traceparent[""']?[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static Int32 _incompleteWarned;
    #endregion

    #region 配置解析
    /// <summary>有效浏览器埋点配置</summary>
    internal sealed class BrowserConfig
    {
        /// <summary>应用标识</summary>
        public String AppId { get; init; }

        /// <summary>星尘服务端地址（已去掉末尾斜杠）</summary>
        public String Server { get; init; }

        /// <summary>loader 脚本地址</summary>
        public String LoaderUrl { get; init; }

        /// <summary>直报模式配置端点</summary>
        public String ConfigUrl { get; init; }

        /// <summary>直报模式令牌端点</summary>
        public String TokenUrl { get; init; }

        /// <summary>中转模式上报路径</summary>
        public String ReportUrl { get; init; }

        /// <summary>是否中转模式</summary>
        public Boolean Relay { get; init; }

        /// <summary>采样率</summary>
        public Double SampleRate { get; init; }

        /// <summary>忽略的 URL 规则</summary>
        public String IgnoreUrls { get; init; }

        /// <summary>禁用的自动埋点类型</summary>
        public String Disabled { get; init; }

        /// <summary>跨域链路传播目标</summary>
        public String TraceTargets { get; init; }

        /// <summary>发布版本</summary>
        public String Release { get; init; }

        /// <summary>是否调试模式</summary>
        public Boolean Debug { get; init; }
    }

    /// <summary>解析有效配置。未启用或缺少 AppId/Server 时返回空，并只记录一次告警</summary>
    /// <param name="setting">魔方设置</param>
    /// <returns>有效配置；不可注入时为空</returns>
    public static BrowserConfig? Resolve(CubeSetting? setting)
    {
        if (setting == null || !setting.StardustBrowserEnabled) return null;

        var star = StarSetting.Current;
        var appId = FirstNonEmpty(setting.StardustBrowserAppId, star?.AppKey);
        var server = FirstNonEmpty(setting.StardustBrowserServer, star?.Server)?.TrimEnd('/');
        if (appId.IsNullOrEmpty() || server.IsNullOrEmpty())
        {
            WarnIncomplete();
            return null;
        }

        var appIdTrimmed = appId.Trim();
        var sampleRate = setting.StardustBrowserSampleRate;
        if (Double.IsNaN(sampleRate)) sampleRate = 1;
        sampleRate = Math.Clamp(sampleRate, 0, 1);

        return new BrowserConfig
        {
            AppId = appIdTrimmed,
            Server = server,
            LoaderUrl = FirstNonEmpty(setting.StardustBrowserLoader, server + "/stardust/sdk/loader.js"),
            ConfigUrl = EnsureAppId(FirstNonEmpty(setting.StardustBrowserConfigUrl, server + "/stardust/browser-config"), appIdTrimmed),
            TokenUrl = FirstNonEmpty(setting.StardustBrowserTokenUrl, server + "/stardust/browser-token"),
            ReportUrl = ResolveReportPath(setting),
            Relay = IsRelayMode(setting),
            SampleRate = sampleRate,
            IgnoreUrls = Clean(setting.StardustBrowserIgnoreUrls),
            Disabled = Clean(setting.StardustBrowserDisabled),
            TraceTargets = Clean(setting.StardustBrowserTraceTargets),
            Release = Clean(setting.StardustBrowserRelease),
            Debug = setting.StardustBrowserDebug,
        };
    }

    /// <summary>是否启用且处于 relay 模式</summary>
    /// <param name="setting">魔方设置</param>
    /// <returns></returns>
    public static Boolean IsRelayMode(CubeSetting? setting) =>
        setting != null && setting.StardustBrowserEnabled &&
        String.Equals(setting.StardustBrowserMode?.Trim(), "relay", StringComparison.OrdinalIgnoreCase);

    /// <summary>解析中转上报路径。缺省或非法时回退 /stardust/collect</summary>
    /// <param name="setting">魔方设置</param>
    /// <returns></returns>
    public static String ResolveReportPath(CubeSetting? setting)
    {
        var path = setting?.StardustBrowserReportPath?.Trim();
        if (path.IsNullOrEmpty()) return DefaultReportPath;
        if (!path.StartsWith('/')) path = "/" + path;
        if (path == "/" || path.IndexOfAny(new[] { '?', '#', ' ', '\t', '\r', '\n' }) >= 0 || path.Contains("//"))
            return DefaultReportPath;

        return path;
    }

    private static String? FirstNonEmpty(String? first, String? second) => !first.IsNullOrWhiteSpace() ? first.Trim() : (!second.IsNullOrWhiteSpace() ? second.Trim() : null);

    private static String? Clean(String? value) => value.IsNullOrWhiteSpace() ? null : value.Trim();

    /// <summary>给配置端点补上 appId 查询参数，已有同名参数时保持原样</summary>
    private static String EnsureAppId(String url, String appId)
    {
        if (url.IsNullOrEmpty() || appId.IsNullOrEmpty()) return url;

        var hash = url.IndexOf('#');
        var body = hash >= 0 ? url[..hash] : url;
        var fragment = hash >= 0 ? url[hash..] : "";
        var queryIndex = body.IndexOf('?');
        if (queryIndex >= 0)
        {
            var query = body[(queryIndex + 1)..];
            foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var eq = pair.IndexOf('=');
                var key = eq >= 0 ? pair[..eq] : pair;
                if (key.EqualIgnoreCase("appId")) return url;
            }

            return body + (query.Length > 0 ? "&appId=" : "appId=") + Uri.EscapeDataString(appId) + fragment;
        }

        return body + "?appId=" + Uri.EscapeDataString(appId) + fragment;
    }

    private static void WarnIncomplete()
    {
        if (Interlocked.Exchange(ref _incompleteWarned, 1) != 0) return;

        XTrace.WriteLine(L.TLog("Stardust browser telemetry is enabled but AppId/Server is not configured; SPA pages are served unchanged"));
    }
    #endregion

    #region 链路与注入
    /// <summary>读取当前请求的 DefaultSpan.Current 并生成 W3C traceparent；取不到或非法时返回空</summary>
    /// <returns>W3C traceparent 或空</returns>
    public static String? GetTraceparent()
    {
        var span = DefaultSpan.Current;
        if (span == null) return null;

        var flag = span is DefaultSpan ds ? ds.TraceFlag : (Byte)1;
        var value = $"00-{span.TraceId}-{span.Id}-{flag:x2}";

        return IsValidTraceparent(value) ? value : null;
    }

    /// <summary>校验 W3C traceparent 四段格式。TraceId/SpanId 不能全零</summary>
    /// <param name="value">traceparent 值</param>
    /// <returns></returns>
    public static Boolean IsValidTraceparent(String? value)
    {
        if (value.IsNullOrEmpty() || !_traceparentRegex.IsMatch(value)) return false;

        var parts = value.Split('-');
        return !parts[1].All(e => e == '0') && !parts[2].All(e => e == '0');
    }

    /// <summary>向入口页注入 traceparent meta 与星尘 loader。已有 data-stardust-app 时不重复注入 loader</summary>
    /// <param name="html">原入口页 HTML</param>
    /// <param name="config">有效配置</param>
    /// <param name="traceparent">W3C traceparent，为空或非法时不注入 meta</param>
    /// <returns>注入后的 HTML</returns>
    public static String Inject(String html, BrowserConfig? config, String? traceparent)
    {
        if (String.IsNullOrEmpty(html) || config == null) return html;

        var insertion = new StringBuilder(512);
        if (!traceparent.IsNullOrEmpty() && IsValidTraceparent(traceparent) && !_traceparentMetaRegex.IsMatch(html))
            insertion.Append("<meta name=\"traceparent\" content=\"").Append(Escape(traceparent)).Append("\">");

        if (!html.Contains("data-stardust-app", StringComparison.OrdinalIgnoreCase))
        {
            if (insertion.Length > 0) insertion.Append('\n');

            insertion.Append("<script src=\"").Append(Escape(config.LoaderUrl)).Append('"');
            AppendAttr(insertion, "data-stardust-app", config.AppId);
            if (config.Relay)
            {
                AppendAttr(insertion, "data-stardust-mode", "relay");
                AppendAttr(insertion, "data-stardust-report", config.ReportUrl);
            }
            else
            {
                AppendAttr(insertion, "data-stardust-config", config.ConfigUrl);
                AppendAttr(insertion, "data-stardust-token", config.TokenUrl);
                AppendAttr(insertion, "data-stardust-server", config.Server);
            }
            if (config.SampleRate < 1)
                AppendAttr(insertion, "data-stardust-sample", config.SampleRate.ToString("0.####", CultureInfo.InvariantCulture));
            AppendAttr(insertion, "data-stardust-ignore", config.IgnoreUrls);
            AppendAttr(insertion, "data-stardust-disabled", config.Disabled);
            AppendAttr(insertion, "data-stardust-trace-targets", config.TraceTargets);
            AppendAttr(insertion, "data-stardust-release", config.Release);
            if (config.Debug) AppendAttr(insertion, "data-stardust-debug", "true");
            insertion.Append(" defer></script>");
        }

        if (insertion.Length == 0) return html;

        // 注入到 </head> 前；没有 head 时退到 </body> 前，仍没有则追加到末尾
        var index = FindInsertIndex(html);
        var sb = new StringBuilder(html.Length + insertion.Length + 2);
        sb.Append(html, 0, index).Append('\n').Append(insertion).Append('\n').Append(html, index, html.Length - index);

        return sb.ToString();
    }

    private static Int32 FindInsertIndex(String html)
    {
        var index = html.LastIndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        if (index >= 0) return index;

        index = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        return index >= 0 ? index : html.Length;
    }

    private static void AppendAttr(StringBuilder sb, String name, String? value)
    {
        if (value.IsNullOrEmpty()) return;

        sb.Append(' ').Append(name).Append("=\"").Append(Escape(value)).Append('"');
    }

    private static String Escape(String value) => WebUtility.HtmlEncode(value);
    #endregion

    #region 中转端点
    /// <summary>注册中转上报端点。路径在启动时读取设置，处理时始终按当前设置判断是否启用 relay</summary>
    /// <param name="endpoints">端点路由构建器</param>
    public static void MapCollect(IEndpointRouteBuilder endpoints)
    {
        var limiter = new SlidingWindowRateLimiter();
        var clients = new RelayClientCache();

        endpoints.Map(ResolveReportPath(CubeSetting.Current), context => HandleCollectAsync(context, clients, limiter));
    }

    private static async Task HandleCollectAsync(HttpContext context, RelayClientCache clients, SlidingWindowRateLimiter limiter)
    {
        var setting = CubeSetting.Current;
        if (!IsRelayMode(setting))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (!HttpMethods.IsPost(context.Request.Method))
        {
            context.Response.Headers["Allow"] = "POST";
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        var config = Resolve(setting);
        var star = StarSetting.Current;
        if (config == null || star == null || star.Secret.IsNullOrEmpty())
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await WriteJsonAsync(context, new { code = 503, message = "Stardust relay is not configured." });
            return;
        }

        var ip = ResolveClientIp(context);
        if (!limiter.TryAcquire(ip, setting.StardustBrowserRateLimit))
        {
            context.Response.Headers["Retry-After"] = "60";
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await WriteJsonAsync(context, new { code = 429, message = "Too many requests." });
            return;
        }

        var mediaType = context.Request.ContentType?.Split(';')[0].Trim();
        if (!String.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            return;
        }

        if (!IsSameOrigin(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var max = setting.StardustBrowserMaxBodySize > 0 ? setting.StardustBrowserMaxBodySize : 1024 * 1024;
        if (context.Request.ContentLength > max)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }

        using var body = new MemoryStream();
        var buffer = new Byte[8192];
        Int32 read;
        while ((read = await context.Request.Body.ReadAsync(buffer.AsMemory(), context.RequestAborted)) > 0)
        {
            if (body.Length + read > max)
            {
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                return;
            }
            body.Write(buffer, 0, read);
        }

        if (body.Length == 0)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await WriteJsonAsync(context, new { code = 400, message = "The telemetry payload is required." });
            return;
        }

        body.Position = 0;
        try
        {
            var client = clients.Get(config.Server, config.AppId, star.Secret, max);
            await client.ForwardAsync(body, ip, context.RequestAborted);

            context.Response.StatusCode = StatusCodes.Status200OK;
            await WriteJsonAsync(context, new { code = 0 });
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // 浏览器已断开
        }
        catch (InvalidOperationException ex)
        {
            XTrace.WriteException(ex);
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await WriteJsonAsync(context, new { code = 503, message = "Stardust relay is not configured." });
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            context.Response.StatusCode = StatusCodes.Status502BadGateway;
            await WriteJsonAsync(context, new { code = 502, message = "Stardust relay failed." });
        }
    }

    /// <summary>解析真实客户端 IP。优先取 X-Forwarded-For 首段，非法时回退连接地址</summary>
    /// <param name="context">请求上下文</param>
    /// <returns>合法 IP 或 unknown</returns>
    public static String ResolveClientIp(HttpContext context)
    {
        var xff = context.Request.Headers["X-Forwarded-For"].ToString();
        if (!xff.IsNullOrEmpty())
        {
            var first = xff.Split(',')[0].Trim();
            if (IPAddress.TryParse(first, out var address)) return address.ToString();
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private static Boolean IsSameOrigin(HttpRequest request)
    {
        var origin = request.Headers.Origin.ToString();
        if (!origin.IsNullOrEmpty()) return IsSameOrigin(origin, request);

        var referer = request.Headers.Referer.ToString();
        if (!referer.IsNullOrEmpty()) return IsSameOrigin(referer, request);

        // 非浏览器客户端可能不带 Origin/Referer；无来源头时放行，由 Content-Type、大小上限与限流兜底
        return true;
    }

    private static Boolean IsSameOrigin(String value, HttpRequest request)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return false;

        // 兼容反向代理终止 TLS：优先读取首个 X-Forwarded-Proto/X-Forwarded-Host，未设置时回退请求本身
        // 只有可信代理才允许传入这些头；直连部署应剥离客户端自带的转发头
        var scheme = FirstHeader(request, "X-Forwarded-Proto") ?? request.Scheme;
        var authority = FirstHeader(request, "X-Forwarded-Host") ?? request.Host.Value;
        if (!Uri.TryCreate($"{scheme}://{authority}", UriKind.Absolute, out var expected)) return false;

        return uri.Scheme.EqualIgnoreCase(expected.Scheme) && uri.Host.EqualIgnoreCase(expected.Host) && uri.Port == expected.Port;
    }

    private static String? FirstHeader(HttpRequest request, String name)
    {
        var text = request.Headers[name].ToString();
        if (text.IsNullOrEmpty()) return null;

        var first = text.Split(',')[0].Trim();
        return first.IsNullOrEmpty() ? null : first;
    }

    private static Task WriteJsonAsync(HttpContext context, Object value) => context.Response.WriteAsJsonAsync(value, context.RequestAborted);
    #endregion

    #region 中转辅助
    /// <summary>按 IP 的内存滑动窗口限流</summary>
    private sealed class SlidingWindowRateLimiter
    {
        private const Int64 WindowMs = 60_000;
        private readonly Object _lock = new();
        private readonly Dictionary<String, Queue<Int64>> _windows = new(StringComparer.Ordinal);

        public Boolean TryAcquire(String key, Int32 limit)
        {
            if (limit <= 0) return true;

            var now = Environment.TickCount64;
            lock (_lock)
            {
                if (!_windows.TryGetValue(key, out var queue))
                {
                    if (_windows.Count >= 4096) Prune(now);

                    queue = new Queue<Int64>();
                    _windows[key] = queue;
                }

                while (queue.Count > 0 && now - queue.Peek() >= WindowMs) queue.Dequeue();
                if (queue.Count >= limit) return false;

                queue.Enqueue(now);
                return true;
            }
        }

        private void Prune(Int64 now)
        {
            var expired = new List<String>();
            foreach (var item in _windows)
            {
                var queue = item.Value;
                while (queue.Count > 0 && now - queue.Peek() >= WindowMs) queue.Dequeue();
                if (queue.Count == 0) expired.Add(item.Key);
            }

            foreach (var key in expired) _windows.Remove(key);
        }
    }

    /// <summary>按服务端配置复用 BrowserRelayClient（复用登录令牌），配置变化时重建</summary>
    private sealed class RelayClientCache
    {
        private readonly Object _lock = new();
        private BrowserRelayClient? _client;
        private String? _key;

        public BrowserRelayClient Get(String server, String appId, String secret, Int32 maxBodySize)
        {
            var key = $"{server}\n{appId}\n{secret}\n{maxBodySize}";
            lock (_lock)
            {
                if (_client != null && _key == key) return _client;

                var old = _client;
                _client = new BrowserRelayClient(server, appId, secret) { MaxBodySize = maxBodySize };
                _key = key;
                old?.Dispose();

                return _client;
            }
        }
    }
    #endregion
}
