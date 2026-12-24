using System.ComponentModel;
using System.Reflection;
using NewLife.AI.Models;
using NewLife.Collections;
using NewLife.Common;
using NewLife.Cube.AI;
using NewLife.Cube.ViewModels;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Remoting;
using NewLife.Web;
using XCode;
using XCode.Membership;
using XCode.Model;

namespace NewLife.Cube;

/// <summary>只读实体控制器基类</summary>
public partial class ReadOnlyEntityController<TEntity>
{
    #region 属性
    /// <summary>实体工厂</summary>
    public static IEntityFactory Factory => Entity<TEntity>.Meta.Factory;

    /// <summary>实体改变时写日志。默认false</summary>
    protected static Boolean LogOnChange { get; set; }

    /// <summary>系统配置</summary>
    public SysConfig SysConfig { get; set; }

    /// <summary>当前列表页的查询条件缓存Key</summary>
    protected static String CacheKey => $"CubeView_{typeof(TEntity).FullName}";
    #endregion

    #region 构造
    static ReadOnlyEntityController()
    {
        // 强行实例化一次，初始化实体对象
        var entity = new TEntity();
    }

    /// <summary>构造函数</summary>
    public ReadOnlyEntityController()
    {
        var set = PageSetting;
        set.IsReadOnly = true;

#if MVC
        set.EnableTableDoubleClick = CubeSetting.Current.EnableTableDoubleClick;
#endif

        if (set.OrderByKey)
        {
            // 大于100万条数据时，默认不启用数字型主键降序，避免数据库选择主键索引导致复杂查询变慢
            if (Entity<TEntity>.Meta.ShardPolicy == null && Entity<TEntity>.Meta.Count > 1_000_000)
                set.OrderByKey = false;
        }

        SysConfig = SysConfig.Current;
    }
    #endregion

    #region 数据获取
    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected virtual IEnumerable<TEntity> Search(Pager p)
    {
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        // 列表工具栏搜索框 name="q"，部分控制器/旧链接使用 "Q"；两者都接受，避免关键字搜索被静默忽略
        var key = p["Q"];
        if (key.IsNullOrEmpty()) key = p["q"];

        var whereExpression = Entity<TEntity>.SearchWhereByKeys(key);
        if (start > DateTime.MinValue || end > DateTime.MinValue)
        {
            var masterTime = Factory.MasterTime;
            if (masterTime != null)
                whereExpression &= masterTime.Between(start, end);
        }

        //// 根据模型列设置，拼接作为搜索字段的字段
        //var modelTable = ModelTable;
        //var modelCols = modelTable?.GetColumns()?.Where(w => w.ShowInSearch)?.ToList() ?? new List<ModelColumn>();

        //foreach (var col in modelCols)
        //{
        //    var val = p[col.Name];
        //    if (val.IsNullOrWhiteSpace()) continue;
        //    whereExpression &= col.Field == val;
        //}

        // 添加映射字段查询。多选搜索项按逗号拆分后使用 In，其余保持等值匹配
        var searchFields = OnGetFields(ViewKinds.Search, null);
        foreach (var field in Factory.Fields)
        {
            var val = p[field.Name];
            if (val.IsNullOrWhiteSpace()) continue;

            var searchField = searchFields.FirstOrDefault(e => e.Name.EqualIgnoreCase(field.Name)) as SearchField;
            if (searchField?.Multiple == true)
            {
                var values = val.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (values.Length > 1)
                {
                    whereExpression &= field.In(values);
                    continue;
                }
            }

            whereExpression &= field.Equal(val.ChangeType(field.Type));
        }

        return Entity<TEntity>.FindAll(whereExpression, p);
    }

    /// <summary>搜索数据，支持数据权限</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected virtual IEnumerable<TEntity> SearchData(Pager p) => SearchData(p, true, true);

