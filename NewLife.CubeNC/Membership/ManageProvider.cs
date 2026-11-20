using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Web;
using NewLife.Log;
using NewLife.Model;
using NewLife.Serialization;
using XCode.Membership;

namespace NewLife.Cube;

/// <inheritdoc />
public class ManageProvider2 : ManageProvider
{
    #region 静态实例
    internal static IHttpContextAccessor Context;

    /// <summary>
    /// 节点路由
    /// </summary>
    public static IEndpointRouteBuilder EndpointRoute { get; set; }
    #endregion

    #region 属性
    /// <summary>保存于Session的凭证</summary>
    public String SessionKey { get; set; } = "Admin";
    #endregion

    #region IManageProvider 接口
    /// <summary>获取当前用户</summary>
    /// <param name="context"></param>
    /// <returns></returns>
    public override IManageUser GetCurrent(IServiceProvider context = null)
    {
        var ctx = (ModelExtension.GetService<IHttpContextAccessor>(context) ?? Context)?.HttpContext;
        if (ctx == null) return null;

        try
        {
            if (ctx.Items["CurrentUser"] is IManageUser user) return user;

            var session = ctx.Items["Session"] as IDictionary<String, Object>;

            user = session?[SessionKey] as IManageUser;
            ctx.Items["CurrentUser"] = user;

            return user;
        }
        catch (InvalidOperationException ex)
        {
            // 这里捕获一下，防止初始化应用中session还没初始化好报的异常
            // 这里有个问题就是这里的ctx会有两个不同的值
            XTrace.WriteException(ex);
            return null;
        }
    }

    /// <summary>设置当前用户</summary>
    /// <param name="user"></param>
    /// <param name="context"></param>
    public override void SetCurrent(IManageUser user, IServiceProvider context = null)
    {
        var ctx = (ModelExtension.GetService<IHttpContextAccessor>(context) ?? Context)
            ?.HttpContext;
        if (ctx == null) return;

        ctx.Items["CurrentUser"] = user;

        var session = ctx.Items["Session"] as IDictionary<String, Object>;
        if (session == null) return;

        var key = SessionKey;
        // 特殊处理注销
        if (user == null)
        {
            session.Remove(key);
            session.Remove("userId");
        }
        else
        {
            session[key] = user;
            session["userId"] = user.Id;
        }
    }

    /// <summary>登录</summary>
    /// <param name="name"></param>
    /// <param name="password"></param>
    /// <param name="remember">是否记住密码</param>
    /// <returns></returns>
    public override IManageUser Login(String name, String password, Boolean remember)
    {
        IManageUser user = null;

        // OAuth密码模式登录
        var oauths = OAuthConfig.GetValids(TenantContext.CurrentId, GrantTypes.Password);
        if (oauths.Count > 0)
            user = LoginByOAuth(oauths[0], name, password);
        else
            user = base.Login(name, password, remember);

        user = CheckAgent(user) as User;
        Current = user;

        // 过期时间
        var set = CubeSetting.Current;
        var expire = TimeSpan.FromMinutes(0);
        if (remember && user != null)
        {
            expire = TimeSpan.FromDays(365);
        }
        else
        {
            if (set.SessionTimeout > 0)
                expire = TimeSpan.FromSeconds(set.SessionTimeout);
        }

        var context = Context?.HttpContext;
        if (context != null && user != null)
        {
            // 单设备模式：新登录踢掉旧设备，必须在颁发新令牌之前执行，否则会连带吊销刚签发的会话
            if (!set.EnableMultiDeviceLogin) UserToken.RevokeByUser(user.Id);

            // 先颁发令牌（含 UserToken + JWT(jti)），JWT 缓存在 context.Items
            // 记住登录状态（Remember）：JWT 有效期与 Cookie 一致延长到 365 天，前端重开系统免登录
            var tokenExpire = remember ? TimeSpan.FromDays(365) : TimeSpan.FromSeconds(set.TokenExpire);
            context.IssueLoginToken(user, tokenExpire);
        }

        // 保存Cookie（优先取 Items 中带 jti 的 JWT）
        this.SaveCookie(user, expire, context);

        return user;
    }

