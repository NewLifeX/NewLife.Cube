using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube.Areas.Admin;
using NewLife.Cube.ViewModels;
using NewLife.Log;
using NewLife.Security;
using NewLife.Web;
using XCode;
using XCode.Membership;
using UserX = XCode.Membership.User;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>租户关系</summary>
[AdminArea]
[Menu(10, true, Icon = "fa-users", Mode = MenuModes.Admin | MenuModes.Tenant, LastUpdate = "20261210", Searchable = true)]
public class TenantUserController : EntityController<TenantUser, TenantUserModel>
{
    private readonly ITenantContext _tenantContext;

    static TenantUserController()
    {
        LogOnChange = true;

        ListFields.RemoveField("Id", "Remark").RemoveField("CreateUserId", "CreateTime", "CreateIP", "UpdateUserId", "UpdateTime", "UpdateIP");

        {
            var df = AddFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleNames");
        }
        {
            var df = AddFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleName");
        }
        {
            var df = AddFormFields.AddDataField("TenantId", "TenantName");
            df.DataSource = entity => Tenant.FindAllWithCache().OrderByDescending(e => e.Id).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("TenantName");
        }
        {
            var df = EditFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleNames");
        }
        {
            var df = EditFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleName");
        }
        {
            var df = EditFormFields.AddDataField("TenantId", "TenantName");
            df.DataSource = entity => Tenant.FindAllWithCache().OrderByDescending(e => e.Id).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("TenantName");
        }
        {
            // 用户搜索式选择器，替换大下拉框，方便按编码/名称/昵称/手机号搜索
            var ff = AddFormFields.GetField("UserId") as FormField;
            if (ff != null) ff.GroupView = "_Form_UserId";
            var ef = EditFormFields.GetField("UserId") as FormField;
            if (ef != null) ef.GroupView = "_Form_UserId";
        }

        // 成员列表：用户列显示账号或邀请标识，便于识别待加入成员
        {
            var lf = ListFields.GetField("UserId") as ListField;
            if (lf != null) lf.GetValue = entity => (entity as TenantUser)?.UserId > 0 ? UserX.FindById((entity as TenantUser).UserId) + "" : (entity as TenantUser)?.InviteKey + "";
        }
    }

    /// <summary>实例化</summary>
    /// <param name="tenantContext">租户上下文</param>
    public TenantUserController(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
        var tenantId = _tenantContext.TenantId;
        var tenant = Tenant.FindById(tenantId);
        // 历史租户角色组为空时按默认三角色兜底；混入的租户自有角色不作为可用角色。
        // 按名称解析默认角色时必须取全局角色：租户里可能存在同名自有角色（如"普通用户"），否则会选中租户角色
        var allowedRoleIds = ResolveAllowedRoleIds(tenant?.RoleIds);
        Boolean AllowRole(Int32 id) => tenantId == 0 || allowedRoleIds.Contains(id);
        // 新增界面
        {
            // 角色组
            var df = AddFormFields.GetField("RoleIds");
            df.DataSource = entity => Role.FindAllWithCache().Where(e => AllowRole(e.Id)).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }
        {
            // 角色
            var df = AddFormFields.GetField("RoleId");
            df.DataSource = entity => Role.FindAllWithCache().Where(e => AllowRole(e.Id)).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }
        {
            // 租户
            var df = AddFormFields.GetField("TenantId");
            df.DataSource = entity => Tenant.FindAllWithCache().Where(e => tenantId == 0 || e.Id == tenantId).OrderByDescending(e => e.Id).ToDictionary(e => e.Id, e => e.Name);
        }

        // 编辑界面
        {
            // 角色组
            var df = EditFormFields.GetField("RoleIds");
            df.DataSource = entity => Role.FindAllWithCache().Where(e => AllowRole(e.Id)).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }
        {
            // 角色
            var df = EditFormFields.GetField("RoleId");
            df.DataSource = entity => Role.FindAllWithCache().Where(e => AllowRole(e.Id)).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }
        {
            // 租户
            var df = AddFormFields.GetField("TenantId");
            df.DataSource = entity => Tenant.FindAllWithCache().Where(e => tenantId == 0 || e.Id == tenantId).OrderByDescending(e => e.Id).ToDictionary(e => e.Id, e => e.Name);
        }
    }