    /// <summary>搜索数据，可选择是否应用租户与数据权限过滤</summary>
    /// <param name="p">分页与搜索参数</param>
    /// <param name="applyTenant">是否应用租户过滤</param>
    /// <param name="applyDataPermission">是否应用行级数据权限过滤</param>
    /// <returns></returns>
    /// <remarks>
    /// 控制器内需要跨租户或跨用户的查询（如全局统计、数据修复）显式传 false，
    /// 而不是依赖实体层的隐式过滤开关。
    /// </remarks>
    protected virtual IEnumerable<TEntity> SearchData(Pager p, Boolean applyTenant, Boolean applyDataPermission)
    {
        // 数据权限
        var builder = CreateWhere(applyTenant, applyDataPermission);
        if (builder != null)
        {
            builder.Data2 ??= p.Items;
            p.State = builder;
        }

        // 数字型主键，默认降序
        if (PageSetting.OrderByKey && p.Sort.IsNullOrEmpty() && p.OrderBy.IsNullOrEmpty())
        {
            var uk = Factory.Unique;
            if (uk != null && uk.Type.IsInt())
            {
                p.OrderBy = uk.Desc();
            }
        }

        return Search(p);
    }

    /// <summary>搜索数据，支持数据权限。免查总数时多取一条探测是否存在下一页</summary>
    /// <param name="p">分页参数</param>
    /// <param name="needCount">是否查询总记录数。false时跳过SelectCount，改由探测判断下一页</param>
    /// <param name="hasNext">是否存在下一页。免查总数模式下由多取一条的结果判断</param>
    /// <returns></returns>
    protected virtual IEnumerable<TEntity> SearchData(Pager p, Boolean needCount, out Boolean hasNext)
    {
        if (needCount)
        {
            p.RetrieveTotalCount = true;
            hasNext = false;

            // 列表视图通过动态 Model 读取 Count 和 foreach，必须物化为公开列表，避免编译器合成的内部只读集合触发运行时绑定异常
            return SearchData(p).ToList();
        }

        // 免查总数：多取一条探测下一页，随后裁掉探测行，避免列表多出一行
        // 注意用StartRow固定本页偏移，避免PageSize+1导致XCode按(PageIndex-1)*PageSize重新计算偏移而跳过数据
        var pageSize = p.PageSize;
        var startRow = p.StartRow;
        p.StartRow = startRow >= 0 ? startRow : (p.PageIndex - 1) * pageSize;
        p.PageSize = pageSize + 1;
        var list = SearchData(p).ToList();
        p.PageSize = pageSize;
        p.StartRow = startRow;

        hasNext = list.Count > pageSize;
        if (hasNext) list.RemoveAt(list.Count - 1);

        return list;
    }

    /// <summary>查找单行数据</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    protected virtual TEntity Find(Object key)
    {
        // 分表需要特殊处理
        var fact = Factory;
        var shardField = fact.ShardPolicy?.Field;
        if (shardField != null)
        {
            var dt = GetRequest(shardField.Name).ToDateTime();
            if (dt.Year > 2000)
            {
                var entity = new TEntity();
                entity[fact.Unique.Name] = key;
                entity[shardField.Name] = dt;
                return FindByKey(entity);
            }
        }

        return FindByKey(key);
    }

    private TEntity FindByKey(Object key)
    {
        var fact = Factory;
        if (fact.Unique == null)
        {
            var pks = fact.Table.PrimaryKeys;
            if (pks.Length > 0)
            {
                var exp = new WhereExpression();
                foreach (var item in pks)
                {
                    // 如果前端没有传值，则不要参与构造查询
                    var val = GetRequest(item.Name);

                    // 2021.04.18 添加
                    // 表结构没有唯一键，只有联合主键，并且id是其中一个主键，
                    // 而id作为路由参数，上面从Request中获取到空值，
                    // 最终导致联合主键的表查询单条数据，只用到名称为非id的主键
                    if (val == null && item.Name.EqualIgnoreCase("id")) val = key.ToString();

                    if (val != null) exp &= item.Equal(val);
                }

                return Entity<TEntity>.Find(exp);
            }
        }

        return Entity<TEntity>.FindByKeyForEdit(key);
    }

