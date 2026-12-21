using System.Diagnostics;
using System.Web;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.Features;
using NewLife.Common;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.ViewModels;
using NewLife.Cube.Web;
using NewLife.Log;
using NewLife.Security;
using NewLife.Web;
using Stardust.Extensions;
using XCode.DataAccessLayer;
using XCode.Membership;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;

namespace NewLife.Cube.WebMiddleware;

/// <summary>运行时中间件。页面查询执行时间、异常拦截</summary>
public class RunTimeMiddleware
{
    private readonly RequestDelegate _next;
    private readonly OnlineService _onlineService;
    private readonly AccessService _accessService;

    /// <summary>实例化</summary>
    /// <param name="next"></param>
    /// <param name="onlineService">在线服务</param>
    /// <param name="accessService"></param>
    public RunTimeMiddleware(RequestDelegate next, OnlineService onlineService, AccessService accessService)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _onlineService = onlineService;
        _accessService = accessService;
    }

    /// <summary>调用</summary>
    /// <param name="ctx"></param>
    /// <returns></returns>
    public async Task Invoke(HttpContext ctx)
    {
        var userAgent = ctx.Request.Headers.UserAgent + "";
        var ua = new UserAgentParser();
        ua.Parse(userAgent);

        // 识别拦截爬虫
        if (!WebHelper.ValidRobot(ctx, ua)) return;

        // 强制访问Https
        if (MiddlewareHelper.CheckForceRedirect(ctx)) return;

        // 设置魔方区域
        TracerMiddleware.AreaNames = CubeService.AreaNames;

        // 创建Session集合。后续 ManageProvider.User 需要用到Session
        var session = CreateSession(ctx);

        //var uri = ctx.Request.GetRawUrl();
        var ip = ctx.GetUserHost();
        ManageProvider.UserHost = ip;
        var user = ManageProvider.User;

        // SPA/API 走 JWT 且无 Cookie，控制器认证在本中间件之后执行，此处直接按令牌解析用户。
        // 否则在线会话表和访问规则只能看到匿名访客（UserId=0），在线会话里就看不到已登录用户。
        // 注意：不写 HttpContext.Items["CurrentUser"]，认证与租户校验仍由控制器完成，避免绕过租户校验。
        if (user == null)
        {
            var token = ctx.LoadToken();
            if (!token.IsNullOrEmpty())
            {
                try
                {
                    var (login, _) = ManagerProviderHelper.LoadUser(ManageProvider.Provider, token);
                    user = login as IUser;
                }
                catch (Exception ex)
                {
                    // 令牌非法/过期时保持匿名，不影响后续控制器返回 401；避免刷异常堆栈
                    XTrace.WriteLine("[Cube] invalid token when resolving online user: {0}", ex.Message);
                }
            }
        }

        // 安全访问。读取请求体用于威胁检测（仅文本类内容，超限不读）
        var body = await MiddlewareHelper.ReadRequestBodyAsync(ctx);
        var rule = _accessService.Valid(ctx.Request.GetDisplayUrl(), body, ua, ip, user, session, ctx);
        if (rule != null && rule.ActionKind is AccessActionKinds.Block or AccessActionKinds.Limit)
        {
            if (rule.BlockCode == 302)
            {
                ctx.Response.Redirect(rule.BlockContent);
            }
            else if (rule.BlockCode > 0)
            {
                ctx.Response.StatusCode = rule.BlockCode;
                // 拦截页含中文，必须显式声明 UTF-8，否则浏览器按默认编码解码成乱码
                ctx.Response.ContentType = "text/html; charset=utf-8";
                await ctx.Response.WriteAsync(rule.BlockContent);
                await ctx.Response.CompleteAsync();
            }
            else
            {
                ctx.Abort();
            }

            return;
        }

        var inf = new RunTimeInfo();
        ctx.Items[nameof(RunTimeInfo)] = inf;

        var query = DAL.QueryTimes;
        var execute = DAL.ExecuteTimes;
        var sw = Stopwatch.StartNew();

        inf.QueryTimes = query;
        inf.ExecuteTimes = execute;
        inf.Watch = sw;

        // 设计时收集执行的SQL语句
        if (SysConfig.Current.Develop)
        {
            inf.Sqls = [];
            DAL.LocalFilter = s => inf.Sqls.Add(s);
        }

        // 日志控制，精确标注Web类型线程
        WriteLogEventArgs.Current.IsWeb = true;

        var online = session == null || !session.ContainsKey("Online") ? new UserOnline() : session["Online"] as UserOnline;
        try
        {
            var set = CubeSetting.Current;
            var p = ctx.Request.Path + "";
            var trackOnline = set.EnableUserOnline > 0 && !p.EndsWithIgnoreCase(ExcludeSuffixes);
            // 登录请求可能在下游才获得用户，设备 Cookie 必须在响应开始前准备
            var deviceId = trackOnline ? WebHelper.FillDeviceId(ctx) : null;
            if (trackOnline &&
                (set.EnableUserOnline == 2 || set.EnableUserOnline == 1 && user != null))
            {
                // 浏览器设备标识作为会话标识
                //var sessionId = token?.MD5_16() ?? ip;
                var sessionId = deviceId;
                // 外部跳转来源。站内跳转或空时返回空，仅首次外部来源写入在线表
                var refer = WebHelper2.GetExternalRefer(ctx.Request);
                var client = ctx.GetAppClient();
                if (user == null)
                    // 不采信未验签的令牌用户名（可被伪造），避免污染在线列表
                    online = _onlineService.SetStatus(online, sessionId, deviceId, p, userAgent, ua, 0, null, ip, refer, client);
                else
                    online = _onlineService.SetWebStatus(online, sessionId, deviceId, p, userAgent, ua, user, ip, refer, client);
                //FillDeviceId(ctx, olt);
                if (session == null)
                {
                    session = new Dictionary<String, Object>
                    {
                        { "Online", online }
                    };
                }
                else
                {
                    session["Online"] = online;
                }
                ctx.Items["Cube_Online"] = online;
            }
            await _next.Invoke(ctx);

            // 回填下游认证得到的用户，登录首请求也能生成在线记录
            if (trackOnline && ManageProvider.User is { } currentUser)
            {
                if (online == null || online.Times == 0)
                {
                    online = _onlineService.SetWebStatus(null, deviceId, deviceId, p, userAgent, ua, currentUser, ip, WebHelper2.GetExternalRefer(ctx.Request), ctx.GetAppClient());
                    session["Online"] = online;
                    ctx.Items["Cube_Online"] = online;
                }
                else if (online.UserId != currentUser.Id)
                {
                    online.UserId = currentUser.Id;
                    online.Name = currentUser + "";
                    online.SaveAsync(3_000);
                    _onlineService.MarkOnline(currentUser);
                }
            }

            // 租户上下文由下游 DataScopeMiddleware 解析，请求结束后补写在线记录的租户
            if (online is { Times: > 0 } && ctx.Items["TenantId"] is Int32 tenantId && online.TenantId != tenantId)
            {
                online.TenantId = tenantId;
                online.SaveAsync(3_000);
            }

            // 响应完成后追踪HTTP状态码，检测爱虹虫或web扫描攻击
            _accessService.TrackResponse(ctx.Response.StatusCode, ctx.Request.GetDisplayUrl(), ip, user, session);
        }
        catch (Exception ex)
        {
            var uri = HttpExtensions.GetRawUrl(ctx.Request);
            online?.SetError(ex.Message);

            XTrace.Log.Error("[{0}] error [{1}] {2}", uri, ip, ctx.TraceIdentifier);

            LogProvider.Provider?.WriteLog(L.T("Access"), L.T("Error"), false, ex.Message + " " + uri + Environment.NewLine + ex.GetMessage(), user?.Id ?? 0, user + "", ip);

            XTrace.WriteException(ex);

            // 传递给异常处理页面
            ctx.Items["Exception"] = new ErrorModel
            {
                RequestId = DefaultSpan.Current?.TraceId ?? Activity.Current?.Id ?? ctx.TraceIdentifier,
                Uri = uri?.ToUri(),
                Exception = ex
            };

            throw;
        }
        finally
        {
            sw.Stop();

            DAL.LocalFilter = null;
            ManageProvider.UserHost = null;

            // 日志控制
            WriteLogEventArgs.Current.IsWeb = false;
        }
    }

    /// <summary>执行时间字符串</summary>
    public static String DbRunTimeFormat { get; set; } = "Queries {0}, executes {1}, elapsed {2:n0} ms";

    /// <summary>获取执行时间和查询次数等信息</summary>
    /// <param name="ctx"></param>
    /// <returns></returns>
    public static String GetInfo(HttpContext ctx)
    {
        if (ctx.Items[nameof(RunTimeInfo)] is not RunTimeInfo rtinf) return null;

        var inf = String.Format(DbRunTimeFormat,
                                DAL.QueryTimes - rtinf.QueryTimes,
                                DAL.ExecuteTimes - rtinf.ExecuteTimes,
                                rtinf.Watch.ElapsedMilliseconds);

        // 设计时收集执行的SQL语句
        if (SysConfig.Current.Develop)
        {
            var list = rtinf.Sqls;
            if (list != null && list.Count > 0) inf += "<br />" + list.Select(e => HttpUtility.HtmlEncode(e)).Join("<br />" + Environment.NewLine);
        }

        return inf;
    }

    private static IDictionary<String, Object> CreateSession(HttpContext ctx)
    {
        // 准备Session，避免未启用Session时ctx.Session直接抛出异常
        //var ss = ctx.Session;
        var ss = ctx.Features.Get<ISessionFeature>()?.Session;
        if (ss != null && !ss.IsAvailable) ss = null;

        // 关键点在于确定一个唯一的SessionId，没有Session和Cookie时，使用令牌
        var key = ".Cube.Session";
        var sid = "";
        if (sid.IsNullOrEmpty()) sid = ss?.GetString(key);
        if (sid.IsNullOrEmpty()) sid = ctx.Request.Cookies[key];
        if (sid.IsNullOrEmpty()) sid = ctx.Request.Cookies[".AspNetCore.Session"];
        if (sid.IsNullOrEmpty()) sid = ctx.LoadToken();
        if (sid.IsNullOrEmpty())
        {
            sid = Rand.NextString(16);
            if (ss != null)
                ss.SetString(key, sid);
            else
                ctx.Response.Cookies.Append(key, sid);
        }
        else
        {
            // 避免过长
            if (sid.Length > 32) sid = sid.MD5();

            ss?.SetString(key, sid);
        }

        var session = SessionProvider.Instance.GetSession(sid);
        ctx.Items["Session"] = session;

        return session;
    }

    /// <summary>忽略的后缀</summary>
    public static String[] ExcludeSuffixes { get; set; } = new[] {
        ".html", ".htm", ".js", ".css", ".map", ".png", ".jpg", ".gif", ".ico",  // 脚本样式图片
        ".woff", ".woff2", ".svg", ".ttf", ".otf", ".eot"   // 字体
    };
}

/// <summary>运行时间信息</summary>
public class RunTimeInfo
{
    /// <summary>查询次数</summary>
    public Int32 QueryTimes { get; set; }

    /// <summary>执行次数</summary>
    public Int32 ExecuteTimes { get; set; }

    /// <summary>执行耗时</summary>
    public Stopwatch Watch { get; set; }

    /// <summary>查询次数</summary>
    public IList<String> Sqls { get; set; }
}
