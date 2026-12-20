using System.Security.Principal;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using NewLife.Common;
using NewLife.Cube.Entity;
using NewLife.Cube.Extensions;
using NewLife.Cube.Models;
using NewLife.Log;
using NewLife.Model;
using NewLife.Remoting;
using NewLife.Web;
using XCode;
using XCode.Membership;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;
using IServiceCollection = Microsoft.Extensions.DependencyInjection.IServiceCollection;
using JwtBuilder = NewLife.Web.JwtBuilder;
using SameSiteMode = Microsoft.AspNetCore.Http.SameSiteMode;

namespace NewLife.Cube;

/// <summary>管理提供者助手</summary>
public static class ManagerProviderHelper
{
    /// <summary>登录失败统一文案。与 UserService.LoginByPassword 的用户名校验失败文案保持一致，避免泄露用户/租户存在性</summary>
    private static String LoginFailedMessage => L.T("Incorrect username or password!");

    /// <summary>租户校验失败标记（HttpContext.Items 键）。标识"已认证但租户不匹配"（授权失败，应返回 403），
    /// 与"未认证（凭证缺失/无效，应返回 401）"区分，避免客户端把租户拒绝误判为凭证过期而触发无意义的刷新/重登</summary>
    public const String TenantCheckFailedKey = "Cube_TenantCheckFailed";

    /// <summary>租户校验失败用户的 Id 标记（HttpContext.Items 键），与 <see cref="TenantCheckFailedKey"/> 配套。
    /// 单独存 Id：审计日志落库需要真实 userId 关联用户；同时以 Id 是否大于 0 作为"已认证但租户校验失败"的判定（比用户名更可靠）</summary>
    public const String TenantCheckFailedUserIdKey = "Cube_TenantCheckFailedUserId";

    /// <summary>租户校验失败原因标记（HttpContext.Items 键），取值：InvalidIdentifier（显式标识无效）/NotMember（非租户成员）/MissingIdentifier（缺租户标识）。403 响应据此输出差异化文案</summary>
    public const String TenantCheckFailedReasonKey = "Cube_TenantCheckFailedReason";

    /// <summary>已校验租户的用户 Id 标记（HttpContext.Items 键）。每请求只校验一次，避免 TryLogin 与授权过滤器重复解析租户</summary>
    private const String TenantCheckedKey = "Cube_TenantCheckedUserId";

    /// <summary>租户校验结果标记（HttpContext.Items 键），与 <see cref="TenantCheckedKey"/> 配套</summary>
    private const String TenantCheckPassedKey = "Cube_TenantCheckPassed";

    /// <summary>设置当前用户</summary>
    /// <param name="provider">提供者</param>
    /// <param name="context">Http上下文，兼容NetCore</param>
    public static void SetPrincipal(this IManageProvider provider, IServiceProvider context = null)
    {
        var ctx = ModelExtension.GetService<IHttpContextAccessor>(context)?.HttpContext;
        if (ctx == null) return;

        var user = provider.GetCurrent(context);
        if (user == null) return;

        if (user is not IIdentity id || ctx.User?.Identity == id) return;

        // 角色列表
        var roles = new List<String>();
        if (user is IUser user2) roles.AddRange(user2.Roles.Select(e => e + ""));

        var up = new GenericPrincipal(id, roles.ToArray());
        ctx.User = up;
        Thread.CurrentPrincipal = up;
    }

    /// <summary>尝试登录。如果Session未登录则借助Token，分别从Header/Query/Cookie获取令牌</summary>
    /// <param name="provider">提供者</param>
    /// <param name="context">Http上下文，兼容NetCore</param>
    public static IManageUser TryLogin(this IManageProvider provider, HttpContext context)
    {
        ISpan span = null;
        try
        {
            var serviceProvider = context?.RequestServices;

            // 判断当前登录用户
            var user = provider.GetCurrent(serviceProvider);
            if (user != null && !context.ValidateTenant(user))
            {
                // 已登录会话（Cookie 认证早于本过滤器解析）同样要校验租户：
                // 否则多租户下未携带租户标识的普通用户可绕过隔离，直接访问管理端数据
                XTrace.WriteLine(L.TLog("Tenant check failed, access denied: user [{0}] has no valid tenant", user));
                context.Items[TenantCheckFailedKey] = user.Name;
                context.Items[TenantCheckFailedUserIdKey] = user.Id;
                provider.SetCurrent(null, serviceProvider);
                return null;
            }

            if (user == null)
            {
                span = DefaultTracer.Instance?.NewSpan(nameof(TryLogin));

                // 尝试从Token登录
                var token = context.LoadToken(out var tokenSource);
                var (u, jwt) = provider.LoadUser(token);
                if ((user = u) != null)
                {
                    provider.SetCurrent(user, serviceProvider);

                    // 滑动刷新：JWT 剩余有效期低于阈值时自动续期并写入 Cookie
                    if (jwt != null)
                    {
                        var set = CubeSetting.Current;
                        var threshold = set.TokenRefreshThreshold;
                        if (threshold > 0)
                        {
                            var remaining = jwt.Expire - DateTime.Now;
                            if (remaining.TotalSeconds < threshold)
                            {
                                // 仅当本次令牌确实采自 Cookie 时才刷新。Bearer/Query 来源的令牌由调用方持有，
                                // 服务端换发 Cookie 无法更新它，反而会吊销 SPA 当前令牌并导致误登出。
                                var fromCookie = tokenSource == "Cookie";
                                if (fromCookie)
                                {
                                    // 与新令牌有效期一致：SessionTimeout > 0 用配置，否则用 IssueToken 兜底 2h
                                    var expire = set.SessionTimeout > 0 ?
                                        TimeSpan.FromSeconds(set.SessionTimeout) :
                                        TimeSpan.FromHours(2);

                                    // 先颁发带 jti 的新令牌（建立 UserToken 记录），SaveCookie 才能把可吊销令牌写入 Cookie，
                                    // 避免走 IssueToken 兜底生成无记录、无法吊销的孤儿令牌
                                    context.IssueLoginToken(user, expire);

                                    // 吊销旧令牌对应 UserToken，防止滑动续期不断累积不可吊销的令牌
                                    if (!jwt.Id.IsNullOrEmpty() && Int32.TryParse(jwt.Id, out var oldId))
                                    {
                                        var oldUt = UserToken.FindByIdNoCache(oldId);
                                        if (oldUt != null && oldUt.Enable)
                                        {
                                            oldUt.Enable = false;
                                            oldUt.SaveAsync(3_000);
                                        }
                                    }

                                    provider.SaveCookie(user, expire, context);

                                    XTrace.WriteLine(L.TLog("Sliding refresh: user [{0}] token had [{1}]s left, renewed to [{2}]s", user, remaining.TotalSeconds.ToInt(), expire.TotalSeconds.ToInt()));
                                }
                            }
                        }
                    }

#if MVC
                    // 保存登录信息。如果是json请求，不用记录自动登录
                    var req = context?.Request;
                    if (user is IAuthUser mu && !req.IsAjaxRequest())
                    {
                        mu.SaveLogin(null);

                        LogProvider.Provider.WriteLog(L.TLog("User"), L.TLog("Auto sign-in"), true, $"{user} IssuedAt={jwt.IssuedAt.ToFullString()} Expire={jwt.Expire.ToFullString()}", user.Id, user + "", ip: context.GetUserHost());
                    }
#endif
                }
            }

            // 如果Null直接返回
            if (user == null) return null;

            // 认证层租户校验（fail-closed）：多租户开启时，已认证用户必须处于有效租户上下文，否则拒绝访问。
            // 校验失败时清除当前用户，避免 token 路径已 SetCurrent 的用户残留 session，导致下次请求跳过校验。
            // 同时打"租户校验失败"标记，授权过滤器据此返回 403（授权失败），与未认证(401)区分——
            // 已认证但租户不匹配时 token 本身有效，返回 401 会诱导客户端无意义刷新/重登（死循环），403 语义才正确
            if (!context.ValidateTenant(user))
            {
                XTrace.WriteLine(L.TLog("Tenant check failed, access denied: user [{0}] has no valid tenant", user));
                context.Items[TenantCheckFailedKey] = user.Name;
                context.Items[TenantCheckFailedUserIdKey] = user.Id;
                provider.SetCurrent(null, serviceProvider);
                return null;
            }

            // 设置前端当前用户
            provider.SetPrincipal(serviceProvider);

            return user;
        }
        finally
        {
            span?.Dispose();
        }
    }