    /// <summary>查找单行数据，并判断数据权限</summary>
    /// <param name="key"></param>
    /// <returns></returns>
    protected virtual TEntity FindData(Object key)
    {
        // 先查出来，再判断数据权限
        var entity = Find(key);
        if (entity != null)
        {
            // 数据权限
            var builder = CreateWhere();
            // 行级数据权限拒绝属于授权失败，按 403 返回（HTTP 状态码是否同步由 EnableHttpStatusCodes 控制）
            if (builder != null && !builder.Eval(entity)) throw new ApiException(ApiCode.Forbidden.ToInt(), L.T("Illegal data access [{0}]", key));
        }

        return entity;
    }

    /// <summary>创建查询条件构造器，主要用于数据权限</summary>
    /// <returns></returns>
    protected virtual WhereBuilder CreateWhere() => CreateWhere(true, true);

    /// <summary>创建查询条件构造器，可选择是否应用租户与数据权限过滤</summary>
    /// <param name="applyTenant">是否应用租户过滤</param>
    /// <param name="applyDataPermission">是否应用行级数据权限过滤</param>
    /// <returns></returns>
    protected virtual WhereBuilder CreateWhere(Boolean applyTenant, Boolean applyDataPermission)
    {
        var exp = "";
        var att = GetType().GetCustomAttribute<DataPermissionAttribute>();
        if (applyDataPermission && att != null)
        {
            // 已登录用户判断系统角色，未登录时不判断
            var user = HttpContext.Items["CurrentUser"] as IUser;
            user ??= ManageProvider.User;
            if (user == null || !user.Roles.Any(e => e.IsSystem) && !att.Valid(user.Roles))
                exp = att.Expression;
        }

        // 多租户
        var set = CubeSetting.Current;
        if (applyTenant && set.EnableTenant && IsTenantSource)
        {
            var ctxTenant = TenantContext.Current;

            // 无租户上下文（未设置/匿名请求）：严格 fail-closed，返回 1=0 空集，防止无租户场景看到全量数据。
            if (ctxTenant.GetTenantMode() == TenantMode.None)
            {
                if (set.TenantQueryPolicy == TenantQueryPolicies.ThrowOnMissingTenant)
                {
                    // 对外 API 可配置为显式抛错，而不是"假空数据"（P2-7）
                    throw new NoPermissionException(PermissionFlags.None, L.T("Tenant context is missing; querying {0} is not allowed.", typeof(TEntity).Name));
                }
                else
                {
                    XTrace.WriteLine("Tenant context is missing in multi-tenant mode; querying {0} is not allowed.", typeof(TEntity).Name);
                    exp = "1=0";
                }
            }
            else if (ctxTenant.GetTenantMode() == TenantMode.AdminBackend)
            {
                // 管理后台模式，不限制租户数据，管理后台要能看到所有租户的数据
            }
            else
            {
                // 租户模式（TenantId>0）：校验租户存在且启用，无效则 fail-closed，防止伪造租户Id绕过数据隔离
                var tenant = ctxTenant.Tenant;
                tenant ??= Tenant.FindById(ctxTenant.TenantId);
                if (tenant == null || !tenant.Enable)
                {
                    XTrace.WriteLine("Tenant [{0}] does not exist or is disabled in multi-tenant mode; querying {1} is not allowed.", ctxTenant.TenantId, typeof(TEntity).Name);
                    exp = "1=0";
                }
                else
                {
                    // WhereBuilder 内部会从 HttpContext.Items 读取 TenantId
                    HttpContext.Items["TenantId"] = tenant.Id;

                    if (typeof(TEntity) == typeof(Tenant))
                    {
                        if (!exp.IsNullOrEmpty())
                            exp = "Id={#TenantId} and " + exp;
                        else
                            exp = "Id={#TenantId}";
                    }
                    else
                    {
                        if (!exp.IsNullOrEmpty())
                            exp = "TenantId={#TenantId} and " + exp;
                        else
                            exp = "TenantId={#TenantId}";
                    }
                }
            }
        }

        if (exp.IsNullOrEmpty()) return null;

        var builder = new WhereBuilder
        {
            Factory = Factory,
            Expression = exp,
        };
        builder.SetData(Session ?? new Dictionary<String, Object>());
        builder.SetData2(HttpContext.Items.ToDictionary(e => e.Key + "", e => e.Value));

        return builder;
    }

