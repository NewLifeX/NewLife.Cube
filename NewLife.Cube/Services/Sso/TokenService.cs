using System.Web;
using NewLife.Cube.Entity;
using NewLife.Log;
using NewLife.Security;
using NewLife.Serialization;
using NewLife.Web;
using XCode;
using XCode.Membership;
using ILog = NewLife.Log.ILog;
using IManageUser = NewLife.Model.IManageUser;

namespace NewLife.Cube.Services.Sso;

/// <summary>令牌服务实现</summary>
/// <remarks>
/// 承载 OAuth 2.0 服务端的令牌全生命周期：颁发、解码、刷新、吊销。
/// 支持三种令牌模式：JWT（三段式 xxx.yyy.zzz）、内部刷新令牌（TokenProvider 编码）、AppLog Code 换令牌。
/// JWT 密钥优先级：应用独立密钥 app.Secret（HS256）> 全局配置 CubeSetting.JwtSecret。
/// 外部可通过注册 <see cref="ITokenCustomizer"/> 向 JWT Payload 追加自定义字段。
/// </remarks>
public class TokenService : ITokenService
{
    #region 属性
    /// <summary>应用验证服务</summary>
    public IOAuthAppService AppService { get; set; }

    /// <summary>用户管理提供者</summary>
    public IManageProvider Provider { get; set; }

    /// <summary>性能追踪器</summary>
    public ITracer Tracer { get; set; }

    /// <summary>日志</summary>
    public ILog Log { get; set; }

    /// <summary>令牌定制扩展点</summary>
    public IEnumerable<ITokenCustomizer> TokenCustomizers { get; set; }

    /// <summary>外部认证扩展点。由宿主经 SsoController 注入自定义实现；为空时回退静态 ExternalAuthHelper（ExternalAuthUrl）</summary>
    public IExternalAuthService ExternalAuth { get; set; }
    #endregion

    #region 构造
    /// <summary>实例化</summary>
    public TokenService()
    {
        Provider = ManageProvider.Provider;
    }
    #endregion

    #region 令牌创建与解码
    /// <summary>创建令牌</summary>
    /// <param name="app">目标应用。用于读取独立有效期和独立密钥；为 null 时退回全局配置</param>
    /// <param name="name">令牌主体（Subject），通常是用户名</param>
    /// <param name="payload">附加载荷对象，序列化后合并到 JWT Claims；可为 null</param>
    /// <param name="refreshName">刷新令牌编码名称，通常为 "clientId#userName" 格式</param>
    /// <returns>包含 AccessToken、RefreshToken 和有效秒数的令牌模型</returns>
    public virtual TokenModel CreateToken(App app, String name, Object payload, String refreshName)
    {
        var prv = AppService.GetProvider();

        // 计算有效期，优先应用指定有效期，再使用全局有效期
        var expire = 0;
        if (app != null) expire = app.TokenExpire;

        var set = CubeSetting.Current;
        if (expire <= 0) expire = set.TokenExpire;
        var exp = DateTime.Now.AddSeconds(expire);

        // 颁发JWT令牌，优先应用密钥HS256，同时也是子应用请求sso的密钥。再使用全局密钥
        // app 可能为 null（退回全局配置），因此 Secret/Audience 使用空条件访问
        var jwt = new JwtBuilder
        {
            Algorithm = "HS256",
            Secret = app?.Secret,

            Subject = name,
            Expire = exp,
            //Issuer = Environment.MachineName,
            Audience = app?.Name,
        };
        if (jwt.Secret.IsNullOrEmpty())
        {
            var ss = set.JwtSecret.Split(':');
            if (ss.Length != 2) throw new ArgumentException(L.T("Invalid JwtSecret [{0}]; expected format is 'algorithm:key'.", set.JwtSecret));
            jwt.Algorithm = ss[0];
            jwt.Secret = ss[1];
        }

        // 建立令牌
        var token = new TokenModel
        {
            AccessToken = jwt.Encode(payload),
            RefreshToken = prv.Encode(refreshName, exp),
            ExpireIn = expire
        };

        // 调用令牌定制扩展点
        if (TokenCustomizers != null)
        {
            foreach (var customizer in TokenCustomizers)
            {
                customizer.CustomizeAsync(token, jwt, app, null).ConfigureAwait(false).GetAwaiter().GetResult();
            }
        }

        return token;
    }

