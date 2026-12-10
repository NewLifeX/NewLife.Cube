using System.ComponentModel;
using NewLife.Web;
using XCode;
using XCode.Membership;
using XException = NewLife.XException;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>部门</summary>
[DataPermission(null, "ManagerId={#userId}")]
[DisplayName("部门")]
[AdminArea]
[Menu(95, true, Icon = "UserFilled")]
public class DepartmentController : EntityController<Department, DepartmentModel>
{
    static DepartmentController()
    {
        LogOnChange = true;

        ListFields.RemoveField("Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6");
        ListFields.RemoveUpdateField();
        ListFields.RemoveCreateField();
        ListFields.RemoveRemarkField();

        // 管理者：后端 Search 不支持按管理者过滤（数字搜索实际无效），且用户量巨大无法全量字典，对齐 MVC 从搜索区移除
        SearchFields.RemoveField("ManagerId");

        // 租户：下拉选择，避免按编号范围查询（租户较多时由前端选择器做本地过滤）
        {
            var df = SearchFields.GetField("TenantId");
            if (df != null)
            {
                df.MapField = "TenantId";
                df.MapProvider = new MapProvider { EntityType = typeof(Tenant), Key = "Id" };
                // 用独立参数名：tenantId 是租户切换的保留参数，搜索筛选拿它会被鉴权当成切换租户而拒绝
                df.QueryName = "filterTenantId";
            }
        }

        // 父级：下拉选择。部门缓存作为数据源（对齐 MVC _SelectDepartment 部门选择），单选提交 parentId=Id。
        // label 用层级路径（如 总公司/行政部），避免同名部门混淆；不依赖 FullName 字段的数据质量
        {
            var df = SearchFields.GetField("ParentId");
            df.DataSource = _ =>
            {
                var deps = Department.FindAllWithCache().ToList();
                var map = deps.ToDictionary(e => e.Id, e => e);
                var dict = new Dictionary<Int32, String>();
                foreach (var e in deps)
                {
                    var parts = new List<String> { e.Name };
                    var p = e;
                    var guard = 0;
                    while (p.ParentId > 0 && map.TryGetValue(p.ParentId, out var pp) && pp.Id != p.Id && guard++ < 8)
                    {
                        parts.Insert(0, pp.Name);
                        p = pp;
                    }
                    dict[e.Id] = String.Join("/", parts);
                }
                return dict;
            };
        }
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

        // 搜索区带租户/类型/时间等条件时走完整重载，否则选租户后会被当成全表查询而触发数据权限拦截
        // 优先读搜索区专用参数，兼容旧链接的 tenantId
        var tenantId = p["filterTenantId"].ToInt(-1);
        if (tenantId < 0) tenantId = p["tenantId"].ToInt(-1);
        var type = p["type"].ToInt(-1);
        var managerId = p["managerId"].ToInt(-1);
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        var key = p["Q"];
        if (key.IsNullOrEmpty()) key = p["q"];

        return Department.Search(tenantId, parentId, managerId, (DepartmentTypes)type, visible, enable, start, end, key, p);
    }

    /// <summary>验证数据。租户上下文下上级部门必须属于本租户，且不能改所属租户与负责人</summary>
    /// <param name="entity">部门</param>
    /// <param name="type">操作类型</param>
    /// <param name="post">是否提交后</param>
    /// <returns></returns>
    protected override Boolean Valid(Department entity, DataObjectMethodType type, Boolean post)
    {
        var tenantId = TenantContext.CurrentId;
        if (post && tenantId > 0 && entity.ParentId > 0)
        {
            var parent = Department.FindById(entity.ParentId);
            if (parent == null || parent.TenantId != tenantId)
                throw new XException(L.T("The parent department must belong to the current tenant"));
        }

        if (post && tenantId > 0 && type == DataObjectMethodType.Update)
        {
            var old = Department.FindById(entity.Id);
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
        if (entity != null && !CanView(entity)) throw new InvalidOperationException(L.T("Illegal data access [{0}]", key));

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
}

