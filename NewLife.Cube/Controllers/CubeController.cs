using Stardust.Storages;
using System.Buffers;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Cube.Areas.Cube.Controllers;
using NewLife.Cube.Attributes;
using NewLife.Cube.Entity;
using NewLife.Cube.Membership;
using NewLife.Cube.Models;
using NewLife.Cube.Services;
using NewLife.Cube.Web;
using NewLife.Data;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Web;
using XCode;
using XCode.Membership;
using static XCode.Membership.User;
using NewLife.Cube.ViewModels;
using AreaX = XCode.Membership.Area;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;
using IManageUser = NewLife.Model.IManageUser;

namespace NewLife.Cube.Controllers;

/// <summary>魔方前端数据接口</summary>
/// <param name="pageService"></param>
/// <param name="tokenService"></param>
/// <param name="sources"></param>
/// <param name="fileStorage">分布式文件存储服务</param>
/// <param name="skinManager">前端皮肤管理器，用于站点配置下发当前皮肤标识</param>
[DisplayName("Cube data API")]
[Description("""
    Common APIs that Cube provides to front-end controls, such as user lookup and avatar retrieval.
    """)]
//[ApiExplorerSettings(GroupName = "Cube")]
[Route("[controller]/[action]")]
public class CubeController(PageService pageService, TokenService tokenService, IEnumerable<EndpointDataSource> sources, IFileStorage fileStorage = null, CubeSkinManager skinManager = null) : ControllerBaseX
{
    private readonly IList<EndpointDataSource> _sources = sources.ToList();
    private static String[] _attachmentApis = [nameof(Avatar), nameof(Image), nameof(File)];

    /// <summary>分布式文件存储是否可用于拉取附件。未初始化完成时跳过，避免事件总线尚未创建导致异常</summary>
    private Boolean CanRequestFile => FileStorageExtensions.CanRequestFile(fileStorage);

