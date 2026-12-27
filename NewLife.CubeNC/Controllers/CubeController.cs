using System.Buffers;
using System.ComponentModel;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Cube.Areas.Cube.Controllers;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Web;
using NewLife.Data;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Web;
using Stardust.Storages;
using XCode;
using XCode.Membership;
using static XCode.Membership.User;
using AreaX = XCode.Membership.Area;
using HttpContext = Microsoft.AspNetCore.Http.HttpContext;

namespace NewLife.Cube.Controllers;

/// <summary>魔方前端数据接口</summary>
/// <param name="fileStorage">文件存储服务</param>
/// <param name="tokenService">令牌服务</param>
/// <param name="sources">端点数据源集合</param>
/// <param name="setting">魔方设置</param>
[DisplayName("数据接口")]
public class CubeController(IFileStorage fileStorage, TokenService tokenService, IEnumerable<EndpointDataSource> sources, CubeSetting setting) : ControllerBaseX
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

    #region 服务器信息
    private static readonly String _OS = Environment.OSVersion + "";

    ///// <summary>服务器信息</summary>
    ///// <returns></returns>
    //[Route("[controller]")]
    //public ActionResult Get() => Info(null);

    /// <summary>服务器信息，用户健康检测</summary>
    /// <param name="state">状态信息</param>
    /// <returns></returns>
    [AllowAnonymous]
    public ActionResult Info(String state)
    {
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
    #endregion

    #region 接口信息
    /// <summary>获取所有接口信息</summary>
    /// <returns></returns>
    [AllowAnonymous]
    public ActionResult Apis()
    {
        var set = new List<EndpointDataSource>();
        var eps = new List<String>();
        foreach (var item in _sources)
        {
            if (!set.Contains(item))
            {
                set.Add(item);

                //eps.AddRange(item.Endpoints);
                foreach (var elm in item.Endpoints)
                {
                    var area = elm.Metadata.GetMetadata<AreaAttribute>();
                    var disp = elm.Metadata.GetMetadata<DisplayNameAttribute>();
                    var desc = elm.Metadata.GetMetadata<ControllerActionDescriptor>();
                    var post = elm.Metadata.GetMetadata<HttpPostAttribute>();
                    if (desc == null) continue;

                    //var name = area == null ?
                    //    $"{desc.ControllerName}/{desc.ActionName}" :
                    //    $"{area?.RouteValue}/{desc.ControllerName}/{desc.ActionName}";

                    var sb = new StringBuilder();
                    sb.Append(post != null ? "POST " : "GET ");
                    sb.Append(desc.ControllerName);
                    sb.Append("/");
                    sb.Append(desc.ActionName);
                    sb.Append("(");
                    sb.Append(desc.MethodInfo.GetParameters().Join(",", pi => $"{pi.ParameterType.Name} {pi.Name}"));
                    sb.Append(")");

                    var name = sb.ToString();

                    if (!eps.Contains(name)) eps.Add(name);
                }
            }
        }

        return Json(eps);
    }
    #endregion

    #region 用户
    /// <summary>用户搜索</summary>
    /// <param name="roleId"></param>
    /// <param name="departmentId"></param>
    /// <param name="key"></param>
    /// <returns></returns>
    public ActionResult UserSearch(Int32 roleId = 0, Int32 departmentId = 0, String key = null)
    {
        var page = new PageParameter { PageSize = 20 };

        // 默认排序
        if (page.Sort.IsNullOrEmpty()) page.Sort = "Name";

        var list = XCode.Membership.User.Search(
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
    public ActionResult DepartmentSearch(Int32 parentid = -1, String key = null)
    {
        var page = new PageParameter { PageSize = 20 };

        // 默认排序
        if (page.Sort.IsNullOrEmpty()) page.Sort = "Name";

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
    public ActionResult AreaInfo(Int32 id = 0)
    {
        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, null, L.T("Region not found."));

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
    public ActionResult AreaChilds(Int32 id = 0)
    {
        AreaController.InitAreaData();

        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, null, L.T("Region not found."));

        if (r.Id == 0)
            return Json(0, null, r.Childs.Where(e => e.Enable).Select(e => new { e.Id, e.Name, e.FullName, BigArea = e.GetBig() }).ToArray());
        else
            return Json(0, null, r.Childs.Where(e => e.Enable).Select(e => new { e.Id, e.Name, e.FullName }).ToArray());
    }

    /// <summary>获取地区父级</summary>
    /// <param name="id">查询地区编号</param>
    /// <param name="isContainSelf">是否包含查询的地区</param>
    /// <returns></returns>
    public ActionResult AreaParents(Int32 id = 0, Boolean isContainSelf = false)
    {
        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, null, L.T("Region not found."));

        var list = new List<Object>();
        foreach (var e in r.GetAllParents())
        {
            if (e.Id == 0) continue;
            if (r.Id == 0)
                list.Add(new { e.Id, e.Name, e.FullName, e.ParentId, e.Level, BigArea = e.GetBig() });
            else
                list.Add(new { e.Id, e.Name, e.FullName, e.ParentId, e.Level });
        }

        if (isContainSelf) list.Add(r);

        return Json(0, null, list);
    }

    /// <summary>获取地区所有父级</summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public ActionResult AreaAllParents(Int32 id = 0)
    {
        var r = id <= 0 ? AreaX.Root : AreaX.FindByID(id);
        if (r == null) return Json(500, null, L.T("Region not found."));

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
    public virtual ActionResult Avatar(Int32 id)
    {
        if (id <= 0) throw new ArgumentNullException(nameof(id));

        if (ManageProvider.Provider?.FindByID(id) is not IUser user)
            throw new Exception("User not found: " + id);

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

        // 兼容头像地址为附件接口 URL 的情况（如 /cube/image?id=xxx.jpeg）：
        // 附件仍在时直接返回文件，附件或文件缺失时继续走下方文字头像兜底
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

        // 头像文件不存在时，根据昵称和性别生成 SVG 文字头像
        if (av.IsNullOrEmpty() || !System.IO.File.Exists(av))
        {
            var svg = SvgAvatarService.Generate(user, set.AvatarChars);
            return Content(svg, "image/svg+xml");
        }

        var vs = System.IO.File.ReadAllBytes(av);
        var ct = SvgAvatarService.GetContentType(Path.GetExtension(av));
        return File(vs, ct);
    }
    #endregion

    #region 字典参数        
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

    //    return Ok();
    //}

    /// <summary>
    /// 根据用户、类别及具体的名字保存字典参数到后台
    /// </summary>
    /// <param name="userid">The user identifier.</param>
    /// <param name="category">The category.</param>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    /// <returns></returns>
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

        return Ok();
    }
    #endregion

    #region 附件
    /// <summary>
    /// 访问图片附件
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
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

        // 云存储附件：直接返回预签名Url
        if (!att.IsLocalStorage())
        {
            var url = AttachmentProvider.Provider.GetUrl(att.FilePath);
            if (url.IsNullOrEmpty()) return NotFound(L.T("Attachment file not found."));
            return Redirect(url);
        }

        // 如果附件不存在，则抓取
        var filePath = att.GetFilePath();
        if (!filePath.IsNullOrEmpty() && !System.IO.File.Exists(filePath) && setting.FileStorageFetch && CanRequestFile)
        {
            // 如果本地文件不存在，则从分布式文件存储获取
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

        // 设置文件哈希相关响应头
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

        // 云存储附件：直接返回预签名Url
        if (!att.IsLocalStorage())
        {
            var url = AttachmentProvider.Provider.GetUrl(att.FilePath);
            if (url.IsNullOrEmpty()) return NotFound(L.T("Attachment file not found."));
            return Redirect(url);
        }

        // 如果附件不存在，则抓取
        var filePath = att.GetFilePath();
        if (!filePath.IsNullOrEmpty() && !System.IO.File.Exists(filePath) && setting.FileStorageFetch && CanRequestFile)
        {
            // 如果本地文件不存在，则从分布式文件存储获取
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

        // 设置文件哈希相关响应头
        Response.SetFileHashHeaders(att.Hash);

        PhysicalFileResult result;
        if (!att.ContentType.IsNullOrEmpty() && !att.ContentType.EqualIgnoreCase("application/octet-stream"))
            result = PhysicalFile(filePath, att.ContentType, att.FileName);
        else
            result = PhysicalFile(filePath, "application/octet-stream", att.FileName, true);

        // 开启分段下载
        result.EnableRangeProcessing = true;

        return result;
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

        // 其余分类需要登录
        var user = ManageProvider.User;
        if (user == null) return StatusCode(401);

        // 检查仅所有者可访问的分类：必须是上传人本人
        if (!set.OwnerOnlyAttachmentCategories.IsNullOrEmpty())
        {
            var ownerCats = set.OwnerOnlyAttachmentCategories.Split(',');
            if (ownerCats.Any(c => c.Trim().EqualIgnoreCase(category)) && att.CreateUserId != user.Id)
                return StatusCode(403);
        }

        return null;
    }
    #endregion
}