    /// <summary>解析租户可用角色编号。角色组为空时按默认三角色兜底，并剔除租户自有角色</summary>
    /// <param name="roleIds">租户角色组配置</param>
    /// <returns>只包含全局角色编号</returns>
    private static IList<Int32> ResolveAllowedRoleIds(String roleIds)
    {
        var ids = TenantMemberRules.ResolveAllowedRoleIds(roleIds, FindGlobalRoleId);

        // 必须显式放开租户过滤：租户上下文下 Role.FindByID 被裁剪，查不到全局角色会误判为非全局
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        var globals = new HashSet<Int32>(Role.FindAllWithCache().Where(e => e.TenantId == 0).Select(e => e.Id));
        return TenantMemberRules.FilterGlobalRoles(ids, id => globals.Contains(id));
    }

    /// <summary>按名称解析全局角色编号。租户内可能存在同名自有角色，必须限定 TenantId=0</summary>
    /// <param name="name">角色名称</param>
    /// <returns>角色编号；不存在返回 0</returns>
    private static Int32 FindGlobalRoleId(String name)
    {
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        return Role.FindAllWithCache().FirstOrDefault(e => e.TenantId == 0 && e.Name.EqualIgnoreCase(name))?.Id ?? 0;
    }

    /// <summary>获取字段信息</summary>
    /// <param name="kind"></param>
    /// <param name="model"></param>
    /// <returns></returns>
    protected override FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var rs = base.OnGetFields(kind, model);

        if (_tenantContext.TenantId > 0)
        {
            switch (kind)
            {
                case ViewKinds.Detail:
                case ViewKinds.AddForm:
                case ViewKinds.EditForm:
                    rs.RemoveField("TenantId", "TenantName");
                    break;
                default:
                    break;
            }
        }

        // 成员来源信息属于系统审计字段，界面不展示，避免租户管理员改到邀请状态
        if (kind is ViewKinds.AddForm or ViewKinds.EditForm or ViewKinds.Detail)
            rs.RemoveField("InviteKey");

