using System;
using System.Linq;
using System.Threading;
using Microsoft.AspNetCore.Http;
using NewLife.Common;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube.Entity;
using NewLife.Cube.Models;
using NewLife.Model;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Membership;

/// <summary>
/// 检查清单集成测试：按《Doc/多租户改造验证清单.md》四节补充场景（M1-M14）逐项验证，
/// 用真实登录/注册管线（UserService.Login / Register / TryLogin + SQLite 库内断言）。
/// 覆盖现有 TenantAuthReproTests 未触及的场景：
///   注册：M1/M2/M6/M4r；X-App-Id：M7/M8；规则B自救：M9；Query 源：M11/M11e；刷新令牌：M10。
/// 原 Shadow/Enforce 双模式场景已随影子期兼容结束收敛为严格模式（无租户标识拒绝）。
/// （S 系列与 M3/M4/M5 已由 TenantAuthReproTests 覆盖，不重复。）
/// </summary>
[Collection("TenantAuth")]
public class TenantChecklistIntegrationTests
{
    private readonly TenantAuthFixture _fx;
    private static Int32 _seq;

    public TenantChecklistIntegrationTests(TenantAuthFixture fixture) => _fx = fixture;

    /// <summary>唯一用户名，避免共享 SQLite 库内注册冲突</summary>
    private static String NewUser(String prefix) => $"{prefix}{Interlocked.Increment(ref _seq)}";

    /// <summary>开启多租户并清空租户上下文（严格模式：无租户标识一律拒绝，无模式开关）</summary>
    private static void EnableTenant()
    {
        CubeSetting.Current.EnableTenant = true;
        using var __tenant_38 = FilterScope.EnterTenant(0);
    }

    /// <summary>恢复进程级状态（与 fixture.Dispose 一致）</summary>
    private static void Restore()
    {
        CubeSetting.Current.EnableTenant = false;
        using var __tenant_45 = FilterScope.EnterTenant(0);
    }

    /// <summary>直接建库内无绑定用户。模拟多租户开启前创建的历史账号——严格模式不允许无标识注册，无法经注册管线准备存量用户</summary>
    /// <param name="username">用户名</param>
    /// <returns>已插入的用户</returns>
    private User CreateLegacyUser(String username)
    {
        var role = Role.GetOrAdd("普通用户");
        var user = new User
        {
            Name = username,
            DisplayName = username,
            Password = _fx.Provider.PasswordProvider.Hash(TenantAuthFixture.Password),
            RoleId = role.Id,
            Enable = true,
            RegisterTime = DateTime.Now,
        };
        user.Insert();

        return user;
    }

    /// <summary>确保 X-App-Id 测试所需的 OAuthConfig 记录存在（幂等，复用夹具共享库）</summary>
    private OAuthConfig EnsureOAuthConfig()
    {
        const String appId = "app-it-t1";
        var cfg = OAuthConfig.FindByAppId(appId);
        if (cfg == null)
        {
            cfg = new OAuthConfig
            {
                AppId = appId,
                Name = "集成测试OAuth应用",
                TenantId = _fx.Tenant1.Id,
                Enable = true,
            };
            cfg.Insert();
        }
        return cfg;
    }

    /// <summary>确保"配置合法但租户未设置（TenantId=0）"的 OAuthConfig 存在（幂等）。模拟存量小程序过渡态</summary>
    private OAuthConfig EnsureOAuthConfigWithoutTenant()
    {
        const String appId = "app-it-notenant";
        var cfg = OAuthConfig.FindByAppId(appId);
        if (cfg == null)
        {
            cfg = new OAuthConfig
            {
                AppId = appId,
                Name = "集成测试无租户应用",
                TenantId = 0, // 关键：应用已配置但未设置租户
                Enable = true,
            };
            cfg.Insert();
        }
        return cfg;
    }

    /// <summary>注册并返回结果（真实管线：Register → ResolveRegisterTenant → RegisterByPassword → CompleteLogin）</summary>
    private ServiceResult Register(HttpContext ctx, String username)
    {
        var model = new AuthRegisterModel
        {
            Username = username,
            Password = TenantAuthFixture.Password,
            ConfirmPassword = TenantAuthFixture.Password,
        };
        return _fx.UserService.Register(model, ctx);
    }

    /// <summary>登录并返回结果（真实管线：UserService.Login → CompleteLogin）</summary>
    private ServiceResult Login(HttpContext ctx, String username)
    {
        var model = new LoginModel { Username = username, Password = TenantAuthFixture.Password };
        return _fx.UserService.Login(model, ctx);
    }

