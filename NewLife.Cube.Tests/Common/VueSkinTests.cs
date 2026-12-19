using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Configuration;
using NewLife.Serialization;
using NewLife.Cube.Areas.Cube.Controllers;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Vue;
using NewLife.Cube.Vue.Areas.Cube.Controllers;
using NewLife.Cube.Web;
using XCode.DataAccessLayer;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>Vue 独立设置、背景读取以及上传图片的边界行为。</summary>
[Collection("VueSkinSettings")]
public class VueSkinTests : IDisposable
{
    private readonly String _temp = Path.Combine(Path.GetTempPath(), "CubeVue_" + Guid.NewGuid().ToString("N"));
    private readonly IConfigProvider _provider = Config<VueSetting>.Provider;
    private readonly String _uploadPath = CubeSetting.Current.UploadPath;
    private readonly String _root = CubeSetting.Current.WebRootPath;
    private readonly Int32 _max = CubeSetting.Current.UploadMaxSize;
    private readonly AttachmentProvider _attachment = AttachmentProvider.Provider;
    private readonly Boolean _validate = CubeSetting.Current.ValidateAttachment;

    public VueSkinTests()
    {
        Directory.CreateDirectory(_temp);
        Config<VueSetting>.Provider = new JsonConfigProvider { FileName = Path.Combine(_temp, "Vue.config") };
        Config<VueSetting>.Current = new VueSetting();
        CubeSetting.Current.UploadPath = _temp;
        AttachmentProvider.Provider = new AttachmentProvider();
    }

    public void Dispose()
    {
        Config<VueSetting>.Provider = _provider;
        Config<VueSetting>.Current = new VueSetting();
        CubeSetting.Current.UploadPath = _uploadPath;
        CubeSetting.Current.WebRootPath = _root;
        CubeSetting.Current.UploadMaxSize = _max;
        CubeSetting.Current.ValidateAttachment = _validate;
        AttachmentProvider.Provider = _attachment;
        if (Directory.Exists(_temp)) Directory.Delete(_temp, true);
    }

