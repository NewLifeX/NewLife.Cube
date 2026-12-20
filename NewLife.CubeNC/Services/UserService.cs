using System.Security.Cryptography;
using System.Text;
using NewLife.Caching;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube.Entity;
using NewLife.Cube.Enums;
using NewLife.Cube.Models;
using NewLife.Cube.Services.Sso;
using NewLife.Cube.Web;
using NewLife.Log;
using NewLife.Model;
using NewLife.Security;
using NewLife.Threading;
using NewLife.Web;
using XCode;
using XCode.Membership;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;

namespace NewLife.Cube.Services;

/// <summary>用户服务</summary>
/// <remarks>
/// 基础用户服务：用户名密码登录、注册（含三方）、会话、在线统计、账号注销。
/// 验证码登录/注册/找回/绑定等增强能力由 <c>VerifyCodeService</c> 与 <c>AuthEnhancedService</c> 承载（MVC精简版不编译）。
/// </remarks>
/// <param name="passwordService">密码服务</param>
/// <param name="cacheProvider">缓存提供者</param>
/// <param name="mfaService">MFA 服务</param>
/// <param name="tracer">追踪器</param>
/// <param name="bindingService">用户绑定服务</param>
/// <param name="tenantContext">租户上下文</param>
/// <param name="serviceProvider">服务提供者。用于解析账号注销处理器</param>
public class UserService(PasswordService passwordService, ICacheProvider cacheProvider, IMfaService mfaService, ITracer tracer, IUserBindingService bindingService, ITenantContext tenantContext, IServiceProvider serviceProvider)
{
    #region 缓存Key前缀常量
    /// <summary>OAuth回跳注册待处理缓存前缀</summary>
    private const String OAuthPendingPrefix = "OAuthPending:";

    /// <summary>可信设备缓存前缀。值=设备首次可信时的IP，用于防止设备Id被复制跨IP滥用</summary>
    private const String TrustedDevicePrefix = "TrustedDevice:";
    #endregion

    #region 属性
    private readonly ICache _cache = cacheProvider.Cache;
    private readonly IMfaService _mfa = mfaService;
    private readonly ITenantContext _tenantContext = tenantContext;
    #endregion

    #region 可信设备
    /// <summary>判断设备是否可信。设备Id在可信缓存中且记录的可信IP与当前IP一致</summary>
    /// <param name="deviceId">设备Id</param>
    /// <param name="ip">当前IP</param>
    /// <returns>可信返回 true</returns>
    public Boolean IsTrustedDevice(String deviceId, String ip)
    {
        if (deviceId.IsNullOrEmpty()) return false;

        var set = CubeSetting.Current;
        if (set.TrustedDeviceDays <= 0) return false;

        var key = $"{TrustedDevicePrefix}{deviceId}";
        var value = _cache.Get<String>(key);
        if (value.IsNullOrEmpty()) return false;

        // 可信IP与当前IP不一致时视为不可信，防止设备Id被复制跨IP滥用
        return value.EqualIgnoreCase(ip);
    }

    /// <summary>标记设备为可信设备。登录/注册成功后调用，有效期内免自适应验证码</summary>
    /// <param name="deviceId">设备Id</param>
    /// <param name="ip">当前IP</param>
    public void SetTrustedDevice(String deviceId, String ip)
    {
        if (deviceId.IsNullOrEmpty()) return;

        var set = CubeSetting.Current;
        if (set.TrustedDeviceDays <= 0) return;

        var key = $"{TrustedDevicePrefix}{deviceId}";
        _cache.Set(key, ip, set.TrustedDeviceDays * 24 * 3600);
    }
    #endregion

    #region 登录
    /// <summary>统一登录入口。基础服务仅支持用户名密码登录，验证码登录见 <c>AuthEnhancedService.Login</c></summary>
    /// <param name="loginModel">登录模型</param>
    /// <param name="httpContext">HTTP上下文</param>
    /// <returns>登录结果，包含Token信息或错误信息</returns>
    public ServiceResult<IToken> Login(LoginModel loginModel, HttpContext httpContext) => LoginByPassword(loginModel, httpContext);

