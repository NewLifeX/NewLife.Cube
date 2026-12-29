using System.ComponentModel;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewLife.Caching;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube.Attributes;
using NewLife.Cube.Common;
using NewLife.Cube.Entity;
using NewLife.Cube.Extensions;
using NewLife.Cube.Membership;
using NewLife.Cube.Models;
using NewLife.Cube.Services;
using NewLife.Cube.ViewModels;
using NewLife.Reflection;
using NewLife.Remoting;
using NewLife.Security;
using NewLife.Web;
using XCode;
using XCode.Membership;
using IManageUser = NewLife.Model.IManageUser;

namespace NewLife.Cube.Controllers;

/// <summary>统一认证控制器。为 SPA 前端提供简洁的 /Auth/* 路径，替代旧版 /Admin/User/* 认证路径</summary>
/// <remarks>
/// 旧版 UserController 的登录等接口保持不变，供 SSO 回调和旧版前后端分离项目使用。
/// 本控制器与 UserController 共享 UserService 业务层，不重复实现认证逻辑。
/// </remarks>
/// <remarks>实例化认证控制器</remarks>
/// <param name="userService">用户服务</param>
/// <param name="verifyCode">验证码服务</param>
/// <param name="authEnhanced">增强认证服务</param>
/// <param name="cacheProvider">缓存提供者</param>
/// <param name="accountActivate">账号激活服务</param>
[DisplayName("Authentication")]
[ApiController]
[Produces("application/json")]
[Route("[controller]/[action]")]
[Menu(0, false, Mode = MenuModes.Admin | MenuModes.Tenant)]
public class AuthController(UserService userService, VerifyCodeService verifyCode, AuthEnhancedService authEnhanced, ICacheProvider cacheProvider, AccountActivateService accountActivate) : ControllerBaseX
{
    private const String OAuthPendingPrefix = "OAuthPending:";
    private readonly ICache _cache = cacheProvider.Cache;

    /// <summary>密码登录</summary>
    /// <param name="model">登录模型，包含用户名和密码</param>
    /// <returns>访问令牌和刷新令牌；支持验证码（-6）、MFA（-7）、账号禁用（-8）和账号未激活（-9）交互状态</returns>
    [HttpPost]
    [AllowAnonymous]
    [RateLimit]
    public ApiResponse<LoginTokenModel> Login(LoginModel model)
    {
        var res = new LoginTokenModel();
        if (String.IsNullOrWhiteSpace(model.Username))
            return res.ToFailApiResponse(L.T("Username is required."));
        if (String.IsNullOrWhiteSpace(model.Password))
            return res.ToFailApiResponse(L.T("Password is required."));

        try
        {
            var loginResult = authEnhanced.Login(model, HttpContext);

            // 需要图片验证码：返回专用业务码 + captchaId/image，前端据此展示验证码输入框
            if (loginResult != null && loginResult.CaptchaRequired)
            {
                res.CaptchaRequired = true;
                res.CaptchaId = loginResult.CaptchaId;
                res.CaptchaImage = loginResult.CaptchaImage;
                res.CaptchaUrl = "/Auth/Captcha";
                return res.ToFailApiResponse(CubeCode.CaptchaRequired, loginResult.Message);
            }

            // MFA 拦截：账密通过但需要二步验证。返回专用业务码 + data.mfaToken（CON-04），message 保留旧格式兼容既有客户端
            if (loginResult != null && !loginResult.MfaToken.IsNullOrEmpty())
            {
                res.MfaToken = loginResult.MfaToken;
                return res.ToFailApiResponse(CubeCode.MfaRequired, $"mfa_required:{loginResult.MfaToken}");
            }
            // 账号待激活：引导前端进入 /activate；不得与管理员停用混为一谈
            if (loginResult != null && loginResult.AccountNotActivated)
                return res.ToFailApiResponse(CubeCode.AccountNotActivated, loginResult.Message);
            // 账号已禁用：专用业务码，避免多语言下仅靠 message 关键词识别
            if (loginResult != null && loginResult.AccountDisabled)
                return res.ToFailApiResponse(CubeCode.AccountDisabled, loginResult.Message);
            if (loginResult?.Data == null || loginResult.Data.AccessToken.IsNullOrEmpty())
                return res.ToFailApiResponse(loginResult?.Message);

            res.AccessToken = loginResult.Data.AccessToken;
            res.RefreshToken = loginResult.Data.RefreshToken;
            res.ExpireIn = loginResult.Data.ExpireIn;
            return res.ToOkApiResponse(L.T("Login succeeded."));
        }
        catch (Exception ex)
        {
            // 透传 ApiException 业务码（如短信/邮箱登录抛出的 AccountDisabled/AccountNotActivated）
            if (ex is ApiException aex)
                return res.ToFailApiResponse(aex.Code, aex.Message);
            return res.ToFailApiResponse(ex.Message);
        }
    }