    /// <summary>从令牌加载用户</summary>
    /// <param name="provider"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    public static (IManageUser, JwtBuilder) LoadUser(this IManageProvider provider, String token)
    {
        if (token.IsNullOrEmpty()) return (null, null);

        using var span = DefaultTracer.Instance?.NewSpan(nameof(LoadUser), token);

        //token = token.Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase);
        //span?.AppendTag(token);

        var jwt = GetJwt();
        if (!jwt.TryDecode(token, out var msg))
        {
            span?.AppendTag(L.TLog("Invalid token: {0}", msg));
            XTrace.WriteLine(L.TLog("Invalid token: {0}", msg));

            return (null, jwt);
        }

        var user = jwt.Subject;
        if (user.IsNullOrEmpty()) return (null, jwt);
        span?.AppendTag(L.TLog("Account: {0}", user));

        // 判断有效期
        if (jwt.Expire < DateTime.Now)
        {
            span?.AppendTag(L.TLog("Token expired: {0}", jwt.Expire.ToFullString()));
            XTrace.WriteLine(L.TLog("Token expired: {0} {1}", jwt.Expire, token));

            return (null, jwt);
        }

        // 通过 jti 检查 UserToken 是否已被吊销
        if (jwt.Id.IsNullOrEmpty())
        {
            // 旧令牌可能不含 jti，写日志辅助排查，但仍放行（灰度期）
            span?.AppendTag(L.TLog("Token is missing jti (possibly an old token, please sign in again)"));
        }
        else
        {
            var utId = jwt.Id.ToInt();
            if (utId > 0)
            {
                var ut = UserToken.FindByIdNoCache(utId);
                if (ut == null || !ut.Enable)
                {
                    span?.AppendTag(L.TLog("UserToken revoked: {0}", utId));
                    XTrace.WriteLine(L.TLog("UserToken revoked: {0}", utId));
                    return (null, jwt);
                }
            }
        }

        var u = provider.FindByName(user);
        if (u == null || !u.Enable) return (null, jwt);
        span?.AppendTag(L.TLog("User: {0}", u));

        return (u, jwt);
    }

    /// <summary>设置租户</summary>
    /// <param name="context"></param>
    /// <param name="userId"></param>
    /// <returns>选中的租户编号（0=管理后台）。未开启多租户时返回 -1，调用方据此决定是否落 Cookie</returns>
    public static Int32 ChooseTenant(this HttpContext context, Int32 userId)
    {
        var set = CubeSetting.Current;
        if (!set.EnableTenant) return -1;

        using var span = DefaultTracer.Instance?.NewSpan(nameof(ChooseTenant), new { userId });

        /*
         * 用户登录后的租户选择逻辑（普通用户与系统管理员同一口径）：
         *  已选租户且有效
         *      直接进入已选租户
         *  已选管理后台（租户0）
         *      进入管理后台（所有已登录用户可进）
         *  未选租户
         *      拥有租户
         *          进入第一个租户
         *      未有租户
         *          进入管理后台
         */
        // GetTenantId 已按 Cookie（用户显式选择）优先解析，登录与请求解析共用同一口径
        var tenantId = GetTenantId(context);

        var tlist = TenantUser.FindAllByUserId(userId).Where(e => e.Enable).ToList();

        // 选中结果：0=管理后台，>0=租户
        var chosen = -1;
        if (tenantId.GetTenantMode() == TenantMode.Tenant && tlist.Any(e => e.TenantId == tenantId))
            chosen = tenantId; // 有效租户
        else if (tenantId.GetTenantMode() == TenantMode.AdminBackend)
            chosen = 0; // 管理后台对所有已登录用户开放
        else
        {
            // 如果 tenantId > 0 但无效，则重新选择租户
            chosen = tlist.Count > 0 ? tlist[0].TenantId : 0; // 进入第一个租户，没有租户则进管理后台
        }

        if (chosen >= 0) SetTenant(context, chosen);

        CheckTenantRole();

        return chosen;
    }

    /// <summary>校验租户合法性（认证层 fail-closed）。多租户开启时，已认证用户必须处于有效租户上下文，否则拒绝访问；未开启多租户不校验</summary>
    /// <param name="context">HTTP上下文</param>
    /// <param name="user">已认证用户</param>
    /// <returns>是否允许继续访问</returns>
    public static Boolean ValidateTenant(this HttpContext context, IManageUser user)
    {
        var set = CubeSetting.Current;
        // 未开启多租户，不校验租户
        if (!set.EnableTenant) return true;

        if (user == null) return false;

        // 每请求只校验一次：TryLogin（Cookie 会话）与授权过滤器可能先后调用，避免重复查库解析租户
        if (context.Items[TenantCheckedKey] is Int32 checkedUserId && checkedUserId == user.Id)
        {
            // 区分"未校验过"（null）与"校验过但失败"（false）：本方法返回值可能为空，不能用布尔空值当默认
            return context.Items[TenantCheckPassedKey] as Boolean? == true;
        }

        var passed = context.ValidateTenantCore(user);
        context.Items[TenantCheckedKey] = user.Id;
        context.Items[TenantCheckPassedKey] = passed;

        return passed;
    }

