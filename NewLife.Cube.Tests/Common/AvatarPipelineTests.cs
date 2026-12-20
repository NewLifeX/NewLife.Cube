using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NewLife;
using NewLife.Caching;
using NewLife.Cube.Controllers;
using NewLife.Cube.Services.Sso;
using NewLife.Cube.Tests.Membership;
using NewLife.Model;
using XCode.Membership;
using Xunit;
using IServer = Microsoft.AspNetCore.Hosting.Server.IServer;
using SsoTokenService = NewLife.Cube.Services.Sso.TokenService;

namespace NewLife.Cube.Tests.Common;

/// <summary>真实 MVC 管线头像测试用 Cube 控制器探针。控制器名变为 CacheProbeCube，动作仍走基类实现</summary>
public sealed class CacheProbeCubeController : CubeController
{
    /// <summary>实例化探针。头像动作不会访问这些服务</summary>
    public CacheProbeCubeController() : base(null!, null!, []) { }
}

/// <summary>真实 MVC 管线头像测试用 SSO 控制器探针。控制器名变为 CacheProbeSso，头像动作仍走基类实现</summary>
public sealed class CacheProbeSsoController : SsoController
{
    /// <summary>实例化探针。头像动作只需要绑定服务且不会访问数据库</summary>
    public CacheProbeSsoController() : this(new PipelineStubBindingService()) { }

    private CacheProbeSsoController(PipelineStubBindingService binding)
        : base(CubeSetting.Current, new TestCacheProvider(), new SsoClientService { BindingService = binding }, new SsoServerService(),
            new SsoTokenService(), new OAuthAppService { Setting = CubeSetting.Current }, binding, new TenantContextService())
    {
    }
}

/// <summary>管线头像测试用绑定服务桩，远程头像始终为空以走本地文件或文字头像分支</summary>
public sealed class PipelineStubBindingService : UserBindingService
{
    /// <summary>忽略远程头像</summary>
    /// <param name="user">目标用户</param>
    /// <returns>恒为空</returns>
    public override String TryFetchRemoteAvatar(IManageUser user) => null!;
}

/// <summary>头像真实 MVC 管线回归测试：验证条件请求经 ActionResult 执行器后返回 304 而非 500/200 错误体</summary>
[Collection("CubeResponseCache")]
public class AvatarPipelineTests : IDisposable
{
    private const Int32 FileUserId = 810201;
    private const Int32 SvgUserId = 810202;