    /// <summary>发送验证码（手机/邮箱）</summary>
    /// <param name="model">验证码模型，Channel 为 Sms/Mail，Username 为手机号或邮箱</param>
    /// <returns>验证码记录Id</returns>
    [HttpPost]
    [AllowAnonymous]
    [RateLimit(Limit = 10)]
    public async Task<ApiResponse<Int64>> SendCode(VerifyCodeModel model)
    {
        if (model.Action.EqualIgnoreCase("bind") &&
            model.Channel.EqualIgnoreCase("Sms") &&
            ManageProvider.User is User user &&
            AccountActivateService.IsSameMobile(user.Mobile, model.Username))
        {
            return 0L.ToFailApiResponse(L.T("The new mobile number is the same as the currently bound mobile number."));
        }

        try
        {
            // 兼容旧客户端仍通过 /Auth/SendCode?action=activate 重发激活。
            // 必须复用 AccountActivateService：它会校验账号确实处于待激活状态，
            // 并为邮箱同时生成激活链接；不能直接走通用 SendVerifyCode，否则既可能
            // 绕过“待激活”约束，也无法生成完整的邮箱激活链接。
            if (model.Action.EqualIgnoreCase("activate"))
            {
                var activation = await accountActivate.ResendActivation(model.Channel, model.Username, HttpContext, UserHost);
                return activation.IsSuccess
                    ? 0L.ToOkApiResponse(activation.Message)
                    : 0L.ToFailApiResponse(activation.Message);
            }

            var ip = UserHost;
            var result = await verifyCode.SendVerifyCode(model, ip);
            return result.Id.ToOkApiResponse(L.T("Verification code sent."));
        }
        catch (Exception ex)
        {
            return 0L.ToRemotingErrorApiResponse(L.T("Send failed: {0}", ex.Message));
        }
    }

    /// <summary>刷新令牌</summary>
    /// <param name="model">刷新令牌模型</param>
    /// <returns>新的访问令牌和刷新令牌</returns>
    [HttpPost]
    [AllowAnonymous]
    [RateLimit]
    public ActionResult Refresh(RefreshTokenModel model)
    {
        var userName = model.UserName;
        var refreshToken = model.RefreshToken;
        if (userName.IsNullOrEmpty()) return Json(CubeCode.LogOff.ToInt(), L.T("Username is required."));
        if (refreshToken.IsNullOrEmpty()) return Json(CubeCode.LogOff.ToInt(), L.T("Token is required."));

        // 令牌轮换：旧令牌使用后加入黑名单，防止同一刷新令牌被重复使用（重放攻击/令牌泄漏检测）。
        // 黑名单键取 SHA-256 指纹而非 String.GetHashCode，避免哈希碰撞与 .NET 随机化导致跨进程失效
        var blacklistKey = $"RefreshBlacklist:{Encoding.UTF8.GetBytes(refreshToken).SHA256().ToHex()}";
        if (_cache.ContainsKey(blacklistKey))
            return Json(CubeCode.LogOff.ToInt(), L.T("refresh_token has expired; please sign in again."));

        // RefreshToken 扩展内部校验令牌归属用户、用户启用、令牌未吊销未过期，任一不满足即抛 ApiException(LogOff)
        var user = ManageProvider.Provider.FindByName(userName);
        var tokens = HttpContext.RefreshToken(user, refreshToken);

        // 旧刷新令牌加入黑名单，TTL 匹配刷新令牌有效期（7天）
        _cache.Set(blacklistKey, 1, 7 * 24 * 3600);

        // 同时返回新旧两套字段名，兼容既有客户端（CON-02）
        return Json(0, "ok", new { accessToken = tokens.AccessToken, refreshToken = tokens.RefreshToken, expireIn = tokens.ExpireIn, Token = tokens.AccessToken });
    }

