using System;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using NewLife;
using NewLife.Caching;
using NewLife.Cube.Controllers;
using NewLife.Cube.Services;
using NewLife.Cube.Services.Sso;
using NewLife.Cube.Tests.Membership;
using NewLife.Model;
using XCode.Membership;
using Xunit;
using SsoTokenService = NewLife.Cube.Services.Sso.TokenService;

namespace NewLife.Cube.Tests.Common;

/// <summary>响应缓存测试集合。会改动头像目录与 ManageProvider 静态状态，需独占执行</summary>
[CollectionDefinition("CubeResponseCache", DisableParallelization = true)]
public class CubeResponseCacheCollection { }

/// <summary>头像浏览器缓存测试：内容 ETag、条件请求 304、缓存头与临时响应不缓存</summary>
[Collection("CubeResponseCache")]
public class AvatarCacheTests : IDisposable
{
    private static readonly IServiceProvider _services = new ServiceCollection().BuildServiceProvider();
    private readonly String _root;
    private readonly String _oldAvatarPath;
    private readonly IManageProvider? _oldProvider;

    /// <summary>实例化测试，隔离临时头像目录与当前用户提供者</summary>
    public AvatarCacheTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "NewLife.Cube.AvatarCacheTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _oldAvatarPath = CubeSetting.Current.AvatarPath;
        _oldProvider = ManageProvider.Provider;
        CubeSetting.Current.AvatarPath = _root;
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

    #region 辅助
    private sealed class StubManageProvider : ManageProvider
    {
        public IUser? TargetUser { get; set; }

        public override IManageUser? GetCurrent(IServiceProvider? context = null) => null;

        public override void SetCurrent(IManageUser? user, IServiceProvider? context = null) { }

        public override IManageUser? FindByID(Object userid) => TargetUser != null && userid.ToInt() == TargetUser.Id ? TargetUser as IManageUser : null;
    }

    private sealed class StubBindingService : UserBindingService
    {
        public String? RemoteUrl { get; set; }

        public override String TryFetchRemoteAvatar(IManageUser user) => RemoteUrl!;
    }

    private static User CreateUser(Int32 id, String name, String displayName) => new()
    {
        Id = id,
        Name = name,
        DisplayName = displayName,
        Avatar = "",
    };

    private static (ActionResult Result, DefaultHttpContext Http) RequestCubeAvatar(Int32 id, String? ifNoneMatch = null, String? ifModifiedSince = null, IServiceProvider? services = null)
    {
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        http.RequestServices = services ?? _services;
        if (!ifNoneMatch.IsNullOrEmpty()) http.Request.Headers["If-None-Match"] = ifNoneMatch;
        if (!ifModifiedSince.IsNullOrEmpty()) http.Request.Headers["If-Modified-Since"] = ifModifiedSince;
        var controller = new CubeController(null!, null!, [])
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        return (controller.Avatar(id), http);
    }

    private static (ActionResult Result, DefaultHttpContext Http) RequestSsoAvatar(Int32 id, String? ifNoneMatch = null, String? remoteUrl = null)
    {
        var binding = new StubBindingService { RemoteUrl = remoteUrl };
        var client = new SsoClientService { BindingService = binding };
        var server = new SsoServerService();
        var token = new SsoTokenService();
        var app = new OAuthAppService { Setting = CubeSetting.Current };
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        http.RequestServices = _services;
        if (!ifNoneMatch.IsNullOrEmpty()) http.Request.Headers["If-None-Match"] = ifNoneMatch;
        var controller = new SsoController(CubeSetting.Current, new TestCacheProvider(), client, server, token, app, binding, new TenantContextService())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
        };

