using Microsoft.AspNetCore.Http;
using NewLife.Caching;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube.Common;
using NewLife.Cube.Enums;
using NewLife.Cube.Models;
using NewLife.Log;
using NewLife.Model;
using NewLife.Remoting;
using NewLife.Security;
using NewLife.Web;
using XCode;
using XCode.Membership;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;

namespace NewLife.Cube.Services;

/// <summary>增强认证服务。验证码登录/注册/找回/绑定等能力，供用户中心（API版）使用；MVC精简版不编译本类</summary>
/// <param name="userService">基础用户服务</param>
/// <param name="verifyCodeService">验证码服务</param>
/// <param name="cacheProvider">缓存提供者</param>
/// <param name="passwordService">密码服务</param>
/// <param name="tracer">追踪器</param>
/// <param name="tenantContext">租户上下文</param>
/// <param name="accountActivate">账号激活服务</param>
public class AuthEnhancedService(UserService userService, VerifyCodeService verifyCodeService, ICacheProvider cacheProvider, PasswordService passwordService, ITracer tracer, ITenantContext tenantContext, AccountActivateService accountActivate)
{
    #region 属性
    private readonly UserService _userService = userService;
    private readonly VerifyCodeService _verifyCode = verifyCodeService;
    private readonly ICache _cache = cacheProvider.Cache;
    private readonly PasswordService _passwordService = passwordService;
    private readonly ITenantContext _tenantContext = tenantContext;
    private readonly AccountActivateService _accountActivate = accountActivate;
    #endregion

    #region 登录
    /// <summary>统一登录入口，支持账号密码、手机验证码、邮箱验证码登录。密码登录委托基础服务，验证码登录在本类实现；登录前执行多租户校验（请求显式声明租户标识且开启多租户时，登录用户必须属于该租户，否则当作用户不存在返回）</summary>
    /// <param name="loginModel">登录模型</param>
    /// <param name="httpContext">HTTP上下文</param>
    /// <returns>登录结果，包含Token信息或错误信息</returns>
    public ServiceResult<IToken> Login(LoginModel loginModel, HttpContext httpContext)
    {
        // 图片验证码校验（场景强制 CaptchaScene 或 风险自适应 CaptchaRisk）
        var ip = httpContext.GetUserHost();
        if (_verifyCode.RequireCaptcha(1, ip, loginModel.Username, AuthHelper.GetDeviceId(httpContext)))
        {
            if (loginModel.CaptchaId.IsNullOrEmpty())
            {
                // 需要验证码但未提交：生成并返回，前端据此展示验证码输入框
                var c = _verifyCode.GenerateCaptcha();
                return new ServiceResult<IToken>
                {
                    IsSuccess = false,
                    Message = L.T("Please enter the captcha."),
                    CaptchaRequired = true,
                    CaptchaId = c.CaptchaId,
                    CaptchaImage = c.Image,
                };
            }

            if (!_verifyCode.ValidateCaptcha(loginModel.CaptchaId, loginModel.CaptchaCode))
            {
                // 验证码错误或已过期（校验成功即失效，必须换新），附新验证码供前端刷新
                var c = _verifyCode.GenerateCaptcha();
                return new ServiceResult<IToken>
                {
                    IsSuccess = false,
                    Message = L.T("Captcha is incorrect or has expired. Please try again."),
                    CaptchaRequired = true,
                    CaptchaId = c.CaptchaId,
                    CaptchaImage = c.Image,
                };
            }
        }

        // 多租户校验（提前）：请求显式声明租户标识且开启多租户时，登录用户必须属于该租户，否则当作用户不存在返回。
        // 在登录（自动绑定租户/令牌签发/Cookie 写入）之前执行，被拒登录不产生任何会话副作用；
        // 用户不存在（短信/邮箱自动注册路径）时跳过，交由登录流程注册后自动绑定
        var tenantError = httpContext.ValidateLoginTenant(loginModel.Username);
        if (tenantError != null)
            return new ServiceResult<IToken> { IsSuccess = false, Message = tenantError };

        ServiceResult<IToken> result;
        switch (loginModel.Category)//登录方式
        {
            case AuthCategory.Mobile://手机验证码登录
                result = !ValidFormatHelper.IsMobile(loginModel.Username)
                    ? new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Invalid mobile number format.") }
                    : LoginBySms(loginModel, httpContext);
                break;
            case AuthCategory.Mail://邮箱验证码登录
                result = !ValidFormatHelper.IsEmail(loginModel.Username)
                    ? new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Invalid email format.") }
                    : LoginByMail(loginModel, httpContext);
                break;
            case AuthCategory.OAuth:
            case AuthCategory.Password:
            default:
                result = _userService.LoginByPassword(loginModel, httpContext);
                break;
        }

        return result;
    }