    /// <summary>根据授权码获取令牌</summary>
    /// <remarks>授权码对应一条 AppLog 记录，自发放（GetResult）起 1 分钟内有效，只可使用一次（Action 会更新为 GetToken）</remarks>
    /// <param name="code">授权码，即 AppLog.Id 的字符串形式</param>
    /// <returns>包含 AccessToken、RefreshToken 和有效秒数的令牌模型</returns>
    public virtual TokenModel GetToken(String code)
    {
        var log = AppLog.FindById(code.ToLong());
        if (log == null) throw new ArgumentOutOfRangeException(nameof(code), L.T("Invalid code."));
        if (log.UpdateTime.AddMinutes(1) < DateTime.Now) throw new ArgumentOutOfRangeException(nameof(code), L.T("The code has expired."));

        // 日志不得记录令牌明文
        WriteLog("Token appid={0} code={1} {2}", log.AppName, code, log.CreateUser);

        log.Action = nameof(GetToken);
        log.Update();

        var expire = 0;
        if (log.App != null) expire = log.App.TokenExpire;

        var set = CubeSetting.Current;
        if (expire <= 0) expire = set.TokenExpire;

        return new TokenModel
        {
            AccessToken = log.AccessToken,
            RefreshToken = log.RefreshToken,
            ExpireIn = expire
        };
    }

    /// <summary>解码令牌，返回令牌主体（用户名）</summary>
    /// <remarks>
    /// 按令牌格式自动选择解码路径：
    /// - 三段式（xxx.yyy.zzz）：标准 JWT，优先用 aud 字段对应的应用密钥，回退到全局 JwtSecret
    /// - 其他格式：内部刷新令牌，使用 TokenProvider.TryDecode 解码并校验过期时间
    /// </remarks>
    /// <param name="token">访问令牌或刷新令牌字符串</param>
    /// <returns>令牌主体（Subject），通常为用户名</returns>
    public virtual String Decode(String token)
    {
        // 区分访问令牌和内部刷新令牌
        var ts = token.Split('.');
        if (ts.Length == 3)
        {
            var secret = "";

            // 从头部找到颁发者，拿它的密钥
            var header = JsonParser.Decode(ts[1].ToBase64().ToStr());
            if (header.TryGetValue("aud", out var str))
            {
                var app = App.FindByName(str as String);
                secret = app?.Secret;
            }

            // 从配置加载密钥
            var set = CubeSetting.Current;
            var ss = set.JwtSecret.Split(':');

            var jwt = new JwtBuilder
            {
                Algorithm = ss[0],
                Secret = ss[1],
            };
            if (!secret.IsNullOrEmpty())
            {
                jwt.Algorithm = "HS256";
                jwt.Secret = secret;
            }

            if (!jwt.TryDecode(token, out var msg))
            {
                // 日志不得记录令牌明文
                XTrace.WriteLine("Invalid token: {0}", msg);
                throw new Exception(msg);
            }

            return jwt.Subject;
        }
        else
        {
            var prv = AppService.GetProvider();

            var rs = prv.TryDecode(token, out var name, out var expire);
            if (!rs || name.IsNullOrEmpty()) throw new Exception(L.T("Invalid access token."));
            if (expire < DateTime.Now) throw new Exception(L.T("The token has expired."));

            return name;
        }
    }
    #endregion

    #region 令牌颁发
    /// <summary>检查是否启用OAuth服务端。未启用（EnableOAuthServer=false）时抛出异常，
    /// 禁用OAuth2.0服务端令牌接口（授权码/密码/凭证/刷新），防止绕过登录页直连服务端接口</summary>
    private static void EnsureOAuthServer()
    {
        var set = CubeSetting.Current;
        if (!set.EnableOAuthServer) throw new XException("OAuth service is not enabled.");
    }

    /// <summary>授权码方式获取访问令牌</summary>
    /// <param name="client_id"></param>
    /// <param name="client_secret"></param>
    /// <param name="code"></param>
    /// <param name="ip"></param>
    /// <returns></returns>
    public virtual TokenModel GetAccessToken(String client_id, String client_secret, String code, String ip)
    {
        EnsureOAuthServer();

        using var span = Tracer?.NewSpan(nameof(GetAccessToken), client_id);
        try
        {
            AppService.Auth(client_id, client_secret + "", ip);

            var token = GetToken(code);
            token.Scope = "basic,UserInfo";

            return token;
        }
        catch (Exception ex)
        {
            span?.SetError(ex, new { client_id, client_secret, code, ip });
            throw;
        }
    }