    private static Boolean ValidateTenantCore(this HttpContext context, IManageUser user)
    {
        // 显式标识优先校验（2026-08-16）：请求显式携带租户标识（X-Tenant/X-App-Id/Query/Cookie）时，
        // 按所带租户校验成员——管理员豁免但上下文用所带租户（可进任意租户，数据按所带租户过滤，不落管理后台看全量）；
        // 普通用户必须是所带租户成员，非成员拒绝（403）。杜绝"请求 t2 被静默换 t1"（原 ChooseTenant 回落吞掉显式标识）。
        var resolution = context.ResolveTenant();
        if (resolution.HasIdentifier || context.HasExplicitTenantHeader())
        {
            // 显式但解析无效（X-Tenant 不存在/已禁用、X-App-Id 未配置或未设租户等）→ 拒绝。
            // 生产路径中 X-Tenant/Query/Cookie 无效由 DataScopeMiddleware 先以 400 拦截，
            // 此处兜底 X-App-Id 未配置等中间件不解析的场景，及绕过中间件的直接调用。
            if (!resolution.IsValid)
            {
                XTrace.WriteLine(L.TLog("Tenant check failed: explicit tenant id invalid, access denied: user [{0}] resolution={1}", user, resolution.TenantId));
                context.Items[TenantCheckFailedReasonKey] = "InvalidIdentifier";
                return false;
            }

            // 系统管理员豁免成员校验，但上下文用所带租户
            if (user is IUser su && su.Roles.Any(e => e.IsSystem))
            {
                context.SetTenant(resolution.TenantId);
                return true;
            }

            // 普通用户：必须是所带租户的成员（管理后台 tenantId=0 对所有已登录用户开放，由 IsMember 放行）
            if (!TenantAccessPolicy.IsMember(resolution.TenantId, user))
            {
                XTrace.WriteLine(L.TLog("Tenant check failed: user [{0}] is not a member of tenant [{1}], access denied", user, resolution.TenantId));
                context.Items[TenantCheckFailedReasonKey] = "NotMember";
                return false;
            }

            context.SetTenant(resolution.TenantId);
            return true;
        }

        // 无租户标识：普通用户与管理员同一口径——有有效租户进第一个租户（保持"上次在租户里工作"的连贯），
        // 没有任何租户才进管理后台。管理后台对所有已登录用户开放。
        if (user is IUser au)
        {
            using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
            var first = TenantUser.FindAllByUserId(user.Id).FirstOrDefault(e => e.Enable);

            context.SetTenant(first != null ? first.TenantId : 0);
            return true;
        }

        context.Items[TenantCheckFailedReasonKey] = "MissingIdentifier";
        return false; // 非用户对象（异常身份），保持拒绝
    }

    /// <summary>是否显式提供了租户信息（请求头/查询参数/Cookie 非空即算，不校验有效性）。用于认证层区分"显式但无效"与"完全无标识"</summary>
    private static Boolean HasExplicitTenantHeader(this HttpContext context)
    {
        var req = context?.Request;
        if (req == null) return false;

        return !req.Headers["X-Tenant"].ToString().IsNullOrEmpty()
            || !req.Headers["X-Tenant-Id"].ToString().IsNullOrEmpty()
            || !req.Headers["X-App-Id"].ToString().IsNullOrEmpty()
            || !req.Query["tenantId"].ToString().IsNullOrEmpty()
            || !req.Cookies[$"TenantId-{SysConfig.Current.Name}"].IsNullOrEmpty();
    }

    /// <summary>解析 X-App-Id 到租户Id（OAuth 配置租户，校验存在且启用）。无 appId 或无效返回 -1</summary>
    private static Int32 ResolveTenantByAppId(String appId)
    {
        if (appId.IsNullOrEmpty()) return -1;
        var config = OAuthConfig.FindByAppId(appId);
        return config != null && IsValidTenant(config.TenantId) ? config.TenantId : -1;
    }

    /// <summary>单一租户解析入口：优先 X-App-Id（OAuth 配置租户），其次 X-Tenant/Query/Cookie，返回结构化结果</summary>
    /// <param name="context">HTTP上下文</param>
    /// <returns>租户解析结果</returns>
    public static TenantResolution ResolveTenant(this HttpContext context)
    {
        var req = context?.Request;
        if (req == null) return default;

        var appId = req.Headers["X-App-Id"] + "";
        if (!appId.IsNullOrEmpty())
        {
            var tid = ResolveTenantByAppId(appId);
            if (tid >= 0) return new TenantResolution { HasIdentifier = true, TenantId = tid };

            // 应用已配置但未设租户、或应用未注册时，回退到 X-Tenant/Query/Cookie。
            // 兼容 9/16 影子期行为，也避免同一请求携带有效 X-Tenant 仍被 X-App-Id 判为无效而 403。
            var fallback = context.GetTenantId();
            if (fallback >= 0) return new TenantResolution { HasIdentifier = true, TenantId = fallback };

            return new TenantResolution { HasIdentifier = true, TenantId = tid };
        }

        var id = context.GetTenantId();
        return new TenantResolution { HasIdentifier = id >= 0, TenantId = id };
    }

    /// <summary>确保用户已绑定到当前租户。账密登录与微信小程序/APP 登录共用。
    /// 优先已建立的租户上下文，其次 X-App-Id，再次 X-Tenant/Query/Cookie。
    /// 仅「没有任何启用绑定」的用户才自动补建；已属于其它租户的不自动加入。
    /// 租户角色用 <see cref="ResolveTenantRole"/>（如「普通用户-租户名」），不用用户自己的全局默认角色</summary>
    /// <param name="httpContext">HTTP上下文</param>
    /// <param name="user">当前用户</param>
    /// <param name="ip">客户端IP</param>
    /// <returns>租户用户绑定记录，无需绑定时返回null</returns>
    public static TenantUser EnsureTenantUser(this HttpContext httpContext, IManageUser user, String ip)
    {
        var userId = user?.Id ?? 0;
        var tenantId = httpContext.ResolveTenantForLogin();
        if (tenantId <= 0 || userId <= 0) return null;

        var tenantUser = TenantUser.FindByTenantIdAndUserId(tenantId, userId);
        if (tenantUser != null)
        {
            if (tenantUser.Enable && tenantUser.RoleId <= 0 && tenantUser.RoleIds.IsNullOrEmpty())
            {
                tenantUser.RoleId = ResolveTenantRole(tenantId);
                tenantUser.Update();
            }
            return tenantUser;
        }

        // 按手机号/邮箱认领待加入记录：租户管理员添加成员时用户可能还没注册，
        // 登录/注册后按标识把关系补全，避免用户必须知道邀请链接
        if (user is User userEntity)
        {
            var mail = TenantJoinHelper.Normalize(userEntity.Mail);
            if (mail != null && TenantJoinHelper.IsEmail(mail))
            {
                var pending = TenantJoinHelper.FindPending(tenantId, mail);
                if (pending != null) return pending;
            }
            var mobile = TenantJoinHelper.Normalize(userEntity.Mobile);
            if (mobile != null && !TenantJoinHelper.IsEmail(mobile))
            {
                var pending = TenantJoinHelper.FindPending(tenantId, mobile);
                if (pending != null) return pending;
            }
        }

        if (TenantUser.FindAllByUserId(userId).Any(e => e.Enable))
        {
            XTrace.WriteLine(L.TLog("[TenantBind] user [{0}] already has a valid tenant, refuse to auto-bind to tenant [{1}]", userId, tenantId));
            return null;
        }

        tenantUser = new TenantUser
        {
            TenantId = tenantId,
            UserId = userId,
            RoleId = ResolveTenantRole(tenantId),
            Enable = true,
            CreateIP = ip,
            CreateTime = DateTime.Now,
        };
        tenantUser.Insert();

        XTrace.WriteLine(L.TLog("[{0}] user auto-bound to tenant [{1}]", userId, tenantId));
        LogProvider.Provider.WriteLog(typeof(TenantUser), L.TLog("Auto bind"), true, L.TLog("User [{0}] auto-bound to tenant [{1}]", userId, tenantId), userId, userId + "", ip);
        return tenantUser;
    }