    private static readonly Byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];
    private readonly String _root;
    private readonly String _oldAvatarPath;
    private readonly IManageProvider? _oldProvider;
    private readonly StubManageProvider _provider = new();

    /// <summary>实例化测试：准备临时文件头像、文字头像用户与隔离的头像目录</summary>
    public AvatarPipelineTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "NewLife.Cube.AvatarPipelineTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _oldAvatarPath = CubeSetting.Current.AvatarPath;
        _oldProvider = ManageProvider.Provider;
        CubeSetting.Current.AvatarPath = _root;

        File.WriteAllBytes(Path.Combine(_root, FileUserId + ".png"), _png);
        _provider.Users[FileUserId] = new User { Id = FileUserId, Name = "pipe-file", DisplayName = "文件头像", Avatar = "" };
        _provider.Users[SvgUserId] = new User { Id = SvgUserId, Name = "pipe-svg", DisplayName = "张三", Avatar = "" };
        ManageProvider.Provider = _provider;

        // 名称文字头像在服务端有内存缓存，清掉旧值保证内容与 ETag 来自本轮
        MemoryCache.Instance.Remove($"cube:avatar:svg:{SvgUserId}:{CubeSetting.Current.AvatarChars}");
    }

    /// <summary>恢复全局设置并删除临时头像目录</summary>
    public void Dispose()
    {
        CubeSetting.Current.AvatarPath = _oldAvatarPath;
        ManageProvider.Provider = _oldProvider;

        try
        {
            Directory.Delete(_root, true);
        }
        catch
        {
            // 清理失败不影响测试结论
        }
    }

    private sealed class StubManageProvider : ManageProvider
    {
        public Dictionary<Int32, IUser> Users { get; } = [];

        public override IManageUser? GetCurrent(IServiceProvider? context = null) => null;

        public override void SetCurrent(IManageUser? user, IServiceProvider? context = null) { }

        public override IManageUser? FindByID(Object userid)
        {
            var id = userid.ToInt();

            return Users.TryGetValue(id, out var user) ? user as IManageUser : null;
        }
    }

    private static async Task<(WebApplication App, HttpClient Client)> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddControllers().AddApplicationPart(typeof(AvatarPipelineTests).Assembly);

        var app = builder.Build();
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

    private static async Task AssertConditionalAsync(HttpClient client, String url, String contentType)
    {
        using var first = await client.GetAsync(url);
        var body = await first.Content.ReadAsByteArrayAsync();
        Assert.True(first.StatusCode == HttpStatusCode.OK, $"{url} => {(Int32)first.StatusCode}: {Encoding.UTF8.GetString(body)}");
        Assert.True(body.Length > 0);
        Assert.Equal(contentType, first.Content.Headers.ContentType?.MediaType);
        var cacheControl = first.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl!.Private);
        Assert.True(cacheControl.MustRevalidate);
        Assert.Equal(TimeSpan.FromSeconds(300), cacheControl.MaxAge);
        Assert.False(cacheControl.NoCache);
        var etag = first.Headers.ETag;
        Assert.NotNull(etag);
        Assert.False(etag!.IsWeak);
        Assert.StartsWith("\"", etag.ToString());

        using var conditional = new HttpRequestMessage(HttpMethod.Get, url);
        conditional.Headers.TryAddWithoutValidation("If-None-Match", etag.ToString());
        using var cached = await client.SendAsync(conditional);
        var cachedBody = await cached.Content.ReadAsByteArrayAsync();
        Assert.True(cached.StatusCode == HttpStatusCode.NotModified, $"{url} => {(Int32)cached.StatusCode}: {Encoding.UTF8.GetString(cachedBody)}");
        Assert.Empty(cachedBody);
        var cachedCacheControl = cached.Headers.CacheControl;
        Assert.NotNull(cachedCacheControl);
        Assert.True(cachedCacheControl!.Private);
        Assert.True(cachedCacheControl.MustRevalidate);
        Assert.Equal(TimeSpan.FromSeconds(300), cachedCacheControl.MaxAge);
        Assert.False(cachedCacheControl.NoCache);
        Assert.Equal(etag.ToString(), cached.Headers.ETag?.ToString());

        // 弱标签按 If-None-Match 弱比较规则同样命中 304
        using var weak = new HttpRequestMessage(HttpMethod.Get, url);
        weak.Headers.TryAddWithoutValidation("If-None-Match", "W/" + etag);
        using var weakCached = await client.SendAsync(weak);
        Assert.True(weakCached.StatusCode == HttpStatusCode.NotModified, $"{url} weak => {(Int32)weakCached.StatusCode}: {await weakCached.Content.ReadAsStringAsync()}");
        Assert.Equal("", await weakCached.Content.ReadAsStringAsync());
    }

    [Fact(DisplayName = "真实 MVC 管线：Cube/Sso 文件头像与文字头像 200 后条件请求返回 304 空正文，保留 ETag 与 Cache-Control")]
    public async Task Avatar_Conditional_Request_Should_Return_304_In_Real_Pipeline()
    {
        var (app, client) = await StartAsync();
        try
        {
            foreach (var prefix in new[] { "/CacheProbeCube/Avatar", "/CacheProbeSso/Avatar" })
            {
                await AssertConditionalAsync(client, $"{prefix}?id={FileUserId}", "image/png");
                await AssertConditionalAsync(client, $"{prefix}?id={SvgUserId}", "image/svg+xml");
            }
        }
        finally
        {
            client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
