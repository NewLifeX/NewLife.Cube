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

        // 搜索区：租户下拉 + 用户远程模糊选择，避免按编号范围查询
        {
            var df = SearchFields.GetField("TenantId");
            if (df != null)
            {
                df.MapField = "TenantId";
                df.MapProvider = new MapProvider { EntityType = typeof(Tenant), Key = "Id" };
            }

            df = SearchFields.GetField("UserId");
            if (df != null)
            {
                df.DisplayName = "User";
                df.Description = "Search by user name, nickname or mobile";
                df.ItemType = "user";
            }
        }

        // 角色分配：RoleIds 多选 + RoleId 主角色。
        // 数据源只列本租户可用的全局角色：角色组为空时按默认三角色兜底，并排除租户自有角色。
        // 租户内不能新建角色，权限位由系统管理员在后台维护，租户管理员只做“选角色”。
        {
            var df = AddFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => AllowedRoles((entity as TenantUser)?.TenantId ?? 0).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleNames");

            df = EditFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => AllowedRoles((entity as TenantUser)?.TenantId ?? 0).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleNames");
        }
        {
            var df = AddFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => AllowedRoles((entity as TenantUser)?.TenantId ?? 0).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleName");

            df = EditFormFields.AddDataField("RoleId", "RoleName");
            df.DataSource = entity => AllowedRoles((entity as TenantUser)?.TenantId ?? 0).OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleName");
        }
    }

    /// <summary>当前上下文下可分配的全局角色。管理后台(租户0)不限；租户内取该租户的可用角色</summary>
    /// <param name="tenantId">成员所属租户</param>
    /// <returns>可用角色列表</returns>
    private static IEnumerable<Role> AllowedRoles(Int32 tenantId)
    {
        // 全局角色（TenantId=0）在租户上下文下会被租户过滤器裁掉，必须显式放开
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        var globals = Role.FindAllWithCache().Where(e => e.TenantId == 0).ToList();
        var tid = tenantId > 0 ? tenantId : TenantContext.CurrentId;
        if (tid <= 0) return globals;

        var tenant = Tenant.FindById(tid);
        var allowed = ResolveAllowedRoleIds(tenant?.RoleIds);
        var set = new HashSet<Int32>(allowed);

        return globals.Where(e => set.Contains(e.Id));
    }

    /// <summary>解析租户可用角色编号：角色组为空时按默认三角色兜底，并剔除租户自有角色</summary>
    /// <param name="roleIds">租户角色组配置</param>
    /// <returns>只包含全局角色编号</returns>
    private static IList<Int32> ResolveAllowedRoleIds(String roleIds)
    {
        var ids = TenantMemberRules.ResolveAllowedRoleIds(roleIds, FindGlobalRoleId);
        // 必须从缓存按 TenantId 判断：租户上下文下 Role.FindById 会被租户过滤器裁剪，查不到全局角色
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

    /// <summary>验证数据。新增时补齐租户/用户、校验租户归属并拦截重复绑定；删除或停用租户管理员时拒绝</summary>
    /// <param name="entity">实体</param>
    /// <param name="type">数据操作类型</param>
    /// <param name="post">是否提交</param>
    /// <returns>验证结果</returns>
    protected override Boolean Valid(TenantUser entity, DataObjectMethodType type, Boolean post)
    {
        // 基类已把请求字段写入实体后才调用本方法，判断必须以库中原值为准，不能看已被改写的实体
        if (type == DataObjectMethodType.Delete && IsTenantManager(Original(entity) ?? entity))
            throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot remove the tenant administrator"));

        if (type == DataObjectMethodType.Update && post && entity.Id > 0)
        {
            var old = Original(entity);
            if (old != null)
            {
                if (IsTenantManager(old))
                {
                    if (entity.UserId != old.UserId || entity.TenantId != old.TenantId)
                        throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot change the user or tenant of the tenant administrator"));

                    if (old.Enable && !entity.Enable)
                        throw new ApiException(CubeCode.ParamError.ToInt(), L.T("Cannot disable the tenant administrator"));
                }

                // 改 UserId 等于把原来的人摘出租户，要按移除来拦，不能只看 Enable
                if (!entity.Enable && old.Enable) GuardMember(old, remove: false);
                if (entity.UserId != old.UserId) GuardMember(old, remove: true);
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

        if (post && type is DataObjectMethodType.Insert or DataObjectMethodType.Update)
            EnsureRoleScope(entity);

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
    /// <param name="userId">用户编号。按账号添加时传入</param>
    /// <param name="roleIds">角色组，逗号分隔</param>
    /// <param name="mobile">手机号。按手机/邮箱添加时传入</param>
    /// <param name="mail">邮箱。按手机/邮箱添加时传入</param>
    /// <returns>新建关系</returns>
    [HttpPost("/api/[area]/[controller]/AddMember")]
    [EntityAuthorize(PermissionFlags.Insert)]
    public ActionResult AddMember(Int32 tenantId, Int32 userId, String roleIds, String mobile = null, String mail = null)
    {
        var tid = GetEffectiveTenantId(tenantId);
        if (tid <= 0) throw new XException(L.T("Please select a tenant"));

        // 前端提交手机号或邮箱时走「按手机/邮箱添加」，由配置决定是否建号或等待同意
        if (userId <= 0 && (!mobile.IsNullOrWhiteSpace() || !mail.IsNullOrWhiteSpace()))
            return AddMemberByKey(tid, mobile, mail, roleIds);

        if (userId <= 0) throw new XException(L.T("Please select a user"));

        var exists = TenantUser.FindByTenantIdAndUserId(tid, userId);
        if (exists != null) throw new XException(L.T("The user already exists in current tenant!"));

        var tenant = Tenant.FindById(tid);
        if (tenant == null) throw new XException(L.T("Please select a tenant"));
        var allowedRoleIds = ResolveAllowedRoleIds(tenant.RoleIds);
        var roleReason = TenantMemberRules.RoleScopeReason(roleIds, String.Join(",", allowedRoleIds));
        if (roleReason != null) throw new XException(L.T(roleReason));

        // 未指定角色时按默认普通用户分配，避免成员无角色可鉴权
        var normalized = TenantMemberRules.NormalizeRoleIds(roleIds) ?? (allowedRoleIds.Count > 0 ? allowedRoleIds[0].ToString() : null);

        var tu = new TenantUser
        {
            TenantId = tid,
            UserId = userId,
            RoleIds = normalized,
            Enable = true,
            InviteKey = null,
        };
        tu.Insert();

        return Json(0, L.T("Added"), new { tu.Id });
    }

    /// <summary>按手机号或邮箱添加成员。按 <see cref="TenantJoinModes"/> 决定直接关联、建号还是等待同意</summary>
    /// <param name="tenantId">租户编号</param>
    /// <param name="mobile">手机号</param>
    /// <param name="mail">邮箱</param>
    /// <param name="roleIds">角色组</param>
    /// <returns></returns>
    private ActionResult AddMemberByKey(Int32 tenantId, String mobile, String mail, String roleIds)
    {
        var mode = CubeSetting.Current.TenantJoinMode;
        var input = mail.IsNullOrWhiteSpace() ? mobile : mail;
        var key = TenantJoinHelper.Normalize(input);
        if (key == null) throw new XException(L.T("Please enter a valid mobile number or email address"));

        var tenant = Tenant.FindById(tenantId);
        if (tenant == null) throw new XException(L.T("Please select a tenant"));
        var allowedRoleIds = ResolveAllowedRoleIds(tenant.RoleIds);
        var roleReason = TenantMemberRules.RoleScopeReason(roleIds, String.Join(",", allowedRoleIds));
        if (roleReason != null) throw new XException(L.T(roleReason));

        var normalized = TenantMemberRules.NormalizeRoleIds(roleIds) ?? (allowedRoleIds.Count > 0 ? allowedRoleIds[0].ToString() : null);

        // 已存在的用户直接关联；不存在的用户按模式处理
        var user = TenantJoinHelper.FindUser(key);
        if (user != null)
        {
            if (TenantUser.FindByTenantIdAndUserId(tenantId, user.Id) != null) throw new XException(L.T("The user already exists in current tenant!"));

            var tu = new TenantUser
            {
                TenantId = tenantId,
                UserId = user.Id,
                RoleIds = normalized,
                Enable = true,
                InviteKey = key,
            };
            tu.Insert();

            return Json(0, "Added", new { tu.Id, Pending = false });
        }

        // 不存在：只有 AutoCreate 才建号，Consent 建待加入记录（UserId=0），ExistingOnly 直接报错
        if (mode == TenantJoinModes.ExistingOnly) throw new InvalidOperationException("The mobile or email does not belong to any user");

        if (TenantJoinHelper.FindPending(tenantId, key) != null) throw new XException(L.T("The member is already waiting to join"));

        if (mode == TenantJoinModes.AutoCreate)
        {
            var random = NewLife.Security.Rand.NextString(12);
            var hash = ManageProvider.Provider.PasswordProvider.Hash(random);
            var created = TenantJoinHelper.EnsureUser(key, hash);
            if (created == null) throw new XException(L.T("Failed to create the user"));

            var tu = new TenantUser
            {
                TenantId = tenantId,
                UserId = created.Id,
                RoleIds = normalized,
                Enable = true,
                InviteKey = key,
            };
            tu.Insert();

            LogProvider.Provider.WriteLog(L.TLog("Tenant"), L.TLog("Create member"), true,
                L.TLog("Created user [{0}] and added to tenant [{1}]", created.Id, tenantId), created.Id, created + "", ip: HttpContext.GetUserHost());

            return Json(0, "Added", new { tu.Id, Pending = false });
        }

        // Consent：先落待加入记录，等对方登录后接受
        var pending = new TenantUser
        {
            TenantId = tenantId,
            UserId = 0,
            RoleIds = normalized,
            Enable = false,
            InviteKey = key,
        };
        pending.Insert();

        LogProvider.Provider.WriteLog(L.TLog("Tenant"), L.TLog("Invite member"), true,
            L.TLog("Invited [{0}] to tenant [{1}], waiting for consent", key, tenantId), 0, key, ip: HttpContext.GetUserHost());

        return Json(0, L.T("Pending"), new { pending.Id, Pending = true });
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
        var allowedRoleIds = ResolveAllowedRoleIds(tenant.RoleIds);
        var reason = TenantMemberRules.RoleScopeReason(entity.RoleIds, String.Join(",", allowedRoleIds));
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