    /// <summary>解析登录/绑定租户：优先已建立的租户上下文，其次单一解析入口（X-App-Id / X-Tenant/Query/Cookie）。返回 -1 表示未解析到有效租户</summary>
    /// <param name="context">HTTP上下文</param>
    /// <returns>租户Id，未解析到返回 -1</returns>
    public static Int32 ResolveTenantForLogin(this HttpContext context)
    {
        if (context == null) return -1;

        // 已建立的租户上下文优先
        if (TenantContext.Current.GetTenantMode() == TenantMode.Tenant) return TenantContext.CurrentId;

        return context.ResolveTenant().TenantId;
    }

    /// <summary>校验租户Id是否存在且启用。0（管理后台）视为无效租户；未开启多租户时仅要求大于0</summary>
    /// <param name="tenantId">租户Id</param>
    /// <returns>有效返回true</returns>
    private static Boolean IsValidTenant(Int32 tenantId)
    {
        if (tenantId <= 0) return false;
        if (!CubeSetting.Current.EnableTenant) return true;

        var t = Tenant.FindById(tenantId);
        return t != null && t.Enable;
    }

    /// <summary>获取租户上下文模式（用枚举消灭 0/null 魔法数字，P1-5）</summary>
    /// <param name="tc">租户上下文</param>
    /// <returns>租户模式</returns>
    public static TenantMode GetTenantMode(this TenantContext tc)
        => tc == null ? TenantMode.None : tc.TenantId > 0 ? TenantMode.Tenant : tc.TenantId == 0 ? TenantMode.AdminBackend : TenantMode.None;

    /// <summary>获取租户Id对应模式。&gt;0=租户，0=管理后台，负=未提供</summary>
    /// <param name="tenantId">租户Id</param>
    /// <returns>租户模式</returns>
    public static TenantMode GetTenantMode(this Int32 tenantId)
        => tenantId > 0 ? TenantMode.Tenant : tenantId == 0 ? TenantMode.AdminBackend : TenantMode.None;

    private static Int32 _checkRole;
    /// <summary>检查并添加租户管理员角色</summary>
    private static void CheckTenantRole()
    {
        if (_checkRole > 0 || Interlocked.CompareExchange(ref _checkRole, 1, 0) != 0) return;

        var role = Role.FindByName("租户管理员");
        if (role == null)
        {
            role = new Role
            {
                Name = "租户管理员",
                Enable = true,
            };
            role.Insert();
        }
    }

    /// <summary>设置租户</summary>
    /// <remarks>
    /// 租户上下文的唯一设置者是 DataScopeMiddleware。本方法仅供请求内需要临时切换租户的场景
    /// （登录后选定租户、SSO 指定租户、鉴权确认成员关系），调用方用完必须还原，避免 AsyncLocal 泄漏。
    /// </remarks>
    /// <param name="context"></param>
    /// <param name="tenantId"></param>
    public static void SetTenant(this HttpContext context, Int32 tenantId)
    {
        DefaultSpan.Current?.AppendTag($"SetTenant: {tenantId}");

        TenantContext.Current = new TenantContext { TenantId = tenantId };
        //ManageProvider.Provider.Tenant = Tenant.FindById(tenantId);
    }

    /// <summary>解析租户用户角色：显式指定角色优先；否则取租户默认角色（全局默认角色-租户名，如"普通用户-某某租户"），
    /// 与注册逻辑同口径，避免租户成员无角色。多租户下各租户拥有独立默认角色，互不混淆</summary>
    /// <param name="tenantId">租户编号</param>
    /// <param name="roleId">显式指定角色编号，0表示未指定</param>
    /// <returns>角色编号</returns>
    public static Int32 ResolveTenantRole(Int32 tenantId, Int32 roleId = 0)
    {
        if (roleId > 0) return roleId;

        var set = CubeSetting.Current;
        var name = set.DefaultRole;
        var tenant = Tenant.FindById(tenantId);
        if (tenant != null && !tenant.Name.IsNullOrEmpty()) name += $"-{tenant.Name}";

        return Role.GetOrAdd(name).Id;
    }

    /// <summary>解析注册租户。优先X-App-Id（参考SSO登录按AppId查找OAuth配置取租户），其次X-Tenant（租户编码，与GetTenantId语义一致）。
    /// 多租户开启时注册必须携带有效租户信息，否则返回错误拒绝注册。未开启多租户不解析</summary>
    /// <param name="context">HTTP上下文</param>
    /// <returns>错误信息，null表示成功</returns>
    public static String ResolveRegisterTenant(this HttpContext context)
    {
        var req = context?.Request;
        if (req == null) return null;

        var set = CubeSetting.Current;

        // 未开启多租户时不解析租户，保持原有注册逻辑，不设置租户上下文
        if (!set.EnableTenant) return null;

        // 方式1：X-App-Id，参考SSO登录逻辑，按AppId查找OAuth配置，取配置所属租户
        var appId = req.Headers["X-App-Id"] + "";
        if (!appId.IsNullOrEmpty())
        {
            var config = OAuthConfig.FindByAppId(appId);
            if (config == null)
                return L.T("Application {0} is not configured", nameof(OAuthConfig.AppId));

            // 应用已配置但租户未设置：拒绝注册，须先为应用设置租户
            if (config.TenantId <= 0)
                return L.T("Tenant [{0}] is not configured for application [{1}]; cannot register.", config.Id, appId);

            // 校验配置所属租户有效
            var tenant = Tenant.FindById(config.TenantId);
            if (tenant == null || !tenant.Enable)
                return L.T("Tenant [{0}] does not exist or is disabled.", config.TenantId);

            context.SetTenant(config.TenantId);
            return null;
        }

        // 方式2：X-Tenant 租户编码（Code），与GetTenantId语义一致，内部已校验存在且启用
        var tenantStr = req.Headers["X-Tenant"] + "";
        if (!tenantStr.IsNullOrEmpty())
        {
            var tenantId = ResolveTenantByCode(tenantStr);
            if (tenantId < 0)
                return L.T("Tenant [{0}] does not exist or is disabled.", tenantStr);

            context.SetTenant(tenantId);
            return null;
        }

        // 方式3：回退到已建立的租户上下文（Cookie/中间件）。兼容 MVC 表单注册等无法携带自定义请求头的场景，
        // 此时租户已由 GetTenantId（Cookie）解析并校验过有效性，直接沿用
        if (TenantContext.Current.GetTenantMode() == TenantMode.Tenant) return null;

        // 注册必须携带租户信息，否则拒绝注册
        return L.T("In multi-tenant mode, registration must include X-App-Id or X-Tenant.");
    }

