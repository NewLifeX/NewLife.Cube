using System;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Entity;
using NewLife.Cube.WebMiddleware;
using XCode;
using XCode.Membership;
using Xunit;

namespace XUnitTest;

/// <summary>数据权限去耦测试（MVC 版）。实体层不承担数据权限，页面行权限由控制器特性表达</summary>
/// <remarks>
/// 架构约定：
/// 1. 页面行级数据权限 = 控制器 [DataPermission] 特性，经 SearchData/FindData 管道显式执行；
/// 2. 实体不注册 DataScopeFilter，魔方宿主注入系统态上下文使过滤器休眠；
/// 3. 跨用户业务查询（SSO openid 查重）在任意数据权限上下文下均命中，实体层不得过滤。
/// </remarks>
[Collection("SqliteDb")]
public class DataScopeDecouplingTests
{
    public DataScopeDecouplingTests() => SqliteDb.Ensure();

    [Theory(DisplayName = "控制器_数据权限特性_表达式符合页面行语义")]
    [InlineData(typeof(DepartmentController), "ManagerId={#userId}")]
    [InlineData(typeof(ParameterController), "UserId={#userId}")]
    [InlineData(typeof(UserOnlineController), "UserId={#userId}")]
    [InlineData(typeof(LogController), "CreateUserId={#userId}")]
    [InlineData(typeof(UserController), "Id={#userId}")]
    [InlineData(typeof(UserConnectController), "UserId={#userId}")]
    [InlineData(typeof(UserTokenController), "UserId={#userId}")]
    [InlineData(typeof(OAuthLogController), "UserId={#userId}")]
    [InlineData(typeof(NotificationRecordController), "UserId={#userId}")]
    [InlineData(typeof(NewLife.Cube.Areas.Cube.Controllers.AttachmentController), "CreateUserId={#userId}")]
    [InlineData(typeof(NewLife.Cube.Areas.Cube.Controllers.PrincipalAgentController), "PrincipalId={#userId} or AgentId={#userId}")]
    public void Controllers_HaveExpectedDataPermission(Type controllerType, String expression)
    {
        var att = controllerType.GetCustomAttribute<DataPermissionAttribute>();

        Assert.NotNull(att);
        Assert.Equal(expression, att!.Expression);
    }

    [Fact(DisplayName = "实体层_不注册数据权限过滤器_实体保持纯数据访问")]
    public void Entities_DoNotRegisterDataScopeFilter()
    {
        // 触发实体静态构造与过滤器异步注册（注册内部走 Task.Run + 短等待），留出静默期后统一断言不存在
        _ = new UserConnect();
        _ = new UserToken();
        _ = new OAuthLog();
        _ = new NotificationRecord();

        System.Threading.Thread.Sleep(300);

        Assert.DoesNotContain(Entity<UserConnect>.Meta.Filters.Items, e => e is DataScopeFilter);
        Assert.DoesNotContain(Entity<UserToken>.Meta.Filters.Items, e => e is DataScopeFilter);
        Assert.DoesNotContain(Entity<OAuthLog>.Meta.Filters.Items, e => e is DataScopeFilter);
        Assert.DoesNotContain(Entity<NotificationRecord>.Meta.Filters.Items, e => e is DataScopeFilter);
    }

    [Fact(DisplayName = "数据权限中间件_租户信息快照到Items")]
    public async Task DataScopeMiddleware_SnapshotsTenantToItems()
    {
        var set = CubeSetting.Current;
        var oldEnable = set.EnableTenant;
        var oldTenant = TenantContext.Current;
        try
        {
            set.EnableTenant = true;
            TenantContext.Current = new TenantContext { TenantId = 7, Tenant = new Tenant { Id = 7, Name = "测试租户" } };

            var fake = new FakeTenantContext
            {
                Mode = TenantMode.Tenant,
                TenantId = 7,
                Tenant = TenantContext.Current.Tenant!,
            };
            var ctx = new DefaultHttpContext();
            var mw = new DataScopeMiddleware(_ => Task.CompletedTask, fake);

            await mw.Invoke(ctx);

            Assert.Equal(7, ctx.Items["TenantId"]);
            Assert.Equal("测试租户", ctx.Items["TenantName"]);
        }
        finally
        {
            set.EnableTenant = oldEnable;
            TenantContext.Current = oldTenant;
        }
    }

