using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.ViewModels;
using NewLife.Remoting;
using NewLife.Web;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>租户关系</summary>
[AdminArea]
[Menu(10, false, Icon = "UserFilled", Mode = MenuModes.Admin | MenuModes.Tenant, LastUpdate = "20261206", Searchable = false)]
public class TenantUserController : EntityController<TenantUser, TenantUserModel>
{
    static TenantUserController()
    {
        LogOnChange = true;

        // 列表精简：外键与审计字段不上列表，改为展示名称型虚拟列。
        // Id、UserId 仍要下发：停用和移除靠关系编号，保护规则靠用户编号。两者都不作为可见列。
        ListFields.RemoveField("Remark", "TenantId", "DepartmentId", "RoleId", "RoleIds", "RoleNames")
            .RemoveField("CreateUserId", "CreateIP", "UpdateUserId", "UpdateTime", "UpdateIP");
        foreach (var name in new[] { "Id", "UserId" })
        {
            var field = ListFields.GetField(name);
            if (field != null) field.Visible = false;
        }

        {
            var df = ListFields.AddListField("TenantName", "Enable");
            df.DisplayName = "Tenant";
            df.GetValue = e => (e as TenantUser)?.TenantName;
        }
        {
            var df = ListFields.AddListField("UserName", "Enable");
            df.DisplayName = "User";
            df.GetValue = e => (e as TenantUser)?.UserName;
        }
        {
            var df = ListFields.AddListField("RoleNames", "Enable");
            df.DisplayName = "Role";
            df.GetValue = e => (e as TenantUser)?.RoleNames;
        }
        {
            var df = ListFields.GetField("CreateTime");
            if (df != null) df.DisplayName = "Join time";
        }

        // 管理后台新增/编辑时用租户下拉，避免手输编号（租户模式由 OnGetFields 移除该字段）
        {
            var df = AddFormFields.GetField("TenantId");
            if (df != null) df.DataSource = entity => Tenant.FindAllWithCache().OrderByDescending(e => e.Id).ToDictionary(e => e.Id, e => e.Name);

            df = EditFormFields.GetField("TenantId");
            if (df != null) df.DataSource = entity => Tenant.FindAllWithCache().OrderByDescending(e => e.Id).ToDictionary(e => e.Id, e => e.Name);
        }

        // 角色分配：RoleIds 多选 + RoleId 主角色，数据源为角色缓存（对齐 MVC）
        {
            var df = AddFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleNames");

            df = EditFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleNames");
        }
        {
            var df = AddFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleName");

            df = EditFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleName");
        }
    }

    /// <summary>验证数据。新增时补齐租户/用户并拦截重复绑定</summary>
    /// <param name="entity">实体</param>
    /// <param name="type">数据操作类型</param>
    /// <param name="post">是否提交</param>
    /// <returns>验证结果</returns>
    protected override Boolean Valid(TenantUser entity, DataObjectMethodType type, Boolean post)
    {
        // 表单和 JSON 更新在进 Valid 之前已经把字段抄到实体上。
        // 改 UserId 等于把原来的人摘出租户，要按移除来拦，不能只看 Enable。
        if (type == DataObjectMethodType.Update && post && entity.Id > 0)
        {
            var old = TenantUser.FindById(entity.Id);
            if (old != null)
            {
                if (!entity.Enable && old.Enable) GuardMember(old, remove: false);
                if (entity.UserId != old.UserId) GuardMember(old, remove: true);
            }
        }

        if (type == DataObjectMethodType.Insert)
        {
            if (entity.TenantId == 0) entity.TenantId = TenantContext.CurrentId;
            if (entity.UserId == 0) entity.UserId = ManageProvider.User?.Id ?? 0;

            // 同一租户下不允许重复绑定同一用户
            if (post && entity.TenantId > 0 && entity.UserId > 0)
            {
                var tu = TenantUser.FindByTenantIdAndUserId(entity.TenantId, entity.UserId);
                if (tu != null) throw new Exception(L.T("The user already exists in current tenant!"));
            }
        }

        if (post && type is DataObjectMethodType.Insert or DataObjectMethodType.Update)
            EnsureRoleScope(entity);

        return base.Valid(entity, type, post);
    }

    /// <summary>获取字段信息</summary>
    /// <param name="kind">视图类型</param>
    /// <param name="model">数据模型</param>
    /// <returns>字段集合</returns>
    protected override FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var rs = base.OnGetFields(kind, model);

