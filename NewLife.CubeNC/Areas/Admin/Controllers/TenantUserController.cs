using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube.Areas.Admin;
using NewLife.Cube.ViewModels;
using NewLife.Log;
using NewLife.Web;
using XCode;
using XCode.Membership;
using UserX = XCode.Membership.User;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>租户关系</summary>
[AdminArea]
[Menu(10, false, Icon = "fa-users", Mode = MenuModes.Admin | MenuModes.Tenant, LastUpdate = "20261206", Searchable = false)]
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
        using var scope = EntityFilterScope.SuppressAll();
        var globals = new HashSet<Int32>(Role.FindAllWithCache().Where(e => e.TenantId == 0).Select(e => e.Id));
        return TenantMemberRules.FilterGlobalRoles(ids, id => globals.Contains(id));
    }

    /// <summary>按名称解析全局角色编号。租户内可能存在同名自有角色，必须限定 TenantId=0</summary>
    /// <param name="name">角色名称</param>
    /// <returns>角色编号；不存在返回 0</returns>
    private static Int32 FindGlobalRoleId(String name)
    {
        using var scope = EntityFilterScope.SuppressAll();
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

        return rs;
    }

    /// <summary>列表。租户关系页只能从租户页进入，管理后台无 tenantId 时回到租户列表</summary>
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
            if (entity.UserId == 0) entity.UserId = ManageProvider.Provider.Current.Id;

            // 同一租户下不允许重复绑定同一用户
            if (post && entity.TenantId > 0 && entity.UserId > 0)
            {
                var tu = TenantUser.FindByTenantIdAndUserId(entity.TenantId, entity.UserId);
                if (tu != null) throw new Exception("The user already exists in current tenant!");
            }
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
    /// <param name="userId">用户编号</param>
    /// <param name="roleIds">角色组</param>
    [HttpPost]
    [EntityAuthorize(PermissionFlags.Insert)]
    public ActionResult AddMember(Int32 tenantId, Int32 userId, Int32[] roleIds)
    {
        var tid = GetEffectiveTenantId(tenantId);
        if (tid <= 0) throw new InvalidOperationException("Please select a tenant");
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
        };
        tu.Insert();

        LogProvider.Provider.WriteLog(L.TLog("Tenant"), L.TLog("Add member"), true, L.TLog("Added user [{0}] to tenant [{1}]", userId, tid), userId, userId + "", ip: HttpContext.GetUserHost());

        return Json(0, "Added", new { tu.Id, UserName = UserX.FindById(userId)?.ToString() });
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
