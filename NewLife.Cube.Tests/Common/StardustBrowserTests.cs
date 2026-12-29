using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using NewLife.Log;
using Stardust;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>
/// 星尘浏览器埋点测试。覆盖 SPA 入口页注入（默认开启、缺地址跳过、关闭开关、直报、中转、转义、已有 loader、traceparent）、
/// 静态资源与缺失资源不回退，以及中转端点的转发、限流、来源校验和错误处理。
/// 测试会改写全局 CubeSetting.Current/StarSetting.Current，统一放进 CubeSkin 串行集合。
/// </summary>
[Collection("CubeSkin")]
public class StardustBrowserTests
{
    #region 辅助
    private sealed class Scope : IDisposable
    {
        private readonly CubeSetting _cube;
        private readonly StarSetting _star;

        public Scope(CubeSetting cube, StarSetting? star = null)
        {
            _cube = CubeSetting.Current;
            _star = StarSetting.Current;
            CubeSetting.Current = cube;
            if (star != null) StarSetting.Current = star;
        }

        public void Dispose()
        {
            CubeSetting.Current = _cube;
            StarSetting.Current = _star;
        }
    }

    private static CubeSetting NewCube(String mode = "direct", String appId = "MyWeb", String server = "https://star.example.com:6600") => new()
    {
        SpaSkin = "StardustFake",
        StardustBrowserEnabled = true,
        StardustBrowserMode = mode,
        StardustBrowserAppId = appId,
        StardustBrowserServer = server,
    };

    private static async Task<(WebApplication App, HttpClient Client)> StartAsync(Boolean autoRegistration = false, DefaultSpan? span = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        if (autoRegistration) builder.Services.AddSingleton<CubeSkinManager>();

        var app = builder.Build();
        if (autoRegistration)
        {
            // 模拟 UseCube 内部：RegisterSkins 后由 MapFallback 注册回退
            var manager = CubeSkinService.RegisterSkins(app);
            Assert.NotNull(manager);
            CubeSkinService.MapFallback(app, manager);
            app.UseCubeSkin(app.Environment, "StardustFake");
        }
        else
        {
            app.UseCubeSkin(app.Environment);
        }

        if (span != null)
        {
            app.Use(async (context, next) =>
            {
                var old = DefaultSpan.Current;
                DefaultSpan.Current = span;
                try
                {
                    await next();
                }
                finally
                {
                    DefaultSpan.Current = old;
                }
            });
        }

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();

        return (app, new HttpClient { BaseAddress = new Uri(address) });
    }

    private static async Task StopAsync(WebApplication app, HttpClient client)
    {
        try
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
        finally
        {
            client.Dispose();
        }
    }

    private static async Task<HttpResponseMessage> PostJsonAsync(HttpClient client, String path, String json, String? origin = null, String? referer = null, String? xff = null, String contentType = "application/json", String? forwardedProto = null, String? forwardedHost = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new StringContent(json, Encoding.UTF8, contentType),
        };
        if (origin != null) request.Headers.TryAddWithoutValidation("Origin", origin);
        if (referer != null) request.Headers.TryAddWithoutValidation("Referer", referer);
        if (xff != null) request.Headers.TryAddWithoutValidation("X-Forwarded-For", xff);
        if (forwardedProto != null) request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", forwardedProto);
        if (forwardedHost != null) request.Headers.TryAddWithoutValidation("X-Forwarded-Host", forwardedHost);