    private SsoClient _client;
    private IManageUser LoginByOAuth(OAuthConfig oa, String username, String password)
    {
        // SSO 客户端按当前 OAuth 配置惰性创建。运行期配置变更或多租户各自配置时按需重建，避免沿用陈旧配置
        if (_client == null || _client.Server != oa.Server || _client.AppId != oa.AppId || _client.Secret != oa.Secret || _client.SecurityKey != oa.SecurityKey)
        {
            _client = new SsoClient
            {
                Server = oa.Server,
                AppId = oa.AppId,
                Secret = oa.Secret,
                SecurityKey = oa.SecurityKey,
            };
        }

        //var ti = _client.GetToken(username, password).Result;
        //var ui = _client.GetUser(ti.AccessToken).Result as User;
        var ui = _client.UserAuth(username, password).Result;

        var set = CubeSetting.Current;
        var log = LogProvider.Provider;

        // 仅验证登录，不要角色信息
        if (FindByName(username) is not User user)
        {
            if (!set.AutoRegister && !oa.AutoRegister)
            {
                log.WriteLog(typeof(User), L.TLog("SSO sign-in"), false, $"User [{username}] not found and auto-registration is off", 0, username);

                throw new XException($"User [{username}] not found and auto-registration is off");
            }

            user = new User
            {
                Code = ui["usercode"] as String,
                Name = username,
                DisplayName = ui["nickname"] as String,

                Enable = true,
                RegisterTime = DateTime.Now,
            };

            // 新注册用户采用魔方默认角色
            var defRole = oa.AutoRole;
            if (defRole.IsNullOrEmpty()) defRole = set.DefaultRole;
            user.RoleId = Role.GetOrAdd(defRole).Id;
        }

        if (!user.Enable) throw new XException(L.T("User [{0}] is disabled.", user));

        user.Logins++;
        user.LastLogin = DateTime.Now;
        user.Save();

        log.WriteLog(user.GetType(), L.TLog("OAuth sign-in"), true, $"User [{user}] signed in with [{username}] on [{_client.AppId}]" + Environment.NewLine + ui.ToJson());

        return user;
    }

    /// <summary>检查委托代理</summary>
    /// <param name="user"></param>
    /// <returns></returns>
    public IManageUser CheckAgent(IManageUser user)
    {
        if (user == null) return user;

        // 查找该用户是否有可用待立项，按照创建代理的先后顺序
        var list = PrincipalAgent.GetAllValidByAgentId(user.Id);
        if (list.Count == 0) return user;

        // 脏数据检查
        foreach (var item in list)
        {
            // 没有次数或者已过期，则禁用
            if (item.Enable && (item.Times == 0 || item.Expire.Year > 2000 && item.Expire < DateTime.Now))
            {
                item.Enable = false;
                item.Update();
            }
        }

        // 查找一个可用项
        var pa = list.FirstOrDefault(e => e.Enable);
        if (pa == null || pa.Principal == null) return user;

        var roles = pa.Principal?.Roles;
        if (roles != null && roles.Any(e => e.IsSystem))
        {
            pa.Enable = false;
            pa.Remark = "Security policy: impersonating a system administrator is not allowed";
            pa.Update();

            LogProvider.Provider.WriteLog(L.TLog("User"), L.TLog("Impersonate"), false, $"For security, [{pa.AgentName}] may not impersonate system administrator [{pa.PrincipalName}]", pa.AgentId, pa.AgentName);

            return user;
        }

        pa.Times--;
        if (pa.Times == 0) pa.Enable = false;
        pa.Update();

        LogProvider.Provider.WriteLog(L.TLog("User"), L.TLog("Delegate"), true, $"[{pa.AgentName}] delegated to use the identity of [{pa.PrincipalName}]", pa.PrincipalId, pa.PrincipalName);
        LogProvider.Provider.WriteLog(L.TLog("User"), L.TLog("Impersonate"), true, $"[{pa.AgentName}] is impersonating [{pa.PrincipalName}]", pa.AgentId, pa.AgentName);

        return pa.Principal as IManageUser;
    }

    /// <summary>注销</summary>
    public override void Logout()
    {
        var context = Context?.HttpContext;

        if (Current is User user)
        {
            OnlineService.ClearOnline(user);

            // 根据多设备配置决定吊销范围
            var set = CubeSetting.Current;
            if (set.EnableMultiDeviceLogin)
            {
                // 多设备模式：从请求 JWT 的 jti 精确定位当前令牌，不牵连其他设备
                var tokenId = context?.GetJti() ?? 0;
                if (tokenId > 0)
                    UserToken.RevokeByTokenId(tokenId);
            }
            else
            {
                // 单设备模式：吊销该用户全部令牌
                UserToken.RevokeByUser(user.Id);
            }
        }

        // 注销时销毁所有Session
        var session = context?.Items["Session"] as IDictionary<String, Object>;
        session?.Clear();

        // 销毁Cookie
        this.SaveCookie(null, TimeSpan.Zero, context);

        base.Logout();
    }
    #endregion
}