    /// <summary>手机验证码登录</summary>
    /// <remarks>验证并返回Token</remarks>
    private ServiceResult<IToken> LoginBySms(LoginModel loginModel, HttpContext httpContext)
    {
        var mobile = loginModel.Username?.Trim() ?? "";
        var code = loginModel.Password?.Trim() ?? "";
        var remember = loginModel.Remember;
        var ip = httpContext.GetUserHost();
        using var span = tracer?.NewSpan(nameof(LoginBySms), new { mobile, ip });

        if (mobile.IsNullOrEmpty()) throw new ArgumentNullException(nameof(mobile), L.T("Mobile number is required."));
        if (!ValidFormatHelper.IsMobile(mobile)) throw new XException("Invalid mobile number format.");
        if (code.IsNullOrEmpty()) throw new ArgumentNullException(nameof(code), L.T("Verification code is required."));

        var key = $"{AuthCacheKeys.SmsLoginErrorPrefix}{mobile}";
        var errors = _cache.Get<Int32>(key);
        var ipKey = $"{AuthCacheKeys.SmsLoginErrorIpPrefix}{ip}";
        var ipErrors = _cache.Get<Int32>(ipKey);
        // 子网连续错误校验（仅IPv4）
        var ip24 = AuthHelper.GetSubnet24(ip);
        var ip16 = AuthHelper.GetSubnet16(ip);
        var ip24Key = ip24.IsNullOrEmpty() ? "" : $"{AuthCacheKeys.LoginIpSubnet24Prefix}{ip24}";
        var ip24Errors = ip24Key.IsNullOrEmpty() ? 0 : _cache.Get<Int32>(ip24Key);
        var ip16Key = ip16.IsNullOrEmpty() ? "" : $"{AuthCacheKeys.LoginIpSubnet16Prefix}{ip16}";
        var ip16Errors = ip16Key.IsNullOrEmpty() ? 0 : _cache.Get<Int32>(ip16Key);

        var set = CubeSetting.Current;
        try
        {
            // 错误次数检查
            if (errors >= set.MaxLoginError && set.MaxLoginError > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for [{0}]. Please try again in {1} seconds.", mobile, set.LoginForbiddenTime));
            if (ipErrors >= set.MaxLoginError && set.MaxLoginError > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for IP address [{0}]. Please try again in {1} seconds.", ip, set.LoginForbiddenTime));
            if (!ip24Key.IsNullOrEmpty() && ip24Errors >= set.MaxLoginErrorBySubnet24 && set.MaxLoginErrorBySubnet24 > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for IP range [{0}]. Please try again in {1} seconds.", ip24 + ".*", set.LoginForbiddenTime));
            if (!ip16Key.IsNullOrEmpty() && ip16Errors >= set.MaxLoginErrorBySubnet16 && set.MaxLoginErrorBySubnet16 > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for IP range [{0}]. Please try again in {1} seconds.", ip16 + ".*.*", set.LoginForbiddenTime));

            // 校验验证码
            var codeKey = $"{AuthCacheKeys.SmsLoginCodePrefix}{mobile}";
            var cachedCode = _cache.Get<String>(codeKey);
            if (cachedCode.IsNullOrEmpty()) throw new InvalidOperationException(L.T("Verification code has expired. Please request a new one."));
            if (!cachedCode.EqualIgnoreCase(code)) throw new InvalidOperationException(L.T("Incorrect verification code."));

            // 验证通过，移除验证码缓存
            _cache.Remove(codeKey);

            // 查找用户（按手机号）
            var user = User.FindByMobile(mobile);
            if (user == null)
            {
                // 自动注册
                if (!set.AutoRegister) throw new InvalidOperationException(L.T("User does not exist and auto-registration is disabled."));

                user = new User
                {
                    Name = $"P{mobile}",//添加一个P（phone）前缀，区分登录方式
                    DisplayName = L.T("Mobile user {0}", mobile[^4..]),
                    Mobile = mobile,
                    Enable = true,
                    MobileVerified = true,
                };

                // 设置默认角色
                if (!set.DefaultRole.IsNullOrEmpty())
                {
                    var role = Role.FindByName(set.DefaultRole);
                    if (role != null) user.RoleId = role.Id;
                }

                user.RegisterIP = ip;
                user.RegisterTime = DateTime.Now;
                user.Insert();

                LogProvider.Provider.WriteLog(typeof(User), L.T("SMS registration"), true, L.T("Mobile: {0}, auto-registered", mobile), user.Id, user + "", ip);
            }

            if (!user.Enable)
            {
                if (IsPendingActivation(user, set))
                    throw new ApiException(CubeCode.AccountNotActivated.ToInt(), L.T("The account is not activated. Please activate it via email or mobile before signing in."));
                throw new ApiException(CubeCode.AccountDisabled.ToInt(), L.T("User is disabled."));
            }

            // 验证通过，执行登录
            var provider = ManageProvider.Provider;
            provider.Current = user;

            // 清空错误计数
            if (errors > 0) _cache.Remove(key);
            if (ipErrors > 0) _cache.Remove(ipKey);

            return _userService.CompleteLogin(user, httpContext, remember, L.T("SMS sign-in"), mobile, ip);
        }
        catch (Exception ex)
        {
            _userService.HandleLoginError(ex, L.T("SMS sign-in"), mobile, ip, key, ipKey, errors, ipErrors, ip24Key, ip24Errors, ip16Key, ip16Errors, set.LoginForbiddenTime);
            throw;
        }
    }

    /// <summary>邮箱验证码登录</summary>
    /// <remarks>验证并返回Token</remarks>
    private ServiceResult<IToken> LoginByMail(LoginModel loginModel, HttpContext httpContext)
    {
        var mail = loginModel.Username?.Trim() ?? "";
        var code = loginModel.Password?.Trim() ?? "";
        var remember = loginModel.Remember;
        var ip = httpContext.GetUserHost();
        using var span = tracer?.NewSpan(nameof(LoginByMail), new { mail, ip });

        if (mail.IsNullOrEmpty()) throw new ArgumentNullException(nameof(mail), L.T("Email is required."));
        if (!ValidFormatHelper.IsEmail(mail)) throw new XException(L.T("Invalid email format."));
        if (code.IsNullOrEmpty()) throw new ArgumentNullException(nameof(code), L.T("Verification code is required."));

        var key = $"{AuthCacheKeys.MailLoginErrorPrefix}{mail}";
        var errors = _cache.Get<Int32>(key);
        var ipKey = $"{AuthCacheKeys.MailLoginErrorIpPrefix}{ip}";
        var ipErrors = _cache.Get<Int32>(ipKey);
        // 子网连续错误校验（仅IPv4）
        var ip24 = AuthHelper.GetSubnet24(ip);
        var ip16 = AuthHelper.GetSubnet16(ip);
        var ip24Key = ip24.IsNullOrEmpty() ? "" : $"{AuthCacheKeys.LoginIpSubnet24Prefix}{ip24}";
        var ip24Errors = ip24Key.IsNullOrEmpty() ? 0 : _cache.Get<Int32>(ip24Key);
        var ip16Key = ip16.IsNullOrEmpty() ? "" : $"{AuthCacheKeys.LoginIpSubnet16Prefix}{ip16}";
        var ip16Errors = ip16Key.IsNullOrEmpty() ? 0 : _cache.Get<Int32>(ip16Key);

        var set = CubeSetting.Current;
        try
        {
            // 错误次数检查
            if (errors >= set.MaxLoginError && set.MaxLoginError > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for [{0}]. Please try again in {1} seconds.", mail, set.LoginForbiddenTime));
            if (ipErrors >= set.MaxLoginError && set.MaxLoginError > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for IP address [{0}]. Please try again in {1} seconds.", ip, set.LoginForbiddenTime));
            if (!ip24Key.IsNullOrEmpty() && ip24Errors >= set.MaxLoginErrorBySubnet24 && set.MaxLoginErrorBySubnet24 > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for IP range [{0}]. Please try again in {1} seconds.", ip24 + ".*", set.LoginForbiddenTime));
            if (!ip16Key.IsNullOrEmpty() && ip16Errors >= set.MaxLoginErrorBySubnet16 && set.MaxLoginErrorBySubnet16 > 0)
                throw new InvalidOperationException(L.T("Too many verification attempts for IP range [{0}]. Please try again in {1} seconds.", ip16 + ".*.*", set.LoginForbiddenTime));

            // 校验验证码
            var codeKey = $"{AuthCacheKeys.MailLoginCodePrefix}{mail}";
            var cachedCode = _cache.Get<String>(codeKey);
            if (cachedCode.IsNullOrEmpty()) throw new InvalidOperationException(L.T("Verification code has expired. Please request a new one."));
            if (!cachedCode.EqualIgnoreCase(code)) throw new InvalidOperationException(L.T("Incorrect verification code."));

            // 验证通过，移除验证码缓存
            _cache.Remove(codeKey);

            // 查找用户（按邮箱）
            var user = User.FindByMail(mail);
            if (user == null)
            {
                // 自动注册
                if (!set.AutoRegister) throw new InvalidOperationException(L.T("User does not exist and auto-registration is disabled."));

                user = new User
                {
                    Name = mail.Split('@')[0],
                    DisplayName = L.T("Email user"),
                    Mail = mail,
                    Enable = true,
                    MailVerified = true,
                };

                // 设置默认角色
                if (!set.DefaultRole.IsNullOrEmpty())
                {
                    var role = Role.FindByName(set.DefaultRole);
                    if (role != null) user.RoleId = role.Id;
                }

                user.RegisterIP = ip;
                user.RegisterTime = DateTime.Now;
                user.Insert();

                LogProvider.Provider.WriteLog(typeof(User), L.T("Email registration"), true, L.T("Email: {0}, auto-registered", mail), user.Id, user + "", ip);
            }

            if (!user.Enable)
            {
                if (IsPendingActivation(user, set))
                    throw new ApiException(CubeCode.AccountNotActivated.ToInt(), L.T("The account is not activated. Please activate it via email or mobile before signing in."));
                throw new ApiException(CubeCode.AccountDisabled.ToInt(), L.T("User is disabled."));
            }

            // 验证通过，执行登录
            var provider = ManageProvider.Provider;
            provider.Current = user;

            // 清空错误计数
            if (errors > 0) _cache.Remove(key);
            if (ipErrors > 0) _cache.Remove(ipKey);

            return _userService.CompleteLogin(user, httpContext, remember, L.T("Email sign-in"), mail, ip);
        }
        catch (Exception ex)
        {
            _userService.HandleLoginError(ex, L.T("Email sign-in"), mail, ip, key, ipKey, errors, ipErrors, ip24Key, ip24Errors, ip16Key, ip16Errors, set.LoginForbiddenTime);
            throw;
        }
    }
    #endregion

    /// <summary>判断停用账号是否仍处于注册待激活阶段</summary>
    private static Boolean IsPendingActivation(User user, CubeSetting set) =>
        !user.MailVerified && !user.MobileVerified
        && (set.RequireMailVerify || set.RequireMobileVerify);

    #region 注册
    /// <summary>统一注册入口，支持用户名密码、手机验证码、邮箱验证码注册。用户名/OAuth注册委托基础服务，验证码注册在本类实现。开启邮箱/手机验证时走待激活流程</summary>
    /// <param name="model">注册模型</param>
    /// <param name="httpContext">HTTP上下文</param>
    /// <returns>注册结果。正常返回访问令牌，待激活时返回 pending 信息</returns>
    public async Task<ServiceResult<RegisterResult>> Register(AuthRegisterModel model, HttpContext httpContext)
    {
        var set = CubeSetting.Current;
        if (!set.AllowRegister) return new ServiceResult<RegisterResult> { IsSuccess = false, Message = L.T("Registration is disabled.") };
        if (model == null) return new ServiceResult<RegisterResult> { IsSuccess = false, Message = L.T("Registration parameters are required.") };

        // 租户识别：优先X-App-Id（参考SSO登录按AppId查找OAuth配置取租户），其次X-Tenant租户编码；均未传时不强制，沿用原逻辑
        var tenantError = httpContext.ResolveRegisterTenant();
        if (tenantError != null) return new ServiceResult<RegisterResult> { IsSuccess = false, Message = tenantError };

        // 图片验证码校验（场景强制 CaptchaScene 或 风险自适应 CaptchaRisk）
        var regIp = httpContext.GetUserHost();
        if (_verifyCode.RequireCaptcha(2, regIp, model?.Username, AuthHelper.GetDeviceId(httpContext)))
        {
            if (!_verifyCode.ValidateCaptcha(model.CaptchaId, model.CaptchaCode))
                return new ServiceResult<RegisterResult> { IsSuccess = false, Message = L.T("Captcha is incorrect or has expired. Please try again.") };
        }

        // 需要邮箱/手机验证：注册待激活（账号 Enable=false + 发送激活，不自动登录），激活后方可登录
        if (set.RequireMailVerify || set.RequireMobileVerify)
        {
            var pending = await _accountActivate.RegisterPendingActivation(model, httpContext, regIp);
            return new ServiceResult<RegisterResult>
            {
                IsSuccess = pending.IsSuccess,
                Message = pending.Message,
                Data = pending.IsSuccess ? new RegisterResult
                {
                    PendingActivation = true,
                    Channels = pending.Data?.Channels,
                    Targets = pending.Data?.Targets,
                    ExpireIn = pending.Data?.ExpireIn ?? 0,
                } : null,
            };
        }

        var ip = httpContext.GetUserHost();
        using var span = tracer?.NewSpan(nameof(Register), new { model.Category, model.Username, model.Mobile, model.Email, ip });

        try
        {
            var result = model.Category switch
            {
                AuthCategory.Mobile => RegisterByPhoneCode(model, httpContext, ip),
                AuthCategory.Mail => RegisterByMailCode(model, httpContext, ip),
                AuthCategory.OAuth => _userService.RegisterByOAuthBind(model, httpContext, ip),
                _ => _userService.RegisterByPassword(model, httpContext, ip),
            };

            return new ServiceResult<RegisterResult>
            {
                IsSuccess = result.IsSuccess,
                Message = result.Message,
                MfaToken = result.MfaToken,
                Data = result.Data == null ? null : new RegisterResult { AccessToken = result.Data.AccessToken, RefreshToken = result.Data.RefreshToken, ExpireIn = result.Data.ExpireIn },
            };
        }
        catch (Exception ex)
        {
            span?.SetError(ex, null);
            return new ServiceResult<RegisterResult> { IsSuccess = false, Message = ex.Message };
        }
    }

    private ServiceResult<IToken> RegisterByPhoneCode(AuthRegisterModel model, HttpContext httpContext, String ip)
    {
        var mobile = (model.Mobile ?? model.Username)?.Trim();
        if (mobile.IsNullOrEmpty()) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Mobile number is required.") };
        if (!ValidFormatHelper.IsMobile(mobile)) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Invalid mobile number format.") };
        if (model.Code.IsNullOrEmpty()) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Verification code is required.") };

        // 密码可选：留空则生成随机密码（无法密码登录，仅验证码登录，登录后可再设置密码）
        var pwd = _userService.ResolveRegisterPassword(model);
        if (!pwd.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = pwd.Message };

        var set = CubeSetting.Current;
        if (!set.EnableSms) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("SMS verification is not enabled.") };

        var codeKey = $"{AuthCacheKeys.SmsRegisterCodePrefix}{mobile}";
        var cachedCode = _cache.Get<String>(codeKey);
        if (cachedCode.IsNullOrEmpty()) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Verification code has expired or does not exist. Please request a new one.") };
        if (!cachedCode.EqualIgnoreCase(model.Code)) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Incorrect verification code.") };

        var username = model.Username?.Trim();
        if (username.IsNullOrEmpty()) username = mobile;

        var duplicate = _userService.CheckDuplicate(username, model.Email?.Trim(), mobile);
        if (!duplicate.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = duplicate.Message };

        var user = _userService.CreateUserAndBindContact(username, pwd.Data, model.Email?.Trim(), mobile, ip, false, true);

        _cache.Remove(codeKey);
        LogProvider.Provider.WriteLog(typeof(User), L.T("Mobile registration"), true, L.T("Mobile: {0}", mobile), user.Id, user + "", ip);

        return _userService.CompleteLogin(user, httpContext, false, L.T("Mobile registration"), username, ip);
    }

    private ServiceResult<IToken> RegisterByMailCode(AuthRegisterModel model, HttpContext httpContext, String ip)
    {
        var mail = (model.Email ?? model.Username)?.Trim();
        if (mail.IsNullOrEmpty()) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Email is required.") };
        if (!ValidFormatHelper.IsEmail(mail)) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Invalid email format.") };
        if (model.Code.IsNullOrEmpty()) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Verification code is required.") };

        // 密码可选：留空则生成随机密码（无法密码登录，仅验证码登录，登录后可再设置密码）
        var pwd = _userService.ResolveRegisterPassword(model);
        if (!pwd.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = pwd.Message };

        var set = CubeSetting.Current;
        if (!set.EnableMail) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Email verification is not enabled.") };

        var codeKey = $"{AuthCacheKeys.MailRegisterCodePrefix}{mail}";
        var cachedCode = _cache.Get<String>(codeKey);
        if (cachedCode.IsNullOrEmpty()) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Verification code has expired or does not exist. Please request a new one.") };
        if (!cachedCode.EqualIgnoreCase(model.Code)) return new ServiceResult<IToken> { IsSuccess = false, Message = L.T("Incorrect verification code.") };

        var username = model.Username?.Trim();
        if (username.IsNullOrEmpty()) username = mail;

        var duplicate = _userService.CheckDuplicate(username, mail, model.Mobile?.Trim());
        if (!duplicate.IsSuccess) return new ServiceResult<IToken> { IsSuccess = false, Message = duplicate.Message };

        var user = _userService.CreateUserAndBindContact(username, pwd.Data, mail, model.Mobile?.Trim(), ip, true, false);

        _cache.Remove(codeKey);
        LogProvider.Provider.WriteLog(typeof(User), L.T("Email registration"), true, L.T("Email: {0}", mail), user.Id, user + "", ip);

        return _userService.CompleteLogin(user, httpContext, false, L.T("Email registration"), username, ip);
    }
    #endregion

    #region 绑定账号
    /// <summary>绑定手机号或邮箱到当前登录用户</summary>
    /// <param name="account">手机号或邮箱</param>
    /// <param name="code">验证码</param>
    /// <param name="currentUser">当前用户</param>
    /// <param name="ip">客户端IP</param>
    /// <returns>绑定结果</returns>
    public ServiceResult BindByVerifyCode(String account, String code, IUser currentUser, String ip)
    {
        using var span = tracer?.NewSpan(nameof(BindByVerifyCode), new { account, ip });

        // 1. 公共参数校验
        if (account.IsNullOrEmpty())
            return new ServiceResult { IsSuccess = false, Message = L.T("Mobile number or email is required.") };

        if (code.IsNullOrEmpty())
            return new ServiceResult { IsSuccess = false, Message = L.T("Verification code is required.") };

        if (currentUser == null || currentUser.Id <= 0)
            return new ServiceResult { IsSuccess = false, Message = L.T("Please sign in first.") };

        // 2. 根据账号类型分发到具体处理方法
        if (ValidFormatHelper.IsEmail(account))
            return BindByMailCode(account, code, currentUser, ip);

        if (ValidFormatHelper.IsMobile(account))
            return BindBySmsCode(account, code, currentUser, ip);

        return new ServiceResult { IsSuccess = false, Message = L.T("Please enter a valid mobile number or email.") };
    }

    /// <summary>通过短信验证码绑定手机号</summary>
    private ServiceResult BindBySmsCode(String mobile, String code, IUser currentUser, String ip)
    {
        var set = CubeSetting.Current;
        if (!set.EnableSms) return new ServiceResult { IsSuccess = false, Message = L.T("SMS verification is not enabled.") };

        // 验证验证码
        var codeKey = $"{AuthCacheKeys.SmsBindCodePrefix}{mobile}";
        var cachedCode = _cache.Get<String>(codeKey);
        if (cachedCode.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Verification code has expired or does not exist. Please request a new one.") };
        if (!cachedCode.EqualIgnoreCase(code)) return new ServiceResult { IsSuccess = false, Message = L.T("Incorrect verification code.") };

        // 检查手机号是否已被其他用户绑定
        var existingUser = User.FindByMobile(mobile);
        if (existingUser != null && existingUser.Id > 0 && existingUser.Id != currentUser.Id)
            return new ServiceResult { IsSuccess = false, Message = L.T("This mobile number is already bound to another account.") };

        // 绑定到当前用户
        var user = User.FindById(currentUser.Id);
        if (user == null) return new ServiceResult { IsSuccess = false, Message = L.T("User does not exist.") };

        if (user.Mobile != mobile)
        {
            user.Mobile = mobile;
            user.MobileVerified = true;
            var updated = user.Update();
            if (updated <= 0) return new ServiceResult { IsSuccess = false, Message = L.T("Binding failed. Please try again.") };
        }

        // 验证成功后删除缓存验证码，防止重复使用
        _cache.Remove(codeKey);

        LogProvider.Provider.WriteLog(typeof(User), L.T("Bind mobile"), true, L.T("Mobile: {0}", mobile), currentUser.Id, currentUser + "", ip);

        return new ServiceResult { IsSuccess = true, Message = L.T("Mobile number bound successfully.") };
    }

    /// <summary>通过邮件验证码绑定邮箱</summary>
    private ServiceResult BindByMailCode(String mail, String code, IUser currentUser, String ip)
    {
        var set = CubeSetting.Current;
        if (!set.EnableMail) return new ServiceResult { IsSuccess = false, Message = L.T("Email verification is not enabled.") };

        // 验证验证码
        var codeKey = $"{AuthCacheKeys.MailBindCodePrefix}{mail}";
        var cachedCode = _cache.Get<String>(codeKey);
        if (cachedCode.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Verification code has expired or does not exist. Please request a new one.") };
        if (!cachedCode.EqualIgnoreCase(code)) return new ServiceResult { IsSuccess = false, Message = L.T("Incorrect verification code.") };

        // 检查邮箱是否已被其他用户绑定
        var existingUser = User.FindByMail(mail);
        if (existingUser != null && existingUser.Id > 0 && existingUser.Id != currentUser.Id)
            return new ServiceResult { IsSuccess = false, Message = L.T("This email is already bound to another account.") };

        // 绑定到当前用户
        var user = User.FindById(currentUser.Id);
        if (user == null) return new ServiceResult { IsSuccess = false, Message = L.T("User does not exist.") };

        if (user.Mail != mail)
        {
            user.Mail = mail;
            user.MailVerified = true;
            var updated = user.Update();
            if (updated <= 0) return new ServiceResult { IsSuccess = false, Message = L.T("Binding failed. Please try again.") };
        }

        // 验证成功后删除缓存验证码，防止重复使用
        _cache.Remove(codeKey);

        LogProvider.Provider.WriteLog(typeof(User), L.T("Bind email"), true, L.T("Email: {0}", mail), currentUser.Id, currentUser + "", ip);

        return new ServiceResult { IsSuccess = true, Message = L.T("Email bound successfully.") };
    }
    #endregion

    #region 重置密码
    /// <summary>解密修改密码请求里的 RSA 密文</summary>
    /// <param name="challengeId">挑战标识，为空表示明文传输</param>
    /// <param name="oldPassword">旧密码密文</param>
    /// <param name="newPassword">新密码密文</param>
    /// <param name="confirmPassword">确认密码密文</param>
    /// <returns>解密结果。成功时输出明文三个密码；挑战过期/伪造时输出错误消息</returns>
    /// <remarks>
    /// 修改密码与忘记密码共用同一套挑战机制，避免同一条凭据在登录链路与改密链路使用两种编码。
    /// 未携带挑战时按明文返回，兼容旧客户端；是否允许明文由调用方按 <see cref="CubeSetting.AllowPlainPassword"/> 决定。
    /// </remarks>
    public ServiceResult<(String? OldPassword, String NewPassword, String? ConfirmPassword)> DecryptChangePassword(String? challengeId, String? oldPassword, String newPassword, String? confirmPassword)
    {
        var result = new ServiceResult<(String?, String, String?)> { IsSuccess = true };

        if (challengeId.IsNullOrEmpty())
        {
            result.Data = (oldPassword, newPassword, confirmPassword);
            return result;
        }

        // 携带挑战时必须能取到私钥；取不到（过期/伪造）时明确报错，禁止把密文当作明文继续落库
        var pdic = _cache.Get<Tuple<String, String>>(challengeId);
        var rsaKey = pdic?.Item2;
        if (rsaKey.IsNullOrEmpty())
        {
            result.IsSuccess = false;
            result.Message = L.T("The login challenge has expired or is invalid. Please obtain the public key again and retry.");
            return result;
        }

        String newPass;
        String? oldPass = null;
        String? confirmPass = null;
        try
        {
            newPass = UserService.DecryptByPrivateKey(rsaKey, newPassword);
            if (!oldPassword.IsNullOrEmpty()) oldPass = UserService.DecryptByPrivateKey(rsaKey, oldPassword);
            if (!confirmPassword.IsNullOrEmpty()) confirmPass = UserService.DecryptByPrivateKey(rsaKey, confirmPassword);
        }
        catch (Exception)
        {
            // 公钥与私钥不配对、密文被截断等都会在这里失败，此时不能继续写库
            result.IsSuccess = false;
            result.Message = L.T("Failed to decrypt the password. Please obtain the public key again and retry.");
            return result;
        }

        // 移除挑战私钥信息，避免重放
        _cache.Remove(challengeId);

        result.Data = (oldPass, newPass, confirmPass);
        return result;
    }

    /// <summary>通过手机或邮箱验证码重置密码</summary>
    /// <param name="account">手机号或邮箱</param>
    /// <param name="code">验证码</param>
    /// <param name="newPassword">新密码</param>
    /// <param name="confirmPassword">确认密码</param>
    /// <param name="challengeId">挑战标识</param>
    /// <param name="ip">客户端IP</param>
    /// <returns>重置结果</returns>
    public ServiceResult ResetPassword(String account, String code, String newPassword, String confirmPassword, String challengeId, String ip)
    {
        using var span = tracer?.NewSpan(nameof(ResetPassword), new { account, ip });

        // 1. 公共参数校验
        if (account.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Mobile number or email is required.") };
        if (code.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Verification code is required.") };
        if (newPassword.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("New password is required.") };

        var set = CubeSetting.Current;
        // 安全重置检查：若禁止明文密码且未携带挑战标识，则拒绝
        if (challengeId.IsNullOrEmpty() && !set.AllowPlainPassword)
            return new ServiceResult { IsSuccess = false, Message = L.T("Plain-text password transmission is not allowed. Please obtain the public key and encrypt first.") };

        // 挑战解密：携带 challengeId 时必须能取到私钥；取不到（过期/伪造）时明确报错，禁止把密文当作明文新密码继续落库
        if (!challengeId.IsNullOrEmpty())
        {
            var pdic = _cache.Get<Tuple<String, String>>(challengeId);
            var rsaKey = pdic?.Item2;
            if (rsaKey.IsNullOrEmpty())
                return new ServiceResult { IsSuccess = false, Message = L.T("The login challenge has expired or is invalid. Please obtain the public key again and retry.") };

            newPassword = UserService.DecryptByPrivateKey(rsaKey, newPassword);
            if (!confirmPassword.IsNullOrEmpty())
                confirmPassword = UserService.DecryptByPrivateKey(rsaKey, confirmPassword);

            // 移除挑战私钥信息，避免重放
            _cache.Remove(challengeId);
        }

        if (!confirmPassword.IsNullOrEmpty() && newPassword != confirmPassword)
            return new ServiceResult { IsSuccess = false, Message = L.T("The two passwords do not match.") };
        if (!_passwordService.Valid(newPassword)) return new ServiceResult { IsSuccess = false, Message = L.T("Password is too weak.") };

        // 2. 根据账号类型分发到具体处理方法
        if (ValidFormatHelper.IsEmail(account))
            return ResetByMailCode(account, code, newPassword, ip);

        if (ValidFormatHelper.IsMobile(account))
            return ResetBySmsCode(account, code, newPassword, ip);

        return new ServiceResult { IsSuccess = false, Message = L.T("Please enter a valid mobile number or email.") };
    }

    /// <summary>通过短信验证码重置密码</summary>
    private ServiceResult ResetBySmsCode(String mobile, String code, String newPassword, String ip)
    {
        var set = CubeSetting.Current;
        if (!set.EnableSms) return new ServiceResult { IsSuccess = false, Message = L.T("SMS verification is not enabled.") };

        // 验证验证码
        var codeKey = $"{AuthCacheKeys.SmsResetCodePrefix}{mobile}";
        var cachedCode = _cache.Get<String>(codeKey);
        if (cachedCode.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Verification code has expired or does not exist. Please request a new one.") };
        if (!cachedCode.EqualIgnoreCase(code)) return new ServiceResult { IsSuccess = false, Message = L.T("Incorrect verification code.") };

        // 查找用户并更新密码
        var user = User.FindByMobile(mobile);
        if (user == null || user.Id <= 0)
            return new ServiceResult { IsSuccess = false, Message = L.T("This mobile number is not registered.") };

        var newPassHash = ManageProvider.Provider.PasswordProvider.Hash(newPassword);
        if (user.Password != newPassHash)
        {
            user.Password = newPassHash;
            var updated = user.Update();
            if (updated <= 0) return new ServiceResult { IsSuccess = false, Message = L.T("Password reset failed. Please try again.") };
        }

        // 验证成功后删除缓存验证码，防止重复使用
        _cache.Remove(codeKey);

        LogProvider.Provider.WriteLog(typeof(User), L.T("Reset password"), true, L.T("Mobile: {0}", mobile), user.Id, user + "", ip);

        return new ServiceResult { IsSuccess = true, Message = L.T("Password reset succeeded.") };
    }

    /// <summary>通过邮件验证码重置密码</summary>
    private ServiceResult ResetByMailCode(String mail, String code, String newPassword, String ip)
    {
        var set = CubeSetting.Current;
        if (!set.EnableMail) return new ServiceResult { IsSuccess = false, Message = L.T("Email verification is not enabled.") };

        // 验证验证码
        var codeKey = $"{AuthCacheKeys.MailResetCodePrefix}{mail}";
        var cachedCode = _cache.Get<String>(codeKey);
        if (cachedCode.IsNullOrEmpty()) return new ServiceResult { IsSuccess = false, Message = L.T("Verification code has expired or does not exist. Please request a new one.") };
        if (!cachedCode.EqualIgnoreCase(code)) return new ServiceResult { IsSuccess = false, Message = L.T("Incorrect verification code.") };

        // 查找用户并更新密码
        var user = User.FindByMail(mail);
        if (user == null || user.Id <= 0)
            return new ServiceResult { IsSuccess = false, Message = L.T("This email is not registered.") };

        var newPassHash = ManageProvider.Provider.PasswordProvider.Hash(newPassword);
        if (user.Password != newPassHash)
        {
            user.Password = newPassHash;
            var updated = user.Update();
            if (updated <= 0) return new ServiceResult { IsSuccess = false, Message = L.T("Password reset failed. Please try again.") };
        }

        // 验证成功后删除缓存验证码，防止重复使用
        _cache.Remove(codeKey);

        LogProvider.Provider.WriteLog(typeof(User), L.T("Reset password"), true, L.T("Email: {0}", mail), user.Id, user + "", ip);

        return new ServiceResult { IsSuccess = true, Message = L.T("Password reset succeeded.") };
    }
    #endregion
}