    /// <summary>是否租户实体类</summary>
    protected virtual Boolean IsTenantSource => typeof(TEntity).GetInterfaces().Any(e => e == typeof(ITenantScope));

    /// <summary>获取选中键</summary>
    /// <returns></returns>
    protected virtual String[] SelectKeys => GetRequest("Keys")?.Split(",");

    /// <summary>获取缓存的分页对象。内含查询条件和排序条件</summary>
    /// <returns></returns>
    protected virtual Pager GetCachePager()
    {
        var request = WebHelper.Params;
        var queryData = request["_query"];
        if (!queryData.IsNullOrEmpty())
        {
            queryData = queryData.ToBase64().ToStr();
            var p = new Pager();
            p.Parse(queryData);
            return p;
        }

        // 会话缓存（MVC 版 Index 写入当前查询条件）
        if (Session[CacheKey] is Pager sp) return new Pager(sp);

        // 前后端分离 API 模式无会话缓存，直接使用当前请求参数（与 DeleteAll 一致），
        // 使导出基于当前查询条件全量导出，而非整表
        return new Pager(request);
    }

    /// <summary>多次导出数据</summary>
    /// <returns></returns>
    protected virtual IEnumerable<TEntity> ExportData(Int32 max = 0)
    {
        var set = CubeSetting.Current;
        if (max <= 0) max = set.MaxExport;

        var p = GetCachePager();
        p.RetrieveTotalCount = true;
        p.PageIndex = 1;
        p.PageSize = 1;
        SearchData(p);
        p.PageSize = 20_000;

        //!!! 数据量很大，且有时间条件时，采用时间分片导出。否则统一分页导出
        //if (Factory.Count > 100_000)
        if (p.TotalCount > 100_000)
        {
            var start = p["dtStart"].ToDateTime();
            var end = p["dtEnd"].ToDateTime();
            if (start.Year > 2000 /*&& end.Year > 2000*/)
            {
                if (end.Year < 2000) end = DateTime.Now;

                // 计算步进，80%数据集中在20%时间上，凑够每页10000
                //var speed = (p.TotalCount * 0.8) / (24 * 3600 * 0.2);
                var speed = (Double)p.TotalCount / (24 * 3600);
                var step = p.PageSize / speed;

                XTrace.WriteLine("[{0}] Exporting {1:n0} rows in range ({2}, {3}) with a slice step of {4:n0} seconds", Factory.EntityType.FullName, p.TotalCount, start, end, step);

                return ExportDataByDatetime((Int32)step, max);
            }
        }

        XTrace.WriteLine("[{0}] Exporting {1:n0} rows across {2:n0} pages", Factory.EntityType.FullName, p.TotalCount, p.PageCount);

        return ExportDataByPage(p.PageSize, max);
    }

