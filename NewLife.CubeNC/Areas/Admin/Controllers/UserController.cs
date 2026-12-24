using System.ComponentModel;
using System.Text;
using System.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Caching;
using NewLife.Common;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube.Common;
using NewLife.Cube.Entity;
using NewLife.Cube.Membership;
using NewLife.Cube.Models;
using NewLife.Cube.Services;
using NewLife.Cube.Services.Sso;
using NewLife.Cube.ViewModels;
using NewLife.Data;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Security;
using NewLife.Web;
using XCode;
using XCode.Membership;
using static XCode.Membership.User;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>用户控制器</summary>
[DataPermission(null, "Id={#userId}")]
[DisplayName("用户")]
[Description("系统基于角色授权，每个角色对不同的功能模块具备添删改查以及自定义权限等多种权限设定。")]
[AdminArea]
[Menu(100, true, Icon = "fa-user", HelpUrl = "https://newlifex.com/cube/cube_security", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class UserController : EntityController<User, UserModel>
{
    /// <summary>用于防爆破登录。即使内存缓存，也有一定用处，最糟糕就是每分钟重试次数等于集群节点数的倍数</summary>
    private readonly ICache _cache;
    private readonly PasswordService _passwordService;
    private readonly UserService _userService;
    private readonly ITracer _tracer;
    private readonly ITenantContext _tenantContext;

    private Boolean _isMobile { get; set; } = false;

    static UserController()
    {
        ListFields.RemoveField("Avatar", "RoleIds", "Online", "Age", "Birthday", "LastLoginIP", "RegisterIP", "RegisterTime");
        ListFields.RemoveField("Phone", "Code", "Question", "Answer", "MailVerified", "MobileVerified");
        ListFields.RemoveField("MailVerified", "MobileVerified");
        ListFields.RemoveField("Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6");
        ListFields.RemoveUpdateField();
        ListFields.RemoveField("Remark");

        {
            var df = ListFields.AddListField("AvatarImage", "Name");
            df.Header = "";
            //df.Text = "<img src=\"{Avatar}\" style=\"width:64px;height:64px;\" />";
            //df.Url = "/Admin/User/Edit?id={Id}";
            // 始终显示头像列：无头像文件时由 MyAvatar 回退到 /Cube/Avatar 端点兜底生成 SVG 文字头像
            // 使用ILinkExtend，高度定制头像超链接
            df.AddService(new MyAvatar());
            df.Title = "{Remark}";
        }
        {
            var df = ListFields.GetField("Name") as ListField;
            df.Url = "/Admin/User/Edit?id={Id}";
            df.Target = "_blank";
        }
        {
            var df = ListFields.GetField("DisplayName") as ListField;
            df.Url = "/Admin/User/Edit?id={Id}";
            df.Target = "_blank";
            df.Title = "{Remark}";
        }

        {
            var df = AddFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => Role.FindAllWithCache().Where(x => x.Enable).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleName");
        }
        {
            var df = EditFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => Role.FindAllWithCache().Where(x => x.Enable).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleName");
        }

        {
            var df = AddFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().Where(x => x.Enable).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleNames");
        }
        {
            var df = EditFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().Where(x => x.Enable).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleNames");
        }
        {
            AddFormFields.GroupVisible = (entity, group) => (entity as User).Id == 0 && group != "Extended" && group != L.T("Extended");
        }
        {
            var ff = AddFormFields.GetField("AreaId") as FormField;
            // 使用area4视图
            ff.ItemView = "_Area4";
        }
        {
            var ff = EditFormFields.GetField("AreaId") as FormField;
            //ff.ItemView = "_Area3";
            // 使用area4组件
            ff.ItemType = "area4";
        }
    }

    class MyAvatar : ILinkExtend
    {
        public String Resolve(DataField field, IModel data)
        {
            var user = data as User;
            // 本地有头像文件 → GetAvatarUrl 返回可访问地址；否则回退到 /Cube/Avatar 端点，由服务端兜底生成 SVG 文字头像
            var src = user.GetAvatarUrl() ?? $"/Cube/Avatar?id={user.Id}";
            return $"<a href=\"/Admin/User/Edit?id={user.Id}\" target=\"_blank\"><img src=\"{src}\" style=\"width:32px;height:32px;\" /></a>";
        }
    }

    /// <summary>已重载。</summary>
    /// <param name="filterContext"></param>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        base.OnActionExecuting(filterContext);

        var uAgent = Request.Headers["User-Agent"] + "";
        _isMobile = uAgent.Contains("Android") || uAgent.Contains("iPhone") || uAgent.Contains("iPad");

        if (filterContext.ActionDescriptor is ControllerActionDescriptor act &&
            act.ActionName.EqualIgnoreCase(nameof(Detail), nameof(Edit), nameof(Info), nameof(ChangePassword), nameof(Binds), nameof(TenantSetting)))
        {
            PageSetting.NavView = "_User_Nav";
            PageSetting.EnableNavbar = false;
        }
    }

    /// <summary>实例化用户控制器</summary>
    /// <param name="passwordService"></param>
    /// <param name="cacheProvider"></param>
    /// <param name="userService"></param>
    /// <param name="tracer"></param>
    /// <param name="tenantContext">租户上下文</param>
    public UserController(PasswordService passwordService, ICacheProvider cacheProvider, UserService userService, ITracer tracer, ITenantContext tenantContext)
    {
        _passwordService = passwordService;
        _cache = cacheProvider.Cache;
        _userService = userService;
        _tracer = tracer;
        _tenantContext = tenantContext;
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<User> Search(Pager p)
    {
        var id = p["id"].ToInt(-1);
        if (id > 0)
        {
            var list = new List<User>();
            var entity = FindById(id);
            if (entity != null)
            {
                // 不向浏览器输出密码
                entity.Password = null;
                list.Add(entity);
            }
            return list;
        }

        // 角色搜索多选提交 roleId=1,2（前端字段名 camelCase），兼容 roleIds 复数参数与旧字段名 roleID
        var roleIds = p["roleIds"].SplitAsInt();
        if (roleIds.Length == 0) roleIds = p["roleId"].SplitAsInt();
        if (roleIds.Length == 0) roleIds = p["roleID"].SplitAsInt();
        var departmentIds = p["departmentId"].SplitAsInt();
        var areaIds = p["areaId"].SplitAsInt("/");
        var enable = p["enable"]?.ToBoolean();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        var key = p["q"];

        if (areaIds.Length > 0)
        {
            var rs = areaIds.ToList();
            var r = Area.FindByID(areaIds[areaIds.Length - 1]);
            if (r != null)
            {
                // 城市，要下一级
                if (r.Level == 2)
                {
                    rs.AddRange(r.Childs.Select(e => e.Id));
                }
                // 省份，要下面两级
                else if (r.Level == 1)
                {
                    rs.AddRange(r.Childs.Select(e => e.Id));
                    foreach (var item in r.Childs)
                    {
                        rs.AddRange(item.Childs.Select(e => e.Id));
                    }
                }
            }
            areaIds = rs.ToArray();
        }

        IList<User> list2 = [];

        // 只读取租户相关的用户
        //var tencentId = ManagerProviderHelper.GetTenantId(HttpContext);
        var tencentId = _tenantContext.TenantId;
        if (tencentId > 0)
        {
            list2 = XCode.Membership.User.SearchWithTenant(tencentId, roleIds, departmentIds, areaIds, enable, start, end, key, p);
        }
        else
        {
            list2 = XCode.Membership.User.Search(roleIds, departmentIds, areaIds, enable, start, end, key, p);
        }

        foreach (var user in list2)
        {
            user.Password = null;
        }

        return list2;
    }

    /// <summary>当前登录用户是否为系统角色。非系统角色在用户页只读，资料编辑走用户中心</summary>
    /// <returns></returns>
    private static Boolean IsSystemRole()
    {
        var user = ManageProvider.User;
        return user != null && user.Roles.Any(e => e.IsSystem);
    }

    /// <summary>表单，添加/修改</summary>
    /// <param name="id">主键。可能为空（表示添加），所以用字符串而不是整数</param>
    /// <returns></returns>
    public override ActionResult Edit(String id)
    {
        // 用户页对非系统角色只读：管理表单不可进入，资料编辑统一走用户中心（基本信息页）
        if (!IsSystemRole()) return RedirectToAction(nameof(Info));

        return base.Edit(id);
    }

    /// <summary>验证实体对象</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    protected override Boolean Valid(User entity, DataObjectMethodType type, Boolean post)
    {
        if (!post)
        {
            // 清空密码，不向浏览器输出
            //entity.Password = null;
            entity["Password"] = null;
        }

        if (post && !IsSystemRole())
        {
            // 用户页对非系统角色只读：仅支持查看本人信息，角色/部门/启用等管理字段一律禁止写入
            // （含租户上下文；租户成员角色分配走 TenantUserController，个人资料编辑走用户中心）
            throw new Exception("User page is read-only for non-system roles; edit your profile in the user center!");
        }

        if (post && type == DataObjectMethodType.Update)
        {
            var ds = (entity as IEntity).Dirtys;
            if (ds["Password"])
            {
                if (entity.Password.IsNullOrEmpty())
                    ds["Password"] = false;
                else
                    entity.Password = ManageProvider.Provider.PasswordProvider.Hash(entity.Password);
            }

            if (!entity.RoleIds.IsNullOrEmpty())
            {
                // 角色组存库为包裹逗号，搜索按 ",id," 包含匹配。提交可能是 "1,3"，这里统一归一；无有效编号视为空。
                var ids = entity.RoleIds.SplitAsInt();
                var list = new List<Int32>();
                foreach (var id in ids)
                {
                    if (id > 0 && !list.Contains(id)) list.Add(id);
                }

                var normalized = list.Count == 0 ? null : "," + String.Join(",", list) + ",";
                if (!String.Equals(entity.RoleIds, normalized, StringComparison.Ordinal)) entity.RoleIds = normalized;
            }
        }

        return base.Valid(entity, type, post);
    }

    /// <summary>用户表格导入必须包含账号名称，用于识别新增与更新。</summary>
    protected override String[] GetRequiredImportColumns(IEntityFactory factory)
        => factory == Factory ? [nameof(XCode.Membership.User.Name)] : [];

    /// <inheritdoc />
    protected override Int32 OnMerge(IEntityFactory factory, IList<IEntity> list, ImportContext context)
        => factory == Factory && context.Fields != null
            ? MergeImportByKey(factory, list, context, nameof(XCode.Membership.User.Name))
            : base.OnMerge(factory, list, context);

    /// <summary>导入数据。批量导入绕过 Valid 直接批量写入，同样禁止非系统角色使用</summary>
    /// <param name="factory">实体工厂</param>
    /// <param name="list">新数据列表</param>
    /// <param name="context">导入上下文</param>
    /// <returns></returns>
    protected override Int32 OnImport(IEntityFactory factory, IList<IEntity> list, ImportContext context)
    {
        // 用户页对非系统角色只读：批量导入属于写入旁路，一并禁止
        if (!IsSystemRole()) throw new Exception("User page is read-only for non-system roles; bulk import is not allowed!");

        return base.OnImport(factory, list, context);
    }

    #region 登录注销
    /// <summary>登录</summary>
    /// <returns></returns>
    [AllowAnonymous]
    public ActionResult Login()
    {
        var returnUrl = GetRequest("r");
        if (returnUrl.IsNullOrEmpty()) returnUrl = GetRequest("ReturnUrl");

        // 如果已登录，直接跳转
        if (ManageProvider.User != null)
        {
            if (Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            else
                return RedirectToAction("Index", "Index", new { page = returnUrl });
        }

        // 是否已完成第三方登录
        var logId = Session["Cube_OAuthId"].ToLong();

        // 如果禁用本地登录，且只有一个第三方登录，直接跳转，构成单点登录
        var tenantId = _tenantContext.TenantId;
        var ms = OAuthConfig.GetValids(tenantId, GrantTypes.AuthorizationCode);
        var set = CubeSetting.Current;
        if (ms != null && !set.AllowLogin)
        {
            if (logId > 0) throw new Exception("Third-party sign-in completed, but no local user can be bound and auto-registration is off; turn on auto-registration for the OAuth application");

            // 没有任何第三方登录渠道，且短信/邮箱登录也未开启时明确报错；
            // 不得静默重开密码登录（旧实现 set.AllowLogin=true 仅影响页面展示，服务层已强制拦截账密登录，
            // 两者叠加会陷入"页面有表单却登录不了"的困惑状态）
            if (ms.Count == 0 && !set.EnableSms && !set.EnableMail)
                throw new Exception("Password sign-in is disabled and no third-party channel is configured; enable SSO sign-in on an OAuth application first");

            // 只有一个，跳转
            if (ms.Count == 1)
            {
                var url = $"~/Sso/Login?name={ms[0].Name}";
                if (!returnUrl.IsNullOrEmpty()) url += "&r=" + HttpUtility.UrlEncode(returnUrl);

                return Redirect(url);
            }
        }

        // 部分提供支持应用内免登录，直接跳转
        if (ms != null && ms.Count > 0 && logId == 0 && GetRequest("autologin") != "0")
        {
            var agent = Request.Headers.UserAgent + "";
            if (!agent.IsNullOrEmpty())
            {
                foreach (var item in ms)
                {
                    var client = OAuthClient.Create(tenantId, item.Name);
                    if (client != null && client.Support(agent))
                    {
                        var url = $"~/Sso/Login?name={item.Name}";
                        if (!returnUrl.IsNullOrEmpty()) url += "&r=" + HttpUtility.UrlEncode(returnUrl);

                        return Redirect(url);
                    }
                }
            }
        }

        //ViewBag.IsShowTip = XCode.Membership.User.Meta.Count == 1;
        //ViewBag.ReturnUrl = returnUrl;

        var model = GetViewModel(returnUrl);
        model.OAuthItems = ms.Where(e => e.Visible).ToList();

        // 登录前租户上下文：?tenant=编号|编码|名称，非法时给出明确提示，不静默落到别的租户
        var tenantKey = GetRequest("tenant");
        var tenantError = "";
        var loginTenant = set.EnableTenant ? ResolveLoginTenant(tenantKey, out tenantError) : null;
        if (!tenantError.IsNullOrEmpty()) ViewData["LoginTenantError"] = tenantError;

        // 登录页匿名访问，不要在视图里查库：把租户提示所需数据一次性算好交给视图
        var loginCfg = new LoginConfigModel(loginTenant);
        var loginOptions = loginCfg.LoginTenantSwitch
            ? loginCfg.Tenants.Select(e => new TenantOptionModel { Id = e.Id, Code = e.Code, Name = e.Name }).ToList()
            : [];
        // 开启「登录页显示租户」时，未指定租户必须回落到一个明确租户：
        // 只带 ?tenant= 或只依赖请求上下文时，直接访问登录页会既不提示正在登录哪个租户，
        // 登录表单也不带 tenantid，用户会进到默认租户而毫不知情。
        // 回落不到任何租户时（租户表为空）保持原行为，不能给一张空白提示条。
        // 显式写了非法租户时只给错误提示，不回落：否则提示与「正在登录：默认租户」同时出现，
        // 用户会以为租户其实是有效的，反而更容易进错租户。
        if ((loginCfg.LoginShowTenant || loginCfg.LoginTenantSwitch) && loginTenant == null && tenantError.IsNullOrEmpty())
        {
            loginTenant = ResolveLoginTenant(null, out var _ignore) ?? ResolveDefaultTenant();
            if (loginTenant != null)
            {
                loginCfg = new LoginConfigModel(loginTenant);
                loginOptions = loginCfg.LoginTenantSwitch
                    ? loginCfg.Tenants.Select(e => new TenantOptionModel { Id = e.Id, Code = e.Code, Name = e.Name }).ToList()
                    : [];
            }
        }
        ViewData["LoginConfig"] = BuildLoginTenantContext(loginCfg, loginTenant, loginOptions);
        if (loginTenant != null || loginCfg.LoginShowTenant)
        {
            if (loginTenant != null) model.DisplayName = loginTenant.Name;
            if (!loginTenant?.Logo.IsNullOrEmpty() == true) model.Logo = loginTenant.Logo;
        }

        var key = DateTime.Now.Ticks.ToString();
        var dicKey = _cache.GetOrAdd(key, k => NCreateKeyPair(), 300);
        ViewData["ChallengeKey"] = new KeyValuePair<String, String>(key, dicKey.Item1);

        return _isMobile ? View("MLogin", model) : View(model);
    }

    /// <summary>把登录配置模型整理成视图可直接消费的租户上下文快照</summary>
    /// <param name="cfg">登录配置模型（下拉数据源）</param>
    /// <param name="tenant">已解析的登录租户，可为空</param>
    /// <param name="options">可切换租户选项</param>
    /// <returns>登录页租户上下文</returns>
    private static LoginTenantContext BuildLoginTenantContext(LoginConfigModel cfg, Tenant tenant, IList<TenantOptionModel> options) => new()
    {
        Id = tenant?.Id ?? 0,
        Code = tenant?.Code,
        TenantName = cfg.TenantName,
        ShowTenant = cfg.LoginShowTenant,
        TenantSwitch = cfg.LoginTenantSwitch,
        Tenants = options,
    };

    /// <summary>解析登录页租户。优先 ?tenant=，其次请求上下文（Cookie/请求头），非法时返回空并给出提示</summary>
    /// <param name="key">登录链接带来的租户标识（编号/编码/名称）</param>
    /// <param name="error">非法标识的错误提示，合法或未指定时为 null</param>
    /// <returns>租户实体；未开启多租户或未指定租户时返回 null</returns>
    private Tenant ResolveLoginTenant(String key, out String error)
    {
        error = null;

        if (key.IsNullOrEmpty()) return Tenant.FindById(_tenantContext.TenantId);

        var tenant = ResolveTenant(key);

        // 显式写了租户但解析不到（不存在/已停用），给提示而不是静默回退到默认租户
        if (tenant == null || !tenant.Enable) error = L.T("The specified tenant does not exist or is disabled");

        return tenant;
    }

    /// <summary>取一个可用的默认租户，用于登录页未带租户标识且请求上下文无租户的匿名访问</summary>
    /// <remarks>
    /// 匿名访问登录页时请求上下文没有租户（TenantId=0），此时若不回落，开启「登录页显示租户」也拿不到租户名，
    /// 既不提示正在登录哪个租户，登录表单也不会带上 tenantid，用户会进到默认租户而毫不知情。
    /// 只在租户表里有启用租户时回落，与后台其它「未指定租户取默认租户」的语义保持一致。
    /// </remarks>
    /// <returns>编号最小的启用租户；没有启用租户时返回 null</returns>
    private static Tenant ResolveDefaultTenant() => Tenant.FindAllWithCache().Where(e => e.Enable).OrderBy(e => e.Id).FirstOrDefault();

    /// <summary>按编号、编码或名称查找启用的租户</summary>
    /// <param name="key">租户标识</param>
    /// <returns>租户实体，找不到返回 null</returns>
    private static Tenant ResolveTenant(String key)
    {
        var id = key.ToInt(0);
        if (id > 0)
        {
            var byId = Tenant.FindById(id);
            if (byId != null) return byId;
        }

        var list = Tenant.FindAllWithCache();
        return list.FirstOrDefault(e => e.Code.EqualIgnoreCase(key)) ?? list.FirstOrDefault(e => e.Name.EqualIgnoreCase(key));
    }

    private LoginViewModel GetViewModel(String returnUrl)
    {
        var set = CubeSetting.Current;
        var model = new LoginViewModel
        {
            DisplayName = CubeLocalization.GetSystemName(),

            AllowLogin = set.AllowLogin,
            AllowRegister = set.AllowRegister,
            EnableSms = set.EnableSms,
            EnableMail = set.EnableMail,
            //AutoRegister = set.AutoRegister,

            EnablePasswordComplexity = set.EnablePasswordComplexity,
            PasswordStrength = set.PaswordStrength,

            LoginTip = set.LoginTip,
            ResourceUrl = set.ResourceUrl,
            ReturnUrl = returnUrl,

            //OAuthItems = ms,
        };

        // 默认登录提示，没有新用户之前
        if (model.LoginTip.IsNullOrEmpty() && XCode.Membership.User.Meta.Count <= 1)
            model.LoginTip = L.T("The first registered user becomes the administrator. The default account is admin/admin; third-party sign-in is recommended.");

        if (model.ResourceUrl.IsNullOrEmpty()) model.ResourceUrl = "/Content";
        model.ResourceUrl = model.ResourceUrl.TrimEnd('/');

        // 是否使用Sso登录
        var appId = GetRequest("ssoAppId").ToInt();
        var app = App.FindById(appId);
        if (app != null)
        {
            model.DisplayName = app + "";
            model.Logo = app.Logo;
        }

        return model;
    }

    /// <summary>密码登录</summary>
    /// <returns></returns>
    [HttpPost()]
    [AllowAnonymous]
    public ActionResult Login(LoginModel loginModel)
    {
        ServiceResult<IToken> result = null;
        var returnUrl = GetRequest("r");
        if (returnUrl.IsNullOrEmpty()) returnUrl = GetRequest("ReturnUrl");
        try
        {
            if (ModelState.IsValid)
            {
                result = _userService.Login(loginModel, HttpContext);
                if (result != null && result.IsSuccess && result.Data != null && !result.Data.AccessToken.IsNullOrEmpty())
                {
                    if (IsJsonRequest)
                    {
                        return Json(0, "ok", new { Token = result.Data.AccessToken });//兼容旧API
                    }

                    if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);

                    // 不要嵌入自己
                    if (returnUrl.EndsWithIgnoreCase("/Admin", "/Admin/User/Login")) returnUrl = null;

                    // 登录后自动绑定
                    var logId = Session["Cube_OAuthId"].ToLong();
                    if (logId > 0)
                    {
                        Session["Cube_OAuthId"] = null;
                        var bindingService = HttpContext.RequestServices.GetRequiredService<IUserBindingService>();
                        var log = bindingService.BindAfterLogin(logId);
                        if (log != null && log.Success && !log.RedirectUri.IsNullOrEmpty()) return Redirect(log.RedirectUri);
                    }

                    return RedirectToAction("Index", "Index", new { page = returnUrl });
                }
            }

            // 如果我们进行到这一步时某个地方出错，则重新显示表单
            ModelState.AddModelError("username", L.T("Incorrect username or password!"));
        }
        catch (Exception ex)
        {
            if (IsJsonRequest) return Json(500, ex.Message);

            ModelState.AddModelError("", ex.Message);
        }

        var dkey = DateTime.Now.Ticks.ToString();
        var dicKey = _cache.GetOrAdd(dkey, k => NCreateKeyPair(), 300);
        ViewData["ChallengeKey"] = new KeyValuePair<String, String>(dkey, dicKey.Item1);

        var model = GetViewModel(returnUrl);
        model.LoginTip = result?.Message;
        model.OAuthItems = OAuthConfig.GetVisibles(_tenantContext.TenantId);

        return _isMobile ? View("MLogin", model) : View(model);
    }

    /// <summary>获取登录密钥</summary>
    /// <remarks>对齐 WebAPI 版 GET /Auth/Challenge：返回新鲜的 challengeId 和 RSA 公钥。
    /// 公钥为公开信息，无需鉴权；前端应在提交登录前动态获取，避免页面停留过久导致密钥过期。</remarks>
    /// <returns>返回 challengeId 和 publicKey</returns>
    [AllowAnonymous]
    [HttpGet]
    public ActionResult GetLoginKey()
    {
        if (ManageProvider.User != null)
        {
            return Json(new
            {
                code = 500,
                message = L.T("Already signed in; no key is needed.")
            });
        }
        try
        {
            var key = DateTime.Now.Ticks.ToString();
            var dicKey = _cache.GetOrAdd(key, k => NCreateKeyPair(), 300);

            return Json(new
            {
                code = 0,
                message = "ok",
                data = new
                {
                    challengeId = key,
                    publicKey = dicKey.Item1
                }
            });
        }
        catch (Exception ex)
        {
            return Json(new
            {
                code = 500,
                message = ex.Message
            });
        }
    }

    /// <summary>注销</summary>
    /// <returns></returns>
    [AllowAnonymous]
    public ActionResult Logout()
    {
        var returnUrl = GetRequest("r");
        if (returnUrl.IsNullOrEmpty()) returnUrl = GetRequest("ReturnUrl");

        var set = CubeSetting.Current;
        if (set.LogoutAll)
        {
            // 如果是单点登录，则走单点登录注销
            var name = Session["Cube_Sso"] as String;
            if (!name.IsNullOrEmpty())
            {
                OnlineService.ClearOnline(ManageProvider.User as User);

                return Redirect($"~/Sso/Logout?name={name}&r={HttpUtility.UrlEncode(returnUrl)}");
            }
            //if (!name.IsNullOrEmpty()) return RedirectToAction("Logout", "Sso", new
            //{
            //    area = "",
            //    name,
            //    r = returnUrl
            //});
        }

        ManageProvider.Provider.Logout();

        if (IsJsonRequest) return Ok();

        if (!returnUrl.IsNullOrEmpty()) return Redirect(returnUrl);

        return RedirectToAction(nameof(Login));
    }
    #endregion

    #region 账号管理
    /// <summary>注销账号（依据《个人信息保护法》提供账号注销功能）。禁用账号并清空个性化数据，吊销令牌、解绑三方</summary>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize]
    public ActionResult CloseAccount()
    {
        var user = ManageProvider.User as User;
        if (user == null || user.Id <= 0) return Json(500, "Not signed in, please sign in first");

        var result = _userService.CloseAccount(user, UserHost);
        if (!result.IsSuccess) return Json(500, result.Message);

        // 注销当前会话
        ManageProvider.Provider.Logout();

        return Json(0, "Account closed");
    }

    /// <summary>导出个人数据（依据《个人信息保护法》提供数据可携带权）。下载 JSON 文件</summary>
    /// <returns></returns>
    [HttpGet]
    [EntityAuthorize]
    public ActionResult ExportData()
    {
        var cur = ManageProvider.User as XCode.Membership.User;
        if (cur == null) return RedirectToAction("Login");

        var user = XCode.Membership.User.FindByKeyForEdit(cur.Id);
        if (user == null) throw new Exception(L.T("Invalid user id."));

        var data = PersonalDataExport.Build(user);
        var json = NewLife.Serialization.JsonHelper.ToJson(data, true);
        var bytes = Encoding.UTF8.GetBytes(json);
        var fileName = $"{user.Name}-{L.T("Personal data")}-{DateTime.Now:yyyyMMdd}.json";

        return File(bytes, "application/json; charset=utf-8", fileName);
    }
    #endregion

    /// <summary>获取用户资料</summary>
    /// <param name="id"></param>
    /// <returns></returns>
    //[AllowAnonymous]
    [EntityAuthorize]
    public ActionResult Info(Int32 id)
    {
        //if (id == null || id.Value <= 0) throw new Exception("无效用户编号！");

        var user = ManageProvider.User as XCode.Membership.User;
        if (user == null) return RedirectToAction("Login");

        if (id > 0 && id != user.Id) throw new Exception("Not allowed to view another user's profile");

        user = XCode.Membership.User.FindByKeyForEdit(user.Id);
        if (user == null) throw new Exception(L.T("Invalid user id."));

        //user.Password = null;
        user["Password"] = null;

        if (IsJsonRequest)
        {
            var userInfo = new UserInfo();
            userInfo.Copy(user);
            userInfo.SetPermission(user.Roles);
            userInfo.SetRoleNames(user.Roles);

            return Json(0, "ok", userInfo);
        }

        // 用于显示的列
        if (ViewBag.Fields == null) ViewBag.Fields = OnGetFields(ViewKinds.EditForm, null);
        ViewBag.Factory = Factory;

        // 「我的租户」摘要：个人中心基本信息页展示当前用户加入了哪些租户
        if (CubeSetting.Current.EnableTenant) ViewBag.Tenants = TenantMembershipHelper.GetMemberships(user.Id);

        // 必须指定视图名，因为其它action会调用
        //return View("Info", user);
        return _isMobile ? View("MInfo", user) : View("Info", user);
    }

    /// <summary>更新用户资料</summary>
    /// <param name="user"></param>
    /// <returns></returns>
    [HttpPost]
    //[AllowAnonymous]
    [EntityAuthorize]
    public async Task<ActionResult> Info(User user)
    {
        var cur = ManageProvider.User;
        if (cur == null) return RedirectToAction("Login");

        if (user.Id != cur.Id) throw new Exception("Not allowed to modify another user's profile");

        var entity = user as IEntity;
        if (entity.Dirtys["Name"]) throw new Exception("User name cannot be modified!");
        if (entity.Dirtys["RoleId"]) throw new Exception("Role cannot be modified!");
        if (entity.Dirtys["RoleIds"]) throw new Exception("Role cannot be modified!");
        if (entity.Dirtys["Enable"]) throw new Exception("Enable state cannot be modified!");

        var file = HttpContext.Request.Form.Files["avatar"];
        if (file != null)
        {
            var ext = Path.GetExtension(file.FileName);
            if (!ext.EqualIgnoreCase(".png", ".jpg", ".gif", ".bmp", ".tiff", ".svg"))
                throw new Exception("Only image files can be uploaded!");

            //var set = CubeSetting.Current;
            //var fileName = user.Id + Path.GetExtension(file.FileName);
            var att = await SaveFile(user, file, null, null);
            if (att != null) user.Avatar = ViewHelper.GetAttachmentUrl(att);
        }

        // 资料编辑不走密码流程：清除 Password 脏标记，防止构造请求绕过密码哈希直接明文入库
        (user as IEntity).Dirtys["Password"] = false;

        user.Update();

        return Info(user.Id);
    }

    /// <summary>修改密码</summary>
    /// <returns></returns>
    //[AllowAnonymous]
    [EntityAuthorize]
    public ActionResult ChangePassword()
    {
        var user = ManageProvider.User as XCode.Membership.User;
        if (user == null) return RedirectToAction("Login");

        var name = Session["Cube_Sso"] as String;
        var model = new ChangePasswordModel
        {
            Name = user.Name,
            SsoName = name,
        };

        return _isMobile ? View("MChangePassword", model) : View("ChangePassword", model);
    }

    /// <summary>修改密码</summary>
    /// <param name="model"></param>
    /// <returns></returns>
    [HttpPost]
    //[AllowAnonymous]
    [EntityAuthorize]
    public ActionResult ChangePassword(ChangePasswordModel model)
    {
        if (model.NewPassword.IsNullOrWhiteSpace()) throw new ArgumentException($"New password cannot be null or blank", nameof(model.NewPassword));
        if (model.NewPassword2.IsNullOrWhiteSpace()) throw new ArgumentException($"Confirm password cannot be null or blank", nameof(model.NewPassword2));
        if (model.NewPassword != model.NewPassword2) throw new ArgumentException($"The two passwords do not match", nameof(model.NewPassword));

        if (!_passwordService.Valid(model.NewPassword)) throw new ArgumentException($"Password too weak; at least 8 characters with digits, upper/lower case letters and symbols", nameof(model.NewPassword));

        // SSO 登录不需要知道原密码就可以修改，原则上更相信外方，同时也避免了直接第三方登录没有设置密码的尴尬
        var ssoName = Session["Cube_Sso"] as String;
        var requireOldPass = ssoName.IsNullOrEmpty();
        if (requireOldPass)
        {
            if (model.OldPassword.IsNullOrWhiteSpace()) throw new ArgumentException($"Old password cannot be null or blank", nameof(model.OldPassword));
            if (model.NewPassword == model.OldPassword) throw new ArgumentException($"New password must differ from the old one", nameof(model.NewPassword));
        }

        var current = ManageProvider.User;
        if (current == null) return RedirectToAction("Login");

        var user = ManageProvider.Provider.ChangePassword(current.Name, model.NewPassword, requireOldPass ? model.OldPassword : null);

        //(user as User).Update();

        ViewBag.StatusMessage = L.T("Password changed successfully.");

        if (IsJsonRequest) return Ok(ViewBag.StatusMessage);

        return ChangePassword();
    }

    /// <summary>用户绑定</summary>
    /// <returns></returns>
    //[AllowAnonymous]
    [EntityAuthorize]
    public ActionResult Binds()
    {
        var user = ManageProvider.User as XCode.Membership.User;
        if (user == null) return RedirectToAction("Login");

        user = XCode.Membership.User.FindByKeyForEdit(user.Id);
        if (user == null) throw new Exception(L.T("Invalid user id."));

        // 第三方绑定
        var ucs = UserConnect.FindAllByUserId(user.Id);
        var ms = OAuthConfig.GetValids(_tenantContext.TenantId, GrantTypes.AuthorizationCode);

        var model = new BindsModel
        {
            Name = user.Name,
            Connects = ucs,
            OAuthItems = ms,
        };

        if (IsJsonRequest) return Ok(data: model);

        return View(model);
    }

    /// <summary>注册（统一认证：用户名密码/手机验证码/邮箱验证码）</summary>
    /// <returns></returns>
    [HttpPost]
    [AllowAnonymous]
    public ActionResult Register(AuthRegisterModel registerModel)
    {
        var set = CubeSetting.Current;
        if (!set.AllowRegister) throw new Exception("Registration is not allowed!");

        var returnUrl = GetRequest("r");
        if (returnUrl.IsNullOrEmpty()) returnUrl = GetRequest("ReturnUrl");

        try
        {
            // 复用统一认证服务：涵盖验证码校验、去重、租户绑定、登录 Cookie 写入（CompleteLogin）
            var result = _userService.Register(registerModel, HttpContext);
            if (result == null || !result.IsSuccess || result.Data == null)
            {
                var msg = result?.Message ?? L.T("Registration failed. Please try again later.");
                if (IsJsonRequest) return Json(500, msg);

                throw new ArgumentException(msg, nameof(registerModel));
            }

            if (IsJsonRequest) return Json(0, "ok", new { Token = result.Data.AccessToken });

            // 注册成功（已写入登录 Cookie），跳转
            if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);

            return RedirectToAction(nameof(Login));
        }
        catch (ArgumentException aex)
        {
            ModelState.AddModelError(aex.ParamName, aex.Message);
        }

        var key = DateTime.Now.Ticks.ToString();
        var dicKey = _cache.GetOrAdd(key, k => NCreateKeyPair(), 300);
        ViewData["ChallengeKey"] = new KeyValuePair<String, String>(key, dicKey.Item1);
        // 注册失败回到登录页并停留在注册标签，避免命中不存在的 Register 视图
        ViewData["ActiveTab"] = "Register";

        var model = GetViewModel(returnUrl);
        model.OAuthItems = OAuthConfig.GetVisibles(_tenantContext.TenantId);

        return _isMobile ? View("MLogin", model) : View("Login", model);
    }

    /// <summary>清空密码</summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Update)]
    public ActionResult ClearPassword(Int32 id)
    {
        if (!ManageProvider.User.Roles.Any(e => e.IsSystem)) throw new Exception("Clearing the password requires administrator permission!");

        // 前面表单可能已经清空密码
        var user = FindById(id);
        if (user == null)
        {
            if (IsJsonRequest) return Json(1, "User not found");
            return RedirectToAction("Index");
        }

        //user.Password = "nopass";
        user.Password = null;
        user.SaveWithoutValid();

        if (IsJsonRequest) return Ok();

        return RedirectToAction("Edit", new { id });
    }

    /// <summary>吊销令牌。吊销指定用户的所有访问令牌，不依赖在线状态，适用于安全运维场景</summary>
    /// <param name="id">用户编号</param>
    /// <returns></returns>
    [DisplayName("吊销令牌")]
    [EntityAuthorize(PermissionFlags.Update)]
    public ActionResult RevokeTokens(Int32 id)
    {
        // 吊销令牌属于安全运维操作，仅管理员可用（用户页对非系统角色只读，防跨用户令牌吊销）
        if (!IsSystemRole()) throw new Exception("Revoking tokens requires administrator permission!");

        var user = FindById(id);
        if (user == null)
        {
            if (IsJsonRequest) return Json(1, "User not found");
            return RedirectToAction("Edit", new { id });
        }

        var count = UserToken.RevokeByUser(id);

        LogProvider.Provider.WriteLog(L.TLog("User"), L.TLog("Revoke tokens"), true,
            L.TLog("Revoked {0} tokens of user [{1}]", count, user.Name), id, user.Name);

        if (IsJsonRequest) return Json(0, L.T("Revoked {0} tokens.", count));

        return RedirectToAction("Edit", new { id });
    }

    /// <summary>撤销当前用户的所有登录令牌。仅限本人自助操作，不接受用户编号，避免越权撤销他人令牌</summary>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize]
    public ActionResult RevokeMyTokens()
    {
        var user = ManageProvider.User as User;
        if (user == null || user.Id <= 0)
        {
            if (IsJsonRequest) return Json(500, L.T("Please sign in again"));
            return RedirectToAction("Login");
        }

        var count = UserToken.RevokeByUser(user.Id);

        // 令牌只拦截 JWT，已认证的浏览器会话还保存在 SessionProvider 的内存缓存中，需要一并清理才能立即下线
        SessionProvider.Instance.RemoveUserSessions(user.Id);

        LogProvider.Provider.WriteLog(L.TLog("User"), L.TLog("Revoke tokens"), true,
            L.TLog("Revoked {0} tokens of user [{1}].", count, user.Name), user.Id, user.Name);

        if (IsJsonRequest) return Json(0, L.T("Revoked {0} tokens.", count));

        return RedirectToAction(nameof(Info));
    }

    /// <summary>我的租户。展示当前用户加入的全部租户，并允许切换</summary>
    /// <returns></returns>
    [EntityAuthorize]
    public ActionResult TenantSetting()
    {
        var user = ManageProvider.User as User;
        if (user == null) return RedirectToAction("Login");

        var model = new TenantSettingModel(user.Name)
        {
            CurrentTenantId = _tenantContext.TenantId,
            IsSystemAdmin = user.Roles?.Any(e => e.IsSystem) == true,
            Tenants = CubeSetting.Current.EnableTenant ? TenantMembershipHelper.GetMemberships(user.Id) : [],
        };

        if (IsJsonRequest) return Ok(data: model);

        ViewData["TenantId"] = _tenantContext.TenantId;

        return View(model);
    }

    /// <summary>插入实体</summary>
    protected override Int32 OnInsert(User entity)
    {
        var ef = base.OnInsert(entity);

        if (_tenantContext.TenantId > 0)//默认插入当前租户下的用户
        {
            var tu = new TenantUser
            {
                TenantId = _tenantContext.TenantId,
                UserId = entity.Id,
                RoleId = ManagerProviderHelper.ResolveTenantRole(_tenantContext.TenantId, entity.RoleId),
                CreateIP = entity.RegisterIP,
                Enable = entity.Enable,

            };
            tu.InsertAsync();
        }

        return ef;
    }

    /// <summary>导出用户附加信息</summary>
    /// <param name="data"></param>
    /// <param name="page"></param>
    protected override void OnExportZip(IDictionary<Type, IEnumerable<IEntity>> data, Pager page)
    {
        // 导出用户时，附带导出所属角色和部门等信息
        // （仅用于演示，不具备实际业务意义）

        var p = page;
        var roleIds = p["roleIds"].SplitAsInt();
        if (roleIds.Length == 0) roleIds = p["roleId"].SplitAsInt();
        if (roleIds.Length == 0) roleIds = p["roleID"].SplitAsInt();
        var departmentIds = p["departmentId"].SplitAsInt();

        // 角色
        if (roleIds != null && roleIds.Length > 0)
            data[typeof(Role)] = Role.FindAllByIds(roleIds);
        else
            data[typeof(Role)] = Role.FindAllWithCache();

        // 部门
        if (departmentIds != null && departmentIds.Length > 0)
            data[typeof(Department)] = Department.FindAllByIds(departmentIds);
        else
            data[typeof(Department)] = Department.FindAllWithCache();

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        if (start.Year > 2000 || end.Year > 2000)
        {
            // 连接
            data[typeof(UserConnect)] = UserConnect.Search(start, end, null, null);
            data[typeof(UserToken)] = UserToken.Search(start, end, null, null);
        }
    }

    /// <summary>切换租户。0=管理后台（所有已登录用户），&gt;0=当前用户所属的有效租户</summary>
    /// <param name="model"></param>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize]
    public ActionResult TenantSetting(TenantSettingModel model)
    {
        var tagTenantId = Request.Form["TagTenantId"].ToInt(-1);

        var user = ManageProvider.User;
        if (user == null) return RedirectToAction("Login");

        if (tagTenantId == 0)
        {
            // 管理后台对所有已登录用户开放，页面可见性由权限控制
            HttpContext.SaveTenant(0);

            return Redirect("/Admin");
        }

        // 仅允许切换到当前用户所属的有效租户，防止越权写入任意租户Cookie
        if (tagTenantId > 0)
        {
            if (user is not NewLife.Model.IManageUser mu || !TenantAccessPolicy.IsMember(tagTenantId, mu))
                throw new InvalidOperationException("No permission to switch to this tenant!");

            HttpContext.SaveTenant(tagTenantId);
        }

        ViewBag.StatusMessage = "Saved";
        if (IsJsonRequest) return Ok(ViewBag.StatusMessage);

        return TenantSetting();
    }

    ///// <summary>设置租户</summary>
    ///// <param name="userId">当前用户编号</param>
    //private void SetTenant(Int32 userId)
    //{
    //    var tenantUser = TenantUser.FindAllByUserId(userId);
    //    if (tenantUser != null && tenantUser.Count > 0)
    //    {
    //        var entity = tenantUser.FirstOrDefault().Tenant;

    //        if (entity == null || !entity.Enable) return;

    //        HttpContext.SaveTenant(tenantUser.FirstOrDefault().TenantId);
    //    }
    //}

    ///// <summary>批量启用</summary>
    ///// <param name="keys"></param>
    ///// <returns></returns>
    //[EntityAuthorize(PermissionFlags.Update)]
    //public ActionResult EnableSelect(String keys) => EnableOrDisableSelect();

    ///// <summary>批量禁用</summary>
    ///// <param name="keys"></param>
    ///// <returns></returns>
    //[EntityAuthorize(PermissionFlags.Update)]
    //public ActionResult DisableSelect(String keys) => EnableOrDisableSelect(false);

    //private ActionResult EnableOrDisableSelect(Boolean isEnable = true)
    //{
    //    var count = 0;
    //    var ids = GetRequest("keys").SplitAsInt();
    //    if (ids.Length > 0)
    //    {
    //        foreach (var id in ids)
    //        {
    //            var user = FindById(id);
    //            if (user != null && user.Enable != isEnable)
    //            {
    //                user.Enable = isEnable;
    //                user.Update();

    //                Interlocked.Increment(ref count);
    //            }
    //        }
    //    }

    //    return JsonRefresh($"共{(isEnable ? "启用" : "禁用")}[{count}]个用户");
    //}

    #region 密码辅助工具
    /// <summary>
    /// 创建RSA密钥对（临时方案，后续会newlife.core中增加相关生成代码）
    /// </summary>
    /// <param name="strength"></param>
    /// <returns></returns>
    public static Tuple<String, String> NCreateKeyPair(Int32 strength = 2048)
    {
        var result = RSTool.GeneratePemKey();

        return new Tuple<String, String>(result[0], result[1]);
    }

    /// <summary>解密代码</summary>
    /// <param name="privateKey"></param>
    /// <param name="decryptString"></param>
    /// <returns></returns>
    public static String Decrypt(String privateKey, String decryptString)
    {
        var decryptedData = RSAHelper.Decrypt(Convert.FromBase64String(decryptString), privateKey, false);

        return Encoding.UTF8.GetString(decryptedData);
    }
    #endregion
}

