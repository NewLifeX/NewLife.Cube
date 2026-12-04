using System;
using NewLife.Cube;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>头像地址解析单元测试</summary>
/// <remarks>
/// 附件接口头像（/cube/image?id=xxx.jpeg）统一走 /Cube/Avatar，由头像接口在附件或文件缺失时回退文字头像；
/// 远程地址与其他本地绝对路径保持原样。
/// </remarks>
public class AvatarUrlTests
{
    [Fact(DisplayName = "附件接口头像统一改走头像接口")]
    public void AttachmentAvatar_UsesAvatarEndpoint()
    {
        var user = new User { Id = 123, Avatar = "/cube/image?id=7522126589745074176.jpeg" };

        Assert.Equal("/Cube/Avatar?id=123", user.GetAvatarUrl());
    }

    [Fact(DisplayName = "附件接口头像大小写混用同样改走头像接口")]
    public void AttachmentAvatar_MixedCase_UsesAvatarEndpoint()
    {
        var user = new User { Id = 456, Avatar = "/Cube/Image?id=100.png" };

        Assert.Equal("/Cube/Avatar?id=456", user.GetAvatarUrl());
    }

    [Fact(DisplayName = "远程地址与其他本地绝对路径保持原样")]
    public void OtherAvatar_Unchanged()
    {
        Assert.Equal("/Sso/Avatar?id=1", new User { Id = 1, Avatar = "/Sso/Avatar?id=1" }.GetAvatarUrl());
        Assert.Equal("/Avatars/1.png", new User { Id = 1, Avatar = "/Avatars/1.png" }.GetAvatarUrl());
        Assert.Equal("https://example.com/a.png", new User { Id = 1, Avatar = "https://example.com/a.png" }.GetAvatarUrl());
    }

    [Fact(DisplayName = "空头像与未保存用户返回空")]
    public void EmptyAvatar_ReturnsNull()
    {
        Assert.Null(new User { Id = 1 }.GetAvatarUrl());
        Assert.Null(new User { Id = 0, Avatar = "/cube/image?id=1.jpeg" }.GetAvatarUrl());
    }
}