    /// <summary>分页导出数据</summary>
    /// <param name="pageSize">页大小。默认10_000</param>
    /// <param name="max">最大行数</param>
    /// <returns></returns>
    protected virtual IEnumerable<TEntity> ExportDataByPage(Int32 pageSize, Int32 max)
    {
        // 跳过头部一些页数，导出当前页以及以后的数据
        //var p = Session[CacheKey] as Pager;
        //p = new Pager(p)
        //{
        //    // 不要查记录数
        //    RetrieveTotalCount = false,
        //    PageIndex = 1,
        //    PageSize = pageSize
        //};
        var p = GetCachePager();
        p.RetrieveTotalCount = false;
        p.PageIndex = 1;
        p.PageSize = pageSize;

        while (max > 0)
        {
            if (HttpContext.RequestAborted.IsCancellationRequested) yield break;
            if (p.PageSize > max) p.PageSize = max;

            var list = SearchData(p);

            var count = list.Count();
            if (count == 0) break;
            max -= count;

            foreach (var item in list)
            {
                yield return item;
            }

            if (count < p.PageSize) break;

            p.PageIndex++;
        }

        // 回收内存
        GC.Collect();
    }

    /// <summary>时间分片导出数据</summary>
    /// <param name="step">分片不仅。默认60</param>
    /// <param name="max">最大行数</param>
    /// <returns></returns>
    protected virtual IEnumerable<TEntity> ExportDataByDatetime(Int32 step, Int32 max)
    {
        // 跳过头部一些页数，导出当前页以及以后的数据
        //var p = Session[CacheKey] as Pager;
        //p = new Pager(p)
        //{
        //    // 不要查记录数
        //    RetrieveTotalCount = false,
        //    PageIndex = 1,
        //    PageSize = 0,
        //};
        var p = GetCachePager();
        p.RetrieveTotalCount = false;
        p.PageIndex = 1;
        p.PageSize = 0;

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        if (end.Year < 2000) end = DateTime.Now;

        //!!! 前后同一天必须查跨天
        if (start == start.Date && end == end.Date) end = end.AddDays(1);

        var dt = start;
        while (max > 0 && dt < end)
        {
            if (HttpContext.RequestAborted.IsCancellationRequested) yield break;

            var dt2 = dt.AddSeconds(step);
            if (dt2 > end) dt2 = end;

            p["dtStart"] = dt.ToFullString();
            p["dtEnd"] = dt2.ToFullString();

            var list = SearchData(p);

            var count = list.Count();
            //if (count == 0) break;

            foreach (var item in list)
            {
                yield return item;
            }

            dt = dt2;
            max -= count;
        }

        // 回收内存
        GC.Collect();
    }
    #endregion

    #region AI 对话
    // AI 对话端点已统一收拢到全局 AiController（/Ai/AiChat）。
    // 本控制器实现 IEntityAiContext 能力接口，向全局端点提供数据查询（SearchData）、工具集（CreateCubeTools）与提示词（BuildChatSystemPrompt）等重载点。

    /// <summary>创建 AI 工具集。二次开发者可重载，返回自定义工具集以调整 AI 使用的数据逻辑</summary>
    /// <remarks>
    /// 默认工具集 <see cref="CubeTools{TEntity}"/> 提供数据上下文、表单 Schema、回填表单等能力。
    /// 重载时通常继承 <see cref="CubeTools{TEntity}"/> 并重写其 virtual 工具方法
    /// （GetDataContext / GetFormSchema / FillForm），或重写数据收集方法（GetListContext / GetRecordContext），
    /// 或返回全新的 IToolProvider 实现。数据查询委托默认走 SearchData（保留子类重载与数据权限）。
    /// </remarks>
    /// <param name="pager">当前查询条件（可为空）</param>
    /// <param name="entityId">当前记录编号</param>
    /// <returns>AI 工具集</returns>
    protected virtual CubeTools<TEntity> CreateCubeTools(Pager? pager, Int64 entityId)
        => new CubeTools<TEntity>(Factory, pager, entityId, p => SearchData(p).ToList());

