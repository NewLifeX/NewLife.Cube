using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NewLife;
using NewLife.Model;
using XCode.Membership;
using Xunit;
using IServer = Microsoft.AspNetCore.Hosting.Server.IServer;

namespace NewLife.Cube.Tests.Common;

/// <summary>单对象元数据管线探针。直接执行真实 ObjectController.Meta，用于验证条件缓存</summary>
[Area("CacheProbe")]
[Route("__cacheprobe/object")]
public sealed class MetaCacheProbeObjectController : ObjectController<MetaCacheProbeConfig>
{
    /// <summary>要展现的对象</summary>
    protected override MetaCacheProbeConfig Value { get; set; } = new();

    /// <summary>匿名调用真实 Meta，便于验证 304</summary>
    /// <returns>页面元数据</returns>
    [AllowAnonymous]
    [HttpGet("meta")]
    public ApiResponse<Object> ProbeMeta() => base.Meta();
}

/// <summary>管线测试用配置对象</summary>
public sealed class MetaCacheProbeConfig
{
    /// <summary>名称</summary>
    [System.ComponentModel.DisplayName("名称")]
    public String Name { get; set; } = "test";
}

/// <summary>实体元数据管线探针。直接执行真实 ReadOnlyEntityController.Meta，用于验证条件缓存</summary>
[Area("CacheProbe")]
[Route("__cacheprobe/entity")]
public sealed class MetaCacheProbeEntityController : ReadOnlyEntityController<User>
{
    /// <summary>匿名调用真实 Meta，便于验证 304</summary>
    /// <returns>页面元数据</returns>
    [AllowAnonymous]
    [HttpGet("meta")]
    public ApiResponse<Object> ProbeMeta() => base.Meta();
}

/// <summary>元数据条件缓存测试。覆盖真实 ASP.NET Core MVC 管线下的 200/304，以及 CheckNotModified 的条件规则</summary>
[Collection("CubeResponseCache")]
public class MetaCachePipelineTests
{
    private sealed class NullManageProvider : ManageProvider
    {
        public override IManageUser? GetCurrent(IServiceProvider? context = null) => null;

        public override void SetCurrent(IManageUser? user, IServiceProvider? context = null) { }
    }

    private sealed class ConditionalProbeController : ControllerBaseX
    {
        public Boolean Check(Object data) => CheckNotModified(data);
    }

    private static Boolean CheckNotModified(HttpContext http, Object data)
    {
        var controller = new ConditionalProbeController
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        return controller.Check(data);
    }

    private static async Task<(WebApplication App, HttpClient Client)> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddControllers().AddApplicationPart(typeof(MetaCachePipelineTests).Assembly);

        var app = builder.Build();
        // 权限过滤器定位菜单后会写入 CurrentMenu；无数据库的测试环境直接提供当前菜单，避免触发菜单查询
        app.Use(async (context, next) =>
        {
            context.Items["CurrentMenu"] = new Menu { Id = 1, Name = "CacheProbe" };
            await next();
        });
        app.MapControllers();

        await app.StartAsync();

        var server = (IServer)app.Services.GetService(typeof(IServer))!;
        var address = server.Features.Get<IServerAddressesFeature>()!.Addresses.First();
        var client = new HttpClient { BaseAddress = new Uri(address) };