    /// <summary>密码式获取令牌</summary>
    /// <param name="client_id">应用标识</param>
    /// <param name="username">用户名</param>
    /// <param name="password">密码。支持md5密码，以md5#开头</param>
    /// <param name="ip"></param>
    /// <returns></returns>
    public virtual TokenModel GetAccessTokenByPassword(String client_id, String username, String password, String ip)
    {
        EnsureOAuthServer();

        // 安全开关：后台关闭密码登录（AllowLogin=false）后，密码式授权同样拒绝。
        // 密码式授权直接用用户名密码换取令牌，绕过登录页与 UserService.LoginByPassword 的
        // AllowLogin 守卫，不在此拦截将留下另一条账密通道（/Sso/Token grant_type=password 等）
        if (!CubeSetting.Current.AllowLogin)
            throw new XException("Password sign-in is disabled. Please use SSO or another sign-in method.");

        var log = new AppLog
        {
            Action = "Password",
            Success = true,

            ClientId = client_id,
            ResponseType = "password",

            TraceId = DefaultSpan.Current?.TraceId,
            CreateIP = ip,
            CreateTime = DateTime.Now,
        };

        using var span = Tracer?.NewSpan(nameof(GetAccessTokenByPassword), username);
        try
        {
            var app = AppService.Auth(client_id, null, ip);
            log.AppId = app.Id;

            // 验证应用能力
            var scopes = app.Scopes?.Split(",");
            if (scopes == null || !"password".EqualIgnoreCase(scopes)) throw new InvalidOperationException(L.T("Application [{0}] is not allowed to use the password grant.", app));

            IManageUser user = null;
            // 传给外部认证的密码：普通分支为入参明文；RSA 分支为解密后的明文；md5# 分支拿不到明文，原样传给自定义实现自行处理
            var authPassword = password;
            if (password.StartsWithIgnoreCase("md5#"))
            {
                var pass = password["md5#".Length..];

                // 同普通分支口径：用户不存在/账号禁用时 User.Login 抛 EntityException 而非返回 null，
                // 捕获后落入外部认证回退；md5 密码不匹配仍抛 InvalidOperationException 冒泡（外部认证协议需要明文密码，md5 场景回退无意义）
                try
                {
                    user = User.Login(username, u =>
                    {
                        if (!u.Password.IsNullOrEmpty() && !u.Password.EqualIgnoreCase(pass))
                            throw new InvalidOperationException(L.T("Incorrect password."));
                    });
                }
                catch (EntityException) { }
            }
            else if (password.StartsWithIgnoreCase("$rsa$"))
            {
                var ss = password.Split('$');
                // 从应用密钥中取 RSA 私钥；格式为 "keyName$keyValue"，此处取 keyValue 部分
                var key = "";
                var sk = app?.Secret + "";
                var idx = sk.IndexOf('$');
                if (idx >= 0)
                    key = sk[(idx + 1)..];
                else
                    key = sk;
                var pass = ss[ss.Length - 1];
                pass = RSAHelper.Decrypt(pass.ToBase64(), key).ToStr();

                // RSA 解密得到明文密码，外部认证回退按明文验证，与普通分支口径一致
                authPassword = pass;

                // 同普通分支口径：本地验证失败（明文密码错误/用户不存在/账号禁用）抛 EntityException 而非返回 null，
                // 捕获后落入外部认证回退；解密失败（密文损坏/私钥不匹配）仍直接抛出，不属于认证回退场景
                try
                {
                    if (Provider is ManageProvider prv)
                        user = prv.LoginCore(username, pass);
                    else
                        user = User.Login(username, pass, false);
                }
                catch (EntityException) { }
            }
            else
            {
                // XCode LoginCore 在本地验证失败（密码错误/用户名不存在）时抛 EntityException 而非返回 null，
                // 捕获后按 null 处理，让下方外部认证回退得以生效；外部认证也失败时仍抛"authentication failed"
                try
                {
                    if (Provider is ManageProvider prv)
                        user = prv.LoginCore(username, password);
                    else
                        user = User.Login(username, password, false);
                }
                catch (EntityException) { }
            }
            if (user == null)
            {
                // 本地验证失败，尝试外部验证服务。
                // 优先 DI 扩展点 IExternalAuthService：有实现且验证成功时短路采用其结果；
                // 无实现或验证失败时回退静态 ExternalAuthHelper（走 ExternalAuthUrl），原行为不变
                var extUser = ExternalAuth?.Validate(username, authPassword);
                if (extUser == null)
                {
                    var extAuthUrl = CubeSetting.Current.ExternalAuthUrl;
                    if (!extAuthUrl.IsNullOrEmpty())
                        extUser = ExternalAuthHelper.Validate(username, authPassword, extAuthUrl);
                }
                if (extUser != null)
                    user = ExternalAuthHelper.CreateOrUpdateUser(extUser, ip, CubeSetting.Current);

                if (user == null) throw new XException("User [{0}] authentication failed.", username);
            }

            if (user is IUser iu && !iu.Enable)
                throw new XException(L.T("User [{0}] is disabled.", user));

            var token = CreateToken(app, user.Name, null, $"{client_id}#{user.Name}");

            log.AccessToken = token.AccessToken;
            log.RefreshToken = token.RefreshToken;

            log.CreateUser = user.Name;
            log.Scope = token.Scope;

            return token;
        }
        catch (Exception ex)
        {
            log.Success = false;
            log.Remark = ex.GetTrue()?.Message;

            span?.SetError(ex, new { client_id, username, ip });

            throw;
        }
        finally
        {
            log.Insert();
        }
    }