    /// <summary>构建 AI 对话系统提示词，注入当前页面上下文</summary>
    /// <param name="req">对话请求</param>
    /// <param name="pager">当前查询条件</param>
    /// <returns></returns>
    protected virtual String BuildChatSystemPrompt(AiChatRequest req, Pager? pager)
    {
        var tb = Factory.Table.DataTable;
        var name = L.T(Factory.EntityType.GetDisplayName() ?? tb.DisplayName ?? Factory.EntityType.Name);
        // 系统名称按当前语言选择，空值时兜底为默认名称
        var sysName = CubeLocalization.GetSystemName();
        if (sysName.IsNullOrEmpty()) sysName = L.T("Cube admin console");

        var sb = Pool.StringBuilder.Get();
        sb.AppendLine(L.T("You are the AI assistant of {0}, helping an administrator work on the current page.", sysName));
        sb.AppendLine();
        sb.AppendLine(L.T("Current entity: {0} (table {1})", name, tb.TableName));
        if (!tb.Description.IsNullOrEmpty()) sb.AppendLine(L.T("Entity description: {0}", L.T(tb.Description)));
        var pageName = L.T("List page");
        if (req is CubeAiChatRequest cubeReq)
        {
            // 页面字段由魔方请求（CubeAiChatRequest）承载，NAI 通用请求不含
            pageName = cubeReq.Page switch
            {
                "form" => cubeReq.Mode.EqualIgnoreCase("edit") ? L.T("Edit form") : L.T("Add form"),
                "detail" => L.T("Detail page"),
                _ => L.T("List page"),
            };
        }
        sb.AppendLine(L.T("Page type: {0}", pageName));
        if (req is CubeAiChatRequest cube && cube.Id > 0) sb.AppendLine(L.T("Current record id: {0}", cube.Id));
        if (pager != null && pager.Params.Count > 0)
        {
            sb.AppendLine(L.T("Current query conditions:"));
            foreach (var kv in pager.Params.Where(e => !e.Key.EqualIgnoreCase("_query", "Sort", "Desc", "PageIndex", "PageSize", "orderBy")))
            {
                sb.AppendLine($"- {kv.Key}: {kv.Value}");
            }
        }

        sb.AppendLine();
        sb.AppendLine(L.T("Available tools: get_data_context / get_form_schema / fill_form / get_page_context / get_system_info / run_js (see the function definitions; call them when needed)"));
        sb.AppendLine();
        sb.AppendLine(L.T("Rules:"));
        sb.AppendLine(L.T("1. Answer in the same language as the user's question, concisely and professionally"));
        sb.AppendLine(L.T("2. When the user asks to analyze or gain insight into the current data or a single record, call get_data_context first, then give conclusions and suggestions"));
        sb.AppendLine(L.T("3. When the user asks to create, fill in or complete a form, call get_form_schema first to inspect the fields, then call fill_form to generate values (invent a reasonable unique value for empty writable fields such as codes when appropriate, keep existing values, and never fabricate real personal data such as emails, mobile numbers or birthdays); finally ask the user to review before submitting"));
        sb.AppendLine(L.T("4. When the user asks about page structure or elements (table columns, paging, visible rows and other DOM details), call get_page_context to collect the current page content from the browser"));
        sb.AppendLine(L.T("5. When the user asks about system status or diagnostics, call get_system_info"));
        sb.AppendLine(L.T("6. When the user asks to read or operate elements of the current page (fill inputs, click buttons, read titles and so on), you may call run_js; the script runs in the user's current page and may use document.querySelector to locate elements; explain any write operation (changing page content, submitting forms) to the user before running it"));
        sb.AppendLine(L.T("7. Never invent data; ask the user for clarification when information is insufficient"));

        return sb.Return(true);
    }

    #region 能力接口
    // IEntityAiContext：向全局 AiController 暴露实体 AI 重载点（仿 IPageDataContext 能力接口模式），子类重载经 virtual 委托生效
    IEntityFactory IEntityAiContext.Factory => Factory;

