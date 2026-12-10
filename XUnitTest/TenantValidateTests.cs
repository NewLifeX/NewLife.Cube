using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NewLife.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>多租户认证层校验（ValidateTenant）语义测试：普通用户必须携带有效租户，管理员豁免</summary>
[Collection("SqliteDb")]
public class TenantValidateTests : IDisposable
{
    private readonly Boolean _origin;

    public TenantValidateTests()
    {
        SqliteDb.Ensure();

        // Tenant 表已在 SqliteDb 共享初始化中建好；实体缓存懒加载，不必在这里再触发表结构检查
        _origin = CubeSetting.Current.EnableTenant;
        CubeSetting.Current.EnableTenant = true;
    }

    public void Dispose() => CubeSetting.Current.EnableTenant = _origin;

    [Fact(DisplayName = "多租户校验：普通用户缺租户标识被拒，管理员豁免")]
    public void MissingIdentifier()
    {
        var ctx = new DefaultHttpContext();
        var user = CreateUser(false);

        Assert.False(ctx.ValidateTenant(user));
        Assert.Equal("MissingIdentifier", ctx.Items[ManagerProviderHelper.TenantCheckFailedReasonKey] as String);

        var admin = CreateUser(true);
        var ctx2 = new DefaultHttpContext();
        Assert.True(ctx2.ValidateTenant(admin));
    }

    [Fact(DisplayName = "多租户校验：显式租户不存在被拒，非成员被拒，成员放行")]
    public void ExplicitTenant()
    {
        var tenant = CreateTenant();
        var user = CreateUser(false);

        var ctx1 = new DefaultHttpContext();
        ctx1.Request.Headers["X-Tenant"] = "not-exist-" + Guid.NewGuid().ToString("N")[..6];
        Assert.False(ctx1.ValidateTenant(user));
        Assert.Equal("InvalidIdentifier", ctx1.Items[ManagerProviderHelper.TenantCheckFailedReasonKey] as String);

        var ctx2 = new DefaultHttpContext();
        ctx2.Request.Headers["X-Tenant"] = tenant.Code;
        Assert.False(ctx2.ValidateTenant(user));
        Assert.Equal("NotMember", ctx2.Items[ManagerProviderHelper.TenantCheckFailedReasonKey] as String);

        new TenantUser { TenantId = tenant.Id, UserId = user.Id, Enable = true }.Insert();

        var ctx3 = new DefaultHttpContext();
        ctx3.Request.Headers["X-Tenant"] = tenant.Code;
        Assert.True(ctx3.ValidateTenant(user));
    }

    [Fact(DisplayName = "多租户校验：X-Tenant-Id 数字编号仍被识别")]
    public void ExplicitTenantIdHeader()
    {
        var tenant = CreateTenant();
        var user = CreateUser(false);
        new TenantUser { TenantId = tenant.Id, UserId = user.Id, Enable = true }.Insert();

        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Tenant-Id"] = tenant.Id + "";
        Assert.True(ctx.ValidateTenant(user));
    }

    [Fact(DisplayName = "登录页租户：匿名访问未带 tenant 时有默认租户可回落，不会只剩空白提示条")]
    public void DefaultTenantAvailableForAnonymousLogin()
    {
        var tenant = CreateTenant();
        try
        {
            var fallback = ResolveDefaultTenant();
            Assert.NotNull(fallback);
            Assert.True(fallback!.Enable);
            Assert.False(String.IsNullOrEmpty(fallback.Name));
        }
        finally
        {
            tenant.Delete();
        }
    }

    [Fact(DisplayName = "登录页租户：禁用租户不会被选作登录页默认租户")]
    public void DisabledTenantNotUsedAsDefault()
    {
        var origin = Tenant.FindAllWithCache().Where(e => e.Enable).Select(e => e.Id).ToArray();
        var disabled = new Tenant { Name = $"停用租户_{Guid.NewGuid():N}", Code = "d" + Guid.NewGuid().ToString("N")[..8], Enable = false };
        disabled.Insert();
        try
        {
            var fallback = ResolveDefaultTenant();
            if (fallback == null) return; // 库里没有启用租户时回落到空，属正常
            Assert.NotEqual(disabled.Id, fallback.Id);
            Assert.Contains(fallback.Id, origin);
        }
        finally
        {
            disabled.Delete();
        }
    }

    /// <summary>调用控制器私有的默认租户解析（登录页匿名回落用）</summary>
    private static Tenant ResolveDefaultTenant()
    {
        var method = typeof(UserController).GetMethod("ResolveDefaultTenant", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);
        return method!.Invoke(null, null) as Tenant;
    }

    private static User CreateUser(Boolean system)
    {
        var role = new Role { Name = $"租户角色_{Guid.NewGuid():N}", IsSystem = system };
        role.Insert();

        var user = new User { Name = $"租户用户_{Guid.NewGuid():N}", RoleId = role.Id, Enable = true };
        user.Insert();
        return user;
    }

    private static Tenant CreateTenant()
    {
        var tenant = new Tenant { Name = $"租户_{Guid.NewGuid():N}", Code = "t" + Guid.NewGuid().ToString("N")[..8], Enable = true };
        tenant.Insert();
        return tenant;
    }
}
