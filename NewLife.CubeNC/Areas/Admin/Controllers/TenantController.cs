using System.ComponentModel;
using NewLife.Cube.Areas.Admin;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>租户管理</summary>
[AdminArea]
[Menu(75, true, Icon = "fa-user-circle", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class TenantController : EntityController<Tenant, TenantModel>
{
    private readonly ITenantContext _tenantContext;

    static TenantController()
    {
        LogOnChange = true;

        //ListFields.RemoveField("Secret", "Logo", "AuthUrl", "AccessUrl", "UserUrl", "Remark");
        ListFields.RemoveField("Remark")
            .RemoveField("CreateUserId", "CreateTime", "CreateIP", "UpdateUserId", "UpdateTime", "UpdateIP");

        {
            // 成员管理友好界面入口；标准列表可通过管理页内链接访问
            var df = ListFields.AddListField("Users", null, "ManagerName");
            df.DisplayName = "Member";
            df.Url = "/Admin/TenantUser/Manage?tenantId={Id}";
        }

        {
            var df = AddFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => AllowedRoles((entity as Tenant)?.RoleIds).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleNames");
        }
        {
            var df = EditFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => AllowedRoles((entity as Tenant)?.RoleIds).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleNames");
        }

        {
            AddFormFields.GroupVisible = (entity, group) => (entity as Tenant).Id == 0 && group != "Extended" && group != L.T("Extended");
        }
    }

    /// <summary>实例化</summary>
    /// <param name="tenantContext">租户上下文</param>
    public TenantController(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    /// <summary>搜索数据集。租户上下文只能看到自己这一条租户</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<Tenant> Search(Pager p)
    {
        if (_tenantContext.TenantId > 0) PageSetting.EnableAdd = false;

        var id = p["id"].ToInt(-1);
        if (id > 0)
        {
            var entity = Tenant.FindById(id);
            if (entity != null && (_tenantContext.TenantId <= 0 || entity.Id == _tenantContext.TenantId)) return new[] { entity };
        }

        // 租户模式只返回当前租户，避免越权看到其它租户
        if (_tenantContext.TenantId > 0)
        {
            var self = Tenant.FindById(_tenantContext.TenantId);
            return self != null ? new[] { self } : [];
        }

        var managerId = p["managerId"].ToInt(-1);
        //var roleIds = p["roleIds"].SplitAsInt();
        var enable = p["enable"]?.ToBoolean();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        return Tenant.Search(null, managerId, enable, start, end, p["q"], p);
    }

    /// <summary>获取字段信息。租户上下文只开放名称/Logo/域名/备注，其余字段只读</summary>
    /// <param name="kind">字段类型</param>
    /// <param name="model">获取字段列表时的相关模型</param>
    /// <returns></returns>
    protected override FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var rs = base.OnGetFields(kind, model);

        // 配额字段只有存储，框架不强制（TENANT-多租户 §9.4）。
        // 模型注释只写「上限」，管理员填了会以为真的生效，这里显式说明，避免误判。
        if (kind is ViewKinds.List or ViewKinds.Detail or ViewKinds.AddForm or ViewKinds.EditForm)
        {
            if (rs.GetField("MaxUsers") is { } maxUsers) maxUsers.Description = "Quota only, not enforced by the framework (0 = unlimited)";
            if (rs.GetField("MaxStorage") is { } maxStorage) maxStorage.Description = "Quota only, not enforced by the framework (0 = unlimited)";
        }

        if (_tenantContext.TenantId > 0 && kind is ViewKinds.AddForm or ViewKinds.EditForm)
        {
            rs.RemoveField("Code", "Type", "Enable", "Level", "RoleIds", "RoleNames", "Expired", "MaxUsers", "MaxStorage",
                "DatabaseName", "TableName", "ManagerId", "ManagerName");
        }

        return rs;
    }

    /// <summary>验证数据</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    protected override Boolean Valid(Tenant entity, DataObjectMethodType type, Boolean post)
    {
        // 租户上下文只能改名称/Logo/域名/备注，且不能新建租户。其余字段以库中值为准
        if (_tenantContext.TenantId > 0)
        {
            if (post && type == DataObjectMethodType.Insert) throw new InvalidOperationException("Tenant administrators cannot create tenants");
            if (type == DataObjectMethodType.Insert) entity.Id = _tenantContext.TenantId;

            if (post && type == DataObjectMethodType.Update)
            {
                var old = Tenant.FindById(entity.Id);

                // 租户上下文只能改「当前租户」这一条。直接按 Id 改别的租户必须拒绝：
                // 否则把 Id 换成别家租户就能绕过下面「以库中值为准」的保护，等于改了别人的编码/启用状态。
                if (old != null && old.Id != _tenantContext.TenantId) throw new InvalidOperationException("Tenant administrators can only modify the current tenant");

                if (old != null && old.Id == _tenantContext.TenantId)
                {
                    entity.Code = old.Code;
                    entity.Type = old.Type;
                    entity.Enable = old.Enable;
                    entity.Level = old.Level;
                    entity.RoleIds = old.RoleIds;
                    entity.Expired = old.Expired;
                    entity.MaxUsers = old.MaxUsers;
                    entity.MaxStorage = old.MaxStorage;
                    entity.DatabaseName = old.DatabaseName;
                    entity.TableName = old.TableName;
                    entity.ManagerId = old.ManagerId;
                }
            }
        }

        if (type == DataObjectMethodType.Insert && entity.ManagerId == 0)
        {
            // 当前用户可能为空（异常会话），避免直接解引用导致保存失败
            var current = ManageProvider.Provider?.Current;
            if (current != null) entity.ManagerId = current.Id;
        }

        // 角色组为空时写入默认三角色：既是保存值，也保证后续成员授权下拉有可选项
        entity.RoleIds = EnsureDefaultRoleIds(entity.RoleIds);

        return base.Valid(entity, type, post);
    }

    /// <summary>补齐租户可用角色。已有配置原样返回，为空时写入默认三角色</summary>
    /// <param name="roleIds">提交或已有的角色组</param>
    /// <returns>规范化后的角色组</returns>
    private static String EnsureDefaultRoleIds(String roleIds)
    {
        var ids = TenantMemberRules.ResolveAllowedRoleIds(roleIds, FindRoleIdByName);
        return ids.Count > 0 ? String.Join(",", ids) : roleIds;
    }

    /// <summary>租户可用角色实体列表。角色组为空时以默认三角色兜底，并始终排除租户自有角色</summary>
    /// <param name="roleIds">租户角色组配置</param>
    /// <returns>只包含全局角色</returns>
    private static IEnumerable<Role> AllowedRoles(String roleIds)
    {
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        var ids = TenantMemberRules.ResolveAllowedRoleIds(roleIds, FindRoleIdByName);
        var globals = Role.FindAllWithCache().Where(e => e.TenantId == 0).ToList();
        var set = new HashSet<Int32>(TenantMemberRules.FilterGlobalRoles(ids, id => globals.Any(e => e.Id == id)));

        return globals.Where(e => set.Contains(e.Id));
    }

    private static Int32 FindRoleIdByName(String name)
    {
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        return Role.FindAllWithCache().FirstOrDefault(e => e.TenantId == 0 && e.Name.EqualIgnoreCase(name))?.Id ?? 0;
    }

    /// <summary></summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    protected override Int32 OnInsert(Tenant entity)
    {
        var result = base.OnInsert(entity);

        // 无有效管理员时不创建成员关系，避免 UserId=0 脏数据
        if (entity.ManagerId > 0) SyncManagerMembership(entity, null);

        return result;
    }

    /// <summary></summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    protected override Int32 OnUpdate(Tenant entity)
    {
        var oldTenantEntity = Tenant.FindById(entity.Id);
        // 旧记录缺失时仍允许更新租户本身，跳过成员同步
        if (oldTenantEntity != null) SyncManagerMembership(entity, oldTenantEntity);

        return base.OnUpdate(entity);
    }

    /// <summary>同步租户管理员对应的 TenantUser 成员关系。
    /// 变更管理员时禁用旧绑定（若不存在则跳过）；确保新管理员有启用的绑定。
    /// 历史数据常缺 TenantUser，直接解引用会触发 NRE（表现为「保存失败！Object reference...」）。</summary>
    /// <param name="entity">当前提交的租户</param>
    /// <param name="oldEntity">更新前的租户；新增时传 null</param>
    private static void SyncManagerMembership(Tenant entity, Tenant oldEntity)
    {
        // 管理员变更：禁用旧管理员绑定（历史库可能没有该行，必须判空）
        if (oldEntity != null
            && entity.ManagerId != oldEntity.ManagerId
            && oldEntity.ManagerId > 0)
        {
            var oldTu = TenantUser.FindByTenantIdAndUserId(oldEntity.Id, oldEntity.ManagerId);
            if (oldTu != null)
            {
                oldTu.Enable = false;
                oldTu.Save();
            }
        }

        if (entity.ManagerId <= 0) return;

        var tu = TenantUser.FindByTenantIdAndUserId(entity.Id, entity.ManagerId);
        tu ??= new TenantUser
        {
            TenantId = entity.Id,
            UserId = entity.ManagerId
        };

        // 新增时强制启用；更新时跟随租户启用状态
        tu.Enable = oldEntity == null || entity.Enable;
        tu.RoleIds = entity.RoleIds;
        tu.Save();
    }
}