    IEnumerable<Object> IEntityAiContext.SearchData(Pager p) => SearchData(p).Cast<Object>();

    Object IEntityAiContext.CreateCubeTools(Pager? pager, Int64 entityId) => CreateCubeTools(pager, entityId);

    String IEntityAiContext.BuildChatSystemPrompt(AiChatRequest req, Pager? pager) => BuildChatSystemPrompt(req, pager);
    #endregion
    #endregion

    #region 实体操作重载
    /// <summary>验证实体对象</summary>
    /// <param name="entity">实体对象</param>
    /// <param name="type">操作类型</param>
    /// <param name="post">是否提交数据阶段</param>
    /// <returns></returns>
    protected virtual Boolean Valid(TEntity entity, DataObjectMethodType type, Boolean post)
    {
        if (!ValidPermission(entity, type, post))
        {
            switch (type)
            {
                case DataObjectMethodType.Select: throw new NoPermissionException(PermissionFlags.Detail, L.T("No permission to view data."));
                case DataObjectMethodType.Update: throw new NoPermissionException(PermissionFlags.Update, L.T("No permission to update data."));
                case DataObjectMethodType.Insert: throw new NoPermissionException(PermissionFlags.Insert, L.T("No permission to insert data."));
                case DataObjectMethodType.Delete: throw new NoPermissionException(PermissionFlags.Delete, L.T("No permission to delete data."));
            }
        }

        if (post && LogOnChange)
        {
            // 必须提前写修改日志，否则修改后脏数据失效，保存的日志为空
            switch (type)
            {
                case DataObjectMethodType.Insert:
                case DataObjectMethodType.Delete:
                case DataObjectMethodType.Update when (entity as IEntity).HasDirty:
                    LogProvider.Provider.WriteLog(type + "", entity);
                    break;
            }
        }

        // 多租户写路径归属校验：租户模式下，租户实体的新增/修改/删除必须归属当前租户
        if (post && CubeSetting.Current.EnableTenant && IsTenantSource)
        {
            var tenantId = TenantContext.CurrentId;
            if (tenantId.GetTenantMode() == TenantMode.Tenant)
            {
                var ie = entity as IEntity;
                var entityTenantId = ie?["TenantId"].ToInt() ?? 0;
                switch (type)
                {
                    case DataObjectMethodType.Insert:
                        // 新增强制归属当前租户
                        if (ie != null) ie["TenantId"] = tenantId;
                        break;
                    case DataObjectMethodType.Update:
                    case DataObjectMethodType.Delete:
                        // 修改/删除校验归属，防止跨租户操作
                        if (entityTenantId != tenantId)
                            throw new NoPermissionException(PermissionFlags.None, L.T("No permission to operate on data of another tenant [{0}]", entityTenantId));
                        break;
                }
            }
        }

        return true;
    }

    /// <summary>验证实体对象</summary>
    /// <param name="entity">实体对象</param>
    /// <param name="type">操作类型</param>
    /// <param name="post">是否提交数据阶段</param>
    /// <returns></returns>
    protected virtual Boolean ValidPermission(TEntity entity, DataObjectMethodType type, Boolean post) => true;
    #endregion

    #region 列表字段和表单字段
    private static FieldCollection _ListFields;
    /// <summary>列表字段过滤</summary>
    protected static FieldCollection ListFields => _ListFields ??= new FieldCollection(Factory, ViewKinds.List);

    //private static FieldCollection _FormFields;
    ///// <summary>表单字段过滤</summary>
    //[Obsolete]
    //protected static FieldCollection FormFields => _FormFields ??= new FieldCollection(Factory, "Form");

    private static FieldCollection _AddFormFields;
    /// <summary>表单字段过滤</summary>
    protected static FieldCollection AddFormFields => _AddFormFields ??= new FieldCollection(Factory, ViewKinds.AddForm);

