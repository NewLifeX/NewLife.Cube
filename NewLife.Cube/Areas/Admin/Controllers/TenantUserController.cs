using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Models;
using NewLife.Cube.ViewModels;
using NewLife.Remoting;
using NewLife.Web;
using XCode;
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

    /// <summary>验证数据。新增时补齐租户/用户、校验租户归属并拦截重复绑定；删除或停用租户管理员时拒绝</summary>
    /// <param name="entity">实体</param>
    /// <param name="type">数据操作类型</param>
    /// <param name="post">是否提交</param>
    /// <returns>验证结果</returns>
    protected override Boolean Valid(TenantUser entity, DataObjectMethodType type, Boolean post)
    {
        // 基类已把请求字段写入实体后才调用本方法，管理员判断必须以库中原值为准，不能看已被改写的实体
        if (type == DataObjectMethodType.Delete && IsTenantManager(Original(entity) ?? entity))
            throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot remove the tenant administrator"));

        if (type == DataObjectMethodType.Update)
        {
            var original = Original(entity);
            if (IsTenantManager(original))
            {
                if (entity.UserId != original.UserId || entity.TenantId != original.TenantId)
                    throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot change the user or tenant of the tenant administrator"));

                if (original.Enable && !entity.Enable)
                    throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot disable the tenant administrator"));
            }
        }

        if (type == DataObjectMethodType.Insert)
        {
            // 租户模式只能写入当前租户，不允许表单带其它租户；管理后台模式缺省取路由 tenantId
            var current = TenantContext.CurrentId;
            var routeId = Request.Query["tenantId"].ToInt(0);
            if (current > 0)
            {
                if (entity.TenantId > 0 && entity.TenantId != current)
                    throw new NoPermissionException(PermissionFlags.None, L.T("No permission to operate on data of another tenant [{0}]", entity.TenantId));

                entity.TenantId = current;
            }
            else if (entity.TenantId == 0 && routeId > 0)
                entity.TenantId = routeId;

            // 路由声明的租户必须与最终写入的租户一致，避免写错租户
            if (post && routeId > 0 && entity.TenantId != routeId)
                throw new ApiException(CubeCode.ParamError.ToInt(), L.T("The tenantId in the request does not match the tenant of the member."));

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

    /// <summary>批量启用或禁用。批量禁用前先整体校验，包含租户管理员时拒绝，避免部分成员已被停用</summary>
    /// <param name="isEnable">启用/禁用</param>
    /// <param name="reason">操作原因</param>
    /// <returns>成功更新的行数</returns>
    protected override Int32 EnableOrDisableSelect(Boolean isEnable, String reason)
    {
        if (!isEnable)
        {
            foreach (var id in GetRequest("keys").SplitAsInt())
            {
                if (IsTenantManager(TenantUser.FindByKey(id)))
                    throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot disable the tenant administrator"));
            }
        }

        return base.EnableOrDisableSelect(isEnable, reason);
    }

    /// <summary>批量或按条件删除。先预检全部候选行，包含租户管理员时整体拒绝且不删除任何行</summary>
    /// <remarks>基类逐条删除，遇到管理员时之前的普通成员已被删除；预检按 ids 或搜索条件取与基类相同的候选集。</remarks>
    /// <param name="ids">主键集合</param>
    /// <returns>删除结果响应</returns>
    public override ApiResponse<String> DeleteAll([FromQuery] String[] ids = null)
    {
        if (Request.Query.ContainsKey("ids"))
        {
            var keys = (ids ?? []).SelectMany(e => e.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToArray();
            // 空值与超限交给基类按原有错误返回
            if (keys.Length > 0 && keys.Length <= MaxBatchDelete)
            {
                foreach (var key in keys)
                {
                    if (IsTenantManager(FindData(key)))
                        throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot remove the tenant administrator"));
                }
            }
        }
        else
        {
            var p = new Pager(WebHelper.Params) { PageSize = 0 };
            // 没有业务条件时基类会拒绝，这里不必扫描
            if (p.Params.Keys.Any(e => !e.EqualIgnoreCase("pageIndex", "pageSize", "sort", "desc", "ids")))
            {
                foreach (var entity in SearchData(p))
                {
                    if (IsTenantManager(entity))
                        throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot remove the tenant administrator"));
                }
            }
        }

        return base.DeleteAll(ids);
    }

    /// <summary>保存一批导入数据。通用导入的合并/覆盖会改写已有行，预检不得更改、停用租户管理员</summary>
    /// <remarks>
    /// 基类导入不经过 Valid。发现管理员行被改绑用户/租户、停用或被覆盖时抛 ApiException 终止本次导入，
    /// 异常不在批次内吞掉，调用方得到明确错误；已提交的更早批次不回滚。仅预检更新类模式，仅插入与插入忽略不会改写已有行。
    /// </remarks>
    /// <param name="factory">实体工厂</param>
    /// <param name="list">本批待保存实体</param>
    /// <param name="context">导入上下文</param>
    /// <param name="report">导入报告</param>
    /// <returns>成功保存的行数</returns>
    protected override Int32 SaveImportBatch(IEntityFactory factory, IList<IEntity> list, ImportContext context, ImportReport report)
    {
        if (factory?.EntityType == typeof(TenantUser) && context?.Mode is not (ImportMode.Insert or ImportMode.InsertIgnore))
        {
            var full = context?.Mode is ImportMode.Replace or ImportMode.Upsert;
            foreach (var item in list)
            {
                if (item is TenantUser row && ChangesTenantManager(row, full))
                    throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot change, disable or overwrite the tenant administrator by import"));
            }
        }

        return base.SaveImportBatch(factory, list, context, report);
    }

    // 导入行会命中的已有行：按主键或租户+用户唯一键，与基类合并匹配一致；一律读库，不走缓存
    private static Boolean ChangesTenantManager(TenantUser row, Boolean full)
    {
        var dirtys = ((IEntity)row).Dirtys;
        var targets = new List<TenantUser>();
        if (row.Id > 0 && TenantUser.FindByKey(row.Id) is { } byId) targets.Add(byId);
        if (row.TenantId > 0 && row.UserId > 0 && TenantUser.Find(["TenantId", "UserId"], [row.TenantId, row.UserId]) is { } byUnique) targets.Add(byUnique);

        foreach (var target in targets)
        {
            if (!IsTenantManager(target)) continue;

            // 覆盖/更新插入写全部列；合并只写出现在文件中的列
            if ((full || dirtys[nameof(TenantUser.UserId)]) && row.UserId != target.UserId) return true;
            if ((full || dirtys[nameof(TenantUser.TenantId)]) && row.TenantId != target.TenantId) return true;
            if ((full || dirtys[nameof(TenantUser.Enable)]) && target.Enable && !row.Enable) return true;
            // 覆盖插入先删后插，主键变化等于替换掉管理员行
            if (full && row.Id > 0 && row.Id != target.Id) return true;
        }

        return false;
    }

    private static TenantUser Original(TenantUser entity) => entity.Id > 0 ? TenantUser.FindByKey(entity.Id) : null;

    // 一律读库：租户管理员刚变更后，缓存里的旧管理员不能继续被当作依据
    private static Boolean IsTenantManager(TenantUser entity)
    {
        if (entity == null || entity.TenantId <= 0 || entity.UserId <= 0) return false;

        var tenant = Tenant.FindByKey(entity.TenantId);
        return tenant != null && tenant.ManagerId == entity.UserId;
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

    /// <summary>搜索数据集。管理后台模式必须明确租户，任何经此方法的列表、导出、按条件删除都只落在一个租户内</summary>
    /// <remarks>
    /// 关键字 q 改走 XCode 的 9 参 Search（唯一能带 departmentId 的重载，不改 XCode）：旧 8 参按整段 q 匹配
    /// RoleIds/CreateIP/UpdateIP/Remark，新重载按空格拆成多个词，每个词都要在文本字段上命中，多词关键字的命中语义因此不同。
    /// </remarks>
    /// <param name="p">分页与搜索参数</param>
    /// <returns>成员列表</returns>
    protected override IEnumerable<TenantUser> Search(Pager p)
    {
        var tenantId = ParseId(p, "tenantId");
        var current = TenantContext.CurrentId;
        if (current > 0)
        {
            // 租户模式固定当前租户，不能通过参数查看其他租户
            if (tenantId > 0 && tenantId != current)
                throw new NoPermissionException(PermissionFlags.None, L.T("No permission to operate on data of another tenant [{0}]", tenantId));

            tenantId = current;
        }
        else if (tenantId <= 0)
            throw new XException(L.T("Open tenant members from the tenant page."));

        // 外键筛选沿用“大于 0 才生效”的语义；部门 0 表示未分配部门，是有效筛选值。参数出现但不是整数时报错，不能静默放大范围
        var userId = ParseId(p, "userId");
        var departmentId = ParseId(p, "departmentId");
        var roleId = ParseId(p, "roleId");
        var enable = p["enable"]?.ToBoolean();

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        // /meta 下发的搜索字段必须全部在此生效，否则“删除全部”会按更大范围执行
        return TenantUser.Search(tenantId > 0 ? tenantId : -1, userId > 0 ? userId : -1, departmentId, roleId > 0 ? roleId : -1, enable, start, end, p["q"], p);
    }

    private static Int32 ParseId(Pager p, String name)
    {
        var value = p[name];
        if (value.IsNullOrWhiteSpace()) return -1;
        if (!Int32.TryParse(value.Trim(), out var id))
            throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Invalid request parameter: {0}.", name));

        return id;
    }
}
