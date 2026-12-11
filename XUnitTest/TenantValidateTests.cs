using System;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;
using System.Reflection;
using NewLife.Caching;
using NewLife.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube;
using XCode.DataAccessLayer;
using XCode;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>多租户认证层校验（ValidateTenant）语义测试：管理后台对所有已登录用户开放，具体租户要求成员绑定</summary>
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

    [Fact(DisplayName = "多租户校验：无租户标识的普通用户进第一个租户，无租户则进管理后台")]
    public void MissingIdentifier()
    {
        var ctx = new DefaultHttpContext();
        var user = CreateUser(false);

        // 无任何租户：进入管理后台（0），管理后台对所有已登录用户开放
        Assert.True(ctx.ValidateTenant(user));
        Assert.Equal(0, TenantContext.CurrentId);

        // 有一个有效租户：无标识时进入第一个租户，避免Cookie丢失后静默掉回管理后台
        var tenant = CreateTenant();
        try
        {
            new TenantUser { TenantId = tenant.Id, UserId = user.Id, Enable = true }.Insert();

            TenantContext.Current = null!;
            var ctx2 = new DefaultHttpContext();
            Assert.True(ctx2.ValidateTenant(user));
            Assert.Equal(tenant.Id, TenantContext.CurrentId);
        }
        finally
        {
            TenantContext.Current = null!;
            tenant.Delete();
        }
    }

    [Fact(DisplayName = "多租户校验：普通用户携带管理后台标识（0）放行")]
    public void AdminBackendOpenToNormalUser()
    {
        var user = CreateUser(false);

        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["Cookie"] = $"TenantId-{NewLife.Common.SysConfig.Current.Name}=0";
        Assert.True(ctx.ValidateTenant(user));

        Assert.True(TenantAccessPolicy.IsMember(0, user));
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

    [Fact(DisplayName = "租户管理员_按Id改别家租户_被拒绝而不是静默改成自己那条")]
    public void TenantAdminCannotModifyOtherTenant()
    {
        var mine = CreateTenant();
        var other = CreateTenant();
        try
        {
            var controller = CreateTenantController(mine.Id);

            // 模拟把编辑表单的 Id 换成别家租户，并试图改它的编码与启停
            var forged = new Tenant { Id = other.Id, Name = "被篡改", Code = "hacked", Enable = false };

            var ex = Assert.Throws<TargetInvocationException>(() => InvokeValid(controller, forged, System.ComponentModel.DataObjectMethodType.Update));
            Assert.IsType<InvalidOperationException>(ex.InnerException);

            // 库里的别家租户必须原样
            var reload = Tenant.FindById(other.Id)!;
            Assert.NotEqual("hacked", reload.Code);
            Assert.True(reload.Enable);
        }
        finally
        {
            mine.Delete();
            other.Delete();
        }
    }

    [Fact(DisplayName = "租户管理员_改自己这条_编码等只读字段以库中值为准")]
    public void TenantAdminKeepsReadOnlyFieldsOnOwnTenant()
    {
        var mine = CreateTenant();
        try
        {
            var controller = CreateTenantController(mine.Id);
            var originCode = mine.Code;

            var posted = new Tenant { Id = mine.Id, Name = "新名称", Code = "hacked", Enable = false, Type = (XCode.Membership.TenantTypes)9 };
            InvokeValid(controller, posted, System.ComponentModel.DataObjectMethodType.Update);

            Assert.Equal(originCode, posted.Code);
            Assert.True(posted.Enable);
            Assert.Equal("新名称", posted.Name);
        }
        finally
        {
            mine.Delete();
        }
    }

    /// <summary>构造租户控制器，指定当前租户（模拟租户管理员进租户）</summary>
    private static TenantController CreateTenantController(Int32 tenantId) => new(new FakeTenantContext { Mode = TenantMode.Tenant, TenantId = tenantId })
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
    };

    /// <summary>反射调用受保护的 Valid</summary>
    private static Boolean InvokeValid(TenantController controller, Tenant entity, System.ComponentModel.DataObjectMethodType type)
    {
        var method = typeof(TenantController).GetMethod("Valid", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(method);
        return (Boolean)method!.Invoke(controller, [entity, type, true])!;
    }

    private sealed class FakeTenantContext : ITenantContext
    {
        public TenantMode Mode { get; set; }
        public Int32 TenantId { get; set; }
        public ITenant Tenant { get; set; } = null!;
    }

    [Fact(DisplayName = "租户管理员_按Id改别家角色_被拒绝")]
    public void TenantAdminCannotModifyOtherRole()
    {
        var mine = CreateTenant();
        var other = CreateTenant();
        try
        {
            var otherRole = new Role { Name = $"别家角色_{Guid.NewGuid():N}", TenantId = other.Id, Enable = true };
            otherRole.Insert();

            var controller = CreateRoleController(mine.Id);
            var forged = new Role { Id = otherRole.Id, Name = "被篡改", TenantId = mine.Id, Enable = true };

            var ex = Assert.Throws<TargetInvocationException>(() => InvokeValidGeneric(controller, forged, DataObjectMethodType.Update));
            Assert.IsType<InvalidOperationException>(ex.InnerException);

            Assert.NotEqual("被篡改", Role.FindById(otherRole.Id)!.Name);
        }
        finally
        {
            mine.Delete();
            other.Delete();
        }
    }

    [Fact(DisplayName = "租户管理员_按Id改别家部门_被拒绝")]
    public void TenantAdminCannotModifyOtherDepartment()
    {
        var mine = CreateTenant();
        var other = CreateTenant();
        try
        {
            var otherDept = new Department { Name = $"别家部门_{Guid.NewGuid():N}", TenantId = other.Id, Enable = true };
            otherDept.Insert();

            var controller = CreateDepartmentController(mine.Id);
            var forged = new Department { Id = otherDept.Id, Name = "被篡改", TenantId = mine.Id, Enable = true };

            var ex = Assert.Throws<TargetInvocationException>(() => InvokeValidGeneric(controller, forged, DataObjectMethodType.Update));
            Assert.IsType<InvalidOperationException>(ex.InnerException);

            Assert.NotEqual("被篡改", Department.FindById(otherDept.Id)!.Name);
        }
        finally
        {
            mine.Delete();
            other.Delete();
        }
    }

    /// <summary>构造角色控制器（租户管理员视角）</summary>
    private static RoleController CreateRoleController(Int32 tenantId) => new(new FakeTenantContext { Mode = TenantMode.Tenant, TenantId = tenantId })
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
    };

    /// <summary>构造部门控制器（租户管理员视角）</summary>
    private static DepartmentController CreateDepartmentController(Int32 tenantId) => new(new FakeTenantContext { Mode = TenantMode.Tenant, TenantId = tenantId })
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
    };

    /// <summary>反射调用受保护的 Valid（任意实体控制器）</summary>
    private static Boolean InvokeValidGeneric(Object controller, Object entity, DataObjectMethodType type)
    {
        var method = controller.GetType().GetMethod("Valid", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(method);
        return (Boolean)method!.Invoke(controller, [entity, type, true])!;
    }
}