    /// <summary>获取图片验证码</summary>
    /// <remarks>
    /// 当 CubeSetting.CaptchaScene 中包含对应场景位或风险自适应触发时，前端须先调用本接口获取验证码，
    /// 再将 captchaId 和用户填写的 captchaCode 随请求一并提交。
    /// 验证码 TTL 为 300 秒，校验成功后立即失效（防重放）。
    /// </remarks>
    /// <returns>captchaId（校验时回传）和 image（SVG 文本）</returns>
    [HttpGet]
    [AllowAnonymous]
    public ActionResult Captcha()
    {
        var result = verifyCode.GenerateCaptcha();
        return Json(0, null, result);
    }

    /// <summary>获取登录页配置（OAuth 提供商列表、是否允许注册等）</summary>
    /// <param name="tenant">可选租户标识：租户Id整数、tenantCode 或 tenantName；为空时按请求域名自动匹配</param>
    /// <returns>登录配置信息</returns>
    [HttpGet]
    [AllowAnonymous]
    public ActionResult LoginConfig(String tenant = null)
    {
        Tenant t = null;
        if (!tenant.IsNullOrEmpty())
        {
            if (Int32.TryParse(tenant, out var id))
                t = Tenant.FindById(id);
            else
                t = Tenant.FindByCode(tenant) ?? Tenant.FindByName(tenant);
        }

        var model = new LoginConfigModel(t);

        // 风险自适应验证码：按当前请求环境动态判定（CaptchaScene 强制 或 风险触发）
        var ip = HttpContext.GetUserHost();
        var deviceId = HttpContext.Request.Cookies["CubeDeviceId"];
        if (deviceId.IsNullOrEmpty()) deviceId = HttpContext.Request.Cookies["CubeDeviceId0"];
        model.ApplyRiskCaptcha(
            verifyCode.RequireCaptcha(1, ip, null, deviceId),
            verifyCode.RequireCaptcha(2, ip, null, deviceId),
            verifyCode.RequireCaptcha(4, ip, null, null));

        return Json(0, null, model);
    }

    /// <summary>获取当前登录用户信息</summary>
    /// <returns>用户信息，包含权限和角色</returns>
    [HttpGet]
    [EntityAuthorize]
    [Menu(0, false, Mode = MenuModes.Admin | MenuModes.Tenant)]
    public ActionResult Info()
    {
        if (ManageProvider.User is not User user) throw new Exception(L.T("The current user is invalid."));

        user = XCode.Membership.User.FindByKeyForEdit(user.Id);
        if (user == null) throw new Exception(L.T("Invalid user id."));

        // 资料 DTO 不含密码字段，避免把凭据（哪怕是空串或哈希）下发给客户端
        var userInfo = new Areas.Admin.Models.UserInfo();
        userInfo.Copy(user);

        // user.Roles 走 GetRoleIds()：租户上下文下按 TenantUser 的角色组替代自有角色组（这是租户内鉴权语义），
        // 但「是否系统管理员」属于账号固有属性，必须看自有角色，否则系统管理员进入租户后会被误判。
        userInfo.SetPermission(user.Roles);
        userInfo.SetRoleNames(user.Roles);

        // 系统管理员放行全部动作：前端据此跳过 menuId#flags 权限串判断。
        // 该字段与是否开启多租户无关，必须无条件下发（角色权限串对系统管理员通常是空的）。
        userInfo.IsSystemAdmin = ResolveOwnRoles(user).Any(e => e.IsSystem);

        // 多租户信息：当前租户 + 用户可切换租户列表。未开启多租户时全部为空/空列表，前端据此隐藏租户 UI
        var set = CubeSetting.Current;
        userInfo.EnableTenant = set.EnableTenant;
        userInfo.TenantDeniedTip = set.TenantDeniedTip;
        if (set.EnableTenant)
        {
            var tc = TenantContext.Current;
            userInfo.TenantId = TenantContext.CurrentId;
            userInfo.TenantMode = (Int32)tc.GetTenantMode();

            // 当前租户名称与可切换租户同样要跨租户读取：Tenant/TenantUser 实现 ITenantScope，
            // 不放开过滤会被裁剪成当前租户，导致切换器只剩一个选项。
            using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);

            if (userInfo.TenantId > 0)
            {
                var tenant = XCode.Membership.Tenant.FindById(userInfo.TenantId);
                if (tenant != null)
                {
                    userInfo.TenantCode = tenant.Code;
                    userInfo.TenantName = tenant.Name;
                }
            }

            userInfo.Tenants = TenantMembershipHelper.GetSwitchable(user.Id)
                .Select(e => new TenantItem
                {
                    Id = e.TenantId,
                    Code = e.Code,
                    Name = e.Name,
                })
                .ToArray();
        }