    /// <summary>从当前请求的 JWT 中提取 jti（UserToken.Id），用于多设备模式精确吊销</summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>UserToken.Id，未找到返回 0</returns>
    public static Int32 GetJti(this HttpContext context)
    {
        var token = context.LoadToken();
        if (token.IsNullOrEmpty()) return 0;

        try
        {
            var set = CubeSetting.Current;
            var ss = set.JwtSecret.Split(':');

            var jwt = new JwtBuilder
            {
                Algorithm = ss[0],
                Secret = ss[1],
            };

            if (jwt.TryDecode(token, out _) && !jwt.Id.IsNullOrEmpty())
                return jwt.Id.ToInt();
        }
        catch
        {
            // 解码失败不影响主流程
        }

        return 0;
    }

    /// <summary>生成令牌</summary>
    /// <returns></returns>
    public static JwtBuilder GetJwt()
    {
        var set = CubeSetting.Current;

        // 生成令牌
        var ss = set.JwtSecret?.Split(':');
        if (ss == null || ss.Length < 2) throw new InvalidOperationException(L.T("JWT algorithm and secret are not configured."));

        var jwt = new JwtBuilder
        {
            Algorithm = ss[0],
            Secret = ss[1],
        };

        return jwt;
    }

    #region 用户Cookie
    /// <summary>从上下文加载令牌</summary>
    /// <param name="context">Http上下文，兼容NetCore</param>
    /// <returns></returns>
    public static String LoadToken(this HttpContext context) => context.LoadToken(out _);

    /// <summary>从上下文加载令牌，并返回令牌来源</summary>
    /// <param name="context">Http上下文，兼容NetCore</param>
    /// <param name="source">令牌来源：Header/X-Token/Query/Cookie</param>
    /// <returns></returns>
    public static String LoadToken(this HttpContext context, out String source)
    {
        //using var span = DefaultTracer.Instance?.NewSpan(nameof(LoadToken));

        source = null;
        var req = context?.Request;
        var token = "";

        // 尝试从头部获取token
        if (!IsJwtToken(token))
        {
            token = req?.Headers[HeaderNames.Authorization].ToString().TrimPrefix("Bearer ");
            if (IsJwtToken(token)) source = "Header";
        }
        if (!IsJwtToken(token))
        {
            token = req?.Headers["X-Token"].ToString().TrimPrefix("Bearer ");
            if (IsJwtToken(token)) source = "X-Token";
        }

        // 尝试从url中获取token
        if (!IsJwtToken(token))
        {
            token = req?.Query["token"];
            if (IsJwtToken(token)) source = "Query";
        }
        if (!IsJwtToken(token))
        {
            token = req?.Query["jwtToken"];
            if (IsJwtToken(token)) source = "Query";
        }

        // 尝试从Cookie获取token
        if (CubeSetting.Current.TokenCookie)
        {
            var key = $"token-{SysConfig.Current.Name}";
            if (!IsJwtToken(token))
            {
                token = req?.Cookies[key];
                if (IsJwtToken(token)) source = "Cookie";
            }
        }

        if (!IsJwtToken(token))
        {
            source = null;
            return null;
        }

        return token;
    }

    /// <summary>判断字符串是否三段式 JWT</summary>
    /// <param name="token"></param>
    /// <returns></returns>
    private static Boolean IsJwtToken(String token) => !token.IsNullOrEmpty() && token.Split('.').Length == 3;

    /// <summary>给用户颁发令牌</summary>
    /// <param name="context"></param>
    /// <param name="user"></param>
    /// <param name="expire"></param>
    /// <returns></returns>
    public static String IssueToken(this HttpContext context, IManageUser user, TimeSpan expire)
    {
        var token = context.Items["jwtToken"] as String;
        if (!token.IsNullOrEmpty()) return token;

        if (user != null)
        {
            // 令牌有效期，默认2小时
            var exp = DateTime.Now.Add(expire.TotalSeconds > 0 ? expire : TimeSpan.FromHours(2));
            var jwt = GetJwt();
            jwt.Subject = user.Name;
            jwt.Expire = exp;

            token = jwt.Encode(null);
        }

        context.Items["jwtToken"] = token;

        return token;
    }