        // 租户模式下新增/编辑/详情不再展示租户字段，由租户过滤器自动补齐与校验
        if (TenantContext.CurrentId > 0 && kind is ViewKinds.Detail or ViewKinds.AddForm or ViewKinds.EditForm)
            rs.RemoveField("TenantId");

        return rs;
    }

    /// <summary>列表。租户关系页只能从租户页进入，管理后台无 tenantId 时拒绝访问</summary>
    /// <returns>列表响应</returns>
    public override ApiListResponse<ApiRow> Index()
    {
        if (TenantContext.CurrentId == 0 && Request.Query["tenantId"].ToInt(0) <= 0)
            throw new XException(L.T("Open tenant members from the tenant page."));

        return base.Index();
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<TenantUser> Search(Pager p)
    {
        var tenantId = p["tenantId"].ToInt(-1);
        var userId = p["userId"].ToInt(-1);
        var roleId = p["roleId"].ToInt(-1);
        var enable = p["enable"]?.ToBoolean();

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        return TenantUser.Search(tenantId, userId, roleId, enable, start, end, p["q"], p);
    }

    /// <summary>批量启用或停用。先检查整批，再写入。碰到受保护成员时不能留下已经停用的前几行</summary>
    /// <param name="isEnable">启用或停用</param>
    /// <param name="reason">操作原因</param>
    /// <returns>成功更新的行数</returns>
    protected override Int32 EnableOrDisableSelect(Boolean isEnable, String reason)
    {
        if (!isEnable)
        {
            foreach (var id in GetRequest("keys").SplitAsInt())
            {
                var entity = TenantUser.FindById(id);
                if (entity != null && entity.Enable) GuardMember(entity, remove: false);
            }
        }

        return base.EnableOrDisableSelect(isEnable, reason);
    }

    /// <summary>单行停用在写入 Enable 之前校验。批量停用已在整批写入前拦截</summary>
    /// <param name="entity">成员关系</param>
    /// <param name="fieldName">字段名</param>
    /// <param name="value">新值</param>
    /// <returns>字段值已变更时为 true</returns>
    protected override Boolean OnSetField(TenantUser entity, String fieldName, Boolean value)
    {
        if (entity != null && fieldName.EqualIgnoreCase("Enable") && entity.Enable && !value)
            GuardMember(entity, remove: false);
        return base.OnSetField(entity, fieldName, value);
    }

    /// <summary>批量或按条件删除。先检查整批，再删除。受保护成员不能留在已经删掉的前几行后面才报错</summary>
    /// <param name="ids">主键集合</param>
    /// <returns>删除结果</returns>
    public override ApiResponse<String> DeleteAll([FromQuery] String[] ids = null)
    {
        if (Request.Query.ContainsKey("ids"))
        {
            var keys = (ids ?? []).SelectMany(e => e.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToArray();
            if (keys.Length > 0 && keys.Length <= MaxBatchDelete)
            {
                foreach (var item in keys)
                {
                    if (FindData(item) is TenantUser row) GuardMember(row, remove: true);
                }
            }
        }
        else
        {
            var p = new Pager(WebHelper.Params) { PageSize = 0 };
            var sys = new[] { "pageIndex", "pageSize", "sort", "desc", "ids" };
            if (p.Params.Keys.Any(e => !e.EqualIgnoreCase(sys)))
            {
                foreach (var row in SearchData(p).ToList())
                    GuardMember(row, remove: true);
            }
        }

        return base.DeleteAll(ids);
    }

    /// <summary>删除前保护租户管理员和当前用户本人</summary>
    /// <param name="entity">成员关系</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(TenantUser entity)
    {
        GuardMember(entity, remove: true);
        return base.OnDelete(entity);
    }

    /// <summary>添加成员。一次写入用户与租户角色，避免先建空关系再改角色</summary>
    /// <param name="tenantId">租户编号</param>
    /// <param name="userId">用户编号</param>
    /// <param name="roleIds">角色组，逗号分隔</param>
    /// <returns>新建关系</returns>
    [HttpPost("/api/[area]/[controller]/AddMember")]
    [EntityAuthorize(PermissionFlags.Insert)]
    public ActionResult AddMember(Int32 tenantId, Int32 userId, String roleIds)
    {
        var tid = GetEffectiveTenantId(tenantId);
        if (tid <= 0) throw new XException(L.T("Please select a tenant"));
        if (userId <= 0) throw new XException(L.T("Please select a user"));

        var exists = TenantUser.FindByTenantIdAndUserId(tid, userId);
        if (exists != null) throw new XException(L.T("The user already exists in current tenant!"));

        var tenant = Tenant.FindById(tid);
        if (tenant == null) throw new XException(L.T("Please select a tenant"));
        var roleReason = TenantMemberRules.RoleScopeReason(roleIds, tenant.RoleIds);
        if (roleReason != null) throw new XException(L.T(roleReason));

        var tu = new TenantUser
        {
            TenantId = tid,
            UserId = userId,
            RoleIds = TenantMemberRules.NormalizeRoleIds(roleIds),
            Enable = true,
        };
        tu.Insert();

        return Json(0, L.T("Added"), new { tu.Id });
    }

    /// <summary>移除成员</summary>
    /// <param name="id">成员编号</param>
    /// <returns>操作结果</returns>
    [HttpPost("/api/[area]/[controller]/RemoveMember")]
    [EntityAuthorize(PermissionFlags.Delete)]
    public ActionResult RemoveMember(Int32 id)
    {
        var tu = RequireMember(id);
        GuardMember(tu, remove: true);
        tu.Delete();
        return Json(0, L.T("Removed"));
    }

    /// <summary>启用或停用成员</summary>
    /// <param name="id">成员编号</param>
    /// <param name="enable">是否启用</param>
    /// <returns>操作结果</returns>
    [HttpPost("/api/[area]/[controller]/ToggleMember")]
    [EntityAuthorize(PermissionFlags.Update)]
    public ActionResult ToggleMember(Int32 id, Boolean enable)
    {
        var tu = RequireMember(id);
        // 启用也要核对租户。只在停用时走管理员保护，不能因此放过别的租户的成员。
        GetEffectiveTenantId(tu.TenantId);
        if (!enable) GuardMember(tu, remove: false);
        tu.Enable = enable;
        tu.Update();
        return Json(0, enable ? L.T("Enabled") : L.T("Disabled"));
    }

    /// <summary>按关系编号取成员。缺少记录时返回 404，避免前端把 code 0 当成已经停用或移除</summary>
    /// <param name="id">成员关系编号</param>
    /// <returns>成员关系</returns>
    private TenantUser RequireMember(Int32 id)
    {
        var tu = id > 0 ? TenantUser.FindById(id) : null;
        if (tu == null) throw new ApiException(ApiCode.NotFound.ToInt(), L.T("Member not found"));
        return tu;
    }

    /// <summary>插入和更新都按租户允许的角色校验，不能只拦添加成员接口</summary>
    /// <param name="entity">成员关系</param>
    void EnsureRoleScope(TenantUser entity)
    {
        if (entity == null) return;
        var tid = GetEffectiveTenantId(entity.TenantId);
        if (tid <= 0) return;

        var tenant = Tenant.FindById(tid);
        if (tenant == null) return;
        var reason = TenantMemberRules.RoleScopeReason(entity.RoleIds, tenant.RoleIds);
        if (reason != null) throw new XException(L.T(reason));
    }

    /// <summary>拒绝移除或停用受保护成员</summary>
    /// <param name="entity">成员关系</param>
    /// <param name="remove">true 为移除，false 为停用</param>
    private void GuardMember(TenantUser entity, Boolean remove)
    {
        if (entity == null) return;
        var tid = GetEffectiveTenantId(entity.TenantId);
        var managerId = Tenant.FindById(tid)?.ManagerId ?? 0;
        var currentId = ManageProvider.User?.Id ?? 0;
        var reason = remove
            ? TenantMemberRules.RemoveBlockReason(managerId, entity.UserId, currentId)
            : TenantMemberRules.DisableBlockReason(managerId, entity.UserId);
        if (reason != null) throw new XException(L.T(reason));
    }

    /// <summary>解析生效租户。租户上下文忽略越权参数，平台管理员使用请求参数</summary>
    /// <param name="tenantId">请求租户编号</param>
    /// <returns>生效租户编号</returns>
    private Int32 GetEffectiveTenantId(Int32 tenantId)
    {
        var ctx = TenantContext.CurrentId;
        var reason = TenantMemberRules.CrossTenantReason(ctx, tenantId);
        if (reason != null) throw new XException(L.T(reason));
        return ctx > 0 ? ctx : tenantId;
    }
}
