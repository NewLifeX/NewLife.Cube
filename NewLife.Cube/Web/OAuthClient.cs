using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Web;
using System.Xml.Serialization;
using NewLife.Cube;
using NewLife.Cube.Entity;
using NewLife.Log;
using NewLife.Model;
using NewLife.Reflection;
using NewLife.Serialization;
using SexKinds = XCode.Membership.SexKinds;

namespace NewLife.Web;

/// <summary>OAuth 2.0 客户端</summary>
/// <remarks>
/// 最简单易懂的 OAuth2.0
/// http://www.ruanyifeng.com/blog/2019/04/oauth-grant-types.html
/// 
/// OAuth 2.0 的四种方式:
/// 1，code 授权码
/// 2，token 隐藏式
/// 3，password 密码式
/// 4，client_credentials 凭证式
/// </remarks>
public class OAuthClient
{
    #region 属性
    /// <summary>名称</summary>
    public String Name { get; set; }

    /// <summary>验证服务器地址</summary>
    public String Server
    {
        get => _server;
        set => _server = NormalizeServer(value);
    }
    private String _server;

    /// <summary>令牌服务地址。可以不同于验证地址的内网直达地址</summary>
    public String AccessServer
    {
        get => _accessServer;
        set => _accessServer = NormalizeServer(value);
    }
    private String _accessServer;

    /// <summary>应用Key</summary>
    public String Key { get; set; }

    /// <summary>安全码</summary>
    public String Secret { get; set; }

    /// <summary>验证地址</summary>
    public String AuthUrl { get; set; }

    /// <summary>访问令牌地址</summary>
    public String AccessUrl { get; set; }

    /// <summary>响应类型</summary>
    /// <remarks>
    /// 验证服务器跳转回来子系统时的类型，默认code，此时还需要子系统服务端请求验证服务器换取AccessToken；
    /// 可选token，此时验证服务器直接返回AccessToken，子系统不需要再次请求。
    /// </remarks>
    public String ResponseType { get; set; } = "code";

    /// <summary>作用域</summary>
    public String Scope { get; set; }

    /// <summary>
    /// 字段映射
    /// </summary>
    public IDictionary<String, Object> FieldMap { get; set; }

    /// <summary>OAuth配置</summary>
    [XmlIgnore, IgnoreDataMember]
    public OAuthConfig Config { get; set; }

    /// <summary>APM跟踪器</summary>
    public static ITracer Tracer { get; set; } = DefaultTracer.Instance;
    #endregion

    #region 返回参数
    /// <summary>授权码</summary>
    public String Code { get; set; }

    /// <summary>访问令牌</summary>
    public String AccessToken { get; set; }

    /// <summary>刷新令牌</summary>
    public String RefreshToken { get; set; }

    /// <summary>统一标识。当前应用下唯一</summary>
    public String OpenId { get; set; }

    /// <summary>企业级标识。当前企业所有应用下唯一</summary>
    public String UnionId { get; set; }

    /// <summary>过期时间</summary>
    public DateTime Expire { get; set; }

    /// <summary>访问项</summary>
    public IDictionary<String, Object> Items { get; set; }
    #endregion

    #region 构造
    /// <summary>实例化</summary>
    public OAuthClient()
    {
        Name = GetType().Name.TrimSuffix("Client");

        // 标准地址格式
        AuthUrl = "authorize?response_type={response_type}&client_id={key}&redirect_uri={redirect}&state={state}&scope={scope}";
        AccessUrl = "access_token?grant_type=authorization_code&client_id={key}&client_secret={secret}&code={code}&state={state}&redirect_uri={redirect}";
    }
    #endregion

    #region 静态创建
    private static IDictionary<String, Type> _map;
    /// <summary>根据名称创建客户端</summary>
    /// <param name="tenantId"></param>
    /// <param name="name"></param>
    /// <returns></returns>
    public static OAuthClient Create(Int32 tenantId, String name)
    {
        //if (name.IsNullOrEmpty()) throw new ArgumentNullException(nameof(name));

        // 初始化映射表
        if (_map == null)
        {
            var dic = new Dictionary<String, Type>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in typeof(OAuthClient).GetAllSubclasses())
            {
                var key = item.Name.TrimSuffix("Client");
                var ct = item.CreateInstance() as OAuthClient;
                if (!ct.Name.IsNullOrEmpty()) key = ct.Name;

                dic[key] = item;
            }

            _map = dic;
        }