    /// <summary>账号密码登录</summary>
    /// <remarks>验证并返回Token</remarks>
    internal ServiceResult<IToken> LoginByPassword(LoginModel loginModel, HttpContext httpContext)
    {
        var username = loginModel.Username;
        var password = loginModel.Password;
        var remember = loginModel.Remember;
        var ip = httpContext.GetUserHost();
        using var span = tracer?.NewSpan(nameof(LoginByPassword), new { username, ip });

        // 连续错误校验
        var key = $"{AuthCacheKeys.PasswordLoginUserPrefix}{username}";
        var errors = _cache.Get<Int32>(key);
        var ipKey = $"{AuthCacheKeys.PasswordLoginIpPrefix}{ip}";
        var ipErrors = _cache.Get<Int32>(ipKey);
        // 子网连续错误校验（仅IPv4）
        var ip24 = AuthHelper.GetSubnet24(ip);
        var ip16 = AuthHelper.GetSubnet16(ip);
        var ip24Key = ip24.IsNullOrEmpty() ? "" : $"{AuthCacheKeys.LoginIpSubnet24Prefix}{ip24}";
        var ip24Errors = ip24Key.IsNullOrEmpty() ? 0 : _cache.Get<Int32>(ip24Key);
        var ip16Key = ip16.IsNullOrEmpty() ? "" : $"{AuthCacheKeys.LoginIpSubnet16Prefix}{ip16}";
        var ip16Errors = ip16Key.IsNullOrEmpty() ? 0 : _cache.Get<Int32>(ip16Key);

        var set = CubeSetting.Current;

        // 安全开关：关闭密码登录（AllowLogin=false，仅保留SSO等）后，直接拒绝所有账密登录请求，
        // 防止攻击者绕过登录页直接调用登录接口。本方法是 MVC 版与 API 版共用的账密登录汇聚点
        // （Auth/Login、Admin/User/Login 均汇聚到此），统一在此拦截即可覆盖全部密码登录入口
        if (!set.AllowLogin)
            throw new InvalidOperationException(L.T("Password sign-in is disabled. Please use SSO or another sign-in method."));

        try
        {
            if (username.IsNullOrEmpty()) throw new ArgumentNullException(nameof(username), L.T("Username is required."));
            if (password.IsNullOrEmpty()) throw new ArgumentNullException(nameof(password), L.T("Password is required."));

            if (errors >= set.MaxLoginError && set.MaxLoginError > 0)
                throw new InvalidOperationException(L.T("Too many sign-in attempts for [{0}]. Please try again in {1} seconds.", username, set.LoginForbiddenTime));
            if (ipErrors >= set.MaxLoginError && set.MaxLoginError > 0)
                throw new InvalidOperationException(L.T("Too many sign-in attempts for IP address [{0}]. Please try again in {1} seconds.", ip, set.LoginForbiddenTime));
            if (!ip24Key.IsNullOrEmpty() && ip24Errors >= set.MaxLoginErrorBySubnet24 && set.MaxLoginErrorBySubnet24 > 0)
                throw new InvalidOperationException(L.T("Too many sign-in attempts for IP range [{0}]. Please try again in {1} seconds.", ip24 + ".*", set.LoginForbiddenTime));
            if (!ip16Key.IsNullOrEmpty() && ip16Errors >= set.MaxLoginErrorBySubnet16 && set.MaxLoginErrorBySubnet16 > 0)
                throw new InvalidOperationException(L.T("Too many sign-in attempts for IP range [{0}]. Please try again in {1} seconds.", ip16 + ".*.*", set.LoginForbiddenTime));

            // 安全登录检查：若禁止明文密码且未携带挑战标识，则拒绝
            if (loginModel.ChallengeId.IsNullOrEmpty() && !set.AllowPlainPassword)
                throw new InvalidOperationException(L.T("Plain-text password transmission is not allowed. Please obtain the public key and encrypt first."));

            // 携带 challengeId 时必须能取到私钥；取不到（过期/伪造）时明确报错，
            // 避免把密文当明文密码验证，导致"密码不正确"掩盖密钥过期根因
            if (!loginModel.ChallengeId.IsNullOrEmpty())
            {
                var pdic = _cache.Get<Tuple<String, String>>(loginModel.ChallengeId);
                var rsaKey = pdic?.Item2;
                if (rsaKey.IsNullOrEmpty())
                    throw new InvalidOperationException(L.T("The login challenge has expired or is invalid. Please obtain the public key again and retry."));

                try
                {
                    password = DecryptByPrivateKey(rsaKey, password);
                }
                catch (Exception ex) when (ex is FormatException or CryptographicException)
                {
                    // 客户端加密失败或密文损坏：允许明文登录时按明文继续，否则提示重新获取公钥，
                    // 不把 Base64/RSA 内部异常直接暴露到登录页
                    if (!set.AllowPlainPassword)
                        throw new InvalidOperationException(L.T("The login challenge has expired or is invalid. Please obtain the public key again and retry."), ex);
                }
            }

            var provider = ManageProvider.Provider;

            // XCode LoginCore 在本地验证失败（密码错误/用户名不存在）时抛 EntityException 而非返回 null，
            // 此处捕获并按"本地验证未通过"处理，让下方外部认证回退得以生效；
            // 若外部认证同样失败则重抛原异常，交由外层 catch 统一处理（错误计数、日志、响应语义均保持原逻辑）
            IManageUser localUser = null;
            EntityException localFailure = null;
            try
            {
                localUser = provider.Login(username, password, remember);
            }
            catch (EntityException ex) { localFailure = ex; }

            if (localUser == null)
            {
                // 未激活账号（需邮箱/手机验证注册）：明确提示而非"密码错误"，前端据此提供重发激活入口
                var u = User.FindByName(username) ?? User.FindByMail(username) ?? User.FindByMobile(username);
                if (u != null && !u.Enable)
                    return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("The account is not activated. Please activate it via email or mobile before signing in.") };

                // 本地验证失败，尝试外部验证服务。
                // 优先 DI 扩展点 IExternalAuthService：有实现且验证成功时短路采用其结果；
                // 无实现或验证失败时回退静态 ExternalAuthHelper（走 ExternalAuthUrl），原行为不变
                var extUser = ModelExtension.GetService<IExternalAuthService>(serviceProvider)?.Validate(username, password)
                    ?? ExternalAuthHelper.Validate(username, password, set.ExternalAuthUrl);
                if (extUser == null)
                {
                    // 本地登录失败的原异常重抛，保持错误计数与响应语义不变
                    if (localFailure != null) throw localFailure;
                    return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Incorrect username or password!") };
                }

                // 外部验证成功，创建或更新本地用户
                var extLocalUser = ExternalAuthHelper.CreateOrUpdateUser(extUser, ip, set);
                provider.Current = extLocalUser;

                // 清空错误计数
                if (errors > 0) _cache.Remove(key);
                if (ipErrors > 0) _cache.Remove(ipKey);

                // 移除挑战私钥信息，避免重放
                if (!loginModel.ChallengeId.IsNullOrEmpty()) _cache.Remove(loginModel.ChallengeId);

                return CompleteLogin(extLocalUser, httpContext, remember, "外部验证登录", username, ip);
            }

            // 本地登录成功，清空错误数
            if (errors > 0) _cache.Remove(key);
            if (ipErrors > 0) _cache.Remove(ipKey);

            // 移除挑战私钥信息，避免重放
            if (!loginModel.ChallengeId.IsNullOrEmpty()) _cache.Remove(loginModel.ChallengeId);

            return CompleteLogin(provider.Current, httpContext, remember, "密码登录", username, ip);
        }
        catch (Exception ex)
        {
            HandleLoginError(ex, "登录", username, ip, key, ipKey, errors, ipErrors, ip24Key, ip24Errors, ip16Key, ip16Errors, set.LoginForbiddenTime);
            throw;
        }
    }

    /// <summary>完成登录，记录统计并生成Token。若用户已开启 MFA 则中断，返回挂起令牌要求二步验证</summary>
    internal ServiceResult<IToken> CompleteLogin(IManageUser user, HttpContext httpContext, Boolean remember, String action, String username, String ip)
    {
        var set = CubeSetting.Current;

        // 登录/注册成功，标记设备可信，有效期内免自适应验证码
        SetTrustedDevice(AuthHelper.GetDeviceId(httpContext), ip);

        // 头像为空时，自动设置基于用户Id的默认头像
        if (user is User userAv && userAv.Avatar.IsNullOrEmpty())
        {
            userAv.Avatar = $"/Sso/Avatar?id={user.Id}";
            (userAv as IEntity).Update();
        }

        // 记录在线统计
        var stat = UserStat.GetOrAdd(DateTime.Today);
        if (stat != null)
        {
            stat.Logins++;
            stat.SaveAsync(5_000);
        }

        // 自动绑定用户到当前租户。角色取租户默认角色，不用用户自己的全局默认角色
        if (set.EnableTenant)
        {
            // 先接受邀请：把本邮箱/手机下待加入的租户关系转为正式成员，再走正常绑定
            TenantJoinHelper.AcceptPending(user, ip);
            httpContext.EnsureTenantUser(user, ip);
        }

        // 设置租户，并把选中的租户持久化到 Cookie（-1 表示普通用户无有效租户，不落 Cookie）。
        // 管理后台（0）也是有效选择，必须落 Cookie，否则普通用户无标识时无法恢复租户
        var tenantId = httpContext.ChooseTenant(user.Id);
        if (tenantId >= 0) httpContext.SaveTenant(tenantId);

        // 外部来源。登录/注册来自外部系统跳转时，来源写入登录日志，并回填用户归属（仅空时写入）
        var source = httpContext.GetSourceUrl();
        if (user is User userSource && !source.IsNullOrEmpty() && userSource.Ex4.IsNullOrEmpty())
        {
            userSource.Ex4 = source.GetHost();
            userSource.SaveAsync();
        }

        LogProvider.Provider.WriteLog(typeof(User), action, true, L.TLog("User: {0}", username) + (source.IsNullOrEmpty() ? "" : L.TLog(" (source: {0})", source)), user.Id, user + "", ip);

        // MFA 拦截：账密通过但用户已开启 MFA，不下发正式令牌，改为下发挂起令牌
        if (set.EnableMfa && _mfa != null && user is IUser iuser && _mfa.IsEnabled(iuser))
        {
            var mfaToken = _mfa.IssuePendingToken(user.Id);
            return new ServiceResult<IToken>
            {
                IsSuccess = true,
                Message = "mfa_required",
                MfaToken = mfaToken,
            };
        }

        // 单设备模式：新登录踢掉旧设备，确保同一账号仅保留当前会话。必须在 MFA 拦截之后执行，
        // 否则用户未完成二步验证就已把其他设备踢下线；若本次请求已提前颁发令牌（密码登录管线），
        // 说明踢机已在其颁发前完成，此处跳过以免吊销刚签发的会话
        if (!set.EnableMultiDeviceLogin && user.Id > 0 && httpContext.Items["jwtToken"] == null) UserToken.RevokeByUser(user.Id);

        // 先颁发令牌，JWT 缓存在 context.Items["jwtToken"]
        // 记住登录状态（Remember）：JWT 有效期与 Cookie 一致延长到 365 天，
        // 前端（SPA 存 localStorage）在有效期内重开系统免登录；令牌带 jti，退出登录仍可吊销
        var tokenExpire = remember ? TimeSpan.FromDays(365) : TimeSpan.FromSeconds(set.TokenExpire);
        var tokens = httpContext.IssueLoginToken(user, tokenExpire);

        // 再存 Cookie（优先取 Items 中的 JWT，即包含 jti 的那个）
        var provider = ManageProvider.Provider;
        var expire = remember ? TimeSpan.FromDays(365) : TimeSpan.FromMinutes(0);
        if (set.SessionTimeout > 0 && !remember)
            expire = TimeSpan.FromSeconds(set.SessionTimeout);
        provider.SaveCookie(user, expire, httpContext);

        return new ServiceResult<IToken> { IsSuccess = true, Data = tokens, Message = "登录成功" };
    }

    /// <summary>处理登录错误，记录日志并累加错误次数（含子网计数）</summary>
    internal void HandleLoginError(Exception ex, String action, String username, String ip, String key, String ipKey, Int32 errors, Int32 ipErrors, String ip24Key, Int32 ip24Errors, String ip16Key, Int32 ip16Errors, Int32 forbiddenTime)
    {
        var logAction = ex is InvalidOperationException ? "风控" : action;
        LogProvider.Provider.WriteLog(typeof(User), logAction, false, ex.Message, 0, username, ip);
        XTrace.WriteLine(L.TLog("[{0}] {1} failed! {2}", username, action, ex.Message));

        // 累加错误数，首次出错时设置过期时间
        _cache.Increment(key, 1);
        _cache.Increment(ipKey, 1);
        var time = forbiddenTime > 0 ? forbiddenTime : 300;
        if (errors <= 0) _cache.SetExpire(key, TimeSpan.FromSeconds(time));
        if (ipErrors <= 0) _cache.SetExpire(ipKey, TimeSpan.FromSeconds(time));

        // 累加子网错误数，首次出错时设置过期时间（ip24Key/ip16Key 为空则说明非IPv4，跳过）
        if (!ip24Key.IsNullOrEmpty())
        {
            _cache.Increment(ip24Key, 1);
            if (ip24Errors <= 0) _cache.SetExpire(ip24Key, TimeSpan.FromSeconds(time));
        }
        if (!ip16Key.IsNullOrEmpty())
        {
            _cache.Increment(ip16Key, 1);
            if (ip16Errors <= 0) _cache.SetExpire(ip16Key, TimeSpan.FromSeconds(time));
        }
    }

    private static String Decrypt(String privateKey, String decryptString)
    {
        var decryptedData = RSAHelper.Decrypt(Convert.FromBase64String(decryptString), privateKey, false);

        return Encoding.UTF8.GetString(decryptedData);
    }

    /// <summary>使用 RSA-PKCS1v15 解密（对应前端 JSEncrypt 默认加密）</summary>
    private static String DecryptPkcs1v15(String pemPrivateKey, String base64Encrypted)
    {
        using var rsa = System.Security.Cryptography.RSA.Create();
        rsa.ImportFromPem(pemPrivateKey);
        var decrypted = rsa.Decrypt(
            Convert.FromBase64String(base64Encrypted),
            System.Security.Cryptography.RSAEncryptionPadding.Pkcs1);
        return Encoding.UTF8.GetString(decrypted);
    }

    /// <summary>使用 RSA-OAEP 解密（对应前端 Web Crypto API RSA-OAEP 加密）</summary>
    private static String DecryptOAEP(String xmlPrivateKey, String base64Encrypted)
    {
        using var rsa = System.Security.Cryptography.RSA.Create();
        rsa.FromXmlString(xmlPrivateKey);
        var decrypted = rsa.Decrypt(
            Convert.FromBase64String(base64Encrypted),
            System.Security.Cryptography.RSAEncryptionPadding.OaepSHA256);
        return Encoding.UTF8.GetString(decrypted);
    }

    /// <summary>按私钥格式自动分派解密。PEM 私钥用 PKCS1v15（对应前端 JSEncrypt），XML 私钥用 OAEP/SHA-256（对应前端 Web Crypto RSA-OAEP）</summary>
    /// <param name="privateKey">PEM 或 XML 格式 RSA 私钥</param>
    /// <param name="base64Encrypted">前端用公钥加密后的 Base64 密文</param>
    /// <returns>解密后的原始密码</returns>
    internal static String DecryptByPrivateKey(String privateKey, String base64Encrypted)
        => privateKey.StartsWith("-----BEGIN")
            ? DecryptPkcs1v15(privateKey, base64Encrypted)
            : DecryptOAEP(privateKey, base64Encrypted);

    /// <summary>生成RSA密钥对并缓存，返回挑战标识和PEM格式公钥。客户端用公钥加密密码后携带 challengeId 提交登录</summary>
    /// <param name="ttl">密钥有效期（秒），默认300秒</param>
    /// <returns>挑战标识和PEM格式RSA公钥</returns>
    public (String challengeId, String publicKey) GetPublicKey(Int32 ttl = 300)
    {
        var ks = RSAHelper.GenerateKey(); // ks[0]=私钥XML, ks[1]=公钥XML
        var challengeId = Guid.NewGuid().ToString("N");
        // Item1=公钥XML（备查），Item2=私钥XML（DecryptOAEP解密用）
        _cache.Set(challengeId, Tuple.Create(ks[1], ks[0]), ttl);
        // 将 XML 公钥转换为标准 PEM(SPKI) 格式，供前端 Web Crypto API 使用
        var pemPublicKey = ConvertXmlPublicKeyToPem(ks[1]);
        return (challengeId, pemPublicKey);
    }

    /// <summary>将 .NET XML 格式RSA公钥转换为标准 PEM(SPKI) 格式，供前端 Web Crypto API 导入使用</summary>
    /// <param name="xmlPublicKey">XML格式RSA公钥</param>
    /// <returns>PEM(SPKI)格式RSA公钥字符串</returns>
    private static String ConvertXmlPublicKeyToPem(String xmlPublicKey)
    {
        using var rsa = System.Security.Cryptography.RSA.Create();
        rsa.FromXmlString(xmlPublicKey);
        var pkiBytes = rsa.ExportSubjectPublicKeyInfo();
        return "-----BEGIN PUBLIC KEY-----\n"
            + Convert.ToBase64String(pkiBytes, Base64FormattingOptions.InsertLineBreaks)
            + "\n-----END PUBLIC KEY-----";
    }
    #endregion

    #region 注册
    /// <summary>统一注册入口。基础服务支持用户名密码/OAuth注册，验证码注册见 <c>AuthEnhancedService.Register</c></summary>
    /// <param name="model">注册模型</param>
    /// <param name="httpContext">HTTP上下文</param>
    /// <returns>注册并登录结果</returns>
    public ServiceResult<IToken> Register(AuthRegisterModel model, HttpContext httpContext)
    {
        var set = CubeSetting.Current;
        if (!set.AllowRegister) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Registration is disabled.") };
        if (model == null) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Registration parameters are required.") };

        // 租户识别：优先X-App-Id（参考SSO登录按AppId查找OAuth配置取租户），其次X-Tenant租户编码；均未传时不强制，沿用原逻辑
        var tenantError = httpContext.ResolveRegisterTenant();
        if (tenantError != null) return new ServiceResult<IToken> { IsSuccess = false, Message = tenantError };

        var ip = httpContext.GetUserHost();
        using var span = tracer?.NewSpan(nameof(Register), new { model.Category, model.Username, model.Mobile, model.Email, ip });

        try
        {
            return model.Category switch
            {
                AuthCategory.OAuth => RegisterByOAuthBind(model, httpContext, ip),
                _ => RegisterByPassword(model, httpContext, ip),
            };
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            return new ServiceResult<IToken> { IsSuccess = false, Message = ex.Message };
        }
    }

    internal ServiceResult<IToken> RegisterByPassword(AuthRegisterModel model, HttpContext httpContext, String ip)
    {
        var username = model.Username?.Trim();
        var email = model.Email?.Trim();
        var mobile = model.Mobile?.Trim();

        var check = ValidatePasswordAndConfirm(model.Password, model.ConfirmPassword);
        if (!check.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = check.Message };

        if (username.IsNullOrEmpty())
            return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Username is required.") };

        var duplicate = CheckDuplicate(username, email, mobile);
        if (!duplicate.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = duplicate.Message };

        var user = CreateUserAndBindContact(username, model.Password, email, mobile, ip);
        return CompleteLogin(user, httpContext, false, "注册", username, ip);
    }

    internal ServiceResult<IToken> RegisterByOAuthBind(AuthRegisterModel model, HttpContext httpContext, String ip)
    {
        if (model.OAuthToken.IsNullOrEmpty())
            return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("OAuth callback token is required.") };

        var pendingKey = $"{OAuthPendingPrefix}{model.OAuthToken}";
        var pending = _cache.Get<OAuthPendingInfoModel>(pendingKey);
        if (pending == null)
            return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("OAuth callback information has expired. Please start the third-party sign-in again.") };

        // 密码可选：留空则生成随机密码（三方登录用户无需密码，登录后可再设置）
        var pwd = ResolveRegisterPassword(model);
        if (!pwd.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = pwd.Message };

        var username = model.Username?.Trim();
        if (username.IsNullOrEmpty()) username = pending.Username?.Trim();

        var email = model.Email?.Trim();
        if (email.IsNullOrEmpty()) email = pending.Email?.Trim();

        var mobile = model.Mobile?.Trim();
        if (mobile.IsNullOrEmpty()) mobile = pending.Mobile?.Trim();

        if (username.IsNullOrEmpty())
        {
            if (!email.IsNullOrEmpty())
                username = email.Split('@')[0];
            else if (!mobile.IsNullOrEmpty())
                username = $"P{mobile}";
            else
                username = $"OAuth_{Rand.NextString(8)}";
        }

        var duplicate = CheckDuplicate(username, email, mobile);
        if (!duplicate.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = duplicate.Message };

        var user = CreateUserAndBindContact(username, pwd.Data, email, mobile, ip);
        var result = CompleteLogin(user, httpContext, false, "OAuth回跳注册", username, ip);

        var oauthId = httpContext.Session?.GetString("Cube_OAuthId").ToLong() ?? 0;
        if (oauthId <= 0)
            return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("OAuth binding session has expired. Please start the third-party sign-in again.") };

        var log = bindingService.BindAfterLogin(oauthId);
        if (log == null)
            return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Binding failed. Please try again.") };

        httpContext.Session.Remove("Cube_OAuthId");
        _cache.Remove(pendingKey);

        LogProvider.Provider.WriteLog(typeof(User), L.TLog("OAuth callback registration"), true, L.TLog("Provider: {0}", pending.Provider), user.Id, user + "", ip);

        return result;
    }

    internal ServiceResult ValidatePasswordAndConfirm(String password, String confirmPassword)
    {
        if (password.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Password is required.") };
        if (confirmPassword.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Confirm password is required.") };
        if (password != confirmPassword) return new ServiceResult { IsSuccess = false, Message = L.T("The two passwords do not match.") };
        if (!passwordService.Valid(password)) return new ServiceResult { IsSuccess = false, Message = L.T("Password is too weak.") };

        return new ServiceResult { IsSuccess = true };
    }

    /// <summary>注册密码解析：留空生成随机密码（验证码/OAuth 注册无需密码，仅验证码/三方登录，登录后可再设置），非空则校验强度与一致性</summary>
    /// <param name="model">注册模型</param>
    /// <returns>解析后的密码；失败时 Message 为错误信息</returns>
    internal ServiceResult<String> ResolveRegisterPassword(AuthRegisterModel model)
    {
        var password = model.Password?.Trim();
        if (password.IsNullOrEmpty())
        {
            // 未设置密码：生成随机密码，该账号无法使用密码登录，仅支持验证码/三方登录，后续可主动设置密码
            return new ServiceResult<String> { IsSuccess = true, Data = Rand.NextString(16) };
        }

        var check = ValidatePasswordAndConfirm(model.Password, model.ConfirmPassword);
        if (!check.IsSuccess) return new ServiceResult<String> { IsSuccess = false, Message = check.Message };

        return new ServiceResult<String> { IsSuccess = true, Data = password };
    }

    internal ServiceResult CheckDuplicate(String username, String email, String mobile)
    {
        if (!username.IsNullOrEmpty() && User.FindByName(username) != null)
            return new ServiceResult { IsSuccess = false, Message = L.T("User [{0}] already exists.", username) };

        if (!email.IsNullOrEmpty() && User.FindByMail(email) != null)
            return new ServiceResult { IsSuccess = false, Message = L.T("Email [{0}] already exists.", email) };

        if (!mobile.IsNullOrEmpty() && User.FindByMobile(mobile) != null)
            return new ServiceResult { IsSuccess = false, Message = L.T("Mobile number [{0}] already exists.", mobile) };

        return new ServiceResult { IsSuccess = true };
    }

    /// <summary>创建用户并绑定联系方式</summary>
    /// <param name="username">用户名</param>
    /// <param name="password">密码</param>
    /// <param name="email">邮箱</param>
    /// <param name="mobile">手机</param>
    /// <param name="ip">注册IP</param>
    /// <param name="mailVerified">邮箱已验证（仅验证码注册路径传入 true）</param>
    /// <param name="mobileVerified">手机已验证（仅验证码注册路径传入 true）</param>
    /// <param name="enable">是否启用。false 表示待激活（需邮箱/手机验证），由账号激活服务使用</param>
    /// <returns>新用户</returns>
    internal IManageUser CreateUserAndBindContact(String username, String password, String email, String mobile, String ip, Boolean mailVerified = false, Boolean mobileVerified = false, Boolean enable = true)
    {
        var set = CubeSetting.Current;

        foreach (var item in OAuthConfig.GetValids(_tenantContext.TenantId))
        {
            if (username.StartsWithIgnoreCase($"{item.Name}_"))
                throw new ArgumentException(L.T("The prefix [{0}_] is not allowed.", item.Name), nameof(username));
        }

        var role = Role.GetOrAdd(set.DefaultRole);
        var provider = ManageProvider.Provider;
        provider.Register(username, password, role?.Id ?? 0, enable);

        var user = provider.FindByName(username) as User ?? User.FindByName(username);
        if (user == null) throw new InvalidOperationException(L.T("Registration failed. Please try again later."));

        var changed = false;
        // 只有经过验证码校验的联系方式才标记为已验证（mailVerified/mobileVerified 由各注册路径传入），
        // 用户名密码注册携带的联系方式未经校验，保持未验证状态，防止"未验证却标已验证"
        if (!email.IsNullOrEmpty() && !email.EqualIgnoreCase(user.Mail))
        {
            user.Mail = email;
            if (mailVerified) user.MailVerified = true;
            changed = true;
        }
        if (!mobile.IsNullOrEmpty() && !mobile.EqualIgnoreCase(user.Mobile))
        {
            user.Mobile = mobile;
            if (mobileVerified) user.MobileVerified = true;
            changed = true;
        }
        if (user.Enable != enable)
        {
            user.Enable = enable;
            changed = true;
        }
        if (user.RegisterIP.IsNullOrEmpty())
        {
            user.RegisterIP = ip;
            changed = true;
        }
        if (user.RegisterTime.Year < 2000)
        {
            user.RegisterTime = DateTime.Now;
            changed = true;
        }

        if (changed) user.Update();

        return user;
    }
    #endregion

    #region 账号管理（注销 / 导出）
    /// <summary>注销账号：禁用账号并清空个性化数据（依据《个人信息保护法》提供账号注销功能）</summary>
    /// <remarks>
    /// 按注册顺序调用所有 <see cref="IAccountCloseHandler"/>（全部尽力而为，单个失败不影响其它处理器），
    /// 默认处理器负责吊销令牌、解绑第三方、清理个人数据并脱敏用户行；
    /// 处理器完成后，框架兜底禁用账号（保留 Id/Name 防重名与审计），确保注销后无法登录。
    /// </remarks>
    /// <param name="user">当前用户</param>
    /// <param name="ip">客户端IP</param>
    /// <returns>注销结果</returns>
    public ServiceResult CloseAccount(IUser user, String ip)
    {
        using var span = tracer?.NewSpan(nameof(CloseAccount), new { user?.Id, ip });

        if (user == null || user.Id <= 0) return new ServiceResult { IsSuccess = false, Message = "用户未登录" };

        // 注销脱敏前快照，供处理器定位并清理个人数据。走 SQL 查询，避免单对象缓存返回陈旧副本
        var entity0 = User.FindByIdFromDatabase(user.Id);
        IUser snapshot = entity0?.CloneEntity();

        // 调用所有处理器清理个人数据。全部尽力而为，单个失败不影响其它处理器
        InvokeCloseHandlers(snapshot ?? user, ip);

        // 兜底禁用账号：不依赖任何处理器，确保注销后无法登录。
        // 从数据库重新加载，避免单对象缓存中的陈旧实体把处理器已脱敏的字段写回
        var entity = User.FindByIdFromDatabase(user.Id);
        if (entity != null)
        {
            entity.Enable = false;
            entity.Update();
        }
        User.Meta.SingleCache.Clear("账号注销");

        LogProvider.Provider.WriteLog(typeof(User), L.TLog("Close account"), true, L.TLog("User: {0}", user), user.Id, user + "", ip);

        return new ServiceResult { IsSuccess = true, Message = L.T("Account closed.") };
    }

    /// <summary>逐个调用账号注销处理器。全部尽力而为，单个异常被隔离记录；处理器必须按 Singleton 注册</summary>
    /// <param name="user">注销前的用户快照</param>
    /// <param name="ip">客户端IP</param>
    private void InvokeCloseHandlers(IUser user, String ip)
    {
        if (serviceProvider == null) return;

        var handlers = ModelExtension.GetServices<IAccountCloseHandler>(serviceProvider);
        foreach (var handler in handlers)
        {
            // 埋点：每个处理器一个子 Span，便于观测各自耗时与失败
            using var span = tracer?.NewSpan($"CloseAccount:{handler.GetType().Name}", new { user?.Id });
            try
            {
                handler.HandleAsync(user, ip).ConfigureAwait(false).GetAwaiter().GetResult();
                if (span != null) span.Value++;
            }
            catch (Exception ex)
            {
                span?.SetError(ex, null);
                XTrace.WriteLine(L.TLog("[CloseAccount] handler {0} failed to clean up (user {1}): {2}", handler.GetType().FullName, user?.Id, ex.Message));
                XTrace.WriteException(ex);
            }
        }
    }
    #endregion

    #region 定时任务
    private TimerX _timer;
    private TimerX _timer2;
    private Int32 _onlines;
    private Int32 _lastOnlineTotal;

    private void StartTimer()
    {
        if (_timer != null) return;

        lock (this)
        {
            if (_timer != null) return;

            //!!! 临时关闭OnlineTime累加字段
            User.Meta.Factory.AdditionalFields.Remove("OnlineTime");

            _timer = new TimerX(s => ClearExpire(), null, 1000, 60 * 1000) { Async = true };
            _timer2 = new TimerX(DoStat, null, 3000, 60 * 1000) { Async = true };
        }
    }
    #endregion

    #region 用户在线
    /// <summary>设置会话状态</summary>
    /// <returns></returns>
    public UserOnline SetStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, Int32 userid = 0, String name = null, String ip = null, String refer = null)
        => SetStatus(online, sessionId, deviceId, page, status, userAgent, userid, name, ip, refer, default);

    /// <summary>设置会话状态，并记录客户端应用信息</summary>
    /// <param name="online">在线对象</param>
    /// <param name="sessionId">会话标识</param>
    /// <param name="deviceId">设备标识</param>
    /// <param name="page">页面</param>
    /// <param name="status">状态</param>
    /// <param name="userAgent">客户端UA解析器</param>
    /// <param name="userid">用户编号</param>
    /// <param name="name">用户名称</param>
    /// <param name="ip">IP地址</param>
    /// <param name="refer">外部跳转来源</param>
    /// <param name="client">客户端应用信息</param>
    /// <returns></returns>
    public UserOnline SetStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, Int32 userid, String name, String ip, String refer, AppClient client)
    {
        // 网页使用一个定时器来清理过期
        StartTimer();

        // 清理过期或注销可能已删除记录，但会话中仍持有旧对象；不能继续更新已不存在的主键
        if (online != null && (online.SessionId != sessionId || UserOnline.FindBySessionId(sessionId)?.Id != online.Id)) online = null;

        // LastError 设计缺陷，非空设计导致无法在插入中忽略
        online ??= UserOnline.GetOrAdd(sessionId, UserOnline.FindBySessionId, k => new UserOnline
        {
            SessionId = k,
            LastError = new DateTime(1970, 1, 2),//MSSql不能使用1973年之前的日期
            CreateIP = ip,
            CreateTime = DateTime.Now
        });
        online.DeviceId = deviceId;
        online.Page = page;

        if (userAgent != null)
        {
            online.Platform = userAgent.Platform;
            online.OS = userAgent.OSorCPU;
            if (userAgent.Device.IsNullOrEmpty() || !userAgent.DeviceBuild.IsNullOrEmpty() && userAgent.DeviceBuild.Contains(userAgent.Device))
                online.Device = userAgent.DeviceBuild;
            else
                online.Device = userAgent.Device;
            online.Brower = userAgent.Brower;
            online.NetType = userAgent.NetType;
        }

        if (!status.IsNullOrEmpty() || online.LastError.AddMinutes(3) < DateTime.Now) online.Status = status;

        online.Times++;
        if (userid > 0)
        {
            online.UserId = userid;
            if (ManageProvider.Provider?.FindByID(userid) is IUser user) MarkOnline(user);
        }
        if (!name.IsNullOrEmpty()) online.Name = name;

        online.Address = ip.IPToAddress();

        // 累加在线时间
        online.UpdateTime = DateTime.Now;
        online.UpdateIP = ip;
        online.OnlineTime = (Int32)(online.UpdateTime - online.CreateTime).TotalSeconds;
        online.TraceId = DefaultSpan.Current?.TraceId;

        // 记录外部跳转来源。仅在为空时写入，站内跳转不清空，保持会话首次外部来源
        if (!refer.IsNullOrEmpty() && online.Referer.IsNullOrEmpty()) online.Referer = refer;

        // 客户端应用信息。请求头缺失时保留历史值，避免同一会话被不同来源覆盖
        if (!client.AppId.IsNullOrEmpty()) online.AppId = client.AppId;
        if (!client.Version.IsNullOrEmpty()) online.AppVersion = client.Version;
        if (!client.Platform.IsNullOrEmpty()) online.AppPlatform = client.Platform;

        online.SaveAsync(5_000);

        if (_onlines == 0 || online.Times <= 1)
            Interlocked.Increment(ref _onlines);

        return online;
    }

    /// <summary>设置网页会话状态</summary>
    /// <returns></returns>
    public UserOnline SetWebStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, IUser user, String ip, String refer = null)
        => SetWebStatus(online, sessionId, deviceId, page, status, userAgent, user, ip, refer, default);

    /// <summary>设置网页会话状态，并记录客户端应用信息</summary>
    /// <param name="online">在线对象</param>
    /// <param name="sessionId">会话标识</param>
    /// <param name="deviceId">设备标识</param>
    /// <param name="page">页面</param>
    /// <param name="status">状态</param>
    /// <param name="userAgent">客户端UA解析器</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">IP地址</param>
    /// <param name="refer">外部跳转来源</param>
    /// <param name="client">客户端应用信息</param>
    /// <returns></returns>
    public UserOnline SetWebStatus(UserOnline online, String sessionId, String deviceId, String page, String status, UserAgentParser userAgent, IUser user, String ip, String refer, AppClient client)
    {
        // 网页使用一个定时器来清理过期
        StartTimer();

        if (user == null) return SetStatus(online, sessionId, deviceId, page, status, userAgent, 0, null, ip, refer, client);

        // 根据IP修正用户城市
        if (user is User user2 && (user2.AreaId == 0 || user2.AreaId % 10000 == 0))
        {
            try
            {
                var rs = Area.SearchIP(ip, 2);
                if (rs.Count > 0)
                {
                    user2.AreaId = rs[rs.Count - 1].Id;
                    user2.SaveAsync();
                }
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }

        return SetStatus(online, sessionId, deviceId, page, status, userAgent, user.Id, user + "", ip, refer, client);
    }

    /// <summary>将存在活跃在线会话的用户标记为在线</summary>
    /// <param name="user">用户</param>
    public void MarkOnline(IUser user)
    {
        if (user is not User entity || entity.Online) return;

        // User.Online 是 UserOnline 会话状态的聚合标记，旧登录路径或过期清理可能留下离线脏值。
        // 有活跃会话就回填为在线，详情页与列表随后即可读到真实状态。
        entity.Online = true;
        entity.Update();
    }

    /// <summary>删除过期，指定过期时间</summary>
    /// <param name="secTimeout">超时时间，20 * 60秒</param>
    /// <returns></returns>
    public IList<UserOnline> ClearExpire(Int32 secTimeout = 20 * 60)
    {
        // 无在线则不执行
        if (_onlines == 0) return [];

        using var span = tracer?.NewSpan("ClearExpireOnline");

        var set = CubeSetting.Current;

        // 减少Sql日志。DbSession 按线程缓存，Db.ShowSQL 只影响之后新建的会话，必须直接关闭当前线程会话
        var dal = UserOnline.Meta.Session.Dal;
        try
        {
            using var showSql = dal.Session.SetShowSql(false);

            // 10分钟不活跃将会被删除
            var exp = UserOnline._.UpdateTime < DateTime.Now.AddSeconds(-secTimeout);
            var list = UserOnline.FindAll(exp, null, null, 0, 0);

            // 删除前读取在线总数（Meta.Count 带短缓存，删除后再读可能返回含过期行的旧值导致重复扣减）
            var total0 = UserOnline.Meta.Count;
            list.Delete();

            // 删除后真实在线数 = 删除前总数 - 删除行数
            var total = total0 - list.Count;

            // 在线数变化时，检查是否突破历史纪录（在线新高告警，内部自行判断开关与门槛）
            if (total != _lastOnlineTotal)
            {
                _lastOnlineTotal = total;
                OnlineAlertService.Check(total, DateTime.Now);
            }

            // 设置统计
            UserStat stat = null;
            if (total != _onlines || list.Count > 0)
            {
                if (set.EnableUserStat)
                {
                    stat = UserStat.GetOrAdd(DateTime.Today);
                    if (stat != null)
                    {
                        if (total > stat.MaxOnline) stat.MaxOnline = total;
                    }
                }
            }

            _onlines = total;

            // 设置离线。同一用户可能有多条过期会话，全部删除后仍有剩余会话时不能置为离线
            var users = new Dictionary<Int32, User>();
            foreach (var item in list)
            {
                if (stat != null) stat.OnlineTime += item.OnlineTime;
                if (item.UserId <= 0) continue;

                if (!users.TryGetValue(item.UserId, out var user))
                {
                    user = ManageProvider.Provider?.FindByID(item.UserId) as User;
                    if (user != null) users[item.UserId] = user;
                }
                if (user != null) user.OnlineTime += item.OnlineTime;
            }
            if (users.Count > 0)
            {
                // 删除后查回受影响用户中仍有会话的编号，避免逐用户 Count
                var onlineIds = UserOnline.FindOnlineUserIds(users.Keys);

                foreach (var item in users)
                {
                    var user = item.Value;
                    user.Online = onlineIds.Contains(item.Key);
                    user.Save();
                }
            }
            stat?.Update();

            return list;
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            throw;
        }
    }

    /// <summary>
    /// 注销用户时，更新在线表和统计表
    /// </summary>
    /// <param name="user"></param>
    public static void ClearOnline(User user)
    {
        var set = CubeSetting.Current;

        // 在线表删除
        var olts = UserOnline.FindAllByUserId(user.Id);
        if (olts.Count > 0)
        {
            foreach (var olt in olts)
            {
                user.OnlineTime += olt.OnlineTime;
                olt.Delete();
            }
            if (set.EnableUserStat)
            {
                var stat = UserStat.GetOrAdd(DateTime.Today);
                foreach (var olt in olts)
                {
                    stat.OnlineTime += olt.OnlineTime;
                }
                stat.Update();
            }
        }

        user.Online = false;
        user.SaveAsync();
    }
    #endregion

    #region 用户统计
    private void DoStat(Object state)
    {
        // 无在线则不执行
        if (_onlines == 0) return;

        var set = CubeSetting.Current;
        if (!set.EnableUserStat) return;

        using var span = tracer?.NewSpan("UserStat");

        var t1 = DateTime.Today.AddDays(-0);
        var t7 = DateTime.Today.AddDays(-7);
        var t30 = DateTime.Today.AddDays(-30);

        var selects = UserStat._.Id.Count();
        selects &= User.BuildStatSelects(t1, t7, t30);

        // 减少Sql日志。DbSession 按线程缓存，Db.ShowSQL 只影响之后新建的会话，必须直接关闭当前线程会话
        var dal = User.Meta.Session.Dal;
        try
        {
            using var showSql = dal.Session.SetShowSql(false);

            var list = User.FindAll(null, null, selects, 0, 1);
            if (list.Count > 0)
            {
                var user = list[0];

                var st = UserStat.GetOrAdd(DateTime.Today);
                st.Total = user.Id;
                st.Actives = user["activeT1"].ToInt();
                st.ActivesT7 = user["activeT7"].ToInt();
                st.ActivesT30 = user["activeT30"].ToInt();
                st.News = user["newT1"].ToInt();
                st.NewsT7 = user["newT7"].ToInt();
                st.NewsT30 = user["newT30"].ToInt();

                st.Update();
            }
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            throw;
        }
    }
    #endregion
}