    /// <summary>凭证式获取令牌</summary>
    /// <param name="client_id">应用标识</param>
    /// <param name="client_secret">密钥</param>
    /// <param name="username">用户名。可以是设备编码等唯一使用者标识</param>
    /// <param name="ip"></param>
    /// <returns></returns>
    public virtual TokenModel GetAccessTokenByClientCredentials(String client_id, String client_secret, String username, String ip)
    {
        EnsureOAuthServer();

        var log = new AppLog
        {
            Action = "ClientCredentials",
            Success = true,

            ClientId = client_id,
            ResponseType = "client_credentials",

            TraceId = DefaultSpan.Current?.TraceId,
            CreateIP = ip,
            CreateTime = DateTime.Now,
        };

        using var span = Tracer?.NewSpan(nameof(GetAccessTokenByClientCredentials), username);
        try
        {
            var app = App.FindByName(client_id);
            if (app != null) log.AppId = app.Id;

            app = AppService.Auth(client_id, client_secret + "", ip);
            log.AppId = app.Id;

            // 验证应用能力
            var scopes = app.Scopes?.Split(",");
            if (scopes == null || !"client_credentials".EqualIgnoreCase(scopes)) throw new InvalidOperationException(L.T("Application [{0}] is not allowed to use the client_credentials grant.", app));

            var code = !username.IsNullOrEmpty() ? username : ("_" + Rand.NextString(7));
            var token = CreateToken(app, code, null, $"{client_id}#{code}");

            log.AccessToken = token.AccessToken;
            log.RefreshToken = token.RefreshToken;

            log.CreateUser = code;
            log.Scope = token.Scope;

            return token;
        }
        catch (Exception ex)
        {
            log.Success = false;
            log.Remark = ex.GetTrue()?.Message;

            span?.SetError(ex, new { client_id, client_secret, username, ip });

            throw;
        }
        finally
        {
            log.Insert();
        }
    }

    /// <summary>刷新令牌</summary>
    /// <param name="client_id">应用标识</param>
    /// <param name="refresh_token">刷新令牌</param>
    /// <param name="ip">IP地址</param>
    /// <returns></returns>
    public virtual TokenModel RefreshToken(String client_id, String refresh_token, String ip)
    {
        EnsureOAuthServer();

        var log = new AppLog
        {
            Action = "RefreshToken",
            Success = true,

            ClientId = client_id,
            ResponseType = "refresh_token",

            TraceId = DefaultSpan.Current?.TraceId,
            CreateIP = ip,
            CreateTime = DateTime.Now,
        };

        using var span = Tracer?.NewSpan(nameof(RefreshToken), refresh_token);
        try
        {
            var app = App.FindByName(client_id);
            if (app != null) log.AppId = app.Id;

            app = AppService.Auth(client_id, null, ip);
            log.AppId = app.Id;

            var name = Decode(refresh_token);
            var ss = name.Split("#");
            if (ss.Length != 2 || ss[0] != client_id) throw new Exception(L.T("Invalid token."));

            // 使用者标识保持不变
            var code = ss[1];
            var token = CreateToken(app, code, null, $"{client_id}#{code}");

            log.AccessToken = token.AccessToken;
            log.RefreshToken = token.RefreshToken;

            log.CreateUser = code;
            log.Scope = token.Scope;

            return token;
        }
        catch (Exception ex)
        {
            log.Success = false;
            log.Remark = ex.GetTrue()?.Message;

            span?.SetError(ex, new { client_id, refresh_token, ip });

            throw;
        }
        finally
        {
            log.Insert();
        }
    }
    #endregion

