using System.ComponentModel;
﻿using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>租户管理</summary>
[AdminArea]
[Menu(75, true, Icon = "Avatar", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class TenantController : EntityController<Tenant, TenantModel>
{
    private readonly ITenantContext _tenantContext;

    static TenantController()
    {
        LogOnChange = true;

        //ListFields.RemoveField("Secret", "Logo", "AuthUrl", "AccessUrl", "UserUrl", "Remark");

        // 成员管理入口：租户关系菜单默认隐藏，只能从租户页进入
        var df = ListFields.AddListField("Members", null, "ManagerName");
        df.DisplayName = "Member";
        df.Url = "/Admin/TenantUser/Manage?tenantId={Id}";
        df.Target = "_self";

        {
            // 可用角色组：只允许全局角色，避免把租户自有角色配成租户可用角色
            var ff = AddFormFields.AddDataField("RoleIds", "RoleNames");
            ff.DataSource = entity => AllowedRoles((entity as Tenant)?.RoleIds).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleNames");
        }
        {
            var ff = EditFormFields.AddDataField("RoleIds", "RoleNames");
            ff.DataSource = entity => AllowedRoles((entity as Tenant)?.RoleIds).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleNames");
        }
    }

    /// <summary>实例化</summary>
    /// <param name="tenantContext">租户上下文</param>
    public TenantController(ITenantContext tenantContext) => _tenantContext = tenantContext;

    /// <summary>验证数据</summary>
    /// <param name="entity">租户</param>
    /// <param name="type">操作类型</param>
    /// <param name="post">是否提交后</param>
    /// <returns></returns>
    protected override Boolean Valid(Tenant entity, DataObjectMethodType type, Boolean post)
    {
        // 租户上下文只能改名称/Logo/域名/备注，且不能新建租户；其余字段以库中值为准
        if (_tenantContext.TenantId > 0)
        {
            if (post && type == DataObjectMethodType.Insert) throw new XException(L.T("Tenant administrators cannot create tenants"));

            if (post && type == DataObjectMethodType.Update)
            {
                var old = Tenant.FindById(entity.Id);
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
            // 异常会话下当前用户可能为空，避免直接解引用导致保存失败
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

    /// <summary>租户可用角色。角色组为空时以默认三角色兜底，并始终排除租户自有角色</summary>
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

    /// <summary>删除前校验：仍有成员的租户不允许直接删除</summary>
    /// <remarks>TenantUser 没有级联删除，直接删租户会留下指向已删除租户的孤儿关系，影响后续成员查询与租户隔离判断</remarks>
    /// <param name="entity">租户</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(Tenant entity)
    {
        var count = TenantUser.FindAllByTenantId(entity.Id).Count;
        if (count > 0) throw new XException(L.T("Tenant [{0}] still has {1} member(s); remove them before deleting.", entity.Name, count));

        return base.OnDelete(entity);
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<Tenant> Search(Pager p)
    {
        // 租户模式只返回当前租户，避免越权看到其它租户
        if (_tenantContext.TenantId > 0)
        {
            var self = Tenant.FindById(_tenantContext.TenantId);
            return self != null ? new[] { self } : [];
        }

        var id = p["id"].ToInt(-1);
        if (id > 0)
        {
            var entity = Tenant.FindById(id);
            if (entity != null) return new[] { entity };
        }

        var managerId = p["managerId"].ToInt(-1);
        //var roleIds = p["roleIds"].SplitAsInt();
        var enable = p["enable"]?.ToBoolean();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        return Tenant.Search(null, managerId, enable, start, end, p["q"], p);
    }
}