        return (app, client);
    }

    [Fact(DisplayName = "CheckNotModified 发出 private no-cache、ETag 与 Vary，并支持弱标签/通配符/多标签命中")]
    public void CheckNotModified_Should_Emit_Meta_Cache_Headers()
    {
        var data = new System.Collections.Generic.Dictionary<String, Object>
        {
            ["name"] = "Alice",
            ["count"] = 1,
        };

        var http1 = new DefaultHttpContext();
        Assert.False(CheckNotModified(http1, data));
        Assert.Equal(200, http1.Response.StatusCode);
        Assert.Equal("private, no-cache", http1.Response.Headers["Cache-Control"].ToString());
        Assert.Equal("Accept-Language, Authorization, Cookie, X-Tenant, X-App-Id", http1.Response.Headers["Vary"].ToString());
        var etag = http1.Response.Headers["ETag"].ToString();
        Assert.StartsWith("\"", etag);
        Assert.EndsWith("\"", etag);

        // 相同数据必须得到相同 ETag，否则浏览器永远无法命中 304
        var http2 = new DefaultHttpContext();
        Assert.False(CheckNotModified(http2, data));
        Assert.Equal(etag, http2.Response.Headers["ETag"].ToString());

        // 数据变化后 ETag 必须变化
        var httpChanged = new DefaultHttpContext();
        httpChanged.Request.Headers["If-None-Match"] = etag;
        Assert.False(CheckNotModified(httpChanged, new System.Collections.Generic.Dictionary<String, Object>
        {
            ["name"] = "Alice",
            ["count"] = 2,
        }));
        Assert.Equal(200, httpChanged.Response.StatusCode);
        Assert.NotEqual(etag, httpChanged.Response.Headers["ETag"].ToString());

        foreach (var tag in new[] { etag, "W/" + etag, "*", "\"other\", " + etag })
        {
            var http = new DefaultHttpContext();
            http.Request.Headers["If-None-Match"] = tag;
            Assert.True(CheckNotModified(http, data), tag);
            Assert.Equal(304, http.Response.StatusCode);
            Assert.Equal(etag, http.Response.Headers["ETag"].ToString());
            Assert.Equal("private, no-cache", http.Response.Headers["Cache-Control"].ToString());
            Assert.Contains("X-Tenant", http.Response.Headers["Vary"].ToString());
        }

        var mismatch = new DefaultHttpContext();
        mismatch.Request.Headers["If-None-Match"] = "\"other\"";
        Assert.False(CheckNotModified(mismatch, data));
        Assert.Equal(200, mismatch.Response.StatusCode);
        Assert.Equal(etag, mismatch.Response.Headers["ETag"].ToString());

        // 数据为空时放弃 ETag，不写缓存头
        var empty = new DefaultHttpContext();
        Assert.False(CheckNotModified(empty, null!));
        Assert.True(empty.Response.Headers["ETag"].ToString().IsNullOrEmpty());
        Assert.True(empty.Response.Headers["Cache-Control"].ToString().IsNullOrEmpty());
    }

    [Fact(DisplayName = "真实 MVC 管线下 meta 条件请求：200 带缓存头，304 命中时为空正文且保留校验头")]
    public async Task Meta_Should_Return_304_In_Real_Pipeline()
    {
        var oldProvider = ManageProvider.Provider;
        var oldMenu = ManageProvider.CurrentMenu;
        ManageProvider.Provider = new NullManageProvider();
        ManageProvider.CurrentMenu = null;
        var (app, client) = await StartAsync();
        try
        {
            foreach (var path in new[] { "/__cacheprobe/object/meta", "/__cacheprobe/entity/meta" })
            {
                using var first = await client.GetAsync(path);
                var body = await first.Content.ReadAsStringAsync();
                Assert.True(first.StatusCode == HttpStatusCode.OK, $"{path} => {(Int32)first.StatusCode}: {body}");
                Assert.False(body.IsNullOrEmpty());
                Assert.Contains("\"code\":0", body);
                // HttpClient 会按 CacheControlHeaderValue 规范化指令顺序，这里按语义校验 private + no-cache
                var cacheControl = first.Headers.CacheControl;
                Assert.NotNull(cacheControl);
                Assert.True(cacheControl!.Private);
                Assert.True(cacheControl.NoCache);
                Assert.Null(cacheControl.MaxAge);
                var etag = first.Headers.GetValues("ETag").Single();
                Assert.False(etag.IsNullOrEmpty());
                var vary = String.Join(", ", first.Headers.GetValues("Vary"));
                Assert.Contains("Accept-Language", vary);
                Assert.Contains("Authorization", vary);
                Assert.Contains("Cookie", vary);
                Assert.Contains("X-Tenant", vary);
                Assert.Contains("X-App-Id", vary);

                using var conditional = new HttpRequestMessage(HttpMethod.Get, path);
                conditional.Headers.TryAddWithoutValidation("If-None-Match", etag);
                using var cached = await client.SendAsync(conditional);
                Assert.Equal(HttpStatusCode.NotModified, cached.StatusCode);
                Assert.Equal("", await cached.Content.ReadAsStringAsync());
                var cachedCacheControl = cached.Headers.CacheControl;
                Assert.NotNull(cachedCacheControl);
                Assert.True(cachedCacheControl!.Private);
                Assert.True(cachedCacheControl.NoCache);
                Assert.Equal(etag, cached.Headers.GetValues("ETag").Single());
                Assert.Equal(vary, String.Join(", ", cached.Headers.GetValues("Vary")));

                // 弱标签按 If-None-Match 弱比较规则同样命中 304
                using var weak = new HttpRequestMessage(HttpMethod.Get, path);
                weak.Headers.TryAddWithoutValidation("If-None-Match", "W/" + etag);
                using var weakResponse = await client.SendAsync(weak);
                Assert.Equal(HttpStatusCode.NotModified, weakResponse.StatusCode);
                Assert.Equal("", await weakResponse.Content.ReadAsStringAsync());

                // ETag 不匹配时必须返回 200 与 JSON 正文
                using var mismatch = new HttpRequestMessage(HttpMethod.Get, path);
                mismatch.Headers.TryAddWithoutValidation("If-None-Match", "\"not-the-current-etag\"");
                using var fresh = await client.SendAsync(mismatch);
                var freshBody = await fresh.Content.ReadAsStringAsync();
                Assert.True(fresh.StatusCode == HttpStatusCode.OK, $"{path} => {(Int32)fresh.StatusCode}: {freshBody}");
                Assert.False(freshBody.IsNullOrEmpty());
                Assert.Contains("\"code\":0", freshBody);
            }
        }
        finally
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
            ManageProvider.Provider = oldProvider;
            ManageProvider.CurrentMenu = oldMenu;
        }
    }
}