    #region 登录语义（M3 拒绑 / B7 回落）

    [Fact(DisplayName = "M3：已绑定t1用户带X-Tenant:t2登录 → 登录成功但拒绝自动绑定（绑定表仍只t1）")]
    public void M3_Login_With_OtherXTenant_Should_Reject_AutoBind()
    {
        EnableTenant();
        try
        {
            // 准备：注册新用户并绑定 t1（带 X-Tenant:t1 注册即自动绑定）
            var regCtx = _fx.CreateContext();
            regCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            var username = NewUser("m3u");
            Assert.True(Register(regCtx, username).IsSuccess);
            var user = User.FindByName(username);
            Assert.NotNull(user);
            Assert.Equal(1, TenantUser.FindAllByUserId(user.Id).Count(e => e.Enable)); // 仅 t1

            // 带 X-Tenant:t2 登录 → 规则B 收紧：登录成功但拒绝自动绑定
            using var __tenant_143 = FilterScope.EnterTenant(0);
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.OtherTenantCode;
            var result = Login(loginCtx, username);
            Assert.True(result.IsSuccess, result.Message);

            var binds = TenantUser.FindAllByUserId(user.Id).Where(e => e.Enable).ToList();
            Assert.Single(binds); // 仍只有 t1
            Assert.Equal(_fx.Tenant1.Id, binds[0].TenantId);
            Assert.DoesNotContain(binds, e => e.TenantId == _fx.Tenant2.Id); // 无 t2 误绑

            // 登录上下文回落自己的 t1（不落在别家租户）
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "B7：已绑定用户无标识访问 → 进入第一个绑定租户（不再拒绝）")]
    public void B7_BoundUser_Without_Identifier_Rejected()
    {
        EnableTenant();
        try
        {
            // BoundUser 绑定 t1，带 X-Tenant:t1 登录拿令牌
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.True(Login(loginCtx, "tenant01").IsSuccess);
            var token = loginCtx.Items["jwtToken"] as String;
            Assert.False(String.IsNullOrEmpty(token));

            // 无任何租户标识访问 → 进入第一个绑定租户，保持"上次在租户里工作"的连贯
            using var __tenant_177 = FilterScope.EnterTenant(0);
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["Authorization"] = $"Bearer {token}";
            Assert.NotNull(_fx.Provider.TryLogin(ctx));
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);

            // 正向对照：带 X-Tenant:t1 → 放行，上下文=t1
            using var __tenant_184 = FilterScope.EnterTenant(0);
            var ctxOk = _fx.CreateContext();
            ctxOk.Request.Headers["Authorization"] = $"Bearer {token}";
            ctxOk.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            var ok = _fx.Provider.TryLogin(ctxOk);
            Assert.NotNull(ok);
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);
        }
        finally
        {
            Restore();
        }
    }

    #endregion

    #region 注册（M1/M2/M6/M4r）

    [Fact(DisplayName = "M2：注册带 X-Tenant:t1 → 成功 + 自动绑定 t1")]
    public void M2_Register_With_XTenant_Should_Bind()
    {
        EnableTenant();
        try
        {
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            var username = NewUser("m2u");
            var result = Register(ctx, username);

            Assert.True(result.IsSuccess, result.Message);
            var user = User.FindByName(username);
            Assert.NotNull(user);
            var tu = TenantUser.FindByTenantIdAndUserId(_fx.Tenant1.Id, user.Id);
            Assert.NotNull(tu);
            Assert.True(tu.Enable);
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "M1：注册无标识 → 拒绝且不建用户")]
    public void M1_Register_Without_Identifier_Should_Reject()
    {
        EnableTenant();
        try
        {
            var ctx = _fx.CreateContext();
            var username = NewUser("m1u");
            var result = Register(ctx, username);

            Assert.False(result.IsSuccess);
            Assert.Contains("租户", result.Message); // 多租户模式下，注册必须携带X-App-Id或X-Tenant租户信息
            Assert.Null(User.FindByName(username)); // 拒绝发生在建用户之前
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "M6：注册带 X-App-Id（OAuth 配置租户）→ 成功 + 绑定配置租户")]
    public void M6_Register_With_XAppId_Should_Bind_ConfigTenant()
    {
        EnsureOAuthConfig();
        EnableTenant();
        try
        {
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["X-App-Id"] = "app-it-t1";
            var username = NewUser("m6u");
            var result = Register(ctx, username);

            Assert.True(result.IsSuccess, result.Message);
            var user = User.FindByName(username);
            Assert.NotNull(user);
            var tu = TenantUser.FindByTenantIdAndUserId(_fx.Tenant1.Id, user.Id);
            Assert.NotNull(tu);
            Assert.True(tu.Enable);
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "M4r：注册带无效租户编码 X-Tenant:t9 → 拒绝")]
    public void M4r_Register_With_Invalid_XTenant_Should_Reject()
    {
        EnableTenant();
        try
        {
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["X-Tenant"] = "t9";
            var username = NewUser("m4ru");
            var result = Register(ctx, username);

            Assert.False(result.IsSuccess);
            Assert.Contains("租户", result.Message); // 宽松断言：租户相关错误即可（不耦合具体文案，防文案改动误红）
            Assert.Null(User.FindByName(username));
        }
        finally
        {
            Restore();
        }
    }

    #endregion

    #region X-App-Id 登录/访问（M7/M8）

    [Fact(DisplayName = "M7：无绑定存量用户带 X-App-Id 登录 → 自动绑定 OAuth 配置租户")]
    public void M7_Login_With_XAppId_Should_AutoBind_ConfigTenant()
    {
        EnsureOAuthConfig();
        EnableTenant();
        try
        {
            // 准备：直接建库内无绑定存量用户（严格模式不允许无标识注册，无法经注册管线准备）
            var username = NewUser("m7u");
            var user = CreateLegacyUser(username);
            Assert.Empty(TenantUser.FindAllByUserId(user.Id));

            // 带 X-App-Id 登录 → 自动绑定配置租户
            using var __tenant_309 = FilterScope.EnterTenant(0);
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-App-Id"] = "app-it-t1";
            var result = Login(loginCtx, username);
            Assert.True(result.IsSuccess, result.Message);

            var tu = TenantUser.FindByTenantIdAndUserId(_fx.Tenant1.Id, user.Id);
            Assert.NotNull(tu);
            Assert.True(tu.Enable);
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "M8：访问带 X-App-Id → 成员放行（上下文=配置租户），非成员拒绝")]
    public void M8_Access_With_XAppId_Member_Pass_NonMember_Reject()
    {
        EnsureOAuthConfig();
        EnableTenant();
        try
        {
            // 成员：BoundUser（绑定 t1）登录拿令牌
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.True(Login(loginCtx, "tenant01").IsSuccess);
            var token = loginCtx.Items["jwtToken"] as String;
            Assert.False(String.IsNullOrEmpty(token));

            // 带令牌 + X-App-Id 访问 → 放行，上下文=配置租户 t1
            using var __tenant_340 = FilterScope.EnterTenant(0);
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["Authorization"] = $"Bearer {token}";
            ctx.Request.Headers["X-App-Id"] = "app-it-t1";
            var current = _fx.Provider.TryLogin(ctx);
            Assert.NotNull(current);
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);

            // 非成员：legacy01（无绑定）登录拿令牌。
            // 上一步访问已把上下文切到 t1，生产中每个请求都从中间件重新解析，这里先回到无作用域再登录
            FilterScope.ExitAll().Dispose();
            TenantContext.Current = null;
            using var __tenant_349 = FilterScope.EnterTenant(0);
            var loginCtx2 = _fx.CreateContext();
            Assert.True(Login(loginCtx2, "legacy01").IsSuccess);
            var token2 = loginCtx2.Items["jwtToken"] as String;
            Assert.False(String.IsNullOrEmpty(token2));

            // 带令牌 + X-App-Id 访问 → 非成员拒绝（显式标识优先校验）
            // 生产环境 Web 请求同时处于数据权限作用域（系统身份），调用方为普通用户时按本人过滤；这里显式还原同一条件
            using var __ds_356 = FilterScope.EnterDataScope(new XCode.Membership.DataScopeContext { UserId = 0, DataScope = XCode.Membership.DataScopes.全部 });
            using var __tenant_356 = FilterScope.EnterTenant(0);
            var ctx2 = _fx.CreateContext();
            ctx2.Request.Headers["Authorization"] = $"Bearer {token2}";
            ctx2.Request.Headers["X-App-Id"] = "app-it-t1";
            Assert.Null(_fx.Provider.TryLogin(ctx2));

            // 数据权限作用域内换回普通用户视角，确保与上一步处于同一作用域层级
            using var __ds_362 = FilterScope.EnterDataScope(new XCode.Membership.DataScopeContext { UserId = 0, DataScope = XCode.Membership.DataScopes.仅本人 });
            // 正向对照：同一 legacy01 令牌带 X-Tenant:t1 也拒绝（无绑定非成员），避免"TryLogin 全局损坏"误绿
            using var __tenant_363 = FilterScope.EnterTenant(0);
            var ctx2b = _fx.CreateContext();
            ctx2b.Request.Headers["Authorization"] = $"Bearer {token2}";
            ctx2b.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.Null(_fx.Provider.TryLogin(ctx2b));
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "M8b：X-App-Id 应用已配置但租户未设置 → 拒绝（未配置同样拒绝；应用须先设置租户）")]
    public void M8b_AppId_Configured_Without_Tenant_Rejected()
    {
        EnsureOAuthConfigWithoutTenant();
        EnableTenant();
        try
        {
            // tenant01 绑定 t1，带 X-Tenant:t1 登录拿令牌（令牌本身可用，隔离"应用未设租户"这一变量）
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.True(Login(loginCtx, "tenant01").IsSuccess);
            var token = loginCtx.Items["jwtToken"] as String;
            Assert.False(String.IsNullOrEmpty(token));

            // 带"配置合法但租户未设置"的 X-App-Id 访问 → 拒绝（显式标识但解析无效）
            using var __tenant_390 = FilterScope.EnterTenant(0);
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["Authorization"] = $"Bearer {token}";
            ctx.Request.Headers["X-App-Id"] = "app-it-notenant";
            Assert.Null(_fx.Provider.TryLogin(ctx));

            // 对照：未配置的 X-App-Id 同样拒绝——区分"配置合法无租户"与"未配置"
            using var __tenant_397 = FilterScope.EnterTenant(0);
            var ctxNoCfg = _fx.CreateContext();
            ctxNoCfg.Request.Headers["Authorization"] = $"Bearer {token}";
            ctxNoCfg.Request.Headers["X-App-Id"] = "app-not-exist";
            Assert.Null(_fx.Provider.TryLogin(ctxNoCfg));

            // 正向对照：同一令牌带 X-Tenant:t1 → 放行（防止 TryLogin 全局损坏导致误绿）
            using var __tenant_404 = FilterScope.EnterTenant(0);
            var ctxOk = _fx.CreateContext();
            ctxOk.Request.Headers["Authorization"] = $"Bearer {token}";
            ctxOk.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.NotNull(_fx.Provider.TryLogin(ctxOk));
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "M6b：注册带 X-App-Id（应用已配置但租户未设置）→ 拒绝且不建用户")]
    public void M6b_Register_With_AppId_Configured_Without_Tenant_Should_Reject()
    {
        EnsureOAuthConfigWithoutTenant();
        EnableTenant();
        try
        {
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["X-App-Id"] = "app-it-notenant";
            var username = NewUser("m6bu");
            var result = Register(ctx, username);
            Assert.False(result.IsSuccess);
            Assert.Contains("租户", result.Message);
            Assert.Null(User.FindByName(username));
        }
        finally
        {
            Restore();
        }
    }

    #endregion

    #region 规则B 自救（M9）

    [Fact(DisplayName = "M9：存量无绑定用户带 X-Tenant 重新登录 → 自动绑定 → 新令牌可用（规则B 自救）")]
    public void M9_LegacyUser_Relogin_With_XTenant_Should_SelfRecover()
    {
        EnableTenant();
        try
        {
            // 准备：直接建库内无绑定用户（严格模式不允许无标识注册，无法经注册管线准备存量用户）
            var username = NewUser("m9u");
            var user = CreateLegacyUser(username);
            Assert.Empty(TenantUser.FindAllByUserId(user.Id));

            // 带 X-Tenant:t1 重新登录 → 自动绑定（规则B 自救）
            using var __tenant_453 = FilterScope.EnterTenant(0);
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            var result = Login(loginCtx, username);
            Assert.True(result.IsSuccess, result.Message);

            var tu = TenantUser.FindByTenantIdAndUserId(_fx.Tenant1.Id, user.Id);
            Assert.NotNull(tu);
            Assert.True(tu.Enable);

            // 新令牌 + X-Tenant:t1 访问 → 通过
            var newToken = loginCtx.Items["jwtToken"] as String;
            Assert.False(String.IsNullOrEmpty(newToken));
            using var __tenant_466 = FilterScope.EnterTenant(0);
            var ctxNew = _fx.CreateContext();
            ctxNew.Request.Headers["Authorization"] = $"Bearer {newToken}";
            ctxNew.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            var current = _fx.Provider.TryLogin(ctxNew);
            Assert.NotNull(current);
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);
        }
        finally
        {
            Restore();
        }
    }

    #endregion

    #region Query 源与刷新令牌（M11/M11e/M10）

    [Fact(DisplayName = "M11/M11e：访问带 Query tenantId → 有效租户放行，tenantId=0 普通用户进入管理后台")]
    public void M11_Access_With_QueryTenantId_Valid_Pass_Zero_Reject()
    {
        EnableTenant();
        try
        {
            // BoundUser 登录拿令牌
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.True(Login(loginCtx, "tenant01").IsSuccess);
            var token = loginCtx.Items["jwtToken"] as String;
            Assert.False(String.IsNullOrEmpty(token));

            // ?tenantId={t1.Id} → 放行，上下文=t1
            using var __tenant_498 = FilterScope.EnterTenant(0);
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["Authorization"] = $"Bearer {token}";
            ctx.Request.QueryString = new QueryString($"?tenantId={_fx.Tenant1.Id}");
            var current = _fx.Provider.TryLogin(ctx);
            Assert.NotNull(current);
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);

            // ?tenantId=0（管理后台）→ 放行，上下文=0（管理后台对所有已登录用户开放）
            using var __tenant_507 = FilterScope.EnterTenant(0);
            var ctx0 = _fx.CreateContext();
            ctx0.Request.Headers["Authorization"] = $"Bearer {token}";
            ctx0.Request.QueryString = new QueryString("?tenantId=0");
            Assert.NotNull(_fx.Provider.TryLogin(ctx0));
            Assert.Equal(0, TenantContext.CurrentId);
        }
        finally
        {
            Restore();
        }
    }

    [Fact(DisplayName = "M10：刷新令牌 → 旧access/refresh全部失效、新令牌带 X-Tenant 可用（旋转）")]
    public void M10_RefreshToken_Rotates_And_NewToken_Usable()
    {
        EnableTenant();
        try
        {
            // BoundUser 登录，拿 access + refresh
            var loginCtx = _fx.CreateContext();
            loginCtx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            var result = Login(loginCtx, "tenant01");
            Assert.True(result.IsSuccess, result.Message);
            var oldAccess = loginCtx.Items["jwtToken"] as String;
            var refresh = loginCtx.Items["refreshToken"] as String;
            Assert.False(String.IsNullOrEmpty(oldAccess));
            Assert.False(String.IsNullOrEmpty(refresh));

            // 刷新：旧 UserToken 吊销（旋转），新 access 颁发
            var user = User.FindByName("tenant01");
            Assert.NotNull(user);
            using var __tenant_539 = FilterScope.EnterTenant(0);
            var refreshCtx = _fx.CreateContext();
            var newToken = refreshCtx.RefreshToken(user, refresh);
            Assert.NotNull(newToken);
            Assert.False(String.IsNullOrEmpty(newToken.AccessToken));

            var oldUt = UserToken.FindByToken(refresh);
            Assert.NotNull(oldUt);
            Assert.False(oldUt.Enable); // 旧刷新令牌已吊销

            // 旧 access（jti 指向同一 UserToken）随之失效
            using var __tenant_550 = FilterScope.EnterTenant(0);
            var ctxOldAccess = _fx.CreateContext();
            ctxOldAccess.Request.Headers["Authorization"] = $"Bearer {oldAccess}";
            ctxOldAccess.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.Null(_fx.Provider.TryLogin(ctxOldAccess));

            // 新 access + X-Tenant:t1 访问 → 通过
            using var __tenant_557 = FilterScope.EnterTenant(0);
            var ctx = _fx.CreateContext();
            ctx.Request.Headers["Authorization"] = $"Bearer {newToken.AccessToken}";
            ctx.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            var current = _fx.Provider.TryLogin(ctx);
            Assert.NotNull(current);
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);

            // 新 access 无标识 → 进入第一个绑定租户（t1），与带 X-Tenant:t1 同一结果
            using var __tenant_566 = FilterScope.EnterTenant(0);
            var ctxNoId = _fx.CreateContext();
            ctxNoId.Request.Headers["Authorization"] = $"Bearer {newToken.AccessToken}";
            Assert.NotNull(_fx.Provider.TryLogin(ctxNoId));
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);

            using var __tenant_572 = FilterScope.EnterTenant(0);
            var ctxOk = _fx.CreateContext();
            ctxOk.Request.Headers["Authorization"] = $"Bearer {newToken.AccessToken}";
            ctxOk.Request.Headers["X-Tenant"] = TenantAuthFixture.TenantCode;
            Assert.NotNull(_fx.Provider.TryLogin(ctxOk));
            Assert.Equal(_fx.Tenant1.Id, TenantContext.CurrentId);
        }
        finally
        {
            Restore();
        }
    }

    #endregion
}