    /// <summary>统一登录令牌颁发。创建 UserToken 记录并嵌入 JWT 的 jti，所有认证路径（密码/验证码/SSO/MFA）均走此方法</summary>
    /// <remarks>
    /// 流程：① CreateRefreshToken → ② UserToken.Insert（获取自增 Id）→ ③ JWT { sub, jti=ut.Id, exp }
    /// accessToken(jti) 与 refreshToken(Token字段) 共用同一条 UserToken 记录，Enable=false 时同时失效。
    /// </remarks>
    /// <param name="context">HTTP 上下文</param>
    /// <param name="user">登录用户</param>
    /// <param name="expire">accessToken 有效期（秒）</param>
    /// <returns>令牌模型</returns>
    public static TokenModel IssueLoginToken(this HttpContext context, IManageUser user, TimeSpan expire)
    {
        // 幂等：同一请求内已颁发过登录令牌时直接复用，避免重复插入 UserToken 产生孤儿记录（P2-10）
        var existingAccess = context.Items["jwtToken"] as String;
        var existingRefresh = context.Items["refreshToken"] as String;
        if (!existingAccess.IsNullOrEmpty() && !existingRefresh.IsNullOrEmpty())
            return new TokenModel { AccessToken = existingAccess, RefreshToken = existingRefresh, ExpireIn = expire.TotalSeconds.ToInt() };

        // 1. 创建刷新令牌（纯字符串，尚未入库）并插入 UserToken 记录（获取自增 Id）
        String refreshToken = null;
        UserToken ut = null;
        if (user != null)
        {
            refreshToken = CreateRefreshToken(user, DateTime.Now.AddDays(7));
            ut = new UserToken
            {
                Token = refreshToken,
                UserId = user.Id,
                Enable = true,
                Expire = DateTime.Now.AddDays(7),
                CreateIP = context.GetUserHost(),
            };
            ut.Insert();
        }

        // 3. 再颁发 JWT，jti = UserToken.Id
        String accessToken = null;
        if (user != null)
        {
            var exp = DateTime.Now.Add(expire.TotalSeconds > 0 ? expire : TimeSpan.FromHours(2));
            var jwt = GetJwt();
            jwt.Subject = user.Name;
            jwt.Expire = exp;
            if (ut != null) jwt.Id = ut.Id.ToString();
            accessToken = jwt.Encode(null);
        }
        context.Items["jwtToken"] = accessToken;
        context.Items["refreshToken"] = refreshToken;

        return new TokenModel
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpireIn = expire.TotalSeconds.ToInt()
        };
    }

    // IssueTokenAndRefreshToken 已迁移至 IssueLoginToken，旧名不再保留

    /// <summary>从请求头中获取令牌</summary>
    /// <param name="context">HTTP 上下文</param>
    /// <param name="queryToken">查询串中的令牌（已弃用，仅作兼容）</param>
    /// <returns>解析出的令牌</returns>
    /// <remarks>
    /// 优先读取 <c>Authorization: Bearer</c>；仅当头缺失时才回退到查询串，并输出 Warning 头与日志。
    /// 查询串令牌会进入访问日志、代理日志、Referer 与浏览器历史，OAuth 2.0 Security BCP 明确不建议。
    /// </remarks>
    public static String ResolveAccessToken(this HttpContext context, String queryToken)
    {
        var header = (context.Request.Headers["Authorization"] + "").TrimPrefix("Bearer ").Trim();
        if (!header.IsNullOrEmpty()) return header;

        if (!queryToken.IsNullOrEmpty())
        {
            context.Response.Headers["Warning"] = "299 - \"access_token in query string is deprecated; use Authorization: Bearer\"";
            XTrace.WriteLine($"Deprecated access_token in query string: {context.Request.Path}");
        }

        return queryToken;
    }

    /// <summary>刷新令牌</summary>
    /// <remarks>
    /// 安全要求：刷新令牌必须属于请求用户本人，且用户处于启用状态、令牌记录未被吊销且未过期。
    /// 任一条件不满足均视为令牌泄漏或跨账号接管尝试，统一按登出（CubeCode.LogOff）拒绝，不颁发新令牌。
    /// </remarks>
    /// <param name="context">HTTP 上下文</param>
    /// <param name="user">按请求用户名解析出的用户</param>
    /// <param name="refresh_token">刷新令牌</param>
    /// <returns>新的访问令牌与刷新令牌</returns>
    /// <exception cref="ApiException">令牌无效、已吊销、已过期，或与请求用户不匹配</exception>
    public static IToken RefreshToken(this HttpContext context, IManageUser user, String refresh_token)
    {
        var set = CubeSetting.Current;
        var result = DecodeRefreshToken(refresh_token, out var username, out _);
        if (!result) throw new ApiException(CubeCode.LogOff.ToInt(), L.T("Failed to refresh the token: {0}", refresh_token));

        // 令牌内用户名必须与请求用户一致，防止用自己的刷新令牌 + 他人用户名换取他人访问令牌（账号接管）。
        // 不区分具体原因，统一使用同一文案，避免泄露账号/令牌状态
        if (user == null || !user.Name.EqualIgnoreCase(username))
            throw new ApiException(CubeCode.LogOff.ToInt(), L.T("refresh_token has expired; please sign in again."));

        // 用户必须启用
        if (!user.Enable) throw new ApiException(CubeCode.LogOff.ToInt(), L.T("User is disabled."));

        // 刷新令牌必须仍然有效：存在、未吊销、未过期，否则视为重放
        var oldUt = UserToken.FindByToken(refresh_token);
        if (oldUt == null || !oldUt.Enable || oldUt.Expire <= DateTime.Now)
            throw new ApiException(CubeCode.LogOff.ToInt(), L.T("refresh_token has expired; please sign in again."));

        // 吊销旧令牌，实现令牌旋转
        oldUt.Enable = false;
        oldUt.Update();

        return context.IssueLoginToken(user, TimeSpan.FromSeconds(set.TokenExpire));
    }

    /// <summary>创建刷新令牌</summary>
    /// <param name="user"></param>
    /// <param name="expire"></param>
    /// <returns></returns>
    private static String CreateRefreshToken(IManageUser user, DateTime expire)
    {
        var tokenProverder = new TokenProvider();
        var r = tokenProverder.ReadKey("refresh.prvkey", true);
        return tokenProverder.Encode(user.Name, expire);
    }

    /// <summary></summary>
    /// <param name="token"></param>
    /// <param name="username"></param>
    /// <param name="expire"></param>
    /// <returns></returns>
    private static Boolean DecodeRefreshToken(String token, out String username, out DateTime expire)
    {
        var tokenProverder = new TokenProvider();
        _ = tokenProverder.ReadKey("refresh.pubkey");
        return tokenProverder.TryDecode(token, out username, out expire);
    }

    /// <summary>验证令牌是否有效，同时校验 UserToken 未被吊销</summary>
    /// <param name="access_token"></param>
    /// <param name="manageProvider"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException"></exception>
    public static IManageUser Auth(String access_token, IManageProvider manageProvider)
    {
        if (access_token.IsNullOrEmpty()) throw new ArgumentNullException(nameof(access_token));

        var username = Decode(access_token, out var jwt);
        // 通过 jti 检查 UserToken 是否已被吊销
        if (jwt != null && !jwt.Id.IsNullOrEmpty())
        {
            var utId = jwt.Id.ToInt();
            if (utId > 0)
            {
                var ut = UserToken.FindByIdNoCache(utId);
                if (ut == null || !ut.Enable)
                {
                    XTrace.WriteLine(L.TLog("UserToken revoked: {0}", utId));
                    return null;
                }
            }
        }

        // 设置登录用户
        var user = manageProvider.FindByName(username);
        if (user == null) XTrace.WriteLine(L.TLog("User not found: {0}", username));

        return user;
    }

    /// <summary>解码令牌</summary>
    /// <param name="token"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    private static String Decode(String token) => Decode(token, out _);

    /// <summary>解码令牌，同时返回 JwtBuilder 用于读取 jti 等声明</summary>
    /// <param name="token">JWT 字符串</param>
    /// <param name="jwt">解码后的 JWT 构建器</param>
    /// <returns>令牌主体（Subject）</returns>
    /// <exception cref="Exception">令牌无效或格式错误</exception>
    private static String Decode(String token, out JwtBuilder jwt)
    {
        // 区分访问令牌和内部刷新令牌
        var ts = token.Split('.');
        if (ts.Length == 3)
        {
            // 从配置加载密钥
            var set = CubeSetting.Current;
            var ss = set.JwtSecret.Split(':');

            jwt = new JwtBuilder
            {
                Algorithm = ss[0],
                Secret = ss[1],
            };

            if (!jwt.TryDecode(token, out var msg))
            {
                XTrace.WriteLine(L.TLog("Invalid token: {0}", msg));
                throw new Exception(msg);
            }

            return jwt.Subject;
        }

        jwt = null;
        XTrace.WriteLine(L.TLog("Malformed token: {0}", token));
        throw new Exception(L.T("Invalid access token."));
    }

    /// <summary>保存用户信息到Cookie</summary>
    /// <remarks>
    /// 优先使用 context.Items["jwtToken"]（由 IssueLoginToken 设置），确保 Cookie 中的 JWT 也包含 jti。
    /// 若无则回退到 IssueToken（兼容旧调用方）。
    /// </remarks>
    /// <param name="provider">提供者</param>
    /// <param name="user">用户</param>
    /// <param name="expire">过期时间</param>
    /// <param name="context">Http上下文，兼容NetCore</param>
    public static void SaveCookie(this IManageProvider provider, IManageUser user, TimeSpan expire, HttpContext context)
    {
        var set = CubeSetting.Current;
        if (!set.TokenCookie) return;

        using var span = DefaultTracer.Instance?.NewSpan(nameof(SaveCookie), new { user?.Name, expire });

        var res = context?.Response;
        if (res == null) return;

        //var set = CubeSetting.Current;
        var option = new CookieOptions
        {
            SameSite = SameSiteMode.Unspecified,
        };
        // https时，SameSite使用None，此时可以让cookie写入有最好的兼容性，跨域也可以读取
        if (context.Request.GetRawUrl().Scheme.EqualIgnoreCase("https"))
        {
            //if (!set.CookieDomain.IsNullOrEmpty()) option.Domain = set.CookieDomain;
            option.SameSite = SameSiteMode.None;
            option.Secure = true;
        }

        var token = "";
        if (user != null)
        {
            // 优先使用已有 JWT（由 IssueLoginToken 预先颁发，含 jti）
            token = context.Items["jwtToken"] as String;
            if (token.IsNullOrEmpty())
                token = context.IssueToken(user, expire);

            if (expire.TotalSeconds > 0) option.Expires = DateTimeOffset.Now.Add(expire);
        }
        else
        {
            option.Expires = DateTimeOffset.MinValue;
        }

        var key = $"token-{SysConfig.Current.Name}";
        res.Cookies.Append(key, token, option);
    }
    #endregion

    #region 租户Cookie
    /// <summary>改变选中的租户</summary>
    /// <param name="context"></param>
    /// <param name="tenantId">0管理后台场景，大于0租户场景</param>
    public static void SaveTenant(this HttpContext context, Int32 tenantId)
    {
        var res = context?.Response;
        if (res == null) return;

        DefaultSpan.Current?.AppendTag($"SaveTenant: {tenantId}");

        var option = new CookieOptions
        {
            // 统一 SameSite=Lax：Chrome 等浏览器会直接丢弃「SameSite=None 但非 Secure」的 Cookie，
            // 这样的 Cookie 永远写不进去，租户选择在下次请求时丢失。
            SameSite = SameSiteMode.Lax,
            // 租户Cookie仅服务端读取，禁止脚本访问，防止XSS改写租户
            HttpOnly = true,
        };
        // https时开启 Secure（Lax 下不强制），https 与非 https 均能写入
        if (context.Request.GetRawUrl().Scheme.EqualIgnoreCase("https")) option.Secure = true;

        if (tenantId < 0) option.Expires = DateTimeOffset.MinValue;

        var key = $"TenantId-{SysConfig.Current.Name}";
        res.Cookies.Append(key, tenantId + "", option);

        SetTenant(context, tenantId);
    }

    /// <summary>解析请求携带的租户编号</summary>
    /// <remarks>
    /// 顺序为 Cookie → X-Tenant → X-Tenant-Id → Query。
    /// Cookie 是用户在界面上显式点选的租户，优先级必须最高，否则前端随手注入的 X-Tenant
    /// （如其它应用配置的租户编码）会盖掉用户的选择，导致切回别的租户或管理后台永远不生效。
    /// </remarks>
    /// <param name="context"></param>
    /// <returns>租户编号；未携带返回 -1</returns>
    public static Int32 GetTenantId(this HttpContext context)
    {
        var req = context?.Request;
        if (req == null) return -1;

        // 用户显式选择优先。Cookie存的是数字Id
        var key = $"TenantId-{SysConfig.Current.Name}";
        var cookie = req.Cookies[key];
        if (!cookie.IsNullOrEmpty())
        {
            var tid = ResolveTenantById(cookie);
            if (tid.GetTenantMode() != TenantMode.None) return tid;
        }

        // X-Tenant 传租户编码（Code），兼容前后端分离/小程序等不稳定Cookie场景
        var tenant = req.Headers["X-Tenant"].ToString();
        if (!tenant.IsNullOrEmpty()) return ResolveTenantByCode(tenant);

        // X-Tenant-Id 传数字Id。已被 X-Tenant 取代，保留读取以兼容旧客户端
        var idStr = req.Headers["X-Tenant-Id"].ToString();
        if (!idStr.IsNullOrEmpty()) return ResolveTenantById(idStr);

        // QueryString兜底（一般用于调试/回调等），传数字Id
        idStr = req.Query["tenantId"].ToString();
        if (!idStr.IsNullOrEmpty()) return ResolveTenantById(idStr);

        return -1;
    }

    /// <summary>登录租户校验：请求显式声明租户标识且开启多租户时，校验登录用户是否属于该租户。
    /// 非成员返回错误信息（与用户名校验失败的文案一致，不泄露用户与租户的存在性）；校验通过返回 null。
    /// 在登录流程（自动绑定/令牌签发）之前调用，被拒登录不产生任何会话副作用</summary>
    /// <param name="context">HTTP上下文</param>
    /// <param name="username">登录用户名（用户名/邮箱/手机号）</param>
    /// <returns>错误信息；null 表示校验通过</returns>
    public static String ValidateLoginTenant(this HttpContext context, String username)
    {
        var req = context?.Request;
        if (req == null) return null;

        // 未开启多租户不校验
        var set = CubeSetting.Current;
        if (!set.EnableTenant) return null;

        // 统一走单一解析入口（X-App-Id → X-Tenant/Query/Cookie），与自动绑定/访问路径的租户解析语义一致
        var resolution = context.ResolveTenant();

        // 未解析到有效租户：完全未声明不校验；显式声明但无效（不存在/已禁用/应用未设租户）当作用户不存在，拒绝登录
        if (resolution.TenantId <= 0) return context.HasExplicitTenantHeader() ? LoginFailedMessage : null;

        var tenantId = resolution.TenantId;

        // 定位登录用户（用户名/邮箱/手机，与 UserService.LoginByPassword 一致）；查不到交由登录流程返回同样的错误
        var user = User.FindByName(username) ?? User.FindByMail(username) ?? User.FindByMobile(username);
        if (user == null) return null;

        // 用户不属于该租户，当作用户不存在
        if (!TenantAccessPolicy.IsMember(tenantId, user))
            return LoginFailedMessage;

        return null;
    }

    /// <summary>按租户编码（Code）解析租户。X-Tenant 头专用，避免纯数字编码被误判为Id；多租户开启时校验存在且启用，无效返回-1</summary>
    /// <param name="code">租户编码</param>
    /// <returns>租户Id，无效返回-1</returns>
    private static Int32 ResolveTenantByCode(String code)
    {
        if (code.IsNullOrEmpty()) return -1;
        code = code.Trim();

        var t = Tenant.FindByCode(code);
        if (t == null) return -1;

        // 多租户开启时，校验租户启用
        if (CubeSetting.Current.EnableTenant && !t.Enable) return -1;
        return t.Id;
    }

    /// <summary>按数字Id解析租户。Query/Cookie 专用；0表示管理后台；多租户开启时校验存在且启用，无效返回-1</summary>
    /// <param name="idStr">租户数字Id</param>
    /// <returns>租户Id，无效返回-1；0表示管理后台</returns>
    private static Int32 ResolveTenantById(String idStr)
    {
        if (idStr.IsNullOrEmpty()) return -1;

        // 允许传 0（管理后台）
        var id = idStr.ToInt(-1);
        if (id == 0) return 0;
        if (id < 0) return -1;

        // 多租户开启时，校验租户存在且启用，防止伪造租户Id绕过数据隔离
        if (CubeSetting.Current.EnableTenant)
        {
            var t = Tenant.FindById(id);
            if (t == null || !t.Enable) return -1;
        }
        return id;
    }
    #endregion

    /// <summary>
    /// 添加管理提供者
    /// </summary>
    /// <param name="service"></param>
    public static void AddManageProvider(this IServiceCollection service)
    {
        service.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        service.TryAddSingleton<IManageProvider, ManageProvider2>();
    }

    /// <summary>
    /// 使用管理提供者
    /// </summary>
    /// <param name="app"></param>
    public static void UseManagerProvider(this IApplicationBuilder app)
    {
        XTrace.WriteLine(L.TLog("Initialize ManageProvider"));

        var provider = app.ApplicationServices;
        ManageProvider.Provider = ModelExtension.GetService<IManageProvider>(provider);

        //ManageProvider2.EndpointRoute = (IEndpointRouteBuilder)app.Properties["__EndpointRouteBuilder"];
        ManageProvider2.Context = ModelExtension.GetService<IHttpContextAccessor>(provider);

        //// 初始化数据库
        ////_ = Role.Meta.Count;
        //EntityFactory.InitConnection("Membership");
        //EntityFactory.InitConnection("Log");
        //EntityFactory.InitConnection("Cube");
    }
}