    #region 用户信息
    /// <summary>获取用户</summary>
    /// <param name="username"></param>
    /// <returns></returns>
    public virtual IManageUser GetUser(String username)
    {
        var user = Provider?.FindByName(username);
        // 两级单点登录可能因缓存造成查不到用户
        user ??= User.FindForLogin(username);

        return user;
    }

    /// <summary>获取用户信息</summary>
    /// <param name="token"></param>
    /// <param name="user"></param>
    /// <returns></returns>
    public virtual Object GetUserInfo(String token, IManageUser user)
    {
        // 返回用户资源，可作为子系统数据权限
        var res = Parameter.FindAllByUserIdAndCategory(user.Id, "Resources");
        var dic = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in res.Where(e => e.Enable))
        {
            dic[item.Name] = item.Value;
        }

        var online = UserOnline.FindAllByUserId(user.Id).FirstOrDefault(e => !e.DeviceId.IsNullOrEmpty());

        // 获取用户当前租户信息
        Object rs;
        if (user is User user2)
        {
            // 从 TenantUser 查找用户的租户关系
            var tenantId = 0;
            String tenantCode = null;
            String tenantName = null;
            var tenantUser = TenantUser.FindAllByUserId(user2.Id).FirstOrDefault(e => e.Enable);
            if (tenantUser != null)
            {
                tenantId = tenantUser.TenantId;
                var tenant = Tenant.FindById(tenantId);
                if (tenant != null)
                {
                    tenantCode = tenant.Code;
                    tenantName = tenant.Name;
                }
            }

            // 头像URL构建优先级：
            // 1. 本地有头像文件 → /Sso/Avatar?id=xxx#md5$hash（附哈希供下游增量校验）
            // 2. 本地无文件 + user.Avatar 是外部 HTTP URL → 透传原始 URL
            // 3. 其他 → /Sso/Avatar?id=xxx（SVG 虚拟头像降级）
            var avatarUrl = "/Sso/Avatar?id=" + user2.Id;
            var (localAvatarFile, _) = global::NewLife.Cube.Services.SvgAvatarService.FindAvatarFile(CubeSetting.Current.AvatarPath, user2.Id);
            if (!localAvatarFile.IsNullOrEmpty())
            {
                var hash = localAvatarFile.AsFile().MD5().ToHex();
                DefaultSpan.Current?.AppendTag($"avatarFile={localAvatarFile} md5={hash}");
                avatarUrl += $"#md5${hash}";
            }
            else if (!user2.Avatar.IsNullOrEmpty() && user2.Avatar.StartsWithIgnoreCase("http://", "https://"))
            {
                avatarUrl = user2.Avatar;
            }

            rs = new
            {
                userid = user.Id,
                username = user.Name,
                nickname = user.NickName,
                sex = user2.Sex + "",
                mail = user2.Mail,
                mobile = user2.Mobile,
                code = user2.Code,
                roleid = user2.RoleId,
                rolename = user2.RoleName,
                roleids = user2.RoleIds,
                rolenames = user2.Roles.Skip(1).Join(",", e => e + ""),
                departmentCode = user2.Department?.Code,
                departmentName = user2.Department?.Name,
                tenantid = tenantId,
                tenantcode = tenantCode,
                tenantname = tenantName,
                areaid = user2.AreaId,
                areaName = user2.Area?.Path,
                deviceid = online?.DeviceId,
                avatar = avatarUrl,
                birthday = user2.Birthday.ToString("yyyy-MM-dd", ""),
                // 备注由富文本编辑器维护，空内容形如 <p><br></p>；出口过滤，避免把空的富文本同步给下游应用
                detail = EmptyHtmlHelper.IsEmptyHtml(user2.Remark) ? null : user2.Remark,
                resources = dic,
            };
        }
        else
        {
            rs = new
            {
                userid = user.Id,
                username = user.Name,
                nickname = user.NickName,
                resources = dic,
            };
        }

        // 转为字典，后续追加动态字段
        var result = rs.ToDictionary();

