using System.ComponentModel;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Cube.Models;
using NewLife.Cube.ViewModels;
using NewLife.Data;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>角色控制器</summary>
[DisplayName("角色")]
[Description("系统基于角色授权，每个角色对不同的功能模块具备添删改查以及自定义权限等多种权限设定。")]
[AdminArea]
[Menu(90, true, Icon = "fa-user-plus", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class RoleController(ITenantContext tenantContext) : EntityController<Role, RoleModel>
{
    static RoleController()
    {
        ListFields.RemoveField("Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6", "UpdateUserId", "UpdateIP", "Remark");
        ListFields.RemoveCreateField();

        {
            var df = ListFields.AddListField("Remark", "UpdateUser");
        }

        {
            var df = AddFormFields.GetField("DataDepartmentIds");
            df.DataSource = entity => Department.FindAllWithCache().Where(x => x.Enable).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }
        {
            var df = EditFormFields.GetField("DataDepartmentIds");
            df.DataSource = entity => Department.FindAllWithCache().Where(x => x.Enable).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }
    }

    /// <summary>获取字段信息。租户上下文下只开放少量可编辑字段，其余字段只读</summary>
    /// <param name="kind">字段类型</param>
    /// <param name="model">获取字段列表时的相关模型</param>
    /// <returns></returns>
    protected override FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var rs = base.OnGetFields(kind, model);

        // 租户管理员只能改名称/备注/启用，权限位、系统标记与所属租户不可改
        if (tenantContext.TenantId > 0 && kind is ViewKinds.AddForm or ViewKinds.EditForm)
        {
            rs.RemoveField("IsSystem", "TenantId", "DataScope", "DataDepartmentIds", "ViewSensitive", "Permission", "Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6");
        }

        return rs;
    }

    /// <summary>动作执行前</summary>
    /// <param name="filterContext"></param>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        var bs = this.Bootstrap();
        bs.MaxColumn = 1;

        base.OnActionExecuting(filterContext);
    }

    /// <summary>搜索数据集。租户上下文只列出本租户的角色</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<Role> Search(Pager p)
    {
        var tenantId = tenantContext.TenantId;

        var id = p["id"].ToInt(-1);
        if (id > 0)
        {
            var list = new List<Role>();
            var entity = Role.FindById(id);
            if (entity != null && (tenantId <= 0 || entity.TenantId == tenantId)) list.Add(entity);
            return list;
        }

        // 关键字同时兼容列表工具栏的 q 与旧链接的 Q
        var key = p["Q"];
        if (key.IsNullOrEmpty()) key = p["q"];

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        var rs = Role.Search(start, end, key, p);
        if (tenantId > 0) rs = rs.Where(e => e.TenantId == tenantId).ToList();

        return rs;
    }

    /// <summary>验证实体对象</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    protected override Boolean Valid(Role entity, DataObjectMethodType type, Boolean post)
    {
        // 租户管理员创建角色时，强制填充角色所属租户，确保角色归属对应客户
        if (post && type == DataObjectMethodType.Insert && entity.TenantId == 0)
            entity.TenantId = tenantContext.TenantId;

        // 越权授权限制：租户上下文下的非系统管理员只能授予自己拥有的权限
        var current = ManageProvider.User as IUser;
        var restricted = tenantContext.TenantId > 0 && (current == null || !current.Roles.Any(e => e.IsSystem));

        // 字段白名单：租户上下文的受限管理员（非系统管理员）只能改名称/备注/启用。只隐藏界面不够，手工塞参数也要拦下。
        // 权限字符串不能直接清空或覆盖，否则 API 提交路径拿不到申请值，越权位过滤会退化成"全删"或"全放"
        var fieldRestricted = restricted;
        if (post && fieldRestricted)
        {
            if (type == DataObjectMethodType.Insert)
            {
                entity.IsSystem = false;
                entity.TenantId = tenantContext.TenantId;
            }
            else if (type == DataObjectMethodType.Update)
            {
                // 修改时以库中值为准，忽略提交的越权字段；权限字符串原样保留给后续过滤
                var old = Role.FindById(entity.Id);

                // 只能改本租户的角色。直接按 Id 访到别家角色时必须拒绝：
                // 否则「以库中值为准」会把别家角色原样覆盖回去，却悄悄保存了名称/备注等可写字段。
                if (old != null && old.TenantId != tenantContext.TenantId) throw new InvalidOperationException("Tenant administrators can only modify roles of the current tenant");

                if (old != null)
                {
                    entity.IsSystem = old.IsSystem;
                    entity.TenantId = old.TenantId;
                    entity.DataScope = old.DataScope;
                    entity.DataDepartmentIds = old.DataDepartmentIds;
                    entity.ViewSensitive = old.ViewSensitive;
                    entity.Permission = old.Permission;
                    entity.Ex1 = old.Ex1;
                    entity.Ex2 = old.Ex2;
                    entity.Ex3 = old.Ex3;
                    entity.Ex4 = old.Ex4;
                    entity.Ex5 = old.Ex5;
                    entity.Ex6 = old.Ex6;
                }
            }
        }

        var rs = base.Valid(entity, type, post);

        if (post && type is DataObjectMethodType.Insert or DataObjectMethodType.Update)
        {
            // 租户管理员（在租户上下文中操作、且本身不是系统管理员）只能授予自己拥有的权限，
            // 提交时对越权勾选的权限进行拦截，避免越界授权

            // JSON API 请求：权限字符串由前端构建并通过模型绑定写入 entity.Permission
            // 此处需解析字符串并通过 entity.Set() 同步更新 Permissions 字典，确保保存时不会丢失
            if (Request.ContentType != null && Request.ContentType.Contains("application/json"))
            {
                // 解析权限字符串并通过 entity.Set() 同步更新 Permissions 字典，确保保存时不会丢失；
                // 受限模式（租户管理员）只授予自己拥有的权限位，保留系统管理员授予的其它权限
                RolePermissionHelper.Apply(entity, entity.Permission, current, restricted);

                // 初始化权限：系统角色（管理员）新增时默认添加全部权限，非系统角色默认不添加任何权限
                if (entity.IsSystem && type == DataObjectMethodType.Insert && !restricted && entity.Permission.IsNullOrEmpty())
                {
                    foreach (var item in XCode.Membership.Menu.Root.AllChilds)
                    {
                        entity.Set(item.Id, PermissionFlags.All);
                    }
                }

                // JSON 模式仍需清空缓存，确保后续读取拿到最新数据
                Role.Meta.Session.ClearCache($"{type}-{entity}", true);
                RolePermissionHelper.ClearCurrentUserRoleCache(current);
                return rs;
            }

            // MVC 表单提交：通过 p{id} / pf{id}_{flag} 字段处理权限
            // 保存权限项
            var menus = XCode.Membership.Menu.Root.AllChilds;
            var dels = new List<Int32>();
            // 遍历所有权限资源
            foreach (var item in menus)
            {
                // 是否授权该项
                var has = GetBool("p" + item.Id);
                if (!has)
                {
                    // 取消整项授权
                    if (!restricted)
                        dels.Add(item.Id);
                    else
                        // 受限管理员只回收自己拥有的权限子项，保留系统管理员授予的其它权限
                        foreach (var pf in item.Permissions)
                        {
                            var flag = (PermissionFlags)pf.Key;
                            if (current != null && current.Has(item, flag)) entity.Reset(item.Id, flag);
                        }
                }
                else
                {
                    // 遍历所有权限子项
                    var any = false;
                    foreach (var pf in item.Permissions)
                    {
                        var flag = (PermissionFlags)pf.Key;

                        // 防止越界授权：受限管理员只能管理自己拥有的权限子项，其它权限保持不变
                        if (restricted && (current == null || !current.Has(item, flag))) continue;

                        var has2 = GetBool("pf" + item.Id + "_" + pf.Key);

                        if (has2)
                            entity.Set(item.Id, flag);
                        else
                            entity.Reset(item.Id, flag);

                        any |= has2;
                    }
                    // 如果原来没有权限，这是首次授权，且右边没有勾选任何子项，则授权全部
                    if (!any & !entity.Has(item.Id))
                    {
                        if (!restricted)
                            entity.Set(item.Id);
                        else
                            // 受限管理员默认只授予自己拥有的权限子项，杜绝借助默认全量越界
                            foreach (var pf in item.Permissions)
                            {
                                var flag = (PermissionFlags)pf.Key;
                                if (current != null && current.Has(item, flag)) entity.Set(item.Id, flag);
                            }
                    }
                }
            }
            // 删除已经被放弃权限的项
            foreach (var item in dels)
            {
                if (entity.Has(item)) entity.Permissions.Remove(item);
            }
        }

        // 清空缓存
        if (post)
        {
            Role.Meta.Session.ClearCache($"{type}-{entity}", true);
            RolePermissionHelper.ClearCurrentUserRoleCache(ManageProvider.User as IUser);
        }

        return rs;
    }

    private Boolean GetBool(String name)
    {
        var v = GetRequest(name);
        if (v.IsNullOrEmpty()) return false;

        v = v.Split(",")[0];

        if (!v.EqualIgnoreCase("true", "false")) throw new XException("Invalid boolean Request[{0}]={1}", name, v);

        return v.ToBoolean();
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
        var olds = Role.FindAll();
        // 重置主键，避免重复
        foreach (var item in list)
        {
            if (item is Role role) role.Id = 0;
        }

        static Boolean match(IEntity e, IModel m)
        {
            var de = (Role)e;
            var dm = (Role)m;
            return de.TenantId == dm.TenantId && de.Name.EqualIgnoreCase(dm.Name);
        }

        return factory.Merge(list, olds.Cast<IEntity>().ToList(), context.Fields, match);
    }
}
