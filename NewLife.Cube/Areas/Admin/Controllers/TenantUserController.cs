using System.ComponentModel;
using NewLife.Cube.ViewModels;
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

        // 列表精简：主键、外键与审计字段不上列表，改为展示名称型虚拟列
        ListFields.RemoveField("Id", "Remark", "TenantId", "UserId", "DepartmentId", "RoleId", "RoleIds", "RoleNames")
            .RemoveField("CreateUserId", "CreateIP", "UpdateUserId", "UpdateTime", "UpdateIP");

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
}