        // 构建所有提供商连接数据，追加 connect_{Provider} 嵌套集合
        try
        {
            var set = CubeSetting.Current;
            var ss = set.JwtSecret.Split(':');
            var jwt = new JwtBuilder { Algorithm = ss[0], Secret = ss[1] };
            if (jwt.TryDecode(token, out _) && !jwt.Audience.IsNullOrEmpty())
            {
                var app = App.FindByName(jwt.Audience);
                if (app != null)
                {
                    var allConnectData = BuildAllConnectData(user.Id, app.Scopes, app.OAuths);
                    if (allConnectData != null)
                    {
                        foreach (var kv in allConnectData)
                        {
                            result[$"connect_{kv.Key}"] = kv.Value;
                        }
                    }
                }
            }
        }
        catch
        {
            // 解析失败不影响主流程
        }

        return result;
    }

    /// <summary>已知标准 Scope。不在列表中的 Scopes 项视为 UserConnect 字段过滤 pattern</summary>
    private static readonly String[] _knownScopes = ["password", "client_credentials", "refresh_token", "basic", "UserInfo"];

    /// <summary>敏感字段。从 UserConnect 数据中移除，不传递给下游</summary>
    private static readonly String[] _sensitiveFields = ["access_token", "refresh_token", "expires_in", "scope"];

    /// <summary>从 App.Scopes 中提取 UserConnect 字段过滤 pattern 列表</summary>
    /// <param name="scopes">App.Scopes 逗号分隔字符串</param>
    /// <returns>字段过滤 pattern 列表，仅含标准 scope 或空时返回 null</returns>
    private static String[] ParseConnectFieldPatterns(String scopes)
    {
        if (scopes.IsNullOrEmpty()) return null;

        var items = scopes.Split(',');
        var patterns = items.Where(e => !_knownScopes.Contains(e, StringComparer.OrdinalIgnoreCase)).ToArray();
        return patterns.Length > 0 ? patterns : null;
    }

    /// <summary>构建所有提供商的连接数据字典</summary>
    /// <remarks>
    /// 从用户的所有 UserConnect 记录中读取 Remark JSON，
    /// 按 Provider 分组，每个 Provider 独立一个字典。
    /// 过滤掉 <see cref="_sensitiveFields"/> 中的敏感字段。
    /// 通过 App.Scopes 中配置的字段 pattern 做模糊过滤。
    /// 通过 App.OAuths 限制仅返回指定提供商的连接数据。
    /// </remarks>
    /// <param name="userId">用户编号</param>
    /// <param name="scopes">App.Scopes 配置。无字段 pattern 时不返回任何 connect 数据</param>
    /// <param name="oauths">App.OAuths 配置。逗号分隔的提供商白名单，为空时不过滤</param>
    /// <returns>Provider → 过滤后字段字典 的映射</returns>
    private static Dictionary<String, IDictionary<String, Object>> BuildAllConnectData(Int32 userId, String scopes, String oauths = null)
    {
        var patterns = ParseConnectFieldPatterns(scopes);
        // 没有字段过滤规则时，不返回任何 connect 数据
        if (patterns == null) return null;

        // 解析允许的提供商列表
        var allowOAuths = !oauths.IsNullOrEmpty()
            ? oauths.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : null;

        var connects = UserConnect.FindAllByUserId(userId)
            .Where(e => e.Enable && !e.Remark.IsNullOrEmpty())
            .OrderByDescending(e => e.UpdateTime);

        var result = new Dictionary<String, IDictionary<String, Object>>(StringComparer.OrdinalIgnoreCase);

        foreach (var uc in connects)
        {
            // 如果 App.OAuths 有配置，只返回允许的提供商数据
            if (allowOAuths != null && !allowOAuths.Contains(uc.Provider, StringComparer.OrdinalIgnoreCase))
                continue;

            try
            {
                var remark = JsonParser.Decode(uc.Remark);
                if (remark == null) continue;

                var providerData = new Dictionary<String, Object>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in remark)
                {
                    // 跳过敏感字段，不传递给下游
                    if (_sensitiveFields.Contains(kv.Key, StringComparer.OrdinalIgnoreCase)) continue;

                    // patterns 由 ParseConnectFieldPatterns 保证非 null
                    if (patterns.Any(p => StringHelper.IsMatch(p, kv.Key)))
                        providerData[kv.Key] = kv.Value;
                }

                if (providerData.Count > 0)
                    result[uc.Provider] = providerData;
            }
            catch
            {
                // 单条 Remark 解析失败不影响其他记录
            }
        }
        return result;
    }
    #endregion

    #region 日志
    /// <summary>写日志</summary>
    /// <param name="format"></param>
    /// <param name="args"></param>
    public void WriteLog(String format, params Object[] args) => Log?.Info(format, args);
    #endregion
}