    #region 拦截
    /// <summary>执行前</summary>
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        // 仅对未标注 [AllowAnonymous] 的接口进行登录校验
        var descriptor = context.ActionDescriptor as ControllerActionDescriptor;
        var allowAnonymous = descriptor?.MethodInfo.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).FirstOrDefault();
        if (allowAnonymous == null && !ValidateToken(descriptor.ActionName))
        {
            var req = context.HttpContext.Request;
            var accept = (req.Headers["Accept"] + "").ToLowerInvariant();

            // 按客户端期望返回：
            // 1) 接受 json -> 返回 Json 封装的401
            if (accept.Contains("json"))
            {
                context.Result = Json(401, L.T("Unauthorized"));
                return;
            }
            // 2) 接受二进制下载或HTML -> 返回HTTP 401状态码
            if (accept.Contains("octet-stream"))
            {
                context.Result = new StatusCodeResult(401);
                return;
            }

            // 3) 其它情况 -> 跳转登录页并携带returl
            var retUrl = req.GetEncodedPathAndQuery();
            var rurl = "~/Admin/User/Login".AppendReturn(retUrl);
            context.Result = new RedirectResult(rurl);
            return;
        }

        // Image/File 的分享令牌在 CheckAttachmentAccess 校验。它是 8 位 UserToken，Url=attachment:{id}。
        // 基类 LoadToken 只保留三段 JWT，非 JWT 会在进动作前抛认证失败。
        if (descriptor != null && descriptor.ActionName.EqualIgnoreCase(nameof(Image), nameof(File))) return;

        base.OnActionExecuting(context);
    }

    /// <summary>执行后</summary>
    /// <param name="context"></param>
    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Exception != null && !context.ExceptionHandled)
        {
            var ex = context.Exception.GetTrue();
            context.Result = Json(0, null, ex);
            context.ExceptionHandled = true;

            if (XTrace.Debug) XTrace.WriteException(ex);

            return;
        }

        base.OnActionExecuted(context);
    }

    private Boolean ValidateToken(String actionName)
    {
        // Image/File 在方法内部做细粒度权限控制，直接放行
        if (actionName.EqualIgnoreCase(nameof(Image), nameof(File))) return true;
        // 其他附件接口（Avatar）使用全局附件验证开关
        if (!CubeSetting.Current.ValidateAttachment && _attachmentApis.Contains(actionName)) return true;

        var logined = ManageProvider.User != null;
        if (logined) return true;

        var token = GetToken(HttpContext);
        if (!token.IsNullOrEmpty())
        {
            var ap = tokenService.FindBySecret(token);
            if (ap != null && ap.Enable)
                logined = true;
            else
            {
                var set = CubeSetting.Current;
                var (app, ex) = tokenService.TryDecodeToken(token, set.JwtSecret);
                // 验签通过（ex == null）且应用有效才放行；验签失败时 ex 非空绝不能放行，防止伪造 JWT 认证绕过
                if (app != null && app.Enable && ex == null) logined = true;
            }

            // 回退到 UserToken 验证，并校验 Url 防止水平越权
            if (!logined)
            {
                var ut = UserToken.FindByToken(token);
                if (ut != null && ut.Enable && !ut.IsExpired(DateTime.Now))
                {
                    var utUrl = ut.Url + "";
                    // attachment: 前缀令牌仅限附件访问（由 CheckAttachmentAccess 处理），此处不放行
                    if (!utUrl.StartsWithIgnoreCase("attachment:"))
                    {
                        // 令牌未锁定 Url → 全局有效；锁定了 Url → 必须与当前请求路径匹配
                        if (utUrl.IsNullOrEmpty())
                            logined = true;
                        else
                        {
                            var tokenPath = utUrl.Split('?')[0];
                            var reqPath = HttpContext.Request.Path.Value + "";
                            if (reqPath.EqualIgnoreCase(tokenPath)) logined = true;
                        }
                    }
                }
            }

            // 兜底：用户 JWT（Subject=用户名）不在 App/UserToken 表时，走统一登录流程解析，
            // 让非浏览器客户端也能用 Bearer 访问 /Cube/* 服务接口；Tenant 校验与吊销校验统一在此完成
            if (!logined && ManageProvider.Provider.TryLogin(HttpContext) != null) logined = true;
        }

        return logined;
    }

    /// <summary>从请求头中获取令牌</summary>
    /// <param name="httpContext"></param>
    /// <returns></returns>
    public static String GetToken(HttpContext httpContext)
    {
        var request = httpContext.Request;
        var token = request.Query["Token"] + "";
        if (token.IsNullOrEmpty()) token = (request.Headers["Authorization"] + "").TrimPrefix("Bearer ");
        if (token.IsNullOrEmpty()) token = request.Headers["X-Token"] + "";
        if (token.IsNullOrEmpty()) token = request.Cookies["Token"] + "";

        return token;
    }
    #endregion

    #region 站点配置
    /// <summary>获取站点配置。为登录页与前台页面提供匿名可缓存的品牌、语言与功能开关</summary>
    /// <param name="tenant">租户标识，支持编号、编码或名称；为空时取当前请求上下文</param>
    /// <returns>站点配置</returns>
    [AllowAnonymous]
    [HttpGet]
    [RateLimit]
    public ActionResult Site(String tenant = null)
    {
        var model = new SiteConfigModel(ResolveTenant(tenant), skinManager?.CurrentName);

        // 站点配置按语言与租户公共缓存，条件请求命中时返回 304
        var notModified = CheckNotModified(model);
        Response.Headers["Cache-Control"] = "public, max-age=60";
        Response.Headers["Vary"] = "Accept-Language, X-Tenant, X-App-Id, Cookie";
        if (notModified) return new EmptyResult();

        return Json(0, null, model);
    }

    private static ITenant ResolveTenant(String tenant)
    {
        if (!tenant.IsNullOrEmpty())
        {
            if (Int32.TryParse(tenant, out var id)) return Tenant.FindById(id);

            return Tenant.FindByCode(tenant) ?? Tenant.FindByName(tenant);
        }

        return TenantContext.Current?.Tenant;
    }
    #endregion

    #region 服务器信息
    private static readonly String _OS = Environment.OSVersion + "";

    /// <summary>健康检测。匿名可访问的最小信息，供探针与负载均衡器使用，不暴露服务器指纹</summary>
    /// <param name="state">状态信息。可选，原样回显用于校验请求链路</param>
    /// <returns>仅包含 status/time/state</returns>
    [AllowAnonymous]
    [HttpGet]
    public ActionResult Health(String state = null)
    {
        var rs = new
        {
            status = "ok",
            time = DateTime.Now,
            state,
        };

        return Json(0, null, rs);
    }

    /// <summary>服务器信息。仅系统管理员可访问，避免匿名泄露操作系统、端口与版本指纹</summary>
    /// <param name="state">状态信息。可选，用于回显校验</param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult Info(String state = null)
    {
        if (!IsSystemAdmin()) return Json(403, L.T("Only available to system administrators."));

        var asmx = AssemblyX.Entry;
        var conn = HttpContext.Connection;
        var remote = conn.RemoteIpAddress;
        if (remote.IsIPv4MappedToIPv6) remote = remote.MapToIPv4();
        var ip = HttpContext.GetUserHost();

        var rs = new
        {
            asmx?.Name,
            asmx?.Title,
            asmx?.FileVersion,
            asmx?.Compile,
            OS = _OS,

            UserHost = ip?.ToString(),
            Remote = remote?.ToString(),
            Port = conn.LocalPort,
            Time = DateTime.Now,
            State = state,
        };

        return Json(0, null, rs);
    }

    private static Boolean IsSystemAdmin()
    {
        var user = ManageProvider.User;
        return user != null && user.Roles.Any(e => e.IsSystem);
    }
    #endregion

    #region 接口信息
    /// <summary>获取所有接口信息。需登录且系统管理员，并开启 CubeSetting.EnableApiExplorer</summary>
    /// <returns>接口清单，不含参数类型名</returns>
    [HttpGet]
    public ActionResult Apis()
    {
        if (!CubeSetting.Current.EnableApiExplorer) return Json(404, null);
        if (!IsSystemAdmin()) return Json(403, L.T("Only available to system administrators."));

        var set = new List<EndpointDataSource>();
        var eps = new List<String>();
        foreach (var item in _sources)
        {
            if (!set.Contains(item))
            {
                set.Add(item);

                foreach (var elm in item.Endpoints)
                {
                    var desc = elm.Metadata.GetMetadata<ControllerActionDescriptor>();
                    var post = elm.Metadata.GetMetadata<HttpPostAttribute>();
                    if (desc == null) continue;

                    var sb = new StringBuilder();
                    sb.Append(post != null ? "POST " : "GET ");
                    sb.Append(desc.ControllerName);
                    sb.Append("/");
                    sb.Append(desc.ActionName);
                    sb.Append("(");
                    // 只输出参数名，不输出类型名，避免泄露内部实体与类型结构
                    sb.Append(desc.MethodInfo.GetParameters().Join(",", pi => pi.Name));
                    sb.Append(")");

                    var name = sb.ToString();

                    if (!eps.Contains(name)) eps.Add(name);
                }
            }
        }

        return Json(0, null, eps);
    }
    #endregion

    #region 用户
    /// <summary>用户搜索</summary>
    /// <param name="roleId"></param>
    /// <param name="departmentId"></param>
    /// <param name="key"></param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult UserSearch(Int32 roleId = 0, Int32 departmentId = 0, String key = null)
    {
        //var exp = new WhereExpression();
        //if (roleId > 0) exp &= _.RoleId == roleId;
        //if (departmentId > 0) exp &= _.DepartmentId == departmentId;
        //exp &= _.Enable == true;
        //if (!key.IsNullOrEmpty()) exp &= _.Code.StartsWith(key) | _.Name.StartsWith(key) | _.DisplayName.StartsWith(key) | _.Mobile.StartsWith(key);

        var page = new PageParameter { PageSize = 20, Sort = "Name" };

        //// 默认排序
        //if (page.Sort.IsNullOrEmpty()) page.Sort = _.Name;

        //var list = XCode.Membership.User.FindAll(exp, page);
        // roleId/departmentId 为 0 表示不按该维度过滤；直接传 0 会被当成“角色/部门编号等于 0”导致关键字搜索永远为空
        var list = Search(
            roleId > 0 ? [roleId] : null,
            departmentId > 0 ? [departmentId] : null,
            true, DateTime.MinValue, DateTime.MinValue, key, page);

        return Json(0, null, list.Select(e => new
        {
            e.Id,
            e.Code,
            e.Name,
            e.DisplayName,
            //e.DepartmentId,
            DepartmentName = e.Department?.ToString(),
        }).ToArray());
    }
    #endregion

    #region 部门
    /// <summary>网点搜索</summary>
    /// <param name="parentid"></param>
    /// <param name="key"></param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult DepartmentSearch(Int32 parentid = -1, String key = null)
    {
        //var exp = new WhereExpression();
        //if (parentid >= 0) exp &= Department._.ParentId == parentid;
        //exp &= Department._.Enable == true & Department._.Visible == true;
        //if (!key.IsNullOrEmpty()) exp &= Department._.Code.StartsWith(key) | Department._.Name.StartsWith(key) | Department._.FullName.StartsWith(key);

        var page = new PageParameter { PageSize = 20, Sort = "Name" };

        //// 默认排序
        //if (page.Sort.IsNullOrEmpty()) page.Sort = Department._.Name;

        //var list = Department.FindAll(exp, page);
        var list = Department.Search(parentid, true, true, key, page);

        return Json(0, null, list.Select(e => new
        {
            e.Id,
            e.Code,
            e.Name,
            e.FullName,
            //e.ManagerId,
            Manager = FindById(e.ManagerId)?.ToString(),
        }).ToArray());
    }
    #endregion

    #region 地区
    /// <summary>地区信息</summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult GetArea(Int32 id = 0)
    {
        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, L.T("Region not found."));

        return Json(0, null, new
        {
            r.Id,
            r.Name,
            r.FullName,
            r.ParentId,
            r.Level,
            r.Path,
            IdPath = r.GetAllParents().Where(e => e.Id > 0).Select(e => e.Id).Join("/"),
            r.ParentPath
        });
    }

    /// <summary>获取地区子级</summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult AreaChilds(Int32 id = 0)
    {
        AreaController.InitAreaData();

        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, L.T("Region not found."));

        if (r.Id == 0)
            return Json(0, null, r.Childs.Where(e => e.Enable).Select(e => new { e.Id, e.Name, e.FullName, e.ParentId, e.Level, BigArea = e.GetBig() }).ToArray());
        else
            return Json(0, null, r.Childs.Where(e => e.Enable).Select(e => new { e.Id, e.Name, e.FullName, e.ParentId, e.Level }).ToArray());
    }

    /// <summary>获取地区父级</summary>
    /// <param name="id">查询地区编号</param>
    /// <param name="isContainSelf">是否包含查询的地区</param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult AreaParents(Int32 id = 0, Boolean isContainSelf = false)
    {
        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, L.T("Region not found."));

        var list = new List<Object>();
        foreach (var e in r.GetAllParents())
        {
            if (e.Id == 0) continue;
            list.Add(ToAreaItem(e, r.Id == 0));
        }

        // 包含自身时使用与祖先相同的字段投影，避免数组中混入整套实体字段
        if (isContainSelf) list.Add(ToAreaItem(r, r.Id == 0));

        return Json(0, null, list);
    }

    /// <summary>地区下拉/级联使用的精简字段投影</summary>
    private static Object ToAreaItem(AreaX area, Boolean withBigArea) => withBigArea
        ? new { area.Id, area.Name, area.FullName, area.ParentId, area.Level, BigArea = area.GetBig() }
        : (Object)new { area.Id, area.Name, area.FullName, area.ParentId, area.Level };

    /// <summary>获取地区所有父级</summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult AreaAllParents(Int32 id = 0)
    {
        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, L.T("Region not found."));

        var rs = new List<AreaX>();
        foreach (var item in r.GetAllParents())
        {
            rs.AddRange(item.Parent.Childs.Where(e => e.Enable));
        }
        rs.AddRange(r.Parent.Childs);

        var list = new List<Object>();
        foreach (var e in rs)
        {
            if (e.ParentId == 0)
                list.Add(new { e.Id, e.Name, e.ParentId, e.Level, BigArea = e.GetBig() });
            else
                list.Add(new { e.Id, e.Name, e.ParentId, e.Level });
        }

        return Json(0, null, list);
    }
    #endregion

    #region 头像
    /// <summary>获取用户头像。头像文件不存在时根据昵称和性别自动生成 SVG 文字头像</summary>
    /// <param name="id">用户编号</param>
    /// <returns></returns>
    [AllowAnonymous]
    [HttpGet]
    [HttpGet("{id}")]
    public virtual ActionResult Avatar(Int32 id)
    {
        // 头像可能失败或跳转到远程地址，先默认禁止缓存；成功返回文件或文字头像时再写入私有缓存头
        AvatarCache.SetNoStore(HttpContext);

        // 如果id为空，尝试从查询路径获取
        if (id <= 0) id = Request.Query["id"].ToInt();
        if (id <= 0) throw new ArgumentNullException(nameof(id));

        var user = ManageProvider.Provider?.FindByID(id) as IUser;
        if (user == null) throw new Exception(L.T("User [{0}] does not exist.", id));

        var set = CubeSetting.Current;
        var av = "";
        if (!user.Avatar.IsNullOrEmpty() && !user.Avatar.StartsWith("/"))
        {
            // 防路径穿越：仅接受纯文件名（无路径分隔符），外部回填头像地址可能含 .. 或子路径
            var name = Path.GetFileName(user.Avatar);
            if (!name.IsNullOrEmpty() && name == user.Avatar)
            {
                av = set.AvatarPath.CombinePath(name).GetBasePath();
                if (!System.IO.File.Exists(av)) av = null;
            }
        }

        // 用于兼容旧代码：按扩展名优先级查找（.png/.svg/.jpg/.gif/.webp）
        if (av.IsNullOrEmpty() && !set.AvatarPath.IsNullOrEmpty())
        {
            var (found, _) = SvgAvatarService.FindAvatarFile(set.AvatarPath, user.Id);
            av = found;
        }

        // 兼容头像地址为附件接口 URL 的情况（如 /cube/image?id=xxx.png）：
        // 解析编号找到附件文件路径，作为普通头像文件路径复用下方逻辑，不经过附件接口
        if (av.IsNullOrEmpty() && !user.Avatar.IsNullOrEmpty() && user.Avatar.StartsWithIgnoreCase("/cube/image?"))
        {
            var p = user.Avatar.IndexOf("?id=", StringComparison.OrdinalIgnoreCase);
            if (p >= 0)
            {
                var attId = user.Avatar[(p + 4)..];
                var q = attId.IndexOf('&');
                if (q >= 0) attId = attId[..q];

                // 去掉仅用于装饰的后缀名
                var e = attId.IndexOf('.');
                if (e > 0) attId = attId[..e];

                if (Attachment.FindById(attId.ToLong()) is { } att)
                {
                    // 云存储附件没有本地文件，直接跳转附件地址；地址不可用时回退文字头像
                    if (!att.IsLocalStorage())
                    {
                        var url = AttachmentProvider.Provider.GetUrl(att.FilePath);
                        if (!url.IsNullOrEmpty()) return Redirect(url);
                    }
                    else
                    {
                        av = att.GetFilePath();
                        if (!av.IsNullOrEmpty() && !System.IO.File.Exists(av)) av = null;
                    }
                }
            }
        }

        // 头像文件不存在时，从用户连接中查找远程头像并触发异步下载到本地（懒加载兜底，对齐 MVC）
        if (av.IsNullOrEmpty() || !System.IO.File.Exists(av))
        {
            if (user is IManageUser muser)
            {
                var bindingService = HttpContext.RequestServices.GetService<Services.Sso.IUserBindingService>();
                var remote = bindingService?.TryFetchRemoteAvatar(muser);
                if (!remote.IsNullOrEmpty()) return Redirect(remote);
            }

            var svg = SvgAvatarService.Generate(user, set.AvatarChars);
            if (AvatarCache.TryCheckNotModified(HttpContext, AvatarCache.GetETag(svg))) return StatusCode(StatusCodes.Status304NotModified);

            return Content(svg, "image/svg+xml");
        }

        var vs = System.IO.File.ReadAllBytes(av);
        var ct = SvgAvatarService.GetContentType(Path.GetExtension(av));
        // 文件头像使用内容哈希强 ETag + 文件修改时间；同名文件被覆盖后 ETag 立即变化
        var lastModified = new DateTimeOffset(System.IO.File.GetLastWriteTimeUtc(av));
        if (AvatarCache.TryCheckNotModified(HttpContext, AvatarCache.GetETag(vs), lastModified)) return StatusCode(StatusCodes.Status304NotModified);

        return File(vs, ct);
    }
    #endregion

    #region 页面配置
    /// <summary>查询一批Code的数据源。需登录，仅接受已加载程序集中的枚举类型</summary>
    /// <param name="codes">枚举类型全名，逗号分隔，最多 20 个</param>
    /// <returns>按 code 分组的选项字典</returns>
    [HttpGet]
    [RateLimit]
    public ActionResult Lookup(String codes)
    {
        if (codes.IsNullOrEmpty()) return Json(CubeCode.ParamError.ToInt(), L.T("Invalid request parameter"));
        if (codes.Length > 2000) return Json(CubeCode.ParamError.ToInt(), L.T("{0} must not exceed {1} characters.", "codes", 2000));

        var names = codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (names.Length > MaxLookupCodes) return Json(CubeCode.ParamError.ToInt(), L.T("{0} must not exceed {1} characters.", "codes", MaxLookupCodes));

        var source = new Dictionary<String, Object>();
        foreach (var code in names)
        {
            // 只从已加载程序集索引枚举类型，避免 Type.GetType 按程序集限定名加载任意程序集
            var type = LovRegistry.FindEnumType(code);
            if (type != null && type.IsEnum)
                source[code] = GetEnumOptions(code, type);
        }

        return Json(0, null, source);
    }

    private const Int32 MaxLookupCodes = 20;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, Dictionary<String, Object>[]> _enumOptions = new();

    private static Dictionary<String, Object>[] GetEnumOptions(String code, Type type) => _enumOptions.GetOrAdd(type, t =>
    {
        var ns = Enum.GetNames(t);
        var vs = Enum.GetValues(t);
        var list = new Dictionary<String, Object>[ns.Length];
        for (var i = 0; i < ns.Length; i++)
        {
            list[i] = new Dictionary<String, Object>
            {
                ["Label"] = ns[i],
                ["Value"] = vs.GetValue(i),
            };
        }

        return list;
    });

    ///// <summary>
    ///// 保存字典参数到后台
    ///// </summary>
    ///// <param name="para">The para.</param>
    ///// <returns></returns>
    ///// <exception cref="System.ArgumentNullException">para</exception>
    //[HttpPost]
    //public ActionResult SaveParameter(Int32 userid, Parameter para)
    //{
    //    if(para == null) throw new ArgumentNullException(nameof(para));
    //    para.SaveAsync();

    //    return Json(0, "ok");
    //}

    /// <summary>
    /// 根据用户、类别及具体的名字保存字典参数到后台
    /// </summary>
    /// <param name="userid">The user identifier.</param>
    /// <param name="category">The category.</param>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    /// <returns></returns>
    [HttpPost]
    public ActionResult SaveLayout(Int32 userid, String category, String name, String value)
    {
        if (!category.EqualIgnoreCase("LayoutSetting"))
            return Json(203, L.T("This operation is not authorized; only system layout settings can be saved."));

        // 防水平越权：仅允许保存当前登录用户自己的布局；系统管理员可代用户设置
        var cur = ManageProvider.User;
        if (cur == null || userid != cur.Id && !cur.Roles.Any(e => e.IsSystem))
            return Json(403, L.T("You can only save your own layout settings."));

        var para = Parameter.GetOrAdd(userid, category, name);
        para.SetItem("Value", value);
        para.Save();

        return Json(0, "ok");
    }

    /// <summary>获取 AI 助手配置。前端浮窗展示所需的开关与配色，由 CubeSetting 配置</summary>
    /// <returns>返回 AISwitch 开关、主色 PrimaryColor 与辅色 SecondaryColor、Mermaid 图表库地址（默认靛蓝紫渐变）</returns>
    [HttpGet]
    public ActionResult GetAiConfig()
    {
        var set = CubeSetting.Current;
        return Json(0, null, new
        {
            set.AISwitch,
            set.AIPrimaryColor,
            set.AISecondaryColor,
            MermaidUrl = set.GetMermaidUrl(),
        });
    }

    /// <summary>获取页面配置信息。列表页、表单页所需显示字段，以及各字段显示方式</summary>
    /// <param name="kind">种类。用于区分不同的前端类型，如Vue/Antd/QuickVue</param>
    /// <param name="page">页面路径。如/admin/user</param>
    /// <returns></returns>
    [HttpGet]
    public ActionResult GetPageConfig(String kind, String page)
    {
        // 调用方参数缺失属于客户端错误：返回 -2 参数错误，避免 ArgumentNullException 变成 500 并泄露内部参数名
        if (page.IsNullOrEmpty()) return Json(CubeCode.ParamError.ToInt(), L.T("Invalid request parameter"));

        var rs = pageService.GetPageConfig(kind, page, CurrentUser?.Id ?? 0);
        return Json(0, null, rs);
    }

    /// <summary>保存页面配置信息。需要自定义部分字段，其它信息由字段列表和适配器动态生成</summary>
    /// <param name="kind">种类。用于区分不同的前端类型，如Vue/Antd/QuickVue</param>
    /// <param name="page">页面路径。如/admin/user</param>
    /// <param name="value">配置对象。作为Body直接Post的Json配置</param>
    /// <returns></returns>
    [HttpPost]
    public ActionResult SetPageConfig(String kind, String page, [FromBody] JsonElement value)
    {
        if (page.IsNullOrEmpty() || value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return Json(CubeCode.ParamError.ToInt(), L.T("Invalid request parameter"));

        // 当前登录用户配置优先；未登录时写全局配置
        var rs = pageService.SetPageConfig(kind, page, value.ToDictionary(), CurrentUser?.Id ?? 0);
        return Json(0, null, rs);
    }

    /// <summary>获取菜单树（按当前登录用户角色过滤，仅返回该用户有权访问的菜单）</summary>
    /// <param name="module">模块名称，如 Admin；为空时返回全部菜单</param>
    /// <returns>菜单树</returns>
    // 参数必须给默认值 = null：.NET 8+ [ApiController] 会把无默认值的非空引用类型参数（Nullable=annotations 下 String 视为不可空）
    // 隐式推断为 [Required]，导致前端无参调用 /Cube/MenuTree 报 “The module field is required.”，登录后左侧无菜单。
    [HttpGet]
    public ActionResult MenuTree(String module = null) => Json(0, null, BuildMenuTree(module));

    private IList<MenuTree> BuildMenuTree(String module)
    {
        var fact = ManageProvider.Menu;
        var menus = fact.Root.Childs;

        // 根据模块过滤菜单
        if (module.EqualIgnoreCase("base"))
        {
            var ms = menus.FirstOrDefault(e => e.Name.EqualIgnoreCase("base"))?.Childs ?? [];
            foreach (var item in menus)
            {
                if (!item.Name.EqualIgnoreCase("base") && item.Childs.All(e => e.Childs.Count == 0))
                    ms.Add(item);
            }
            menus = ms;
        }
        else if (!module.IsNullOrEmpty())
            menus = menus.FirstOrDefault(e => e.Name.EqualIgnoreCase(module))?.Childs ?? [];

        // 如果顶级只有一层，并且至少有三级目录，则提升一级
        if (menus.Count == 1 && menus[0].Childs.All(m => m.Childs.Count > 0)) { menus = menus[0].Childs; }

        // 按当前用户角色过滤菜单：
        // allowedIds       —— 当前用户角色可访问的菜单Id集合（来自各角色的 Resources）
        // permissionedIds —— 被纳入权限系统的菜单Id集合（任一角色分配过即视为“已声明所需权限”）
        // 规则：未声明所需权限的菜单默认有权限（对所有登录用户可见）；已声明的仅对拥有该权限的角色可见
        // 多租户门控：未开启多租户时，隐藏所有租户相关菜单（控制器声明了 MenuModes.Tenant 的）
        // 说明：Visible=false 的隐藏菜单（如 [Menu(0,false)] 的 UserOnline/UserStat）也保留返回，
        //       前端用它解析标签页标题等；导航渲染时按 Visible 字段自行过滤
        var user = ManageProvider.Provider.Current as IUser;
        var set = CubeSetting.Current;
        var allowTenant = set.EnableTenant;
        // 关闭文件管理时跳过该菜单，避免点进去被授权过滤器直接拒绝
        var allowFile = set.EnableFileManager;
        var allowedIds = user?.Roles?.SelectMany(r => r.Resources).ToArray() ?? [];
        var permissionedIds = Role.FindAll().SelectMany(r => r.Resources).ToArray();

        Boolean IsAccessible(IMenu m) => (allowedIds.Contains(m.Id) || !permissionedIds.Contains(m.Id))
            && (allowTenant || !NewLife.Cube.Membership.MenuHelper.IsTenantMenu(m))
            && (allowFile || !NewLife.Cube.Membership.MenuHelper.IsFileManagerMenu(m))
            // 跨宿主共享菜单数据时，隐藏本站点未部署控制器的菜单（如 MVC 版读到的“值集管理”）
            && m.IsMenuAvailable();

        menus = NewLife.Cube.Membership.MenuHelper.FilterAvailable(menus.Where(IsAccessible).ToList());

        var menuTree = ViewModels.MenuTree.GetMenuTree(pMenuTree =>
        {
            // 递归按当前用户角色过滤子菜单
            var parent = fact.FindByID(pMenuTree.Id);
            var subMenus = parent?.Childs?.Where(IsAccessible).ToList() as IList<IMenu> ?? [];
            return subMenus;
        }, list =>
        {
            if (list == null || list.Count == 0) return null;
            var menuList = (from menu in list
                            let source = menu.DisplayName.IsNullOrEmpty() ? menu.Name : menu.DisplayName
                            select new ViewModels.MenuTree
                            {
                                Id = menu.Id,
                                Name = menu.Name,
                                DisplayName = NewLife.Cube.Membership.MenuHelper.GetDisplayName(menu),
                                Remark = menu.Remark,
                                FullName = menu.FullName,
                                Url = ViewModels.MenuTree.NormalizeUrl(menu.Url),
                                Icon = menu.Icon,
                                Visible = menu.Visible,
                                Searchable = menu.IsSearchable(),
                                NewWindow = menu.NewWindow,
                                ParentId = menu.ParentId,
                                Permissions = NewLife.Cube.Membership.MenuHelper.GetPermissions(menu),
                                // 拼音按库中源文显示名计算，英文界面下也能用中文拼音搜索
                                PinYin = NewLife.Common.PinYin.Get(source),
                                Initials = NewLife.Common.PinYin.GetFirst(source),
                            }).ToList();
            return menuList.Count > 0 ? menuList : null;
        }, menus);

        return menuTree;
    }
    #endregion

    #region 附件
    /// <summary>
    /// 访问图片附件
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet]
    public async Task<ActionResult> Image(String id)
    {
        if (id.IsNullOrEmpty()) return NotFound(L.T("Invalid attachment id."));

        // 去掉仅用于装饰的后缀名
        var p = id.IndexOf('.');
        if (p > 0) id = id[..p];

        var att = Attachment.FindById(id.ToLong());
        if (att == null) return NotFound(L.T("Attachment info not found."));

        // 细粒度附件访问权限校验
        var denied = CheckAttachmentAccess(att);
        if (denied != null) return denied;

        att.Downloads++;
        att.LastDownload = DateTime.Now;
        att.SaveAsync(5_000);

        // 云存储附件：直接返回预签名Url
        if (!att.IsLocalStorage())
        {
            var url = AttachmentProvider.Provider.GetUrl(att.FilePath);
            if (url.IsNullOrEmpty()) return NotFound(L.T("Attachment file not found."));
            return Redirect(url);
        }

        // 如果附件不存在，则抓取
        var filePath = att.GetFilePath();
        var setting = CubeSetting.Current;
        if (!filePath.IsNullOrEmpty() && !System.IO.File.Exists(filePath) && setting.FileStorageFetch && CanRequestFile)
        {
            // 本地缺失时先向其他节点索取，再尝试原始来源地址。
            await fileStorage.RequestFileAsync(att.Id, att.FilePath, "file not found");
            await Task.Delay(setting.FileStorageFetchTimeout);
        }
        if (filePath.IsNullOrEmpty() || !System.IO.File.Exists(filePath))
        {
            var url = att.Source;
            if (url.IsNullOrEmpty()) return NotFound(L.T("Attachment file not found."));

            var rs = await att.Fetch(url);
            if (!rs) return NotFound(L.T("Failed to fetch remote attachment."));

            filePath = att.GetFilePath();
        }
        if (filePath.IsNullOrEmpty() || !System.IO.File.Exists(filePath)) return NotFound(L.T("Attachment file does not exist."));

        // 竞速下载按响应头中的预期哈希选择源节点，缺失时即使返回200也不会选中。
        Response.SetFileHashHeaders(att.Hash);

        if (!att.ContentType.IsNullOrEmpty())
            return PhysicalFile(filePath, att.ContentType, att.FileName);
        else
            return PhysicalFile(filePath, "image/png", att.FileName);
    }

    /// <summary>
    /// 访问附件
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet]
    public async Task<ActionResult> File(String id)
    {
        if (id.IsNullOrEmpty()) return NotFound(L.T("Invalid attachment id."));

        // 去掉仅用于装饰的后缀名
        var p = id.IndexOf('.');
        if (p > 0) id = id[..p];

        var att = Attachment.FindById(id.ToLong());
        if (att == null) return NotFound(L.T("Attachment info not found."));

        // 细粒度附件访问权限校验
        var denied = CheckAttachmentAccess(att);
        if (denied != null) return denied;

        att.Downloads++;
        att.LastDownload = DateTime.Now;
        att.SaveAsync(5_000);

        // 云存储附件：直接返回预签名Url
        if (!att.IsLocalStorage())
        {
            var url = AttachmentProvider.Provider.GetUrl(att.FilePath);
            if (url.IsNullOrEmpty()) return NotFound(L.T("Attachment file not found."));
            return Redirect(url);
        }

        // 如果附件不存在，则抓取
        var filePath = att.GetFilePath();
        var setting = CubeSetting.Current;
        if (!filePath.IsNullOrEmpty() && !System.IO.File.Exists(filePath) && setting.FileStorageFetch && CanRequestFile)
        {
            // 本地缺失时先向其他节点索取，再尝试原始来源地址。
            await fileStorage.RequestFileAsync(att.Id, att.FilePath, "file not found");
            await Task.Delay(setting.FileStorageFetchTimeout);
        }
        if (filePath.IsNullOrEmpty() || !System.IO.File.Exists(filePath))
        {
            var url = att.Source;
            if (url.IsNullOrEmpty()) return NotFound(L.T("Attachment file not found."));

            var rs = await att.Fetch(url);
            if (!rs) return NotFound(L.T("Failed to fetch remote attachment."));

            filePath = att.GetFilePath();
        }
        if (filePath.IsNullOrEmpty() || !System.IO.File.Exists(filePath)) return NotFound(L.T("Attachment file does not exist."));

        // 与 Image 保持相同的文件哈希响应，复用框架现有格式。
        Response.SetFileHashHeaders(att.Hash);

        if (!att.ContentType.IsNullOrEmpty() && !att.ContentType.EqualIgnoreCase("application/octet-stream"))
            return PhysicalFile(filePath, att.ContentType, att.FileName);
        else
            return PhysicalFile(filePath, "application/octet-stream", att.FileName, true);
    }
    #endregion

    #region 权限辅助
    /// <summary>检查附件访问权限</summary>
    /// <param name="att">附件对象</param>
    /// <returns>null=允许访问；StatusCode(401)=未登录；StatusCode(403)=无权限</returns>
    private ActionResult CheckAttachmentAccess(Attachment att)
    {
        var set = CubeSetting.Current;

        // 全局关闭验证 → 所有人公开访问所有附件
        if (!set.ValidateAttachment) return null;

        var category = att.Category + "";

        // 通用图片上传专属分类：登录背景与编辑器图片可直读；不放开其他附件或其他分类。
        if (category == "UploadImage_editor"
            && att.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true)
            return att.Enable ? null : StatusCode(401);

        // 检查公开分类：无需登录即可访问
        if (!set.PublicAttachmentCategories.IsNullOrEmpty())
        {
            var publicCats = set.PublicAttachmentCategories.Split(',');
            if (publicCats.Any(c => c.Trim().EqualIgnoreCase(category))) return null;
        }

        // 检查分享令牌：未登录时凭有效 UserToken 也可访问该附件
        var shareToken = GetToken(HttpContext);
        if (!shareToken.IsNullOrEmpty())
        {
            var ut = UserToken.FindByToken(shareToken);
            // 只追加到当前请求埋点，不新增网络请求，不记录令牌原文。
            var tokenResult = GetAttachmentTokenResult(ut, att.Id, DateTime.Now);
            DefaultSpan.Current?.AppendTag(new { attachmentId = att.Id, attachmentTokenResult = tokenResult, tokenPresent = true });
            if (ut != null && ut.Enable && !ut.IsExpired(DateTime.Now) && ut.Url.EqualIgnoreCase($"attachment:{att.Id}"))
            {
                // 更新使用统计
                var ip = HttpContext.GetUserHost() + "";
                ut.Times++;
                if (ut.FirstTime.Year < 2000)
                {
                    ut.FirstIP = ip;
                    ut.FirstTime = DateTime.Now;
                }
                ut.LastIP = ip;
                ut.LastTime = DateTime.Now;
                ut.SaveAsync(5_000);

                return null;
            }
        }
        else
            DefaultSpan.Current?.AppendTag(new { attachmentId = att.Id, attachmentTokenResult = "token_missing", tokenPresent = false });

        // 其余分类需要登录
        var user = ManageProvider.User;
        if (user == null)
        {
            DefaultSpan.Current?.AppendTag(new { attachmentId = att.Id, attachmentAccess = "unauthorized", httpStatus = 401 });
            return StatusCode(401);
        }

        // 检查仅所有者可访问的分类：必须是上传人本人
        if (!set.OwnerOnlyAttachmentCategories.IsNullOrEmpty())
        {
            var ownerCats = set.OwnerOnlyAttachmentCategories.Split(',');
            if (ownerCats.Any(c => c.Trim().EqualIgnoreCase(category)) && att.CreateUserId != user.Id)
                return StatusCode(403);
        }

        return null;
    }

    internal static String GetAttachmentTokenResult(UserToken token, Int64 attachmentId, DateTime now)
    {
        if (token == null) return "token_not_found";
        if (!token.Enable) return "token_disabled";
        if (token.Expire <= now) return "token_expired";
        if (!token.Url.EqualIgnoreCase($"attachment:{attachmentId}")) return "attachment_mismatch";
        return "accepted";
    }
    #endregion
}