        if (name.IsNullOrEmpty())
        {
            var ms = OAuthConfig.GetValids(tenantId, GrantTypes.AuthorizationCode);
            if (ms.Count > 0) name = ms[0].Name;
        }
        if (name.IsNullOrEmpty()) throw new ArgumentNullException(nameof(name), CubeLocalization.T("OAuth is not configured correctly."));

        //if (!_map.TryGetValue(name, out var type)) throw new Exception($"找不到[{name}]的OAuth客户端");
        // 找不到就用默认
        _map.TryGetValue(name, out var type);

        var client = type?.CreateInstance() as OAuthClient ?? new OAuthClient();
        client.Apply(tenantId, name);

        // NewLife支持注销
        if (name.EqualIgnoreCase("NewLife") && client.LogoutUrl.IsNullOrEmpty()) client.LogoutUrl = "logout?client_id={key}&redirect_uri={redirect}&state={state}";

        return client;
    }
    #endregion

    #region 方法
    /// <summary>应用参数设置</summary>
    /// <param name="tenantId"></param>
    /// <param name="name"></param>
    public void Apply(Int32 tenantId, String name)
    {
        var ms = OAuthConfig.GetValids(tenantId, GrantTypes.AuthorizationCode);
        if (ms.Count == 0) throw new InvalidOperationException(CubeLocalization.T("The OAuth server is not configured."));

        var mi = ms.FirstOrDefault(e => e.Name.EqualIgnoreCase(name));
        if (mi == null && name.IsNullOrEmpty()) mi = ms[0];
        if (mi == null || !mi.Enable) throw new InvalidOperationException(CubeLocalization.T("No valid OAuth server configuration found for [{0}].", name));

        Name = mi.Name;

        if (mi.Debug) Log = XTrace.Log;

        Apply(mi);
    }

    /// <summary>应用参数设置</summary>
    /// <param name="mi"></param>
    public virtual void Apply(OAuthConfig mi)
    {
        Name = mi.Name;
        if (!mi.Server.IsNullOrEmpty()) Server = mi.Server;
        if (!mi.AccessServer.IsNullOrEmpty()) AccessServer = mi.AccessServer;
        if (!mi.AuthUrl.IsNullOrEmpty()) AuthUrl = mi.AuthUrl;
        if (!mi.AccessUrl.IsNullOrEmpty()) AccessUrl = mi.AccessUrl;
        if (!mi.UserUrl.IsNullOrEmpty()) UserUrl = mi.UserUrl;
        if (!mi.AppId.IsNullOrEmpty()) Key = mi.AppId;
        if (!mi.Secret.IsNullOrEmpty()) Secret = mi.Secret;
        if (!mi.Scope.IsNullOrEmpty()) Scope = mi.Scope;
        if (!mi.FieldMap.IsNullOrEmpty()) FieldMap = JsonParser.Decode(mi.FieldMap);

        // 统一携带配置所属租户，保证浏览器SSO与微信登录等所有路径租户传播一致
        TenantId = mi.TenantId;

        Config = mi;
    }

    /// <summary>是否支持指定用户端，也就是判断是否在特定应用内打开，例如QQ/DingDing/WeiXin</summary>
    /// <param name="userAgent"></param>
    /// <returns></returns>
    public virtual Boolean Support(String userAgent) => false;

    /// <summary>构造跳转验证前，针对指定客户端进行初始化</summary>
    /// <param name="userAgent"></param>
    public virtual void Init(String userAgent) { }
    #endregion

    #region 1-跳转验证
    private String _redirect;
    private String _state;

    /// <summary>构建跳转验证地址</summary>
    /// <param name="redirect">验证完成后调整的目标地址</param>
    /// <param name="state">用户状态数据</param>
    /// <param name="baseUri">相对地址的基地址</param>
    public virtual String Authorize(String redirect, String state = null, Uri baseUri = null)
    {
        if (redirect.IsNullOrEmpty()) throw new ArgumentNullException(nameof(redirect));

        if (Key.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Key), CubeLocalization.T("The application key is not configured."));
        if (Secret.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Secret), CubeLocalization.T("The application secret is not configured."));

        //if (state.IsNullOrEmpty()) state = Rand.Next().ToString();

        // 如果是相对路径，自动加上前缀。需要考虑反向代理的可能，不能直接使用Request.Url
        //redirect = redirect.AsUri(baseUri) + "";
        _redirect = redirect;
        _state = state;

        //var url = AuthUrl;
        //// 如果回跳地址是http开头，而授权地址是https开头，则需要使用备用地址（Server2有设置的前提下）
        //if (!url.StartsWithIgnoreCase("http://", "https://") && redirect.StartsWithIgnoreCase("http://") && !Server2.IsNullOrEmpty())
        //    url = Server2.EnsureEnd("/") + url.TrimStart('/');

        var url = GetUrl(nameof(Authorize), AuthUrl);
        if (!state.IsNullOrEmpty()) WriteLog("Authorize {0}", url);

        return url;
    }
    #endregion

    #region 2-获取访问令牌
    /// <summary>根据授权码获取访问令牌</summary>
    /// <param name="code"></param>
    /// <returns></returns>
    public virtual String GetAccessToken(String code)
    {
        if (code.IsNullOrEmpty()) throw new ArgumentNullException(nameof(code), CubeLocalization.T("The authorization code is not configured."));

        Code = code;

        var url = GetUrl(nameof(GetAccessToken), AccessUrl);
        WriteLog("GetAccessToken {0}", url);

        var html = GetHtml(nameof(GetAccessToken), url);
        if (html.IsNullOrEmpty()) return null;

        var dic = GetNameValues(html);
        if (dic != null)
        {
            if (dic.TryGetValue("access_token", out var v) && v != null) AccessToken = v.ToString().Trim();
            if (dic.TryGetValue("expires_in", out v) && v != null) Expire = DateTime.Now.AddSeconds(v.ToInt());
            if (dic.TryGetValue("refresh_token", out v) && v != null) RefreshToken = v.ToString().Trim();

            // 如果响应区域包含用户信息，则增加用户地址
            if (UserUrl.IsNullOrEmpty() && dic.TryGetValue("scope", out v) && v != null)
            {
                var ss = v.ToString().Trim().Split(",");
                if (ss.Contains("UserInfo"))
                {
                    UserUrl = "userinfo?access_token={token}";
                    LogoutUrl = "logout?client_id={key}&redirect_uri={redirect}&state={state}";
                }
            }

            // 提取字符串值传给 OnGetInfo（嵌套对象不参与字段映射）
            var strDic = dic.Where(e => e.Value is String).ToDictionary(e => e.Key, e => (String)e.Value);
            OnGetInfo(strDic);
        }
        Items = dic;

        return html;
    }
    #endregion

    #region 3-获取OpenId
    /// <summary>OpenId地址</summary>
    public String OpenIDUrl { get; set; }

    /// <summary>根据授权码获取访问令牌</summary>
    /// <returns></returns>
    public virtual String GetOpenID()
    {
        if (AccessToken.IsNullOrEmpty()) throw new ArgumentNullException(nameof(AccessToken), CubeLocalization.T("The access token is not configured."));

        var url = GetUrl(nameof(GetOpenID), OpenIDUrl);
        WriteLog("GetOpenID {0}", url);

        var html = GetHtml(nameof(GetOpenID), url);
        if (html.IsNullOrEmpty()) return null;

        var dic = GetNameValues(html);
        if (dic != null)
        {
            if (dic.TryGetValue("expires_in", out var v) && v != null) Expire = DateTime.Now.AddSeconds(v.ToInt());
            if (dic.TryGetValue("openid", out v) && v != null) OpenId = v.ToString().Trim();

            var strDic = dic.Where(e => e.Value is String).ToDictionary(e => e.Key, e => (String)e.Value);
            OnGetInfo(strDic);
        }
        Items = dic;

        return html;
    }
    #endregion

    #region 4-用户信息
    /// <summary>用户信息地址</summary>
    public String UserUrl { get; set; }

    /// <summary>用户Id</summary>
    public Int64 UserId { get; set; }

    /// <summary>用户名</summary>
    public String UserName { get; set; }

    /// <summary>昵称</summary>
    public String NickName { get; set; }

    /// <summary>性别。未知、男、女</summary>
    public SexKinds Sex { get; set; }

    /// <summary>用户代码</summary>
    public String UserCode { get; set; }

    /// <summary>部门代码，唯一标识</summary>
    public String DepartmentCode { get; set; }

    /// <summary>部门名称</summary>
    public String DepartmentName { get; set; }

    /// <summary>父级部门代码，唯一标识</summary>
    public String ParentDepartmentCode { get; set; }

    /// <summary>父级部门名称</summary>
    public String ParentDepartmentName { get; set; }

    /// <summary>手机</summary>
    public String Mobile { get; set; }

    /// <summary>邮箱</summary>
    public String Mail { get; set; }

    /// <summary>头像</summary>
    public String Avatar { get; set; }

    /// <summary>明细。用户个人描述，座右铭等</summary>
    public String Detail { get; set; }

    /// <summary>设备标识。</summary>
    public String DeviceId { get; set; }

    /// <summary>地区编码</summary>
    public Int32 AreaId { get; set; }

    /// <summary>地区名</summary>
    public String AreaName { get; set; }

    /// <summary>生日</summary>
    public DateTime Birthday { get; set; }

    /// <summary>租户编号</summary>
    public Int32 TenantId { get; set; }

    /// <summary>租户代码</summary>
    public String TenantCode { get; set; }

    /// <summary>租户名称</summary>
    public String TenantName { get; set; }

    /// <summary>获取用户信息</summary>
    /// <returns></returns>
    public virtual String GetUserInfo()
    {
        var url = UserUrl;
        if (url.IsNullOrEmpty()) throw new ArgumentNullException(nameof(UserUrl), CubeLocalization.T("The user info URL is not configured."));

        url = GetUrl(nameof(GetUserInfo), url);
        WriteLog("GetUserInfo {0}", url);

        var html = GetHtml(nameof(GetUserInfo), url);
        if (html.IsNullOrEmpty()) return null;

        var dic = GetNameValues(html);
        if (dic != null)
        {
            var strDic = dic.Where(e => e.Value is String).ToDictionary(e => e.Key, e => (String)e.Value);
            OnGetInfo(strDic);

            // 合并字典
            if (Items == null)
                Items = dic;
            else
            {
                foreach (var item in dic)
                {
                    Items[item.Key] = item.Value;
                }
            }
        }

        return html;
    }

    /// <summary>填充用户，登录成功并获取用户信息之后</summary>
    /// <param name="user"></param>
    public virtual void Fill(IManageUser user)
    {
        if (user.Name.IsNullOrEmpty()) user.Name = UserName ?? UnionId ?? OpenId;
        if (user.NickName.IsNullOrEmpty()) user.NickName = NickName;

        //// 头像
        //if (!Avatar.IsNullOrEmpty()) user.SetValue(nameof(Avatar), Avatar);

        // 微信昵称可能包含通用名称。这里也添加，因为星尘等下游会从用户中心拿到昵称
        if (!NickName.IsNullOrEmpty() && (user.NickName == "微信用户" || user.NickName == "欢乐马"))
            user.NickName = NickName;

        //// 租户信息（如果用户支持 TenantId）
        //if (TenantId > 0) user.SetValue(nameof(TenantId), TenantId);
    }
    #endregion

    #region 5-注销
    /// <summary>注销地址</summary>
    public String LogoutUrl { get; set; }

    /// <summary>注销</summary>
    /// <param name="redirect">完成后调整的目标地址</param>
    /// <param name="state">用户状态数据</param>
    /// <param name="baseUri">相对地址的基地址</param>
    /// <returns></returns>
    public virtual String Logout(String redirect = null, String state = null, Uri baseUri = null)
    {
        var url = LogoutUrl;
        if (url.IsNullOrEmpty()) throw new ArgumentNullException(nameof(LogoutUrl), CubeLocalization.T("The logout URL is not configured."));

        // 如果是相对路径，自动加上前缀。需要考虑反向代理的可能，不能直接使用Request.Url
        //redirect = redirect.AsUri(baseUri) + "";
        _redirect = redirect;
        _state = state;

        url = GetUrl(nameof(Logout), url);
        WriteLog("Logout {0}", url);

        return url;
    }
    #endregion

    #region 辅助
    private static String NormalizeServer(String value)
    {
        if (value.IsNullOrEmpty()) return value;

        var parts = value.Split(',', ';').Select(e => e.Trim()).Where(e => !e.IsNullOrEmpty()).ToArray();
        return parts.Length <= 1 ? value : parts[0];
    }

    /// <summary>替换地址模版参数</summary>
    /// <param name="name"></param>
    /// <param name="url"></param>
    /// <returns></returns>
    public virtual String GetUrl(String name, String url)
    {
        if (!url.StartsWithIgnoreCase("http://", "https://", "#http://", "#https://"))
        {
            // 是否内部操作
            var isInternal = !name.EqualIgnoreCase(nameof(Authorize), nameof(Logout));

            // 授权以外的连接，使用令牌服务地址
            var server = !AccessServer.IsNullOrEmpty() && isInternal ? AccessServer : Server;
            url = server.EnsureEnd("/") + url.TrimStart('/');
        }

        url = url
           .Replace("{key}", HttpUtility.UrlEncode(Key + ""))
           .Replace("{secret}", HttpUtility.UrlEncode(Secret + ""))
           .Replace("{response_type}", HttpUtility.UrlEncode(ResponseType) + "")
           .Replace("{token}", HttpUtility.UrlEncode(AccessToken + ""))
           .Replace("{code}", HttpUtility.UrlEncode(Code + ""))
           .Replace("{openid}", HttpUtility.UrlEncode(OpenId + ""))
           .Replace("{unionid}", HttpUtility.UrlEncode(UnionId + ""))
           .Replace("{userid}", UserId + "")
           .Replace("{redirect}", HttpUtility.UrlEncode(_redirect + ""))
           .Replace("{scope}", HttpUtility.UrlEncode(Scope + ""))
           .Replace("{state}", HttpUtility.UrlEncode(_state + ""));

        return url;
    }

    /// <summary>获取名值字典</summary>
    /// <param name="html"></param>
    /// <returns></returns>
    protected virtual IDictionary<String, Object> GetNameValues(String html)
    {
        // 部分提供者的返回Json不是{开头，比如QQ
        var p1 = html.IndexOf('{');
        var p2 = html.LastIndexOf('}');
        if (p1 > 0 && p2 > p1) html = html.Substring(p1, p2 - p1 + 1);

        IDictionary<String, Object> dic = null;
        // Json格式转为名值字典
        if (p1 >= 0 && p2 > p1)
        {
            var js = JsonParser.Decode(html);
            dic = new Dictionary<String, Object>();
            foreach (var item in js)
            {
                var v = item.Value;
                if (v is IList<Object> list)
                    dic[item.Key] = "[" + list.Join() + "]";
                else if (v is IDictionary<String, Object> dic2)
                    dic[item.Key] = dic2;
                else if (v != null)
                    dic[item.Key] = v + "";
            }
        }
        // Url格式转为名值字典
        else if (html.Contains("=") && html.Contains("&"))
        {
            dic = html.SplitAsDictionary("=", "&").ToDictionary(e => e.Key, e => (Object)e.Value);
        }

        return dic != null ? new Dictionary<String, Object>(dic, StringComparer.OrdinalIgnoreCase) : null;
    }

    /// <summary>最后一次请求的响应内容</summary>
    public String LastHtml { get; set; }

    /// <summary>发起请求，获取内容</summary>
    /// <param name="action"></param>
    /// <param name="url"></param>
    /// <returns></returns>
    protected virtual String GetHtml(String action, String url)
    {
        // 部分提供者密钥写在头部
        var client = GetClient();
        var html = "";
        if (url[0] == '#')
        {
            var p = url.IndexOf('?');
            var data = p > 0 ? url[(p + 1)..] : "";
            url = url[1..p];
            var rs = client.PostAsync(url, new StringContent(data, Encoding.UTF8, "application/x-www-form-urlencoded")).Result;
            html = rs.Content.ReadAsStringAsync().Result;
        }
        else
        {
            html = client.GetStringAsync(url).Result;
        }
        if (html.IsNullOrEmpty()) return null;

        html = html.Trim();
        if (Log != null && Log.Enable) WriteLog(html);

        return html;
    }

    private HttpClient _Client;
    private readonly Object _clientLock = new();

    /// <summary>获取客户端</summary>
    /// <returns></returns>
    protected virtual HttpClient GetClient()
    {
        if (_Client != null) return _Client;

        lock (_clientLock)
        {
            if (_Client != null) return _Client;

            //// 允许宽松头部
            //WebClientX.SetAllowUnsafeHeaderParsing(true);

            var client = CreateClient();

            return _Client = client;
        }
    }

    /// <summary>创建客户端</summary>
    /// <returns></returns>
    protected virtual HttpClient CreateClient()
    {
        //var asm = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        //var userAgent = "";
        ////if (asm != null) agent = $"{asm.GetName().Name}/{asm.GetName().Version}";
        //if (asm != null)
        //{
        //    var aname = asm.GetName();
        //    var os = Environment.OSVersion?.ToString().TrimPrefix("Microsoft ");
        //    userAgent = $"{aname.Name}/{aname.Version} ({os})";
        //}

        var client = Tracer.CreateHttpClient();
        //var headers = client.DefaultRequestHeaders;
        //headers.UserAgent.ParseAdd(userAgent);

        return client;
    }

    /// <summary>从响应数据中获取信息</summary>
    /// <param name="dic"></param>
    protected virtual void OnGetInfo(IDictionary<String, String> dic)
    {
        if (dic.TryGetValue("openid", out var str)) OpenId = str.Trim();
        if (dic.TryGetValue("unionid", out str)) UnionId = str.Trim();

        if (dic.TryGetValue("uid", out str)) UserId = str.ToLong();
        if (dic.TryGetValue("userid", out str)) UserId = str.ToLong();
        if (dic.TryGetValue("user_id", out str)) UserId = str.ToLong();

        if (dic.TryGetValue("name", out str)) UserName = str.Trim();
        if (dic.TryGetValue("username", out str)) UserName = str.Trim();
        if (dic.TryGetValue("user_name", out str)) UserName = str.Trim();

        if (dic.TryGetValue("sex", out str)) Sex = ParseSex(str);

        if (dic.TryGetValue("nick", out str)) NickName = str.Trim();
        if (dic.TryGetValue("nickname", out str)) NickName = str.Trim();
        if (dic.TryGetValue("nick_name", out str)) NickName = str.Trim();

        if (dic.TryGetValue("code", out str)) UserCode = str.Trim();
        if (dic.TryGetValue("usercode", out str)) UserCode = str.Trim();
        if (dic.TryGetValue("user_code", out str)) UserCode = str.Trim();

        if (dic.TryGetValue("departmentCode", out str)) DepartmentCode = str.Trim();
        if (dic.TryGetValue("department_code", out str)) DepartmentCode = str.Trim();

        if (dic.TryGetValue("departmentName", out str)) DepartmentName = str.Trim();
        if (dic.TryGetValue("department_name", out str)) DepartmentName = str.Trim();

        if (dic.TryGetValue("mobile", out str)) Mobile = str.Trim();
        if (dic.TryGetValue("usermobile", out str)) Mobile = str.Trim();
        if (dic.TryGetValue("user_mobile", out str)) Mobile = str.Trim();

        if (dic.TryGetValue("mail", out str)) Mail = str.Trim();
        if (dic.TryGetValue("email", out str)) Mail = str.Trim();
        if (dic.TryGetValue("usermail", out str)) Mail = str.Trim();
        if (dic.TryGetValue("user_mail", out str)) Mail = str.Trim();

        if (dic.TryGetValue("detail", out str)) Detail = str.Trim();
        if (dic.TryGetValue("userdetail", out str)) Detail = str.Trim();
        if (dic.TryGetValue("user_detail", out str)) Detail = str.Trim();

        if (dic.TryGetValue("Avatar", out str)) Avatar = str.Trim();
        if (dic.TryGetValue("DeviceId", out str)) DeviceId = str.Trim();

        var city = "";
        if (dic.TryGetValue("province", out str)) city += str.Trim();
        if (dic.TryGetValue("city", out str)) city += "/" + str.Trim();
        if (!city.IsNullOrEmpty() && city != "/") AreaName = city.Trim('/');

        // 地区编码。行政区划代码，如 310116，可直接作为 User.AreaId 使用
        if (dic.TryGetValue("areaid", out str)) AreaId = str.ToInt();
        if (dic.TryGetValue("area_id", out str)) AreaId = str.ToInt();
        if (dic.TryGetValue("areacode", out str)) AreaId = str.ToInt();
        if (dic.TryGetValue("area_code", out str)) AreaId = str.ToInt();

        // 地区名。多级路径用 / 分隔，如 上海市/金山区，供按名称匹配 Area
        if (dic.TryGetValue("areaName", out str)) AreaName = str.Trim();
        if (dic.TryGetValue("area_name", out str)) AreaName = str.Trim();

        // 生日
        if (dic.TryGetValue("birthday", out str))
        {
            var dt = str.ToDateTime();
            if (dt.Year > 1000) Birthday = dt;
        }

        // 租户信息
        if (dic.TryGetValue("tenantid", out str)) TenantId = str.ToInt();
        if (dic.TryGetValue("tenant_id", out str)) TenantId = str.ToInt();

        if (dic.TryGetValue("tenantcode", out str)) TenantCode = str.Trim();
        if (dic.TryGetValue("tenant_code", out str)) TenantCode = str.Trim();

        if (dic.TryGetValue("tenantname", out str)) TenantName = str.Trim();
        if (dic.TryGetValue("tenant_name", out str)) TenantName = str.Trim();

        // 字段映射
        var maps = FieldMap;
        if (maps != null && maps.Count > 0)
        {
            var pis = GetType().GetProperties(true);
            foreach (var map in maps)
            {
                var pi = pis.FirstOrDefault(e => e.Name.EqualIgnoreCase(map.Key));
                if (pi == null) continue;

                // 多个映射字段，顺序执行
                var names = (map.Value + "").Split(",");
                foreach (var item in names)
                {
                    if (dic.TryGetValue(item, out str) && !str.IsNullOrWhiteSpace())
                    {
                        pi.SetValue(this, str.Trim().ChangeType(pi.PropertyType));
                        break;
                    }
                }
            }
        }

        // 获取用户信息出错时抛出异常
        // 2021-07-19 企业微信正常请求返回"errmsg": "ok"，导致登录报错，所以暂时注释
        if ((dic.TryGetValue("error", out str) || dic.TryGetValue("errmsg", out str)) && str != "ok") throw new InvalidOperationException(str);
    }

    /// <summary>获取头像路径</summary>
    /// <returns></returns>
    public String GetAvatarUrl()
    {
        var av = Avatar;
        if (av != null && av.StartsWith("/"))
        {
            // 头像地址用于浏览器展示，优先使用外网地址
            var baseUrl = !Server.IsNullOrEmpty() ? Server : AccessServer;
            if (baseUrl.StartsWithIgnoreCase("http"))
                return new Uri(new Uri(baseUrl), av) + "";
        }

        return av;
    }

    /// <summary>解析性别。兼容数字 0/1/2、中文 未知/男/女、英文 unknown/male/female 等写法</summary>
    /// <param name="value">第三方返回的性别值</param>
    /// <returns>本地性别。未知、男、女</returns>
    protected virtual SexKinds ParseSex(String value)
    {
        if (value.IsNullOrEmpty()) return SexKinds.未知;

        value = value.Trim();

        // 优先数字解析，兼容 "1"/"2"/"0"
        var n = value.ToInt();
        if (n > 0) return (SexKinds)n;

        // 兼容枚举字符串。中文枚举名 男/女
        if (value.EqualIgnoreCase("男", "male", "m")) return SexKinds.男;
        if (value.EqualIgnoreCase("女", "female", "f")) return SexKinds.女;

        return SexKinds.未知;
    }
    #endregion

    #region 日志
    /// <summary>日志</summary>
    public ILog Log { get; set; }

    /// <summary>写日志</summary>
    /// <param name="format"></param>
    /// <param name="args"></param>
    public void WriteLog(String format, params Object[] args) => Log?.Info(format, args);
    #endregion
}
