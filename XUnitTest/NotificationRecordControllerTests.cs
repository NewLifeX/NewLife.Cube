using System;
using System.Collections.Generic;
using System.Linq;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Entity;
using NewLife.Model;
using NewLife.Web;
using XCode;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>通知记录控制器查询范围测试</summary>
[Collection("SqliteDb")]
public class NotificationRecordControllerTests : IDisposable
{
    private readonly IManageProvider _oldProvider;
    private readonly String _marker = "noti-controller-" + Guid.NewGuid().ToString("N");

    public NotificationRecordControllerTests()
    {
        SqliteDb.Ensure();
        _oldProvider = ManageProvider.Provider;
    }

    public void Dispose()
    {
        ManageProvider.Provider = _oldProvider;
        NotificationRecord.Delete(NotificationRecord._.Remark == _marker);
    }

    [Fact(DisplayName = "系统管理员本人通知带 userId 进入时包含系统广播")]
    public void SelfInbox_WithUserId_IncludesBroadcast()
    {
        var user = CreateSystemUser(88001);
        var broadcast = AddNotification("广播", 0);
        var own = AddNotification("本人", user.Id);
        var other = AddNotification("他人", 88002);

        var p = CreatePager(user.Id);
        var list = new TestNotificationRecordController().Query(p);

        Assert.Contains(list, e => e.Id == broadcast.Id);
        Assert.Contains(list, e => e.Id == own.Id);
        Assert.DoesNotContain(list, e => e.Id == other.Id);
    }

    [Fact(DisplayName = "管理员查看指定用户通知仍按目标用户筛选")]
    public void AdminViewTargetUser_UsesTargetUserScope()
    {
        var admin = CreateSystemUser(88011);
        var broadcast = AddNotification("广播", 0);
        var own = AddNotification("管理员本人", admin.Id);
        var target = AddNotification("目标用户", 88012);

        var p = CreatePager(88012);
        var list = new TestNotificationRecordController().Query(p);

        Assert.Contains(list, e => e.Id == target.Id);
        Assert.DoesNotContain(list, e => e.Id == broadcast.Id);
        Assert.DoesNotContain(list, e => e.Id == own.Id);
    }

    private User CreateSystemUser(Int32 userId)
    {
        var role = new Role { Name = "noti-admin-" + Guid.NewGuid().ToString("N"), Enable = true, IsSystem = true };
        role.Insert();
        Role.Meta.Session.ClearCache(nameof(NotificationRecordControllerTests), true);

        var user = new User { Id = userId, Name = "noti-admin-" + userId, RoleId = role.Id, Enable = true };
        ManageProvider.Provider = new StubProvider { Mock = user };
        return user;
    }

    private NotificationRecord AddNotification(String title, Int32 userId)
    {
        var entity = new NotificationRecord
        {
            Channel = NotificationChannels.InApp,
            UserId = userId,
            Title = _marker + " " + title,
            Content = "查询范围测试",
            Remark = _marker,
        };
        entity.Insert();
        return entity;
    }

    private Pager CreatePager(Int32 userId)
    {
        var p = new Pager { PageIndex = 1, PageSize = 100 };
        p["channel"] = NotificationChannels.InApp;
        p["userId"] = userId + "";
        p["Q"] = _marker;
        return p;
    }

    private sealed class TestNotificationRecordController : NotificationRecordController
    {
        public IList<NotificationRecord> Query(Pager p) => Search(p).ToList();
    }

    private sealed class StubProvider : ManageProvider
    {
        public IManageUser? Mock { get; set; }

        public override IManageUser? GetCurrent(IServiceProvider? context = null) => Mock;

        public override void SetCurrent(IManageUser? user, IServiceProvider? context = null) => Mock = user;
    }
}