        return (controller.Avatar(id), http);
    }
    #endregion

    [Fact(DisplayName = "头像 ETag 由内容决定，文本按 UTF-8 与字节结果一致")]
    public void AvatarCache_ETag_Should_Be_Content_Based()
    {
        Assert.Equal("private, max-age=300, must-revalidate", AvatarCache.CacheControl);
        Assert.Equal(300, AvatarCache.MaxAgeSeconds);
        Assert.Equal("\"" + "abc".MD5() + "\"", AvatarCache.GetETag("abc"));
        Assert.Equal(AvatarCache.GetETag("头像"), AvatarCache.GetETag(Encoding.UTF8.GetBytes("头像")));
        Assert.NotEqual(AvatarCache.GetETag("张三"), AvatarCache.GetETag("李四"));
        Assert.NotEqual(AvatarCache.GetETag(new Byte[] { 1, 2 }), AvatarCache.GetETag(new Byte[] { 1, 3 }));
    }

    [Fact(DisplayName = "条件缓存辅助支持强/弱 ETag、通配符、多值与 If-Modified-Since")]
    public void AvatarCache_Conditional_Rules()
    {
        var content = new Byte[] { 1, 2, 3 };
        var etag = AvatarCache.GetETag(content);
        var modified = new DateTimeOffset(2026, 1, 2, 3, 4, 5, 678, TimeSpan.Zero);
        var modifiedHeader = modified.ToString("R", CultureInfo.InvariantCulture);

        var first = new DefaultHttpContext();
        Assert.False(AvatarCache.TryCheckNotModified(first, etag, modified));
        Assert.Equal(200, first.Response.StatusCode);
        Assert.Equal(AvatarCache.CacheControl, first.Response.Headers["Cache-Control"].ToString());
        Assert.Equal(etag, first.Response.Headers["ETag"].ToString());
        Assert.Equal(modifiedHeader, first.Response.Headers["Last-Modified"].ToString());

        foreach (var tag in new[] { etag, "W/" + etag, "*", "\"other\", " + etag, " \"other\" , " + etag })
        {
            var http = new DefaultHttpContext();
            http.Request.Headers["If-None-Match"] = tag;
            Assert.True(AvatarCache.TryCheckNotModified(http, etag, modified), tag);
            Assert.Equal(304, http.Response.StatusCode);
            Assert.Equal(etag, http.Response.Headers["ETag"].ToString());
            Assert.Equal(AvatarCache.CacheControl, http.Response.Headers["Cache-Control"].ToString());
            Assert.Equal(modifiedHeader, http.Response.Headers["Last-Modified"].ToString());
        }

        // If-None-Match 不匹配时以它为准，即使 If-Modified-Since 更新也不能返回 304
        var mismatch = new DefaultHttpContext();
        mismatch.Request.Headers["If-None-Match"] = "\"other\"";
        mismatch.Request.Headers["If-Modified-Since"] = modified.AddMinutes(1).ToString("R", CultureInfo.InvariantCulture);
        Assert.False(AvatarCache.TryCheckNotModified(mismatch, etag, modified));
        Assert.Equal(200, mismatch.Response.StatusCode);

        // 只有 If-Modified-Since 时按秒精度比较，文件时间带毫秒也必须能命中
        var imsEqual = new DefaultHttpContext();
        imsEqual.Request.Headers["If-Modified-Since"] = modifiedHeader;
        Assert.True(AvatarCache.TryCheckNotModified(imsEqual, etag, modified));
        Assert.Equal(304, imsEqual.Response.StatusCode);

        var imsOld = new DefaultHttpContext();
        imsOld.Request.Headers["If-Modified-Since"] = modified.AddSeconds(-1).ToString("R", CultureInfo.InvariantCulture);
        Assert.False(AvatarCache.TryCheckNotModified(imsOld, etag, modified));

        // 文字头像没有 Last-Modified，仅能由 ETag 命中
        var svgNoLastModified = new DefaultHttpContext();
        svgNoLastModified.Request.Headers["If-Modified-Since"] = modified.AddMinutes(1).ToString("R", CultureInfo.InvariantCulture);
        Assert.False(AvatarCache.TryCheckNotModified(svgNoLastModified, etag));
        Assert.True(svgNoLastModified.Response.Headers["Last-Modified"].ToString().IsNullOrEmpty());

        var etagChanged = new DefaultHttpContext();
        etagChanged.Request.Headers["If-None-Match"] = etag;
        Assert.False(AvatarCache.TryCheckNotModified(etagChanged, AvatarCache.GetETag(new Byte[] { 1, 2, 4 }), modified));
        Assert.Equal(200, etagChanged.Response.StatusCode);
    }

    [Fact(DisplayName = "Cube 文件头像返回私有缓存头、ETag 与 Last-Modified，304 及换图后更新")]
    public void CubeAvatar_File_Should_Revalidate()
    {
        const Int32 id = 810001;
        var user = CreateUser(id, "alice", "张三");
        ManageProvider.Provider = new StubManageProvider { TargetUser = user };

        var file = Path.Combine(_root, id + ".png");
        var content1 = new Byte[] { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 };
        System.IO.File.WriteAllBytes(file, content1);
        var lastWrite1 = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        System.IO.File.SetLastWriteTimeUtc(file, lastWrite1);
        var lastModified1 = new DateTimeOffset(lastWrite1).ToString("R", CultureInfo.InvariantCulture);

        var (result1, http1) = RequestCubeAvatar(id);
        var file1 = Assert.IsType<FileContentResult>(result1);
        Assert.Equal(content1, file1.FileContents);
        Assert.Equal("image/png", file1.ContentType);
        Assert.Equal(AvatarCache.CacheControl, http1.Response.Headers["Cache-Control"].ToString());
        var etag1 = http1.Response.Headers["ETag"].ToString();
        Assert.StartsWith("\"", etag1);
        Assert.EndsWith("\"", etag1);
        Assert.Equal(lastModified1, http1.Response.Headers["Last-Modified"].ToString());

        var (result2, http2) = RequestCubeAvatar(id, etag1);
        Assert.Equal(304, Assert.IsType<StatusCodeResult>(result2).StatusCode);
        Assert.Equal(304, http2.Response.StatusCode);
        Assert.Equal(etag1, http2.Response.Headers["ETag"].ToString());
        Assert.Equal(AvatarCache.CacheControl, http2.Response.Headers["Cache-Control"].ToString());
        Assert.Equal(lastModified1, http2.Response.Headers["Last-Modified"].ToString());

        var (result3, http3) = RequestCubeAvatar(id, ifModifiedSince: lastModified1);
        Assert.Equal(304, Assert.IsType<StatusCodeResult>(result3).StatusCode);
        Assert.Equal(304, http3.Response.StatusCode);

        // If-None-Match 不匹配时忽略 If-Modified-Since
        var (result4, http4) = RequestCubeAvatar(id, "\"stale\"", lastModified1);
        Assert.IsType<FileContentResult>(result4);
        Assert.Equal(etag1, http4.Response.Headers["ETag"].ToString());
        Assert.Equal(200, http4.Response.StatusCode);

        // 同名文件被覆盖后旧 ETag 不再命中，返回新内容、新 ETag 与新修改时间
        var content2 = new Byte[] { 0x89, 0x50, 0x4E, 0x47, 9, 8, 7 };
        System.IO.File.WriteAllBytes(file, content2);
        var lastWrite2 = lastWrite1.AddSeconds(10);
        System.IO.File.SetLastWriteTimeUtc(file, lastWrite2);
        var (result5, http5) = RequestCubeAvatar(id, etag1, lastModified1);
        var file5 = Assert.IsType<FileContentResult>(result5);
        Assert.Equal(content2, file5.FileContents);
        var etag5 = http5.Response.Headers["ETag"].ToString();
        Assert.NotEqual(etag1, etag5);
        Assert.Equal(new DateTimeOffset(lastWrite2).ToString("R", CultureInfo.InvariantCulture), http5.Response.Headers["Last-Modified"].ToString());
    }

    [Fact(DisplayName = "Cube 文字头像按 SVG 内容生成 ETag，支持 304 且改名后 ETag 改变")]
    public void CubeAvatar_Svg_Should_Use_Content_ETag()
    {
        const Int32 id = 810002;
        var user = CreateUser(id, "bob", "李四");
        ManageProvider.Provider = new StubManageProvider { TargetUser = user };

        var (result1, http1) = RequestCubeAvatar(id);
        var svg1 = Assert.IsType<ContentResult>(result1);
        Assert.Equal("image/svg+xml", svg1.ContentType);
        Assert.Contains("李四", svg1.Content);
        Assert.Equal(AvatarCache.CacheControl, http1.Response.Headers["Cache-Control"].ToString());
        var etag1 = http1.Response.Headers["ETag"].ToString();
        Assert.Equal("\"" + svg1.Content!.MD5() + "\"", etag1);
        Assert.True(http1.Response.Headers["Last-Modified"].ToString().IsNullOrEmpty());

        var (result2, http2) = RequestCubeAvatar(id, etag1);
        Assert.Equal(304, Assert.IsType<StatusCodeResult>(result2).StatusCode);
        Assert.Equal(304, http2.Response.StatusCode);
        Assert.Equal(etag1, http2.Response.Headers["ETag"].ToString());

        // 模拟改名且服务端 SVG 缓存过期：重新生成后内容与 ETag 同步变化
        user.DisplayName = "王五";
        MemoryCache.Instance.Remove($"cube:avatar:svg:{id}:{CubeSetting.Current.AvatarChars}");
        var (result3, http3) = RequestCubeAvatar(id, etag1);
        var svg3 = Assert.IsType<ContentResult>(result3);
        Assert.Contains("王五", svg3.Content);
        var etag3 = http3.Response.Headers["ETag"].ToString();
        Assert.NotEqual(etag1, etag3);
        Assert.Equal("\"" + svg3.Content!.MD5() + "\"", etag3);
    }

    [Fact(DisplayName = "Cube 头像远程跳转不缓存且不写 ETag")]
    public void CubeAvatar_RemoteRedirect_Should_Be_NoStore()
    {
        const Int32 id = 810003;
        var user = CreateUser(id, "carol", "王五");
        user.Avatar = "https://example.com/remote.png";
        ManageProvider.Provider = new StubManageProvider { TargetUser = user };

        var binding = new StubBindingService { RemoteUrl = "https://example.com/remote.png" };
        var services = new ServiceCollection().AddSingleton<IUserBindingService>(binding).BuildServiceProvider();
        var (result, http) = RequestCubeAvatar(id, services: services);

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("https://example.com/remote.png", redirect.Url);
        Assert.Equal("no-store", http.Response.Headers["Cache-Control"].ToString());
        Assert.True(http.Response.Headers["ETag"].ToString().IsNullOrEmpty());
    }

    [Fact(DisplayName = "SSO 文件头像返回同样的私有缓存头与 ETag，条件请求返回 304")]
    public void SsoAvatar_File_Should_Revalidate()
    {
        const Int32 id = 810004;
        var user = CreateUser(id, "dave", "赵六");
        ManageProvider.Provider = new StubManageProvider { TargetUser = user };

        var file = Path.Combine(_root, id + ".png");
        var content = new Byte[] { 0x89, 0x50, 1, 2, 3, 4 };
        System.IO.File.WriteAllBytes(file, content);

        var (result1, http1) = RequestSsoAvatar(id);
        var file1 = Assert.IsType<FileContentResult>(result1);
        Assert.Equal(content, file1.FileContents);
        Assert.Equal(AvatarCache.CacheControl, http1.Response.Headers["Cache-Control"].ToString());
        var etag = http1.Response.Headers["ETag"].ToString();
        Assert.False(etag.IsNullOrEmpty());
        Assert.False(http1.Response.Headers["Last-Modified"].ToString().IsNullOrEmpty());

        var (result2, http2) = RequestSsoAvatar(id, etag);
        Assert.Equal(304, Assert.IsType<StatusCodeResult>(result2).StatusCode);
        Assert.Equal(304, http2.Response.StatusCode);
        Assert.Equal(etag, http2.Response.Headers["ETag"].ToString());
        Assert.Equal(AvatarCache.CacheControl, http2.Response.Headers["Cache-Control"].ToString());
    }

    [Fact(DisplayName = "SSO 文字头像带 ETag，远程跳转与 404 返回 no-store")]
    public void SsoAvatar_Svg_Remote_And_NotFound_Should_Be_NoStore()
    {
        const Int32 svgId = 810005;
        ManageProvider.Provider = new StubManageProvider { TargetUser = CreateUser(svgId, "erin", "钱七") };
        var (svgResult, svgHttp) = RequestSsoAvatar(svgId);
        var svg = Assert.IsType<ContentResult>(svgResult);
        Assert.Equal("image/svg+xml", svg.ContentType);
        Assert.False(svgHttp.Response.Headers["ETag"].ToString().IsNullOrEmpty());
        Assert.Equal(AvatarCache.CacheControl, svgHttp.Response.Headers["Cache-Control"].ToString());

        var etag = svgHttp.Response.Headers["ETag"].ToString();
        var (cached, cachedHttp) = RequestSsoAvatar(svgId, etag);
        Assert.Equal(304, Assert.IsType<StatusCodeResult>(cached).StatusCode);
        Assert.Equal(304, cachedHttp.Response.StatusCode);

        const Int32 remoteId = 810006;
        var remoteUser = CreateUser(remoteId, "frank", "孙八");
        remoteUser.Avatar = "https://example.com/remote.png";
        ManageProvider.Provider = new StubManageProvider { TargetUser = remoteUser };
        var (redirectResult, redirectHttp) = RequestSsoAvatar(remoteId, remoteUrl: "https://example.com/remote.png");
        var redirect = Assert.IsType<RedirectResult>(redirectResult);
        Assert.Equal("https://example.com/remote.png", redirect.Url);
        Assert.Equal("no-store", redirectHttp.Response.Headers["Cache-Control"].ToString());
        Assert.True(redirectHttp.Response.Headers["ETag"].ToString().IsNullOrEmpty());

        var (notFound, notFoundHttp) = RequestSsoAvatar(999999);
        Assert.IsType<NotFoundResult>(notFound);
        Assert.Equal("no-store", notFoundHttp.Response.Headers["Cache-Control"].ToString());
        Assert.True(notFoundHttp.Response.Headers["ETag"].ToString().IsNullOrEmpty());
    }
}