    [Fact(DisplayName = "租户中间件_非法查询串租户_按400拒绝而不静默放行")]
    public async Task DataScopeMiddleware_RejectsInvalidQueryTenant()
    {
        var set = CubeSetting.Current;
        var oldEnable = set.EnableTenant;
        var oldTenant = TenantContext.Current;
        try
        {
            set.EnableTenant = true;
            TenantContext.Current = new TenantContext { TenantId = 0 };

            var fake = new FakeTenantContext { Mode = TenantMode.None, TenantId = 0 };
            var ctx = new DefaultHttpContext();
            ctx.Request.QueryString = new QueryString("?tenantId=999999");
            var reached = false;
            var mw = new DataScopeMiddleware(_ => { reached = true; return Task.CompletedTask; }, fake);

            await mw.Invoke(ctx);

            Assert.Equal(400, ctx.Response.StatusCode);
            Assert.False(reached, "非法租户标识必须拦在业务之前，不能静默按无租户放行");
        }
        finally
        {
            set.EnableTenant = oldEnable;
            TenantContext.Current = oldTenant;
        }
    }

    [Fact(DisplayName = "租户中间件_列表搜索同名参数_不当作租户标识误拒")]
    public async Task DataScopeMiddleware_IgnoresNonNumericQueryTenant()
    {
        var set = CubeSetting.Current;
        var oldEnable = set.EnableTenant;
        var oldTenant = TenantContext.Current;
        try
        {
            set.EnableTenant = true;
            TenantContext.Current = new TenantContext { TenantId = 0 };

            var fake = new FakeTenantContext { Mode = TenantMode.None, TenantId = 0 };
            var ctx = new DefaultHttpContext();
            // 列表搜索区用同名参数做筛选，值是关键词而不是编号
            ctx.Request.QueryString = new QueryString("?tenantId=abc");
            var reached = false;
            var mw = new DataScopeMiddleware(_ => { reached = true; return Task.CompletedTask; }, fake);

            await mw.Invoke(ctx);

            Assert.True(reached, "非数字的 tenantId 是搜索关键词，不能当伪造租户拒绝");
            Assert.NotEqual(400, ctx.Response.StatusCode);
        }
        finally
        {
            set.EnableTenant = oldEnable;
            TenantContext.Current = oldTenant;
        }
    }

    private sealed class FakeTenantContext : ITenantContext
    {
        public TenantMode Mode { get; set; }
        public Int32 TenantId { get; set; }
        public ITenant Tenant { get; set; } = null!;
    }

    [Fact(DisplayName = "跨用户查询_任意数据权限上下文_实体层均不过滤")]
    public void CrossUserQuery_NotFilteredByEntityLayer()
    {
        var provider = $"E2E_{Guid.NewGuid():N}";
        var uc111 = new UserConnect { Provider = provider, OpenId = "openid_111", UserId = 111, Enable = true };
        var uc222 = new UserConnect { Provider = provider, OpenId = "openid_222", UserId = 222, Enable = true };

        var old = DataScopeContext.Current;
        try
        {
            uc111.Insert();
            uc222.Insert();

            // (a) 无上下文
            DataScopeContext.Current = null;
            var found = UserConnect.FindByProviderAndOpenId(provider, "openid_222");
            Assert.NotNull(found);
            Assert.Equal(222, found!.UserId);

            // (b) 宿主系统态
            DataScopeContext.Current = DataScopeMiddleware.CreateHostScope(null!);
            Assert.NotNull(UserConnect.FindByProviderAndOpenId(provider, "openid_222"));

            // (c) 窄上下文（仅本人=111）：实体层不参与过滤，跨用户查询仍命中（严禁在此加数据范围）
            DataScopeContext.Current = new DataScopeContext { UserId = 111, DataScope = DataScopes.仅本人 };
            Assert.NotNull(UserConnect.FindByProviderAndOpenId(provider, "openid_222"));
        }
        finally
        {
            DataScopeContext.Current = old;

            foreach (var item in UserConnect.FindAll(UserConnect._.Provider == provider))
            {
                item.Delete();
            }
        }
    }
}


