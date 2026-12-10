using System.ComponentModel;
using NewLife.Cube.Models;
using NewLife.Cube.ViewModels;
using NewLife.Data;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>部门</summary>
/// <remarks>实例化</remarks>
/// <param name="tenantContext">租户上下文</param>
[DataPermission(null, "ManagerId={#userId}")]
[DisplayName("部门")]
[AdminArea]
[Menu(95, true, Icon = "fa-users", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class DepartmentController(ITenantContext tenantContext) : EntityController<Department, DepartmentModel>
{
    static DepartmentController()
    {
        LogOnChange = true;

        ListFields.RemoveField("TenantId", "Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6");
        ListFields.RemoveUpdateField();
        ListFields.RemoveCreateField();
        ListFields.RemoveRemarkField();

        //// 创建表单不需要创建更新信息字段
        //AddFormFields.RemoveCreateField();
        //AddFormFields.RemoveUpdateField();
    }

    /// <summary>获取字段信息</summary>
    /// <param name="kind"></param>
    /// <param name="model"></param>
    /// <returns></returns>
    protected override FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var rs = base.OnGetFields(kind, model);

        if (tenantContext.TenantId > 0)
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

            // 租户管理员不能改所属租户与负责人，避免借修改负责人绕过数据权限
            if (kind is ViewKinds.AddForm or ViewKinds.EditForm)
                rs.RemoveField("ManagerId", "ManagerName");
        }

        return rs;
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<Department> Search(Pager p)
    {
        var id = p["id"].ToInt(-1);
        if (id > 0)
        {
            var list = new List<Department>();
            var entity = Department.FindById(id);
            // 分页查询由 WhereBuilder 按管理者过滤，本分支需自行判断，避免绕过数据权限
            if (entity != null && CanView(entity)) list.Add(entity);
            return list;
        }

        var parentId = p["parentId"].ToInt(-1);
        var enable = p["enable"]?.ToBoolean();
        var visible = p["visible"]?.ToBoolean();

        return Department.Search(parentId, enable, visible, p["Q"], p);
    }

    /// <summary>验证数据</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    protected override Boolean Valid(Department entity, DataObjectMethodType type, Boolean post)
    {
        // 租户上下文下，上级部门必须属于本租户，避免把部门挂到别的租户
        if (post && tenantContext.TenantId > 0 && entity.ParentId > 0)
        {
            var parent = Department.FindById(entity.ParentId);
            if (parent == null || parent.TenantId != tenantContext.TenantId)
                throw new InvalidOperationException("The parent department must belong to the current tenant");
        }

        if (/*!post &&*/ type == DataObjectMethodType.Insert)
        {
            if (entity.TenantId == 0) entity.TenantId = tenantContext.TenantId;
            if (entity.ManagerId == 0 && tenantContext.TenantId <= 0) entity.ManagerId = ManageProvider.Provider.Current.Id;
        }

        // 租户管理员不能改负责人与所属租户
        if (post && tenantContext.TenantId > 0 && type == DataObjectMethodType.Update)
        {
            var old = Department.FindById(entity.Id);

            // 只能改本租户的部门。直接按 Id 访到别家部门时必须拒绝，
            // 否则下面的「以库中值为准」会把别家部门原样保存回去，却悄悄改了名称/排序。
            if (old != null && old.TenantId != tenantContext.TenantId) throw new InvalidOperationException("Tenant administrators can only modify departments of the current tenant");

            if (old != null)
            {
                entity.TenantId = old.TenantId;
                entity.ManagerId = old.ManagerId;
            }
        }

        return base.Valid(entity, type, post);
    }

    /// <summary>查找单行数据，并判断数据权限</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    protected override Department FindData(Object key)
    {
        var entity = Find(key);

        // 不用 WhereBuilder.Eval：部门实现 ITenantScope，无租户上下文时求值恒为 false；
        // 可见性以管理者字段为准（与 [DataPermission] 的列表过滤一致）
        if (entity != null && !CanView(entity)) throw new InvalidOperationException($"Illegal data access [{key}]");

        return entity;
    }

    /// <summary>判断当前用户能否查看指定部门。系统角色不受限，普通用户仅限自己管理的部门</summary>
    /// <param name="entity">部门</param>
    /// <returns></returns>
    protected virtual Boolean CanView(Department entity)
    {
        var user = ManageProvider.User;
        if (user == null || user.Roles.Any(e => e.IsSystem)) return true;

        return entity.ManagerId == user.Id;
    }

    /// <summary>合并导入。查出表中已有数据匹配，能匹配的更新，无法匹配的批量插入</summary>
    /// <param name="factory">实体工厂</param>
    /// <param name="list">新数据列表</param>
    /// <param name="context">导入上下文（含表头与字段）</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnMerge(IEntityFactory factory, IList<IEntity> list, ImportContext context)
    {
        if (list == null || list.Count == 0) return 0;

        // 查询已有数据
        var olds = Department.FindAll();
        // 重置主键，避免重复
        foreach (var item in list)
        {
            if (item is Department dep) dep.Id = 0;
        }

        static Boolean match(IEntity e, IModel m)
        {
            var de = (Department)e;
            var dm = (Department)m;
            return de.TenantId == dm.TenantId && de.ParentId == dm.ParentId && de.Name.EqualIgnoreCase(dm.Name);
        }

        return factory.Merge(list, olds.Cast<IEntity>().ToList(), context.Fields, match);
    }
}

