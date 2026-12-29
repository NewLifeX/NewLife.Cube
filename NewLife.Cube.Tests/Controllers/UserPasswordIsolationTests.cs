using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Services.Sso;
using NewLife.Cube.Tests.Membership;
using NewLife.Web;
using XCode;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Controllers;

/// <summary>用户列表搜索清空密码回归测试</summary>
[Collection("TenantAuth")]
public class UserPasswordIsolationTests
{
    private readonly TenantAuthFixture _fx;

    /// <summary>实例化</summary>
    /// <param name="fixture">多租户认证夹具。复用其 SQLite 库</param>
    public UserPasswordIsolationTests(TenantAuthFixture fixture) => _fx = fixture;

    private sealed class UserControllerHost() : UserController(null!, null!, null!, null!)
    {
        public IList<User> InvokeSearch(Pager p) => Search(p).ToList();
    }

    [Fact(DisplayName = "用户搜索清空密码不标脏_随后保存头像不会把密码写空")]
    public async Task UserSearch_ClearsPasswordWithoutDirtyFlag()
    {
        var keyword = "石头_" + Guid.NewGuid().ToString("N")[..8];
        var password = _fx.Provider.PasswordProvider.Hash(TenantAuthFixture.Password);
        var user = new User
        {
            Name = keyword,
            DisplayName = keyword,
            RoleId = _fx.LegacyUser.RoleId,
            Enable = true,
            Password = password,
        };
        user.Insert();

        var oldAvatarPath = CubeSetting.Current.AvatarPath;
        var dir = Path.Combine(Path.GetTempPath(), "cube-user-password-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var controller = new UserControllerHost
            {
                ControllerContext = new ControllerContext { HttpContext = _fx.CreateContext() },
            };
            var p = new Pager(new Dictionary<String, String> { ["q"] = keyword });
            var list = controller.InvokeSearch(p);

            var returned = Assert.Single(list);
            Assert.True(returned.Password.IsNullOrEmpty(), "返回给前端的密码应为空");
            Assert.False(((IEntity)returned).IsDirty("Password"), "索引器清空密码不应标记脏数据");

            // 头像保存时 Update 只应写 Avatar；若搜索误用属性 setter 标脏 Password，这里会把密码写空
            CubeSetting.Current.AvatarPath = dir;
            var bytes = Encoding.UTF8.GetBytes("avatar-test");
            File.WriteAllBytes(Path.Combine(dir, user.Id + ".png"), bytes);
            var md5 = Convert.ToHexString(MD5.HashData(bytes)).ToLowerInvariant();
            var ok = await new UserBindingService().FetchAvatar(returned, $"http://127.0.0.1:1/avatar.png#md5${md5}");
            Assert.True(ok, "头像文件已存在时 FetchAvatar 应成功");

            var db = User.FindByIdFromDatabase(user.Id);
            Assert.NotNull(db);
            Assert.Equal(password, db!.Password);
            Assert.Equal("/Sso/Avatar?id=" + user.Id, db.Avatar);
        }
        finally
        {
            CubeSetting.Current.AvatarPath = oldAvatarPath;
            try { User.FindByIdFromDatabase(user.Id)?.Delete(); } catch { }
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