/// <summary>租户模式。用枚举表达 0/null/&gt;0 三态，避免魔法数字（P1-5）</summary>
public enum TenantMode
{
    /// <summary>未设置/未启用租户上下文</summary>
    None = 0,

    /// <summary>管理后台（租户0，不过滤数据）</summary>
    AdminBackend = 1,

    /// <summary>租户模式（TenantId&gt;0）</summary>
    Tenant = 2,
}

/// <summary>多租户查询策略</summary>
public enum TenantQueryPolicies
{
    /// <summary>无租户上下文返回空集（fail-closed，默认）</summary>
    DenyWithEmpty = 0,

    /// <summary>无租户上下文显式抛错，适合对外 API</summary>
    ThrowOnMissingTenant = 1,
}

/// <summary>租户成员加入方式。按手机号或邮箱添加成员时，如何处理系统中不存在的用户</summary>
public enum TenantJoinModes
{
    /// <summary>只能拉取已有用户。手机号/邮箱不存在时直接报错，最安全</summary>
    ExistingOnly = 1,

    /// <summary>不存在的用户直接在用户表建号，登录名为手机号/邮箱，随机密码且强制改密</summary>
    AutoCreate = 2,

    /// <summary>只能拉取已有用户，但需要对方登录时确认同意，超时自动失效</summary>
    Consent = 3,
}