        return Json(0, "ok", userInfo);
    }

    /// <summary>取账号自有角色（不受租户角色组替代影响）。租户内自有角色集合被裁剪时退回按编号逐个查找</summary>
    /// <param name="user">用户</param>
    /// <returns>自有角色集合</returns>
    private static IRole[] ResolveOwnRoles(User user)
    {
        var ownIds = user.GetOwnRoleIds();

        // Role 实现 ITenantScope，租户上下文下按编号读取会被裁剪成当前租户角色；
        // 这里只需要跨租户读取，数据权限过滤器保持开启，交给账号本身的可见范围约束
        using var scope = FilterScope.Exit(FilterKinds.Tenant);

        return ownIds.Select(e => XCode.Membership.Role.FindById(e)).Where(e => e != null).Cast<IRole>().ToArray();
    }

    /// <summary>获取当前登录用户的租户成员关系。用于个人中心「我的租户」展示，只返回本人数据</summary>
    /// <returns>租户开关、当前租户、是否系统管理员与全部成员关系（含停用关系与停用租户）</returns>
    [HttpGet]
    [EntityAuthorize]
    [Menu(0, false, Mode = MenuModes.Admin | MenuModes.Tenant)]
    public ActionResult Tenants()
    {
        if (ManageProvider.User is not User user) throw new Exception(L.T("The current user is invalid."));

        var set = CubeSetting.Current;
        // 系统管理员是账号固有属性，必须看自有角色：租户内 user.Roles 已被租户角色组替代
        var isSystem = ResolveOwnRoles(user).Any(e => e.IsSystem);
        if (!set.EnableTenant)
            return Json(0, "ok", new
            {
                enableTenant = false,
                currentTenantId = 0,
                tenantMode = (Int32)TenantMode.None,
                isSystemAdmin = isSystem,
                items = Array.Empty<TenantMembership>(),
            });

        return Json(0, "ok", new
        {
            enableTenant = true,
            currentTenantId = TenantContext.CurrentId,
            tenantMode = (Int32)TenantContext.Current.GetTenantMode(),
            isSystemAdmin = isSystem,
            items = TenantMembershipHelper.GetMemberships(user.Id),
        });
    }

    /// <summary>切换当前租户。多租户开启时，将所选租户写入 Cookie（HttpOnly），下次登录沿用；前端切换成功后刷新页面</summary>
    /// <param name="tenantId">租户编号。0=管理后台，&gt;0=租户（须为成员）</param>
    /// <returns>切换结果</returns>
    [HttpPost]
    [EntityAuthorize]
    [Menu(0, false, Mode = MenuModes.Admin | MenuModes.Tenant)]
    public ApiResponse<Boolean> SwitchTenant(Int32 tenantId)
    {
        var set = CubeSetting.Current;
        if (!set.EnableTenant)
            throw new InvalidOperationException(L.T("Multi-tenancy is not enabled; cannot switch tenant."));

        if (ManageProvider.User is not User user)
            throw new InvalidOperationException(L.T("The current user is invalid."));

        // 管理后台（0）对所有已登录用户开放：非系统管理员进入后只看到自身权限允许的个人资料、日志等页面
        if (tenantId != 0)
        {
            // 普通租户：须存在且启用，且当前用户是成员（系统管理员豁免）
            var tenant = XCode.Membership.Tenant.FindById(tenantId);
            if (tenant == null || !tenant.Enable)
                throw new ArgumentException(L.T("Tenant [{0}] does not exist or is disabled.", tenantId), nameof(tenantId));

            if (!TenantAccessPolicy.IsMember(tenantId, user))
                throw new InvalidOperationException(L.T("The current user does not belong to tenant [{0}].", tenant.Name));
        }

        HttpContext.SaveTenant(tenantId);

        return true.ToOkApiResponse(L.T("Switch succeeded."));
    }

    /// <summary>登出</summary>
    /// <returns></returns>
    [HttpPost]
    [AllowAnonymous]
    public ActionResult Logout()
    {
        ManageProvider.Provider.Logout();
        return Json(0, "ok");
    }

    /// <summary>获取RSA公钥挑战，用于客户端加密密码防明文传输。配合Login接口 ChallengeId + 加密密码实现安全登录</summary>
    /// <remarks>
    /// 流程：GET /Auth/Challenge 获取 challengeId 和 publicKey → 前端用 publicKey 以 RSA-OAEP/SHA-256 加密密码
    /// → POST /Auth/Login 携带 challengeId 和加密后的 password。密钥有效期300秒，使用一次后立即失效防重放。
    /// </remarks>
    /// <returns>挑战标识(challengeId)和PEM格式RSA公钥(publicKey)</returns>
    [HttpGet]
    [AllowAnonymous]
    public new ActionResult Challenge()
    {
        var (challengeId, publicKey) = userService.GetPublicKey();
        return Json(0, null, new { challengeId, publicKey });
    }

    /// <summary>通过验证码重置密码（忘记密码流程）。先调用 SendCode 发送验证码，再调用本接口提交新密码</summary>
    /// <param name="model">重置密码模型，含手机号/邮箱、验证码、新密码、确认密码</param>
    /// <returns>重置结果</returns>
    [HttpPost]
    [AllowAnonymous]
    public ApiResponse<Boolean> ResetPassword(ResetPwdModel model)
    {
        var ip = UserHost;
        var result = authEnhanced.ResetPassword(
            model.Username?.Trim() ?? "",
            model.Code?.Trim() ?? "",
            model.NewPassword?.Trim() ?? "",
            model.ConfirmPassword?.Trim() ?? "",
            model.ChallengeId,
            ip);
        return result.IsSuccess
            ? true.ToOkApiResponse(result.Message)
            : false.ToFailApiResponse(result.Message);
    }

    /// <summary>查询OAuth回跳待注册预填信息</summary>
    /// <param name="token">临时令牌</param>
    /// <returns>预填信息</returns>
    [HttpGet]
    [AllowAnonymous]
    public ApiResponse<OAuthPendingInfoModel> OAuthPendingInfo(String token)
    {
        var model = new OAuthPendingInfoModel();
        if (token.IsNullOrEmpty()) return model.ToFailApiResponse(L.T("Token is required."));

        var data = _cache.Get<OAuthPendingInfoModel>($"{OAuthPendingPrefix}{token}");
        if (data == null) return model.ToFailApiResponse(L.T("OAuth profile does not exist or has expired."));

        return data.ToOkApiResponse("ok");
    }

    /// <summary>统一注册（用户名密码/手机验证码/邮箱验证码/OAuth回跳绑定）。开启邮箱/手机验证时注册成功返回待激活信息，激活后方可登录</summary>
    /// <param name="model">注册模型</param>
    /// <returns>注册结果。正常返回访问令牌，待激活时返回 pendingActivation 信息</returns>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ApiResponse<RegisterResult>> Register(AuthRegisterModel model)
    {
        var res = new RegisterResult();
        var registerResult = await authEnhanced.Register(model, HttpContext);
        if (!registerResult.IsSuccess || registerResult.Data == null)
            return res.ToFailApiResponse(registerResult.Message);

        // 待激活：注册成功但需先激活邮箱/手机
        if (registerResult.Data.PendingActivation)
        {
            res.PendingActivation = true;
            res.Channels = registerResult.Data.Channels;
            res.Targets = registerResult.Data.Targets;
            res.ExpireIn = registerResult.Data.ExpireIn;
            return res.ToOkApiResponse(registerResult.Message ?? L.T("Registered successfully. Please activate your email/phone."));
        }

        res.AccessToken = registerResult.Data.AccessToken;
        res.RefreshToken = registerResult.Data.RefreshToken;
        res.ExpireIn = registerResult.Data.ExpireIn;
        return res.ToOkApiResponse(registerResult.Message ?? L.T("Registered successfully."));
    }

    /// <summary>邮箱激活链接直达。激活邮件中的链接指向 {ActivateUrl}?token=&amp;account=，前端解析后调用本接口</summary>
    /// <param name="token">一次性激活令牌</param>
    /// <param name="account">邮箱</param>
    /// <returns>激活结果，data 含 activated</returns>
    [HttpGet]
    [AllowAnonymous]
    public ActionResult Activate(String token, String account)
    {
        var result = accountActivate.ActivateByMailToken(token, account, UserHost);
        return Json(result.IsSuccess ? 0 : 1, result.Message, new { activated = result.IsSuccess });
    }

    /// <summary>验证码激活（邮箱验证码/手机短信验证码）</summary>
    /// <param name="model">激活模型，channel 为 mail/sms，account 为邮箱或手机号</param>
    /// <returns>激活结果，data 含 activated</returns>
    [HttpPost]
    [AllowAnonymous]
    public ActionResult Activate(ActivateModel model)
    {
        var result = accountActivate.ActivateByCode(model.Channel, model.Account, model.Code, UserHost);
        return Json(result.IsSuccess ? 0 : 1, result.Message, new { activated = result.IsSuccess });
    }

    /// <summary>重发激活。未激活账号重新发送激活邮件/短信（登录页「未激活？重新发送」入口）</summary>
    /// <param name="model">验证码模型，channel 为 mail/sms，username 为邮箱或手机号</param>
    /// <returns>发送结果，data 为脱敏目标</returns>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult> SendActivateCode(VerifyCodeModel model)
    {
        try
        {
            var result = await accountActivate.ResendActivation(model.Channel, model.Username, HttpContext, UserHost);
            return Json(result.IsSuccess ? 0 : 1, result.Message, new { target = result.Data });
        }
        catch (Exception ex)
        {
            return Json(1, L.T("Send failed: {0}", ex.Message));
        }
    }

    /// <summary>已登录用户验证/更换邮箱或手机（安全中心）。验证码经 SendCode（action=bind）发送</summary>
    /// <param name="model">验证模型，channel 为 mail/sms，account 为新邮箱或手机号，code 为验证码</param>
    /// <returns>更新后的验证状态</returns>
    [HttpPost]
    [EntityAuthorize]
    public ActionResult VerifyContact(VerifyContactModel model)
    {
        if (ManageProvider.User is not User user) throw new Exception(L.T("The current user is invalid."));

        var result = accountActivate.VerifyContact(user, model.Channel, model.Account, model.Code, UserHost);
        return Json(result.IsSuccess ? 0 : 1, result.Message, result.Data);
    }

    /// <summary>解绑已登录用户的手机号。需校验绑定手机号收到的验证码</summary>
    /// <param name="model">解绑模型，含当前绑定手机号和验证码</param>
    /// <returns>更新后的验证状态</returns>
    [HttpPost]
    [EntityAuthorize]
    public ActionResult UnbindMobile(UnbindContactModel model)
    {
        if (ManageProvider.User is not User user) throw new Exception(L.T("The current user is invalid."));

        var result = accountActivate.UnbindMobile(user, model.Account, model.Code, UserHost);
        return Json(result.IsSuccess ? 0 : 1, result.Message, result.Data);
    }

    /// <summary>注销账号（依据《个人信息保护法》提供账号注销功能）。禁用账号并清空个性化数据，吊销令牌、解绑三方，并通知下游清理业务数据</summary>
    /// <returns>注销结果</returns>
    [HttpPost]
    [EntityAuthorize]
    public ActionResult CloseAccount()
    {
        if (ManageProvider.User is not User user) throw new Exception(L.T("The current user is invalid."));

        var result = userService.CloseAccount(user, UserHost);
        if (!result.IsSuccess) return Json(1, result.Message);

        // 注销当前会话
        ManageProvider.Provider.Logout();

        return Json(0, L.T("Account closed."));
    }
}