    private static FieldCollection _EditFormFields;
    /// <summary>表单字段过滤</summary>
    protected static FieldCollection EditFormFields => _EditFormFields ??= new FieldCollection(Factory, ViewKinds.EditForm);

    private static FieldCollection _DetailFields;
    /// <summary>表单字段过滤</summary>
    protected static FieldCollection DetailFields => _DetailFields ??= new FieldCollection(Factory, ViewKinds.Detail);

    private static FieldCollection _SearchFields;
    /// <summary>搜索字段过滤</summary>
    protected static FieldCollection SearchFields => _SearchFields ??= new FieldCollection(Factory, ViewKinds.Search);

    /// <summary>获取字段信息。支持用户重载并根据上下文定制界面</summary>
    /// <param name="kind">字段类型：1-列表List、2-详情Detail、3-添加AddForm、4-编辑EditForm、5-搜索Search</param>
    /// <param name="model">获取字段列表时的相关模型，可能是实体对象或实体列表，可依次来定制要显示的字段</param>
    /// <returns></returns>
    protected virtual FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var fields = kind switch
        {
            ViewKinds.List => ListFields,
            ViewKinds.Detail => DetailFields,
            ViewKinds.AddForm => AddFormFields,
            ViewKinds.EditForm => EditFormFields,
            ViewKinds.Search => SearchFields,
            _ => ListFields,
        };
        fields = fields.Clone();
#if !MVC
        if (kind == ViewKinds.Search && HttpContext?.Items["userId"].ToInt() > 0)
        {
            var user = fields.GetField("userId");
            if (user != null)
            {
                user.DisplayName = "User";
                user.Description = "Filter by user ID";
                user.ItemType = "user";
            }
        }
#endif
        // 未开启多租户时，隐藏租户字段（TenantId/TenantName），列表/表单/搜索/详情均生效
        if (!CubeSetting.Current.EnableTenant)
            fields.RemoveField("TenantId", "TenantName");

        // 表单嵌入配置字段
        if ((kind == ViewKinds.EditForm || kind == ViewKinds.Detail) && model is TEntity entity)
        {
            // 获取参数对象，展开参数，作为表单字段
            foreach (var item in fields.ToArray())
            {
                var field = (item as FormField)?.Expand;
                var p = field?.Decode?.Invoke(entity);
                if (p != null && p is not String)
                {
                    if (field.Name.IsNullOrEmpty()) field.Name = item.Name;
                    if (field.Category.IsNullOrEmpty()) field.Category = item.Category;
                    if (field.Prefix.IsNullOrEmpty()) field.Prefix = item.Name + "_";

                    var fs = OnExpandFields(field, entity, p);
                    if (fs != null && fs.Count > 0)
                    {
                        fields.AddRange(fs);

                        if (!field.Retain) fields.Remove(item);
                    }
                }
            }
        }

        // B2 请求期统一配置：派生类/区域基类可在此按请求参数、用户或数据量调整字段，
        // 不依赖派生控制器是否声明静态构造函数。fields 已是副本，修改不会污染静态集合
        OnConfigureFields(kind, fields);

        // 字段元数据按请求语言本地化。fields 已是克隆副本，源文（英文）保留在静态字段集合中
        foreach (var item in fields)
        {
            item.Localize();
        }

        return fields;
    }

    /// <summary>请求期调整字段集合。每次获取字段后调用，可在此按当前请求统一增删改字段</summary>
    /// <param name="kind">字段类型</param>
    /// <param name="fields">字段集合副本，可就地修改</param>
    /// <remarks>与静态构造函数相比，本方法不依赖派生控制器是否声明静态构造，也不会污染静态字段集合</remarks>
    protected virtual void OnConfigureFields(ViewKinds kind, FieldCollection fields) { }

    /// <summary>展开字段</summary>
    protected virtual FieldCollection OnExpandFields(ExpandField field, TEntity entity, Object parameter) => field.Expand(entity, parameter);
    #endregion
}