/// <summary>租户解析结果。单一解析入口的返回值（P1 结果对象）</summary>
public readonly struct TenantResolution
{
    /// <summary>是否携带租户标识（无论有效与否）</summary>
    public Boolean HasIdentifier { get; init; }

    /// <summary>解析到的租户Id。&gt;0=租户，0=管理后台，-1=未解析到有效租户</summary>
    public Int32 TenantId { get; init; }

    /// <summary>租户模式</summary>
    public TenantMode Mode => TenantId.GetTenantMode();

    /// <summary>是否解析到有效租户（含管理后台 0）</summary>
    public Boolean IsValid => TenantId >= 0;
}

/// <summary>租户上下文（DI scoped）。封装静态 AsyncLocal，供 ASP.NET 组件读取；XCode 层由中间件同步 AsyncLocal 后读取（P2-6）</summary>
public interface ITenantContext
{
    /// <summary>租户模式</summary>
    TenantMode Mode { get; }

    /// <summary>租户Id。0=管理后台，&gt;0=租户</summary>
    Int32 TenantId { get; }

    /// <summary>租户</summary>
    ITenant Tenant { get; }
}

/// <summary>租户上下文实现。包装静态 <see cref="TenantContext"/>，后续逐步把 ASP.NET 读站点迁移到 DI（P2-6）</summary>
public class TenantContextService : ITenantContext
{
    /// <summary>租户模式</summary>
    public TenantMode Mode => TenantContext.Current.GetTenantMode();

    /// <summary>租户Id</summary>
    public Int32 TenantId => TenantContext.CurrentId;

    /// <summary>租户</summary>
    public ITenant Tenant => TenantContext.Current?.Tenant;
}

/// <summary>租户成员授权统一授权点（三段式之③"成员授权"，方案§4.2）。管理后台（0）对所有已登录用户开放；进入具体租户须有有效 TenantUser 绑定。
/// 认证层 ValidateTenant 与（未来的）授权过滤器共用此唯一逻辑，语义只有一份</summary>
public static class TenantAccessPolicy
{
    /// <summary>校验用户是否属于指定租户。管理后台（tenantId=0）对所有已登录用户开放，具体租户须有有效 TenantUser 绑定（系统管理员豁免）</summary>
    /// <param name="tenantId">租户Id（&gt;0 为租户；0 为管理后台，所有已登录用户可进）</param>
    /// <param name="user">已认证用户</param>
    /// <returns>属于该租户返回true</returns>
    public static Boolean IsMember(Int32 tenantId, IManageUser user)
    {
        if (user == null) return false;
        // 系统管理员豁免：可进管理后台（tenantId=0）及任意租户
        if (user is IUser u && u.Roles.Any(e => e.IsSystem)) return true;
        // 管理后台对所有已登录用户开放：非系统管理员进入后只看到自身权限允许的个人资料、日志等页面
        if (tenantId <= 0) return true;

        // 目标租户可能与当前上下文不同（如切换租户），显式放开租户过滤，保证能读到用户在所有租户下的绑定
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        var tu = TenantUser.FindByTenantIdAndUserId(tenantId, user.Id);

        return tu != null && tu.Enable;
    }
}