        return await client.SendAsync(request);
    }

    private static String OriginOf(HttpClient client) => client.BaseAddress!.GetLeftPart(UriPartial.Authority);

    /// <summary>极简星尘服务端桩：OAuth/Token 发放令牌，Trace/ReportRelay 记录请求</summary>
    private sealed class RelayStub : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly Object _lock = new();

        public String Server { get; }
        public Boolean FailRelay { get; set; }
        public Int32 TokenCalls { get; private set; }
        public Int32 RelayCalls { get; private set; }
        public String? LastQuery { get; private set; }
        public String? LastAuthorization { get; private set; }
        public String LastBody { get; private set; } = "";

        public RelayStub()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();

            Server = $"http://127.0.0.1:{port}";
            _listener.Prefixes.Add(Server + "/");
            _listener.Start();
            _ = Task.Run(LoopAsync);
        }

        private async Task LoopAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = await _listener.GetContextAsync();
                }
                catch
                {
                    return;
                }

                await RespondAsync(ctx);
            }
        }

        private async Task RespondAsync(HttpListenerContext ctx)
        {
            try
            {
                var path = ctx.Request.Url?.AbsolutePath;
                var status = 200;
                String json;
                if (path.EqualIgnoreCase("/OAuth/Token"))
                {
                    lock (_lock) TokenCalls++;
                    json = "{\"code\":0,\"data\":{\"access_token\":\"stub-token\",\"token_type\":\"Bearer\",\"expire_in\":3600}}";
                }
                else if (path.EqualIgnoreCase("/Trace/ReportRelay"))
                {
                    using (var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        var body = await reader.ReadToEndAsync();
                        lock (_lock)
                        {
                            RelayCalls++;
                            LastQuery = ctx.Request.Url?.Query;
                            LastAuthorization = ctx.Request.Headers["Authorization"];
                            LastBody = body;
                        }
                    }
                    if (FailRelay)
                    {
                        status = 500;
                        json = "{\"code\":500,\"message\":\"upstream failed\"}";
                    }
                    else
                    {
                        json = "{\"code\":0,\"data\":{\"period\":60,\"maxSamples\":2,\"maxErrors\":5,\"excludes\":[\"/health\"]}}";
                    }
                }
                else
                {
                    status = 404;
                    json = "{\"code\":404}";
                }

                var buf = Encoding.UTF8.GetBytes(json);
                ctx.Response.StatusCode = status;
                ctx.Response.ContentType = "application/json";
                ctx.Response.ContentLength64 = buf.Length;
                await ctx.Response.OutputStream.WriteAsync(buf, 0, buf.Length);
                ctx.Response.Close();
            }
            catch
            {
                // 客户端提前断开时忽略
            }
        }

        public void Dispose()
        {
            try
            {
                _listener.Stop();
                _listener.Close();
            }
            catch { }
        }
    }
    #endregion

    #region 注入
    [Fact(DisplayName = "星尘浏览器_魔方设置只保留四个接入项")]
    public void CubeSetting_OnlyExposesFourBrowserProperties()
    {
        var names = typeof(CubeSetting).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(e => e.Name.StartsWith("StardustBrowser", StringComparison.Ordinal))
            .Select(e => e.Name)
            .OrderBy(e => e, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[]
        {
            "StardustBrowserAppId",
            "StardustBrowserEnabled",
            "StardustBrowserMode",
            "StardustBrowserServer",
        }, names);
        Assert.True(new CubeSetting().StardustBrowserEnabled);
    }

    [Fact(DisplayName = "星尘浏览器_开关关闭时入口页原样输出")]
    public async Task DefaultDisabled_DoesNotInject()
    {
        var cube = new CubeSetting
        {
            SpaSkin = "StardustFake",
            StardustBrowserEnabled = false,
            StardustBrowserAppId = "MyWeb",
            StardustBrowserServer = "https://star.example.com:6600",
        };
        using var scope = new Scope(cube, new StarSetting());
        var (app, client) = await StartAsync();
        try
        {
            var rs = await client.GetAsync("/cube/user/list?page=2");
            var html = await rs.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, rs.StatusCode);
            Assert.Contains("<div id=\"app\"></div>", html);
            Assert.DoesNotContain("data-stardust", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("name=\"traceparent\"", html, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("no-cache", rs.Headers.CacheControl?.ToString());
            Assert.Equal("text/html", rs.Content.Headers.ContentType?.MediaType);
            Assert.Equal("utf-8", rs.Content.Headers.ContentType?.CharSet);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_默认开启但未配置星尘地址时静默跳过")]
    public async Task DefaultEnabled_WithoutServer_SkipsInjection()
    {
        using var scope = new Scope(new CubeSetting { SpaSkin = "StardustFake" }, new StarSetting());
        var (app, client) = await StartAsync();
        try
        {
            var rs = await client.GetAsync("/");
            var html = await rs.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, rs.StatusCode);
            Assert.Contains("<div id=\"app\"></div>", html);
            Assert.DoesNotContain("data-stardust", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("loader.js", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("name=\"traceparent\"", html, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_配置地址但缺少AppId时不注入")]
    public async Task EnabledWithServerButNoAppId_SkipsInjection()
    {
        var cube = new CubeSetting
        {
            SpaSkin = "StardustFake",
            StardustBrowserServer = "https://star.example.com:6600",
        };
        using var scope = new Scope(cube, new StarSetting());
        var (app, client) = await StartAsync();
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.Contains("<div id=\"app\"></div>", html);
            Assert.DoesNotContain("data-stardust", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("name=\"traceparent\"", html, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_直报模式注入配置并转义属性")]
    public async Task Direct_InjectsEscapedAttributes()
    {
        var cube = NewCube();
        cube.StardustBrowserAppId = "My\"App<&";
        cube.StardustBrowserServer = "https://star.example.com:6600/";

        using var scope = new Scope(cube);
        var (app, client) = await StartAsync();
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.Contains("<script src=\"https://star.example.com:6600/loader.js\"", html);
            Assert.DoesNotContain("/stardust/sdk/loader.js", html);
            Assert.Contains("data-stardust-app=\"My&quot;App&lt;&amp;\"", html);
            Assert.Contains("data-stardust-server=\"https://star.example.com:6600\"", html);
            Assert.Contains(" defer></script>", html);
            Assert.DoesNotContain("data-stardust-mode", html);
            Assert.DoesNotContain("data-stardust-config", html);
            Assert.DoesNotContain("data-stardust-token", html);
            Assert.DoesNotContain("data-stardust-sample", html);
            Assert.DoesNotContain("data-stardust-ignore", html);
            Assert.DoesNotContain("data-stardust-disabled", html);
            Assert.DoesNotContain("data-stardust-trace-targets", html);
            Assert.DoesNotContain("data-stardust-release", html);
            Assert.DoesNotContain("data-stardust-debug", html);
            Assert.DoesNotContain("My\"App", html);

            var script = html.IndexOf("<script src=", StringComparison.OrdinalIgnoreCase);
            var headEnd = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            Assert.True(script >= 0 && script < headEnd);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_配置不全时入口页原样输出")]
    public async Task IncompleteConfig_ServesUnchanged()
    {
        var cube = new CubeSetting { SpaSkin = "StardustFake" };
        using var scope = new Scope(cube, new StarSetting());
        var (app, client) = await StartAsync();
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.Contains("<div id=\"app\"></div>", html);
            Assert.DoesNotContain("data-stardust", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("traceparent", html, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_直报默认取StarSetting并支持覆盖")]
    public async Task Direct_DefaultsFromStarSetting_AndOverrides()
    {
        var star = new StarSetting { Server = "https://star.default:6600", AppKey = "DefaultApp", Secret = "secret" };
        var cube = new CubeSetting { SpaSkin = "StardustFake" };

        using var scope = new Scope(cube, star);
        var (app, client) = await StartAsync();
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();
            Assert.Contains("data-stardust-app=\"DefaultApp\"", html);
            Assert.Contains("src=\"https://star.default:6600/loader.js\"", html);
            Assert.Contains("data-stardust-server=\"https://star.default:6600\"", html);
            Assert.DoesNotContain("data-stardust-sample", html);

            CubeSetting.Current.StardustBrowserAppId = "OverrideApp";
            CubeSetting.Current.StardustBrowserServer = "https://star.override:6600/";

            html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();
            Assert.Contains("src=\"https://star.override:6600/loader.js\"", html);
            Assert.Contains("data-stardust-app=\"OverrideApp\"", html);
            Assert.Contains("data-stardust-server=\"https://star.override:6600\"", html);
            Assert.DoesNotContain("data-stardust-config", html);
            Assert.DoesNotContain("data-stardust-token", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_HTTPS入口页跳过HTTP loader避免混合内容")]
    public async Task SecurePage_WithHttpServer_SkipsInjection()
    {
        using var scope = new Scope(NewCube(server: "http://star.example.com:6600"));
        var (app, client) = await StartAsync();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/");
            request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
            var rs = await client.SendAsync(request);
            var html = await rs.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, rs.StatusCode);
            Assert.Contains("<div id=\"app\"></div>", html);
            Assert.DoesNotContain("loader.js", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("data-stardust", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("name=\"traceparent\"", html, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_HTTPS入口页保留HTTPS loader")]
    public async Task SecurePage_WithHttpsServer_Injects()
    {
        using var scope = new Scope(NewCube(server: "https://star.example.com:6600"));
        var (app, client) = await StartAsync();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/");
            request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
            var rs = await client.SendAsync(request);
            var html = await rs.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, rs.StatusCode);
            Assert.Contains("<script src=\"https://star.example.com:6600/loader.js\"", html);
            Assert.Contains("data-stardust-app=\"MyWeb\"", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_解析配置时在HTTPS页面拦截HTTP服务地址")]
    public void Resolve_HttpsPage_WithHttpServer_ReturnsNull()
    {
        var cube = NewCube(server: "http://star.example.com:6600");

        Assert.Null(CubeStardustBrowser.Resolve(cube, "https"));
        Assert.NotNull(CubeStardustBrowser.Resolve(cube, "http"));
    }

    [Fact(DisplayName = "星尘浏览器_中转模式只额外注入mode")]
    public async Task Relay_InjectsModeOnly()
    {
        var cube = NewCube("relay", "RelayApp", "https://star.example.com:6600");

        using var scope = new Scope(cube);
        var (app, client) = await StartAsync();
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.Contains("<script src=\"https://star.example.com:6600/loader.js\"", html);
            Assert.Contains("data-stardust-app=\"RelayApp\"", html);
            Assert.Contains("data-stardust-mode=\"relay\"", html);
            Assert.Contains("data-stardust-server=\"https://star.example.com:6600\"", html);
            Assert.DoesNotContain("data-stardust-report", html);
            Assert.DoesNotContain("data-stardust-config", html);
            Assert.DoesNotContain("data-stardust-token", html);
            Assert.DoesNotContain("data-stardust-sample", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_模板已有loader时不重复注入")]
    public async Task ExistingLoader_IsNotDuplicated()
    {
        var cube = NewCube("direct", "Injected", "https://star.example.com:6600");
        cube.SpaSkin = "StardustPreloaded";

        using var scope = new Scope(cube);
        var (app, client) = await StartAsync();
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.Equal(1, html.Split("data-stardust-app").Length - 1);
            Assert.Contains("data-stardust-app=\"Existing\"", html);
            Assert.DoesNotContain("data-stardust-app=\"Injected\"", html);
            Assert.Equal(1, html.Split("<script").Length - 1);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_无head时注入到body前")]
    public async Task NoHead_InjectsBeforeBodyEnd()
    {
        var cube = NewCube();
        cube.SpaSkin = "StardustNoHead";

        using var scope = new Scope(cube);
        var (app, client) = await StartAsync();
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            var script = html.IndexOf("<script src=", StringComparison.OrdinalIgnoreCase);
            var bodyEnd = html.IndexOf("</body>", StringComparison.OrdinalIgnoreCase);
            Assert.True(script >= 0 && script < bodyEnd);
            Assert.Contains("data-stardust-app=\"MyWeb\"", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_存在DefaultSpan时注入traceparent meta")]
    public async Task Traceparent_IsInjectedBeforeHeadEnd()
    {
        var span = new DefaultSpan
        {
            TraceId = "0123456789abcdef0123456789abcdef",
            Id = "0123456789abcdef",
            TraceFlag = 1,
        };

        using var scope = new Scope(NewCube());
        var (app, client) = await StartAsync(span: span);
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.Contains("<meta name=\"traceparent\" content=\"00-0123456789abcdef0123456789abcdef-0123456789abcdef-01\">", html);
            var meta = html.IndexOf("<meta name=\"traceparent\"", StringComparison.OrdinalIgnoreCase);
            var headEnd = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            Assert.True(meta >= 0 && meta < headEnd);
            Assert.Contains("data-stardust-app=\"MyWeb\"", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_非法traceparent不注入")]
    public async Task Traceparent_Invalid_IsSkipped()
    {
        var span = new DefaultSpan { TraceId = "not-hex", Id = "0123456789abcdef", TraceFlag = 1 };

        using var scope = new Scope(NewCube());
        var (app, client) = await StartAsync(span: span);
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.DoesNotContain("name=\"traceparent\"", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("data-stardust-app=\"MyWeb\"", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }
    #endregion

    #region 回退与静态资源
    [Fact(DisplayName = "星尘浏览器_静态资源与缺失资源不受影响")]
    public async Task StaticAndMissingAssets_AreUnchanged()
    {
        using var scope = new Scope(NewCube());
        var (app, client) = await StartAsync();
        try
        {
            var js = await client.GetAsync("/app.js");
            var script = await js.Content.ReadAsStringAsync();
            Assert.True(js.IsSuccessStatusCode);
            Assert.Equal("stardust-js", script);
            Assert.DoesNotContain("data-stardust", script);

            var missing = await client.GetAsync("/assets/not-exists.js");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

            var post = await client.PostAsync("/cube/user/list", new StringContent("{}", Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.MethodNotAllowed, post.StatusCode);
            Assert.Contains("GET", post.Content.Headers.Allow);
            Assert.Contains("HEAD", post.Content.Headers.Allow);

            var spa = await client.GetAsync("/cube/user/list?page=2");
            var html = await spa.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, spa.StatusCode);
            Assert.Contains("data-stardust-app=\"MyWeb\"", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_启用注入后仍支持运行时切换皮肤")]
    public async Task Enabled_StillSwitchesSkinAtRuntime()
    {
        using var scope = new Scope(NewCube());
        var (app, client) = await StartAsync();
        try
        {
            var first = await (await client.GetAsync("/")).Content.ReadAsStringAsync();
            Assert.Contains("data-stardust-app=\"MyWeb\"", first);

            CubeSetting.Current.SpaSkin = "FakeB";

            var second = await (await client.GetAsync("/")).Content.ReadAsStringAsync();
            Assert.Contains("FakeB-index", second);
            Assert.Contains("data-stardust-app=\"MyWeb\"", second);
            Assert.Equal("B-js", await (await client.GetAsync("/app.js")).Content.ReadAsStringAsync());
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_UseCube自动注册路径同样注入")]
    public async Task AutoRegistration_Path_Injects()
    {
        using var scope = new Scope(NewCube());
        var (app, client) = await StartAsync(autoRegistration: true);
        try
        {
            var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

            Assert.Contains("<div id=\"app\"></div>", html);
            Assert.Contains("data-stardust-app=\"MyWeb\"", html);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }
    #endregion

    #region 中转端点
    [Fact(DisplayName = "星尘浏览器_未启用或直报模式中转端点返回404")]
    public async Task Relay_Disabled_ReturnsNotFound()
    {
        using var scope = new Scope(new CubeSetting { SpaSkin = "StardustFake" });
        var (app, client) = await StartAsync();
        try
        {
            var disabled = await PostJsonAsync(client, "/stardust/collect", "{}");
            Assert.Equal(HttpStatusCode.NotFound, disabled.StatusCode);

            CubeSetting.Current.StardustBrowserEnabled = true;
            CubeSetting.Current.StardustBrowserMode = "direct";

            var direct = await PostJsonAsync(client, "/stardust/collect", "{}");
            Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_中转端点经BrowserRelayClient转发并传递真实IP")]
    public async Task Relay_ForwardsThroughStub()
    {
        using var stub = new RelayStub();
        using var scope = new Scope(NewCube("relay", "", ""), new StarSetting { Server = stub.Server, AppKey = "RelayApp", Secret = "relay-secret" });
        var (app, client) = await StartAsync();
        try
        {
            var origin = OriginOf(client);
            const String payload = "{\"appId\":\"Browser\",\"builders\":[]}";

            var response = await PostJsonAsync(client, "/stardust/collect", payload, origin: origin, xff: "203.0.113.7, 10.0.0.1");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var responseBody = await response.Content.ReadAsStringAsync();
            using (var doc = System.Text.Json.JsonDocument.Parse(responseBody))
            {
                var root = doc.RootElement;
                Assert.Equal(0, root.GetProperty("code").GetInt32());
                var data = root.GetProperty("data");
                Assert.Equal(2, data.GetProperty("maxSamples").GetInt32());
                Assert.Equal(5, data.GetProperty("maxErrors").GetInt32());
                Assert.Contains("/health", data.GetProperty("excludes").EnumerateArray().Select(e => e.GetString()));
            }
            Assert.Equal(1, stub.TokenCalls);
            Assert.Equal(1, stub.RelayCalls);
            Assert.Equal(payload, stub.LastBody);
            Assert.Contains("clientIp=203.0.113.7", stub.LastQuery);
            Assert.Equal("Bearer stub-token", stub.LastAuthorization);

            // 同源 Referer 也放行，非法 X-Forwarded-For 首段回退连接地址
            var second = await PostJsonAsync(client, "/stardust/collect", payload, referer: origin + "/some/page", xff: "not-an-ip, 10.0.0.1");
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            Assert.Equal(2, stub.RelayCalls);
            Assert.Equal(1, stub.TokenCalls);
            Assert.DoesNotContain("not-an-ip", stub.LastQuery ?? "");
            Assert.Contains("clientIp=127.0.0.1", stub.LastQuery);

            // 反向代理终止 TLS：Origin 为 https，而应用收到的 Scheme 是 http
            var proxied = await PostJsonAsync(client, "/stardust/collect", payload, origin: "https://cube.example.com", xff: "203.0.113.8", forwardedProto: "https", forwardedHost: "cube.example.com");
            Assert.Equal(HttpStatusCode.OK, proxied.StatusCode);
            Assert.Equal(3, stub.RelayCalls);
            Assert.Contains("clientIp=203.0.113.8", stub.LastQuery);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_中转端点拒绝非POST非JSON跨源与大报文")]
    public async Task Relay_RejectsInvalidRequests()
    {
        using var stub = new RelayStub();
        var cube = NewCube("relay", "", "");
        using var scope = new Scope(cube, new StarSetting { Server = stub.Server, AppKey = "RelayApp", Secret = "relay-secret" });
        var (app, client) = await StartAsync();
        try
        {
            var origin = OriginOf(client);
            const String payload = "{\"appId\":\"Browser\"}";

            var get = await client.GetAsync("/stardust/collect");
            Assert.Equal(HttpStatusCode.MethodNotAllowed, get.StatusCode);
            Assert.Contains("POST", get.Content.Headers.Allow);

            var plain = await PostJsonAsync(client, "/stardust/collect", payload, origin: origin, contentType: "text/plain");
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, plain.StatusCode);

            var evilOrigin = await PostJsonAsync(client, "/stardust/collect", payload, origin: "https://evil.example");
            Assert.Equal(HttpStatusCode.Forbidden, evilOrigin.StatusCode);

            var evilReferer = await PostJsonAsync(client, "/stardust/collect", payload, referer: "https://evil.example/page");
            Assert.Equal(HttpStatusCode.Forbidden, evilReferer.StatusCode);

            var big = "{\"data\":\"" + new String('x', 1024 * 1024 + 10) + "\"}";
            var oversize = await PostJsonAsync(client, "/stardust/collect", big, origin: origin);
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversize.StatusCode);

            Assert.Equal(0, stub.RelayCalls);
            Assert.Equal(0, stub.TokenCalls);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_中转按IP限流并返回429")]
    public async Task Relay_RateLimit_PerIp()
    {
        using var stub = new RelayStub();
        var cube = NewCube("relay", "", "");
        using var scope = new Scope(cube, new StarSetting { Server = stub.Server, AppKey = "RelayApp", Secret = "relay-secret" });
        var (app, client) = await StartAsync();
        try
        {
            var origin = OriginOf(client);
            const String payload = "{\"appId\":\"Browser\"}";

            for (var i = 0; i < 120; i++)
            {
                var ok = await PostJsonAsync(client, "/stardust/collect", payload, origin: origin, xff: "198.51.100.20");
                Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            }

            var blocked = await PostJsonAsync(client, "/stardust/collect", payload, origin: origin, xff: "198.51.100.20");
            Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
            Assert.Equal("60", blocked.Headers.GetValues("Retry-After").First());

            var other = await PostJsonAsync(client, "/stardust/collect", payload, origin: origin, xff: "198.51.100.21");
            Assert.Equal(HttpStatusCode.OK, other.StatusCode);
            Assert.Equal(121, stub.RelayCalls);
            Assert.Equal(1, stub.TokenCalls);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }

    [Fact(DisplayName = "星尘浏览器_中转上游失败返回502且不泄露地址密钥")]
    public async Task Relay_UpstreamFailure_ReturnsGeneric502()
    {
        using var stub = new RelayStub { FailRelay = true };
        using var scope = new Scope(NewCube("relay", "", ""), new StarSetting { Server = stub.Server, AppKey = "RelayApp", Secret = "relay-secret" });
        var (app, client) = await StartAsync();
        try
        {
            var response = await PostJsonAsync(client, "/stardust/collect", "{\"appId\":\"Browser\"}", origin: OriginOf(client));

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
            var text = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain(stub.Server, text);
            Assert.DoesNotContain("relay-secret", text);
            Assert.DoesNotContain("127.0.0.1", text);
        }
        finally
        {
            await StopAsync(app, client);
        }
    }
    #endregion
}

/// <summary>测试用皮肤：带 head，用于验证星尘埋点注入</summary>
internal sealed class StardustFakeSkin : ICubeSkin
{
    public String Name => "StardustFake";
    public String DisplayName => "Stardust Fake";
    public IFileProvider CreateFileProvider() => new MemoryFileProvider(new Dictionary<String, String>
    {
        ["index.html"] = "<!doctype html><html><head><title>Fake</title></head><body><div id=\"app\"></div></body></html>",
        ["app.js"] = "stardust-js",
    });
}

/// <summary>测试用皮肤：无 head，仅 body</summary>
internal sealed class StardustNoHeadSkin : ICubeSkin
{
    public String Name => "StardustNoHead";
    public String DisplayName => "Stardust NoHead";
    public IFileProvider CreateFileProvider() => new MemoryFileProvider(new Dictionary<String, String>
    {
        ["index.html"] = "<!doctype html><html><body><div id=\"app\"></div></body></html>",
    });
}

/// <summary>测试用皮肤：模板已自行接入星尘 loader</summary>
internal sealed class StardustPreloadedSkin : ICubeSkin
{
    public String Name => "StardustPreloaded";
    public String DisplayName => "Stardust Preloaded";
    public IFileProvider CreateFileProvider() => new MemoryFileProvider(new Dictionary<String, String>
    {
        ["index.html"] = "<html><head><script src=\"/custom/loader.js\" data-stardust-app=\"Existing\"></script></head><body></body></html>",
    });
}