    [Fact]
    [System.ComponentModel.DisplayName("Vue 背景与公共魔方设置隔离，只公开已保存地址")]
    public void VueSetting_IsSeparate_AndAnonymousReadsOnlyBackdrop()
    {
        var cube = CubeSetting.Current.LoginBackground;
        try
        {
            CubeSetting.Current.LoginBackground = "/common.jpg";
            var controller = NewController();
            var meta = controller.Meta();
            Assert.NotNull(meta);
            Assert.ThrowsAny<Exception>(() => Checked(controller, new VueSetting { LoginBackground = "javascript:alert(1)" }));
            Config<VueSetting>.Current.LoginBackground = Checked(controller, new VueSetting { LoginBackground = " /uploads/backdrop.webp " }).LoginBackground;
            Assert.Equal("/common.jpg", CubeSetting.Current.LoginBackground);
            Assert.Equal("/uploads/backdrop.webp", Config<VueSetting>.Current.LoginBackground);
            Assert.Equal("/uploads/backdrop.webp", GetBackground(controller));
            Assert.DoesNotContain("common.jpg", GetBackground(controller));
        }
        finally
        {
            CubeSetting.Current.LoginBackground = cube;
        }
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://example.com/a.png")]
    [InlineData("//example.com/a.png")]
    [InlineData("https://example.com/a.png\",url(evil)")]
    public void Update_RejectsInvalidBackdropWithoutSaving(String value)
    {
        Config<VueSetting>.Current.LoginBackground = "/previous.jpg";
        var controller = NewController();
        Assert.ThrowsAny<Exception>(() => Checked(controller, new VueSetting { LoginBackground = value }));
        Assert.Equal("/previous.jpg", Config<VueSetting>.Current.LoginBackground);
        Assert.Equal("/previous.jpg", GetBackground(controller));
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://example.com/a.png")]
    public void Update_CanClearOrSaveValidBackdrop(String value)
    {
        Config<VueSetting>.Current.LoginBackground = "/previous.jpg";
        var controller = NewController();
        Assert.Equal(value, Checked(controller, new VueSetting { LoginBackground = value }).LoginBackground);
        Assert.Equal("/previous.jpg", GetBackground(controller));
    }

    [Fact]
    [System.ComponentModel.DisplayName("上传图片返回存储地址，公开背景读取仅限对应分类")]
    public async Task UploadImage_CanBeRead_WithoutOpeningPrivateAttachments()
    {
        using var _conn = TestConnections.Use("Cube", $"Data Source={_temp}.db;provider=sqlite");
        DAL.Create("Cube").SetTables((IDataTable)Attachment.Meta.Table.DataTable.Clone());
        CubeSetting.Current.WebRootPath = _temp;
        var png = File("a.png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02]);
        CubeSetting.Current.ValidateAttachment = false;
        var (url, id) = await UploadImageService.SaveAsync(png, "settings");
        Assert.Matches($"/cube/image\\?id={id}\\.png$", url);
        var att = Attachment.FindById(id);
        Assert.NotNull(att);
        try
        {
            var fakeStore = new TestStore();
            NewLife.Cube.Web.AttachmentProvider.Provider = new() { Storage = fakeStore };
            CubeSetting.Current.ValidateAttachment = true;
            var context = NewController().ControllerContext;
            var controller = new NewLife.Cube.Controllers.CubeController(null!, null!, []) { ControllerContext = context };
            Assert.IsType<StatusCodeResult>(await controller.Image(id + ".png"));
            var stream = await NewLife.Cube.Web.AttachmentProvider.Provider.ReadAsync(att.FilePath);
            Assert.NotNull(stream);
            fakeStore.Deny = true;
            Assert.Null(await NewLife.Cube.Web.AttachmentProvider.Provider.ReadAsync(att.FilePath));
            att.Enable = false;
            att.Update();
            Assert.IsType<StatusCodeResult>(await controller.Image(id + ".png"));
            Config<VueSetting>.Current.LoginBackground = url;
            Assert.Equal(url, Checked(NewController(), new VueSetting { LoginBackground = url }).LoginBackground);
            Assert.Equal(url, GetBackground(NewController()));

            // 背景在未登录时仍可读，不代表上传接口可匿名调用。
            var upload = typeof(UploadImageController).GetMethod(nameof(UploadImageController.Upload))!;
            Assert.NotNull(upload.GetCustomAttributes(typeof(EntityAuthorizeAttribute), true).SingleOrDefault());
        }
        finally
        {
            att.Delete();
        }
    }

    [Theory]
    [InlineData("fake.png", "image/png")]
    [InlineData("fake.svg", "image/svg+xml")]
    public async Task UploadImage_RejectsNonImagePayload(String name, String mime)
    {
        var file = File(name, "<svg onload=alert(1)>"u8.ToArray(), mime);
        await Assert.ThrowsAsync<ArgumentException>(() => UploadImageService.SaveAsync(file));
    }

    [Fact]
    public async Task UploadImage_RejectsInvalidCategoryAndOversize()
    {
        CubeSetting.Current.UploadMaxSize = 1;
        var image = File("a.png", Enumerable.Repeat((Byte)0, 2 * 1024 * 1024).ToArray());
        await Assert.ThrowsAsync<ArgumentException>(() => UploadImageService.SaveAsync(image));
        CubeSetting.Current.UploadMaxSize = _max;
        var ok = File("a.png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        await Assert.ThrowsAsync<ArgumentException>(() => UploadImageService.SaveAsync(ok, "../editor"));
    }

    private sealed class TestStore : IAttachmentStorage
    {
        public String Name => "Local";
        public Boolean Local => false;
        public Boolean Deny { get; set; }
        public Int32 Reads { get; private set; }
        public Task WriteAsync(Stream stream, String path) => Task.CompletedTask;
        public Task<Stream> ReadAsync(String path)
        {
            Reads++;
            return Task.FromResult<Stream>(Deny ? null : new MemoryStream([1, 2, 3]));
        }
        public Task<Boolean> ExistsAsync(String path) => Task.FromResult(false);
        public String GetUrl(String path) => null;
        public Task DeleteAsync(String path) => Task.CompletedTask;
    }
    private static VueSetting Checked(VueController controller, VueSetting value)
    {
        var method = typeof(ConfigController<VueSetting>).GetMethod("ValidateEntry", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        method.Invoke(controller, [value]);
        return value;
    }
    private static FormFile File(String name, Byte[] content, String mime = "image/png") => new(new MemoryStream(content), 0, content.Length, name, name) { Headers = new HeaderDictionary { ["Content-Type"] = mime } };
    private static VueController NewController()
    {
        var http = new DefaultHttpContext();
        http.Request.QueryString = new QueryString("?name=test");
        return new() { ControllerContext = new ControllerContext { HttpContext = http } };
    }
    private static String? GetBackground(VueController controller)
    {
        var result = controller.GetLoginBackground();
        String text = result is ContentResult content ? content.Content! : ((JsonResult)result).Value.ToJson();
        return JsonDocument.Parse(text).RootElement.GetProperty("data").GetProperty("loginBackground").GetString();
    }
}