        return rs;
    }

    /// <summary>列表。租户内直接进入本租户成员；管理后台无 tenantId 时回到租户列表</summary>
    /// <param name="p">分页参数</param>
    /// <returns>列表页或租户列表</returns>
    public override ActionResult Index(Pager p = null)
    {
        if (_tenantContext.TenantId == 0 && Request.Query["tenantId"].ToInt(0) <= 0)
            return Redirect("/Admin/Tenant");

        return base.Index(p);
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<TenantUser> Search(Pager p)
    {
        //var tenantId = p["tenantId"].ToInt(-1);
        var userId = p["userId"].ToInt(-1);
        var roleId = p["roleId"].ToInt(-1);
        var enable = p["enable"]?.ToBoolean();

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        var tenantId = _tenantContext.TenantId;

        tenantId = tenantId == 0 ? p["tenantId"].ToInt(-1) : tenantId;

        return TenantUser.Search(tenantId, userId, roleId, enable, start, end, p["q"], p);
    }

    /// <summary>验证数据</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    protected override Boolean Valid(TenantUser entity, DataObjectMethodType type, Boolean post)
    {
        if (type == DataObjectMethodType.Insert)
        {
            if (entity.TenantId == 0) entity.TenantId = _tenantContext.TenantId;
            if (entity.UserId == 0 && entity.InviteKey.IsNullOrEmpty()) entity.UserId = ManageProvider.Provider.Current.Id;

            // 同一租户下不允许重复绑定同一用户
            if (post && entity.TenantId > 0 && entity.UserId > 0)
            {
                var tu = TenantUser.FindByTenantIdAndUserId(entity.TenantId, entity.UserId);
                if (tu != null) throw new Exception("The user already exists in current tenant!");
            }
        }
        else if (post && _tenantContext.TenantId > 0 && type is DataObjectMethodType.Update or DataObjectMethodType.Delete)
        {
            // 只能动本租户的成员关系。按 Id 访到别家租户的成员行时必须拒绝，
            // 否则租户管理员能改别家成员的角色/启停，甚至直接把人踢出别的租户。
            var old = TenantUser.FindById(entity.Id);
            if (old != null && old.TenantId != _tenantContext.TenantId) throw new InvalidOperationException("Tenant administrators can only manage members of the current tenant");
        }

        return base.Valid(entity, type, post);
    }

    #region 成员管理（友好界面）
    /// <summary>租户成员管理页。友好界面，方便把用户添加到租户下</summary>
    /// <param name="tenantId">租户编号。租户管理员上下文时忽略，使用当前租户</param>
    [EntityAuthorize(PermissionFlags.Detail)]
    public ActionResult Manage(Int32 tenantId = 0)
    {
        var tid = GetEffectiveTenantId(tenantId);
        var tenant = Tenant.FindById(tid);
        if (tenant == null) throw new InvalidOperationException($"Tenant [{tid}] does not exist or has been deleted");

        var p = new Pager();
        var list = TenantUser.Search(tid, 0, 0, null, DateTime.MinValue, DateTime.MinValue, p["q"], p);

        ViewBag.Tenant = tenant;
        ViewBag.TenantId = tid;

        return View("Manage", list);
    }

    /// <summary>添加成员</summary>
    /// <param name="tenantId">租户编号</param>
    /// <param name="userId">用户编号。按账号添加时传入</param>
    /// <param name="roleIds">角色组</param>
    /// <param name="mobile">手机号。按手机/邮箱添加时传入</param>
    /// <param name="mail">邮箱。按手机/邮箱添加时传入</param>
    [HttpPost]
    [EntityAuthorize(PermissionFlags.Insert)]
    public ActionResult AddMember(Int32 tenantId, Int32 userId, Int32[] roleIds, String mobile = null, String mail = null)
    {
        var tid = GetEffectiveTenantId(tenantId);
        if (tid <= 0) throw new InvalidOperationException("Please select a tenant");

        // 前端提交手机号或邮箱时，走「按手机/邮箱添加」，由配置决定是否建号或等待同意
        if (userId <= 0 && (!mobile.IsNullOrWhiteSpace() || !mail.IsNullOrWhiteSpace()))
            return AddMemberByKey(tid, mobile, mail, roleIds);

        if (userId <= 0) throw new InvalidOperationException("Please select a user");

        var tu = TenantUser.FindByTenantIdAndUserId(tid, userId);
        if (tu != null) throw new InvalidOperationException("The user already exists in current tenant!");

        // 未指定角色时使用租户可用角色中的第一个（默认普通用户），避免成员无角色可鉴权
        var ids = roleIds ?? [];
        if (ids.Length == 0)
        {
            var tenant = Tenant.FindById(tid);
            ids = ResolveAllowedRoleIds(tenant?.RoleIds).ToArray();
        }

        tu = new TenantUser
        {
            TenantId = tid,
            UserId = userId,
            RoleIds = ids.Join(","),
            Enable = true,
            InviteKey = null,
        };
        tu.Insert();

        LogProvider.Provider.WriteLog(L.TLog("Tenant"), L.TLog("Add member"), true, L.TLog("Added user [{0}] to tenant [{1}]", userId, tid), userId, userId + "", ip: HttpContext.GetUserHost());

        return Json(0, "Added", new { tu.Id, UserName = UserX.FindById(userId)?.ToString() });
    }

    /// <summary>按手机号或邮箱添加成员。按 <see cref="TenantJoinModes"/> 决定直接关联、建号还是等待同意</summary>
    /// <param name="tenantId">租户编号</param>
    /// <param name="mobile">手机号</param>
    /// <param name="mail">邮箱</param>
    /// <param name="roleIds">角色组</param>
    /// <returns></returns>
    private ActionResult AddMemberByKey(Int32 tenantId, String mobile, String mail, Int32[] roleIds)
    {
        var mode = CubeSetting.Current.TenantJoinMode;
        var input = mail.IsNullOrWhiteSpace() ? mobile : mail;
        var key = TenantJoinHelper.Normalize(input);
        if (key == null) throw new InvalidOperationException("Please enter a valid mobile number or email address");

        var tenant = Tenant.FindById(tenantId);
        var defaultRoleIds = ResolveAllowedRoleIds(tenant?.RoleIds).ToArray();
        var ids = roleIds is { Length: > 0 } ? roleIds : defaultRoleIds;

        // 已存在的用户直接关联；不存在的用户按模式处理
        var user = TenantJoinHelper.FindUser(key);
        if (user != null)
        {
            var bound = TenantUser.FindByTenantIdAndUserId(tenantId, user.Id);
            if (bound != null) throw new InvalidOperationException("The user already exists in current tenant!");

            var tu = new TenantUser
            {
                TenantId = tenantId,
                UserId = user.Id,
                RoleIds = ids.Join(","),
                Enable = true,
                InviteKey = key,
            };
            tu.Insert();

            return Json(0, "Added", new { tu.Id, UserName = user.ToString(), Pending = false });
        }

        // 不存在：只有 AutoCreate 才建号，Consent 建待加入记录（UserId=0），ExistingOnly 直接报错
        if (mode == TenantJoinModes.ExistingOnly) throw new InvalidOperationException("The mobile or email does not belong to any user");

        if (TenantJoinHelper.FindPending(tenantId, key) != null) throw new InvalidOperationException("The member is already waiting to join");

        if (mode == TenantJoinModes.AutoCreate)
        {
            var random = Rand.NextString(12);
            var hash = ManageProvider.Provider.PasswordProvider.Hash(random);
            var created = TenantJoinHelper.EnsureUser(key, hash);
            if (created == null) throw new InvalidOperationException("Failed to create the user");

            var tu = new TenantUser
            {
                TenantId = tenantId,
                UserId = created.Id,
                RoleIds = ids.Join(","),
                Enable = true,
                InviteKey = key,
            };
            tu.Insert();

            LogProvider.Provider.WriteLog(L.TLog("Tenant"), L.TLog("Create member"), true,
                L.TLog("Created user [{0}] and added to tenant [{1}]", created.Id, tenantId), created.Id, created + "", ip: HttpContext.GetUserHost());

            return Json(0, "Added", new { tu.Id, UserName = created.ToString(), Pending = false });
        }

        // Consent：先落待加入记录，等对方登录后由 EnsureTenantUser 接受
        {
            var tu = new TenantUser
            {
                TenantId = tenantId,
                UserId = 0,
                RoleIds = ids.Join(","),
                Enable = false,
                InviteKey = key,
            };
            tu.Insert();

            LogProvider.Provider.WriteLog(L.TLog("Tenant"), L.TLog("Invite member"), true,
                L.TLog("Invited [{0}] to tenant [{1}], waiting for consent", key, tenantId), 0, key, ip: HttpContext.GetUserHost());

            return Json(0, "Pending", new { tu.Id, UserName = key, Pending = true });
        }
    }

    /// <summary>移除成员</summary>
    /// <param name="id">成员编号</param>
    [HttpPost]
    [EntityAuthorize(PermissionFlags.Delete)]
    public ActionResult RemoveMember(Int32 id)
    {
        var tu = TenantUser.FindById(id);
        if (tu == null) return Json(0, "Member not found");

        var tid = GetEffectiveTenantId(tu.TenantId);
        var tenant = Tenant.FindById(tid);
        if (tenant != null && tenant.ManagerId == tu.UserId) throw new InvalidOperationException("Cannot remove the tenant administrator");
        if (tu.UserId == ManageProvider.Provider.Current.Id) throw new InvalidOperationException("Cannot remove yourself");

        tu.Delete();

        LogProvider.Provider.WriteLog(L.TLog("Tenant"), L.TLog("Remove member"), true, L.TLog("Removed user [{1}] from tenant [{0}]", tid, tu.UserId), tu.UserId, tu.UserId + "", ip: HttpContext.GetUserHost());

        return Json(0, "Removed");
    }

    /// <summary>启用或禁用成员</summary>
    /// <param name="id">成员编号</param>
    /// <param name="enable">是否启用</param>
    [HttpPost]
    [EntityAuthorize(PermissionFlags.Update)]
    public ActionResult ToggleMember(Int32 id, Boolean enable)
    {
        var tu = TenantUser.FindById(id);
        if (tu == null) return Json(0, "Member not found");

        var tid = GetEffectiveTenantId(tu.TenantId);
        var tenant = Tenant.FindById(tid);
        if (tenant != null && tenant.ManagerId == tu.UserId && !enable) throw new InvalidOperationException("Cannot disable the tenant administrator");

        tu.Enable = enable;
        tu.Update();

        LogProvider.Provider.WriteLog(L.TLog("Tenant"), enable ? L.TLog("Enable member") : L.TLog("Disable member"), true, L.TLog("Tenant [{0}] user [{1}]", tid, tu.UserId), tu.UserId, tu.UserId + "", ip: HttpContext.GetUserHost());
        return Json(0, enable ? "Enabled" : "Disabled");
    }

    /// <summary>解析生效租户。租户管理员上下文忽略参数，平台管理员使用参数；越权操作其他租户直接拒绝</summary>
    /// <param name="tenantId">请求租户编号</param>
    /// <returns>生效租户编号</returns>
    private Int32 GetEffectiveTenantId(Int32 tenantId)
    {
        var ctx = _tenantContext.TenantId;
        if (ctx > 0)
        {
            if (tenantId > 0 && tenantId != ctx) throw new InvalidOperationException("No permission to operate members of other tenants");
            return ctx;
        }

        return tenantId;
    }
    #endregion
}
