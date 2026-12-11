using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security;
using System.Xml.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewLife.Collections;
using NewLife.Common;
using NewLife.Cube.AI;
using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using NewLife.Data;
using NewLife.Log;
using NewLife.Model;
using NewLife.Office.Excel;
using NewLife.Serialization;
using NewLife.Web;
using NewLife.Xml;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>只读实体控制器基类</summary>
/// <typeparam name="TEntity"></typeparam>
public partial class ReadOnlyEntityController<TEntity> : ControllerBaseX, IEntityAiContext where TEntity : Entity<TEntity>, new()
{
    #region 构造
    /// <summary>动作执行前</summary>
    /// <param name="filterContext"></param>
    public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext filterContext)
    {
        // 多选框强制使用Form提交数据，未选中时不会提交数据，但也要强行覆盖Url参数
        if (Request.HasFormContentType)
        {
            if (filterContext.ActionArguments.TryGetValue("p", out var aa) && aa is Pager p)
            {
                foreach (var item in OnGetFields(ViewKinds.Search, null))
                {
                    if (item is SearchField sf && sf.Multiple)
                    {
                        p[sf.Name] = Request.Form.TryGetValue(sf.Name, out var vs) ? (String)vs : null;
                        //// 以下写法，Form没有数据时，也会返回空字符串，而不是null
                        //p[sf.Name] = Request.Form[sf.Name];
                    }
                }
            }
        }

        base.OnActionExecuting(filterContext);
    }
    #endregion

    #region 默认Action
    /// <summary>多行数据列表</summary>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("{type} management")]
    [HttpGet("/api/[area]/[controller]")]
    public virtual ApiListResponse<ApiRow> Index()
    {
        var p = new Pager(WebHelper.Params)
        {
            // 需要总记录数来分页；海量数据可关闭，免查总数后TotalCount恒为0，由客户端按PageIndex翻页
            RetrieveTotalCount = PageSetting.EnableTotalCount
        };

        return BuildList(p);
    }

    /// <summary>按分页条件查询并投影列表。登录列表和分享列表共用</summary>
    /// <param name="p">分页与查询条件</param>
    /// <returns>列表响应</returns>
    ApiListResponse<ApiRow> BuildList(Pager p)
    {
        var list = SearchData(p).ToList();

        // 输出 = 字段集合 × 行值：集合之外的字段不下发，只写字段不参与投影
        var fields = OnGetOutputFields(ViewKinds.List);
        var rows = new List<ApiRow>(list.Count);
        foreach (var entity in list)
        {
            var row = OnProject(entity, fields);
            AttachListPresentation(row, entity);
            rows.Add(row);
        }

        return new ApiListResponse<ApiRow>
        {
            Data = rows,
            Page = p.ToModel(),
            Stat = p.State is TEntity state ? OnProject(state, fields) : null,
            TraceId = DefaultSpan.Current?.TraceId,
        };
    }

    /// <summary>把列表行样式附到数据行。控制器用 GetRowClass / GetClass 计算的样式只存在于服务端委托，不下发时前端无法着色</summary>
    /// <param name="row">已投影的数据行</param>
    /// <param name="entity">当前实体</param>
    void AttachListPresentation(ApiRow row, TEntity entity)
    {
        if (row == null || entity == null) return;

        var rowClass = ListFields.GetRowClass?.Invoke(entity);
        if (!rowClass.IsNullOrEmpty()) row["__rowClass"] = rowClass;

        Dictionary<String, String>? classes = null;
        foreach (var field in ListFields)
        {
            if (field is not ListField listField || listField.GetClass == null) continue;
            var text = listField.GetClass(entity);
            if (text.IsNullOrEmpty()) continue;
            classes ??= new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
            classes[ToCamelCase(listField.Name)] = text;
        }
        if (classes != null) row["__classes"] = classes;
    }

    /// <summary>按当前查询生成限时分享。需要列表查看权限，不要求开发模式</summary>
    /// <returns>页面链接、过期时间和分享凭据。登录令牌不会出现在链接里</returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("Share {type}")]
    [HttpGet("/api/[area]/[controller]/share")]
    public virtual ActionResult Share()
    {
        var user = CurrentUser as IUser ?? ManageProvider.User;
        if (user == null || user.Id <= 0) throw new XException(L.T("Not signed in, please sign in first."));

        var cs = GetControllerAction();
        var scope = ListShare.BuildScopeUrl(cs[0], cs[1], WebHelper.Params);
        if (CubeSetting.Current.EnableTenant)
        {
            // 没有上下文时 CurrentId 也是 0。写成 shareTenant=0 会变成不过滤的管理范围。
            var current = TenantContext.Current;
            var hasContext = current.GetTenantMode() != TenantMode.None;
            if (!ListShare.TryFreezeTenant(hasContext, current?.TenantId ?? -1, out var tenantId))
                throw new XException(L.T("Please select a tenant"));
            scope = ListShare.AppendTenant(scope, tenantId);
        }
        var ut = ListShare.Upsert(user.Id, scope, CubeSetting.Current.ShareExpire);
        return Json(0, null, new
        {
            url = ListShare.BuildPageLink(scope, ut.Token),
            expire = ut.Expire,
            token = ut.Token,
        });
    }

    /// <summary>撤销当前用户自己的分享。请求体携带凭据，地址栏不放令牌</summary>
    /// <param name="model">分享凭据</param>
    /// <returns>撤销结果</returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("Revoke share")]
    [HttpPost("/api/[area]/[controller]/share/revoke")]
    public virtual ActionResult RevokeShare([FromBody] ShareRevokeRequest model)
    {
        var user = CurrentUser as IUser ?? ManageProvider.User;
        if (user == null || user.Id <= 0) throw new XException(L.T("Not signed in, please sign in first."));
        if (model == null || model.Token.IsNullOrEmpty()) throw new XException(L.T("Share token is required."));
        if (!ListShare.Revoke(user.Id, model.Token)) throw new XException(L.T("The share link does not belong to the current user."));

        return Json(0, L.T("Share revoked."));
    }

    /// <summary>用分享凭据读取被锁定的列表。凭据只能放在 X-Share 头里，查询字符串里的令牌会被拒绝</summary>
    /// <returns>只读列表</returns>
    [AllowAnonymous]
    [DisplayName("Shared {type}")]
    [HttpGet("/api/[area]/[controller]/shared")]
    public virtual ApiListResponse<ApiRow> Shared()
    {
        var ut = AuthorizeShare();

        var nv = ListShare.ParseQuery(ut.Url);
        var pageIndex = GetRequest("pageIndex");
        var pageSize = GetRequest("pageSize");
        if (!pageIndex.IsNullOrEmpty()) nv["pageIndex"] = pageIndex;
        if (!pageSize.IsNullOrEmpty()) nv["pageSize"] = pageSize;

        var p = new Pager(nv)
        {
            RetrieveTotalCount = PageSetting.EnableTotalCount
        };
        return BuildList(p);
    }

    /// <summary>分享页的元数据。凭据同样只走 X-Share，登录用户才能打开的 /meta 不会挡住接收者</summary>
    /// <returns>只读页面元数据</returns>
    [AllowAnonymous]
    [DisplayName("Shared {type} meta")]
    [HttpGet("/api/[area]/[controller]/shared/meta")]
    public virtual ApiResponse<Object> SharedMeta()
    {
        AuthorizeShare();
        return Meta();
    }

    /// <summary>校验分享凭据、分享者权限和租户范围。菜单缺失时拒绝，避免匿名读到列表</summary>
    /// <returns>仍有效的分享令牌</returns>
    UserToken AuthorizeShare()
    {
        if (Request.Query.Keys.Any(e => e.EqualIgnoreCase("share", "token", "access_token", "authorization")))
            throw new XException(L.T("Do not put the share token in the URL."));

        var token = Request.Headers["X-Share"].ToString();
        if (token.IsNullOrEmpty()) throw new XException(L.T("Share token is required."));

        var ut = UserToken.Valid(token, UserHost);
        if (!ListShare.IsShareToken(ut))
            throw new XException(L.T("Share token is required."));

        var cs = GetControllerAction();
        if (!ListShare.Matches(ut.Url, cs[0], cs[1]))
            throw new XException(L.T("This share link is limited to another page."));

        var owner = ut.User;
        var menu = ManageProvider.Menu?.FindByFullName(GetType().FullName);
        if (menu == null || owner == null || !owner.Has(menu, PermissionFlags.Detail))
            throw new XException(L.T("User [{0}] has no access to [{1}].", owner, menu));

        HttpContext.Items["userId"] = owner.Id;
        HttpContext.Items["CurrentUser"] = owner;
        ApplyShareTenant(owner, ut.Url);
        return ut;
    }

    /// <summary>按分享范围还原分享者的租户。接收者自己的租户不能代替分享范围</summary>
    /// <param name="owner">分享者</param>
    /// <param name="scopeUrl">令牌上的范围</param>
    void ApplyShareTenant(IUser owner, String scopeUrl)
    {
        if (!CubeSetting.Current.EnableTenant || owner == null) return;

        // 范围里没有租户就不能猜：成员关系的第一条和接收方当前租户都可能不是被分享的那一份。
        if (!ListShare.TryReadTenant(scopeUrl, out var tenantId))
            throw new XException(L.T("This share link has no tenant scope."));

        if (owner is not IManageUser manageUser || !TenantAccessPolicy.IsMember(tenantId, manageUser))
            throw new XException(L.T("User [{0}] has no access to [{1}].", owner, tenantId));

        HttpContext.SetTenant(tenantId);
    }

    /// <summary>查看单行数据。主键在路径中</summary>
    /// <param name="id">主键</param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("View {type}")]
    [HttpGet("/api/[area]/[controller]/{id}")]
    public virtual ApiResponse<ApiRow> Detail(String id)
    {
        if (id.IsNullOrEmpty()) throw new XException("Missing primary key.");
        var entity = FindData(id);
        if (entity == null || (entity as IEntity).IsNullKey) throw new XException("The requested data [{0}] does not exist.", id);

        // 验证数据权限
        Valid(entity, DataObjectMethodType.Select, false);

        //return entity.ToOkApiResponse();
        return new ApiResponse<ApiRow> { Data = OnProject(entity, OnGetOutputFields(ViewKinds.Detail, entity)) };
    }
    #endregion

    #region 列表字段和表单字段
    /// <summary>是否启用主时间字段区间查询。默认启用，特殊页面或测试可重写关闭</summary>
    protected virtual Boolean EnableTimeRange => true;

    /// <summary>是否树形列表。树形实体的子类重写为 true，前端据此把扁平列表组装成父子层级</summary>
    protected virtual Boolean EnableTree => false;

    /// <summary>获取页面元数据。视图自描述，list/form/add/detail/search 各自输出完整字段数组</summary>
    /// <remarks>
    /// 默认要求登录（不需要具体权限位）。公开页面需要匿名获取元数据时，在子类重写本方法并标注 <see cref="AllowAnonymousAttribute"/>。
    /// </remarks>
    /// <returns></returns>
    [EntityAuthorize]
    [HttpGet("/api/[area]/[controller]/meta")]
    public virtual ApiResponse<Object> Meta()
    {
        // 开发模式与系统管理员标志：驱动前端高级菜单显示备份/还原/清空数据表等开发功能（对齐 MVC Develop 条件）
        var user = CurrentUser as IUser ?? ManageProvider.User;
        var setting = new
        {
            PageSetting.NavView,
            PageSetting.EnableNavbar,
            PageSetting.EnableToolbar,
            PageSetting.EnableAdd,
            PageSetting.EnableSelect,
            PageSetting.EnableFooter,
            PageSetting.IsReadOnly,
            PageSetting.EnableTableDoubleClick,
            PageSetting.OrderByKey,
            PageSetting.DoubleDelete,
            // 树形实体：前端据此把扁平列表组装成父子层级并以树形表格渲染
            tree = EnableTree,
            // 开发模式（SysConfig.Develop），开发功能仅开发模式可用
            develop = SysConfig.Current.Develop,
            // 当前用户是否系统管理员。开发功能仅系统管理员可用
            isSystem = user?.Roles.Any(e => e.IsSystem) == true,
            // 当前页面菜单与动作所需权限位。有效权限由前端结合用户信息计算，避免写入可缓存的 meta
            menuId = Menu?.Id,
            requiredPermissions = new
            {
                add = (Int32)PermissionFlags.Insert,
                update = (Int32)PermissionFlags.Update,
                delete = (Int32)PermissionFlags.Delete,
            },
        };

        // 列表字段直接平铺下发；显隐与顺序由前端 localStorage 保存
        var list = DataField.Localize(OnGetFields(ViewKinds.List, null));
        // 配置星尘地址时自动为 TraceId 生成追踪链接
        PageMetaBuilder.ApplyTraceUrl(list, CubeSetting.Current.StarWeb);

        // 密码等敏感字段只在新增/编辑表单出现（编辑时留空表示不修改），列表/详情/搜索一律不下发
        Func<DataField, Boolean> hideSecret = e => e.IsWriteOnly;
        var listDic = PageMetaBuilder.BuildFields(list, hideSecret);
        // 新增、编辑分别按各自字段配置计算 required，控制器可以为两种操作指定不同要求。
        var formDic = PageMetaBuilder.BuildFields(DataField.Localize(OnGetFields(ViewKinds.EditForm, null)), form: true);
        var addDic = PageMetaBuilder.BuildFields(DataField.Localize(OnGetFields(ViewKinds.AddForm, null)), form: true);
        var detailDic = PageMetaBuilder.BuildFields(DataField.Localize(OnGetFields(ViewKinds.Detail, null)), hideSecret);
        var searchDic = PageMetaBuilder.BuildSearch(DataField.Localize(OnGetFields(ViewKinds.Search, null)), EnableTimeRange ? Factory : null, hideSecret);

        var data = new Dictionary<String, Object>
        {
            ["entity"] = PageMetaBuilder.BuildEntity(Factory.EntityType, Factory),
            ["setting"] = setting,
            ["list"] = listDic,
            ["form"] = formDic,
            ["search"] = searchDic,
        };

        // add/detail 与 form 完全一致时省略，消费端回退 form
        if (!PageMetaBuilder.SameFields(formDic, addDic)) data["add"] = addDic;
        if (!PageMetaBuilder.SameFields(formDic, detailDic)) data["detail"] = detailDic;

        // 工具栏自定义按钮。内置按钮由 setting 控制，这里只下发后端声明的按钮
        if (PageSetting.EnableToolbar)
        {
            var toolbar = OnGetToolbar();
            if (toolbar != null && toolbar.Count > 0)
                data["toolbar"] = toolbar.Select(e => e.ToDictionary()).ToList();
        }

        // 预留的页面 UI 扩展键。核心不解释内容，原样下发给前端 preset / 渲染器消费
        var ui = OnGetPageUi();
        if (ui != null && ui.Count > 0) data["ui"] = ui;

        // 页面可视化区声明：图表与数字卡片。只下发布局与取数地址，数据由各自接口按需提供
        var visual = GetVisualItems();
        var cards = GetCardItems();
        if (cards != null && cards.Count > 0)
        {
            visual ??= new Dictionary<String, Object>();
            visual["cards"] = cards;
        }
        var charts = GetChartItems();
        if (charts != null && charts.Count > 0)
        {
            visual ??= new Dictionary<String, Object>();
            visual["charts"] = charts;
        }
        if (visual != null)
        {
            foreach (var item in visual) data[item.Key] = item.Value;
        }

        if (CheckNotModified(data)) return null;

        return new ApiResponse<Object>
        {
            Data = data,
            TraceId = DefaultSpan.Current?.TraceId,
        };
    }
    #endregion

    #region 工具栏按钮
    private static ToolbarCollection _Toolbar;
    /// <summary>工具栏按钮。与字段集合同层，静态声明；区域统一配置建议重写 <see cref="OnBuildToolbar"/></summary>
    protected static ToolbarCollection Toolbar => _Toolbar ??= new ToolbarCollection();

    /// <summary>获取当前页面的工具栏自定义按钮。克隆配置、合并动作特性、按权限过滤</summary>
    /// <remarks>
    /// 内置按钮（添加/导入/导出/批量删除/刷新）由 <see cref="PageSetting"/> 控制，这里只处理自定义按钮。
    /// 区域/项目级统一追加时重写 <see cref="OnBuildToolbar"/>，在权限过滤前加入按钮。
    /// </remarks>
    /// <returns></returns>
    protected virtual IList<ToolbarItem> OnGetToolbar()
    {
        var user = CurrentUser as IUser ?? ManageProvider.User as IUser;
        return ToolbarBuilder.Build(Toolbar, GetType(), OnBuildToolbar, user, Menu);
    }

    /// <summary>追加工具栏按钮。请求期执行，不依赖静态构造顺序；在权限过滤前调用</summary>
    /// <param name="toolbar">按钮集合</param>
    protected virtual void OnBuildToolbar(ToolbarCollection toolbar) { }

    /// <summary>获取页面 UI 扩展。预留键，核心不解释，原样下发给前端</summary>
    /// <returns>UI 扩展字典；无扩展时返回 null</returns>
    protected virtual IDictionary<String, Object> OnGetPageUi() => null;
    #endregion

    #region 列配置
    /// <summary>应用当前用户的列配置（Parameter 表 Page-React 分类）。重排列顺序、标记隐藏字段 Visible=false</summary>
    /// <param name="list">列表字段集合（就地修改）</param>
    protected virtual void ApplyColumnConfig(List<DataField> list)
    {
        // 页面路径：优先当前菜单 URL（如 /Cube/App）；菜单不可用时从路由推导（/api/Cube/App/meta → /Cube/App）
        var page = Menu?.Url;
        if (page.IsNullOrEmpty())
        {
            var area = RouteData.Values["area"] + "";
            var controller = RouteData.Values["controller"] + "";
            page = area.IsNullOrEmpty() ? $"/{controller}" : $"/{area}/{controller}";
        }
        if (page.IsNullOrEmpty() || CurrentUser == null || list == null || list.Count == 0) return;

        var cfg = LoadColumnConfig("Page-React", page, CurrentUser.Id);
        if (cfg == null || cfg.Count == 0) return;

        // 列顺序：listOrder 字段名数组。未列出的字段保持原顺序排在后面（新增字段自动可见）
        if (cfg.TryGetValue("listOrder", out var orderObj) && orderObj is System.Collections.IList order)
        {
            var names = order.Cast<Object>().Select(e => e + "").ToList();
            var dic = new Dictionary<String, DataField>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in list) dic[f.Name] = f;

            var newList = new List<DataField>(list.Count);
            foreach (var name in names)
            {
                if (dic.TryGetValue(name, out var f))
                {
                    newList.Add(f);
                    dic.Remove(name);
                }
            }
            foreach (var f in list)
            {
                if (dic.ContainsKey(f.Name)) newList.Add(f);
            }

            list.Clear();
            list.AddRange(newList);
        }

        // 隐藏列：listHidden 字段名数组 → 从列表移除（前端列设置由 localStorage 维护）。
        // 注意不能仅标记 Visible=false——DataField 序列化只输出 visible=true，false 不发到前端无法区分
        if (cfg.TryGetValue("listHidden", out var hiddenObj) && hiddenObj is System.Collections.IList hidden)
        {
            var hs = new HashSet<String>(hidden.Cast<Object>().Select(e => e + ""), StringComparer.OrdinalIgnoreCase);
            list.RemoveAll(f => hs.Contains(f.Name));
        }
    }

    /// <summary>加载指定页面列配置。用户级优先，全局兜底</summary>
    /// <param name="category">配置分类，如 Page-React</param>
    /// <param name="page">页面路径，如 /Cube/Area</param>
    /// <param name="userId">当前用户编号</param>
    /// <returns>配置字典</returns>
    protected virtual IDictionary<String, Object> LoadColumnConfig(String category, String page, Int32 userId)
    {
        var p = Parameter.FindByUserIdAndCategoryAndName(userId, category, page)
            ?? Parameter.FindByUserIdAndCategoryAndName(0, category, page);
        if (p == null) return null;

        var value = !p.Value.IsNullOrEmpty() ? p.Value : p.LongValue;
        if (value.IsNullOrEmpty()) return null;

        return value.DecodeJson() as IDictionary<String, Object>;
    }
    #endregion

    #region 图表与指标卡片
    /// <summary>获取页面可视化声明。charts 为图表卡片，cards 为数字卡片；空数组表示不下发</summary>
    /// <remarks>声明只描述形态与取数地址，数据由 <see cref="OnGetChart"/> / <see cref="OnGetStats"/> 按需提供</remarks>
    /// <returns>extra（charts/cards）字典。键值会合并到 meta 顶层；缺省不出现</returns>
    protected virtual IDictionary<String, Object> GetVisualItems() => null;

    /// <summary>页面图表声明</summary>
    /// <returns>图表列表，空列表表示无图表</returns>
    protected virtual IList<ChartItem> GetChartItems() => [];

    /// <summary>页面数字卡片声明</summary>
    /// <returns>卡片列表，空列表表示无卡片</returns>
    protected virtual IList<CardItem> GetCardItems() => [];

    /// <summary>取请求查询参数，供图表按列表页同一口径查询</summary>
    /// <returns>参数字典</returns>
    protected virtual IDictionary<String, String> GetQueryParameters()
    {
        var dic = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in Request.Query)
        {
            dic[item.Key] = item.Value.ToString();
        }
        return dic;
    }

    /// <summary>获取单张图表的数据</summary>
    /// <param name="context">查询上下文（标识与请求参数）</param>
    /// <returns>可视化配置（ECharts option）；无数据返回 null</returns>
    [NonAction]
    protected virtual Object OnGetChart(ChartContext context) => null;

    /// <summary>获取一组数字卡片的数据</summary>
    /// <param name="context">查询上下文（标识与请求参数）</param>
    /// <returns>以卡片 key 为键的指标对象字典；无数据返回 null</returns>
    [NonAction]
    protected virtual Object OnGetStats(StatsContext context) => null;

    /// <summary>单张图表数据</summary>
    /// <param name="key">图表标识</param>
    /// <returns>可视化配置</returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("Chart {type}")]
    [HttpGet("/api/[area]/[controller]/chart/{key}")]
    public virtual Object Chart(String key)
    {
        var item = GetChartItems().FirstOrDefault(e => e.Key.EqualIgnoreCase(key));
        if (item == null) throw new XException("Chart [{0}] not found.", key);

        var context = new ChartContext(key, GetQueryParameters());
        return item.Builder?.Invoke(context) ?? OnGetChart(context);
    }

    /// <summary>一组数字卡片的数据</summary>
    /// <param name="key">卡片组标识（通常是 stats 的 group 名）</param>
    /// <returns>指标对象字典</returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("Stats {type}")]
    [HttpGet("/api/[area]/[controller]/stats/{key}")]
    public virtual Object Stats(String key)
    {
        var context = new StatsContext(key, GetQueryParameters());
        return OnGetStats(context);
    }

    /// <summary>兼容入口：按声明顺序返回全部图表数据。新前端按 key 逐张取</summary>
    /// <returns>可视化配置数组</returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("Charts {type}")]
    [HttpGet("/api/[area]/[controller]/charts")]
    public virtual Object[] Charts()
    {
        var items = GetChartItems();
        if (items.Count > 0)
        {
            var context = new ChartContext(null, GetQueryParameters());
            var list = new List<Object>();
            foreach (var item in items)
            {
                var ctx = new ChartContext(item.Key, context.Params);
                var chart = item.Builder?.Invoke(ctx) ?? OnGetChart(ctx);
                if (chart != null) list.Add(chart);
            }
            return [.. list];
        }

        var p = new Pager(WebHelper.Params)
        {
            RetrieveTotalCount = false,
            PageSize = 1000,
        };

        var data = SearchData(p);

        return OnGetCharts(data);
    }

    /// <summary>构建图表数据。子控制器重写此方法以返回ECharts配置</summary>
    /// <param name="data">搜索得到的数据列表</param>
    /// <returns>ECharts配置数组，每个元素包含 title/option 等属性。无图表时返回空数组</returns>
    [NonAction]
    protected virtual Object[] OnGetCharts(IEnumerable<TEntity> data) => [];
    #endregion

    #region 导出
    /// <summary>统一导出接口。根据 format 参数分发到不同格式的导出逻辑</summary>
    /// <param name="format">导出格式，支持 excel/csv/json/xml，默认 excel</param>
    /// <returns>文件流</returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("Export {type}")]
    [HttpGet("/api/[area]/[controller]/export")]
    public virtual IActionResult Export(String format = "excel")
    {
        if (format.IsNullOrEmpty()) format = "excel";

        return format.ToLower() switch
        {
            "excel" or "xlsx" => OnExportExcel(),
            "csv" => OnExportCsv(),
            "json" => OnExportJson(),
            "xml" => OnExportXml(),
            "zip" => OnExportZip(),
            _ => throw new ArgumentOutOfRangeException(nameof(format), L.T("Unsupported export format: {0}", format)),
        };
    }

    /// <summary>导出Excel</summary>
    /// <returns></returns>
    [NonAction]
    protected virtual IActionResult OnExportExcel()
    {
        // 准备需要输出的列（含计算/扩展字段），并合并实体扩展属性，对齐 MVC ExportExcel
        var fs = BuildExportFields(Factory.AllFields);
        var name = MakeExportFileName(".xlsx");
        var list = ExportData();
        var fields = GetExportFields(fs, list);

        var ms = new MemoryStream();
        WriteExcelToStream(fields, list, ms);
        ms.Position = 0;

        return new FileStreamResult(ms, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet") { FileDownloadName = name };
    }

    /// <summary>构建导出字段列表。过滤对象类型与XmlIgnore字段，并对调基本属性与扩展属性顺序</summary>
    /// <param name="source">字段来源，通常为 Factory.AllFields 或 Factory.Fields</param>
    /// <returns></returns>
    [NonAction]
    protected List<FieldItem> BuildExportFields(IEnumerable<FieldItem> source)
    {
        var fs = new List<FieldItem>();
        foreach (var fi in source)
        {
            // 只写字段（ItemType=password）不导出，避免密码哈希随文件外泄
            if (DataField.IsWriteOnlyField(fi)) continue;
            if (Type.GetTypeCode(fi.Type) == TypeCode.Object) continue;
            if (!fi.IsDataObjectField)
            {
                var pi = Factory.EntityType.GetProperty(fi.Name);
                if (pi != null && pi.GetCustomAttribute<XmlIgnoreAttribute>() != null) continue;
            }

            fs.Add(fi);
        }

        // 基本属性与扩展属性对调顺序
        for (var i = 0; i < fs.Count; i++)
        {
            var fi = fs[i];
            if (fi.OriField != null)
            {
                var k = fs.IndexOf(fi.OriField);
                if (k >= 0)
                {
                    fs[i] = fs[k];
                    fs[k] = fi;
                }
            }
        }

        return fs;
    }

    /// <summary>导出Zip。当前查询数据打包为 zip（.db 二进制数据 + .xml 表结构），支持异地恢复，可被 ImportZip 导回</summary>
    /// <returns></returns>
    [NonAction]
    protected virtual IActionResult OnExportZip()
    {
        var name = MakeExportFileName(".zip");
        var list = ExportData();

        var dic = new Dictionary<Type, IEnumerable<IEntity>>
        {
            { Factory.EntityType, list }
        };

        var p = GetCachePager();
        OnExportZip(dic, p);

        WriteLog(L.T("Export ZIP"), true, L.T("Start exporting [{0}].", dic.Keys.Join()));

        var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var item in dic)
            {
                var type = item.Key;
                // 导出数据
                {
                    var entry = zip.CreateEntry(type.FullName + ".db");
                    using var stream = entry.Open();
                    item.Value.Write(stream);
                }
                // 导出结构
                {
                    var factory = type.AsFactory();
                    if (factory != null)
                    {
                        var xml = DAL.Export([factory.Table.DataTable]);
                        var buf = xml.GetBytes();

                        var entry = zip.CreateEntry(type.FullName + ".xml");
                        using var stream = entry.Open();
                        stream.Write(buf, 0, buf.Length);
                    }
                }
            }
        }

        ms.Position = 0;

        return new FileStreamResult(ms, "application/zip") { FileDownloadName = name };
    }

    /// <summary>导出Zip时，可以添加其它数据集</summary>
    /// <param name="data">将要导出的数据集</param>
    /// <param name="page">分页参数，含请求参数</param>
    [NonAction]
    protected virtual void OnExportZip(IDictionary<Type, IEnumerable<IEntity>> data, Pager page) { }

    /// <summary>导出Csv</summary>
    /// <returns></returns>
    [NonAction]
    protected virtual IActionResult OnExportCsv()
    {
        var name = MakeExportFileName(".csv");
        var list = ExportData();

        // Csv 使用数据库字段（不含计算字段），并合并实体扩展属性，对齐 MVC ExportCsv
        var fields = GetExportFields(Factory.Fields, list);

        var ms = new MemoryStream();
        ExportCsvToStream(fields, list, ms);
        ms.Position = 0;

        return new FileStreamResult(ms, "text/csv") { FileDownloadName = name };
    }

    /// <summary>准备需要输出的列，包括IExtend扩展属性</summary>
    /// <param name="fs">字段列表</param>
    /// <param name="list">数据集。取首条数据判断是否实现 IExtend</param>
    /// <returns></returns>
    [NonAction]
    protected List<DataField> GetExportFields(IList<FieldItem> fs, IEnumerable<TEntity> list)
    {
        // 只写字段（ItemType=password）不导出，避免密码哈希随文件外泄
        var fields = fs.Where(e => !DataField.IsWriteOnlyField(e)).Select(e => new DataField(e)).ToList();
        foreach (var field in fields) field.Localize();

        if (list.FirstOrDefault() is IExtend ext)
        {
            foreach (var item in ext.Items)
            {
                if (!fields.Any(e => e.Name.EqualIgnoreCase(item.Key)))
                {
                    fields.Add(new DataField { Name = item.Key, Type = item.Value?.GetType(), });
                }
            }
        }

        return fields;
    }

    /// <summary>导出Json</summary>
    /// <returns></returns>
    [NonAction]
    protected virtual IActionResult OnExportJson()
    {
        var name = MakeExportFileName(".json");
        var list = ExportData().ToList();

        // 按字段集合投影，只写字段不参与，实体本身不被修改；导出保留字段原名
        var fields = GetExportFields(Factory.Fields, list);
        var rows = list.Select(e => OnProject(e, fields, false)).ToList();

        var json = rows.ToJson(true);
        return new FileContentResult(json.GetBytes(), "application/json") { FileDownloadName = name };
    }

    /// <summary>导出Xml</summary>
    /// <returns></returns>
    [NonAction]
    protected virtual IActionResult OnExportXml()
    {
        var name = MakeExportFileName(".xml");
        var list = ExportData().ToList();

        // 按字段集合投影，只写字段不参与；手工拼 Xml，避免把字典投影序列化成 Dictionary 节点
        var fields = GetExportFields(Factory.Fields, list);
        var typeName = Factory.EntityType.Name;
        var sb = Pool.StringBuilder.Get();
        sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        sb.Append("<ArrayOf").Append(typeName).Append('>');
        foreach (var entity in list)
        {
            var row = OnProject(entity, fields, false);
            sb.Append('<').Append(typeName).Append('>');
            foreach (var item in row)
            {
                var value = item.Value is DateTime dt ? dt.ToString("yyyy-MM-dd HH:mm:ss") : item.Value;
                sb.Append('<').Append(item.Key).Append('>');
                sb.Append(SecurityElement.Escape(value + ""));
                sb.Append("</").Append(item.Key).Append('>');
            }
            sb.Append("</").Append(typeName).Append('>');
        }
        sb.Append("</ArrayOf").Append(typeName).Append('>');

        // 实体列表转 Xml（对齐 MVC OnExportXml：IEntity.ToXml / IList.ToXml），此前误用 ToJson 输出 JSON
        var xml = sb.Return(true);
        return new FileContentResult(xml.GetBytes(), "application/xml") { FileDownloadName = name };
    }

    /// <summary>将数据写入CSV流</summary>
    /// <param name="fields">字段列表（含扩展属性）</param>
    /// <param name="data">数据</param>
    /// <param name="stream">目标流</param>
    [NonAction]
    protected void ExportCsvToStream(IList<DataField> fields, IEnumerable<TEntity> data, Stream stream)
    {
        using var writer = new StreamWriter(stream, System.Text.Encoding.UTF8, 1024, leaveOpen: true);

        // 表头：英文字段名（对齐 MVC CsvResult）
        var headers = fields.Select(f => f.Name).ToArray();
        writer.WriteLine(String.Join(",", headers.Select(h => $"\"{h}\"")));

        // 数据行：枚举导出数字（对齐 MVC CsvResult）；含逗号/引号/换行的字段用引号包裹
        foreach (var entity in data)
        {
            var values = fields.Select(f =>
            {
                var val = f.Type.IsEnum ? Convert.ToInt32(entity[f.Name]) : entity[f.Name];
                var s = val?.ToString() ?? "";
                // CSV 规范：含逗号/引号/换行的字段用引号包裹
                if (s.Contains(',') || s.Contains('"') || s.Contains('\n'))
                    s = $"\"{s.Replace("\"", "\"\"")}\"";
                return s;
            });
            writer.WriteLine(String.Join(",", values));
        }
    }

    /// <summary>将数据写入Excel流（xlsx 格式）</summary>
    /// <param name="fields">字段列表（含扩展属性）</param>
    /// <param name="data">数据</param>
    /// <param name="stream">目标流</param>
    [NonAction]
    protected void WriteExcelToStream(IList<DataField> fields, IEnumerable<TEntity> data, Stream stream)
    {
        using var excel = new ExcelWriter(stream);

        // 表头：优先显示名，其次描述，最后字段名（对齐 MVC ExcelResult）
        var headers = new List<String>();
        foreach (var fi in fields)
        {
            var name = fi.DisplayName;
            if (name.IsNullOrEmpty()) name = fi.Description;
            if (name.IsNullOrEmpty()) name = fi.Name;

            headers.Add(name);
        }
        excel.WriteHeader(null, headers);

        // 数据行：按字段取实体值，ExcelWriter 自动识别常见类型并避免长数字科学计数
        excel.WriteRows(null, data.Select(e => fields.Select(f => e[f.Name]).ToArray()));

        excel.Save();
    }

    /// <summary>生成导出文件名</summary>
    /// <param name="ext">扩展名，如 .xlsx</param>
    /// <returns></returns>
    [NonAction]
    protected virtual String MakeExportFileName(String ext)
    {
        var name = GetType().GetDisplayName();
        if (name.IsNullOrEmpty()) name = Factory.EntityType.GetDisplayName();
        if (name.IsNullOrEmpty()) name = Factory.Table.DataTable.DisplayName;
        if (name.IsNullOrEmpty()) name = GetType().Name.TrimSuffix("Controller");
        if (!ext.IsNullOrEmpty()) ext = ext.EnsureStart(".");

        return $"{name}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
    }
    #endregion

    #region 高级Action
    /// <summary>高级开发接口。开发模式下系统管理员可执行备份/还原/备份导出/清空数据表（对齐 MVC Develop）</summary>
    /// <param name="act">动作：Backup/BackupAndExport/Restore/Clear</param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException">非开发模式或非系统管理员时抛出</exception>
    [EntityAuthorize(PermissionFlags.Detail)]
    [DisplayName("Advanced development")]
    // 必须带模板：无模板的 [HttpGet] 与 Index 的 [HttpGet] 同挂类级路由，GET 请求会 AmbiguousMatchException；
    // 显式 "Develop" 模板对齐 MVC 版 /Controller/Develop?act= 形态（NC 版走约定路由不受影响）
    [HttpGet("Develop")]
    public virtual async Task<ActionResult> Develop(String act)
    {
        if (!SysConfig.Current.Develop) throw new InvalidOperationException(L.T("Only available in development mode."));

        var user = CurrentUser as IUser ?? ManageProvider.User;
        if (user == null || !user.Roles.Any(e => e.IsSystem)) throw new InvalidOperationException(L.T("Only available to system administrators."));

        return act switch
        {
            "Backup" => Backup(),
            "BackupAndExport" => await BackupAndExport(),
            "Restore" => Restore(),
            "Clear" => Clear(),
            _ => throw new NotSupportedException(L.T("Unsupported operation [{0}]", act)),
        };
    }

    /// <summary>清空数据表全部数据。仅无查询条件时允许，防止误删筛选后的数据</summary>
    /// <returns></returns>
    [NonAction]
    public virtual ActionResult Clear()
    {
        // 排除 act 参数后，若还有其它查询参数，禁止全表清空（对齐 MVC：page.Params.Count > 0 拒绝）
        if (WebHelper.Params.Keys.Any(e => !e.EqualIgnoreCase("act")))
            throw new InvalidOperationException(L.T("Query parameters are present; clearing the whole table is not allowed."));

        try
        {
            var count = Entity<TEntity>.Meta.Session.Truncate();

            WriteLog(L.T("Clear data"), true, L.T("Deleted {0} rows.", count));

            return Json(0, L.T("Deleted {0} rows.", count));
        }
        catch (Exception ex)
        {
            WriteLog(L.T("Clear data"), false, ex.GetMessage());

            throw;
        }
    }

    /// <summary>备份全表到服务器本地备份目录（NewLife.Setting.BackupPath）</summary>
    /// <returns></returns>
    [NonAction]
    public virtual ActionResult Backup()
    {
        try
        {
            var set = CubeSetting.Current;

            var fact = Factory;
            if (fact.Session.Count > set.MaxBackup)
                throw new XException("Data count [{0:n0}] exceeds the backup limit [{1:n0}]; backup is not allowed.", fact.Session.Count, set.MaxBackup);

            var dal = fact.Session.Dal;

            var name = GetType().Name.TrimSuffix("Controller");
            var fileName = $"{name}_{DateTime.Now:yyyyMMddHHmmss}.gz";
            var bak = NewLife.Setting.Current.BackupPath.CombinePath(fileName).GetBasePath();
            bak.EnsureDirectory(true);

            // 异步执行备份，阻塞等待一点时间，避免前端超时。
            var task = Task.Factory.StartNew(() =>
            {
                WriteLog(L.T("Backup"), true, L.T("Start backing up [{0}] to [{1}].", name, fileName));
                try
                {
                    var rs = 0;
                    var sw = Stopwatch.StartNew();
                    {
                        // 文件名只精确到秒，同一秒内二次备份会命中同一文件；用 Create 截断，避免残留旧内容导致 gz 损坏
                        using var fs = new FileStream(bak, FileMode.Create);
                        using var gs = new GZipStream(fs, CompressionLevel.SmallestSize, true);
                        rs = dal.Backup(fact.Table.DataTable, gs, default);
                        sw.Stop();
                    }

                    var fi = bak.AsFile();
                    WriteLog(L.T("Backup"), true, L.T("Backup [{0}] to [{1}] ({2:n0} rows, {3} bytes) succeeded. Elapsed: {4}", name, fileName, rs, fi.Length.ToGMK(), sw.Elapsed));
                    return rs;
                }
                catch (Exception ex)
                {
                    WriteLog(L.T("Backup"), false, L.T("Backup [{0}] failed! {1}", fileName, ex.GetMessage()));
                    return -1;
                }
            }, TaskCreationOptions.LongRunning);
            if (task.Wait(5_000))
                return Json(0, L.T("Backup [{0}] ({1:n0} rows) succeeded.", fileName, task.Result));
            else
                return Json(0, L.T("Backup [{0}] is running in the background...", fileName));
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);

            WriteLog(L.T("Backup"), false, ex.GetMessage());

            return Json(500, null, ex);
        }
    }

    /// <summary>备份全表并下载 gz 压缩文件</summary>
    /// <remarks>备份并下载</remarks>
    /// <returns></returns>
    [NonAction]
    public virtual async Task<ActionResult> BackupAndExport()
    {
        var set = CubeSetting.Current;

        var fact = Factory;
        if (fact.Session.Count > set.MaxBackup)
            throw new XException("Data count [{0:n0}] exceeds the backup limit [{1:n0}]; backup is not allowed.", fact.Session.Count, set.MaxBackup);

        var dal = fact.Session.Dal;

        var name = GetType().Name.TrimSuffix("Controller");
        var fileName = $"{name}_{DateTime.Now:yyyyMMddHHmmss}.gz";

        // 允许同步IO，便于刷数据Flush
        var ft = HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpBodyControlFeature>();
        if (ft != null) ft.AllowSynchronousIO = true;

        Response.ContentType = "application/gzip";
        Response.Headers.ContentDisposition = $"attachment; filename={fileName}";

        var ms = Response.Body;
        try
        {
            WriteLog(L.T("Backup export"), true, L.T("Start backup export [{0}].", name));

            var sw = Stopwatch.StartNew();
            await using var gs = new GZipStream(ms, CompressionLevel.SmallestSize, true);
            var count = dal.Backup(fact.Table.DataTable, gs, HttpContext.RequestAborted);
            sw.Stop();

            WriteLog(L.T("Backup export"), true, L.T("Backup [{0}] ({1:n0} rows) succeeded. Elapsed: {2}", name, count, sw.Elapsed));

            return new EmptyResult();
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);

            WriteLog(L.T("Backup export"), false, ex.GetMessage());

            return Json(500, null, ex);
        }
    }

    /// <summary>从服务器本地备份目录还原最新备份文件</summary>
    /// <returns></returns>
    [NonAction]
    public virtual ActionResult Restore()
    {
        try
        {
            var fact = Factory;
            var dal = fact.Session.Dal;

            var name = GetType().Name.TrimSuffix("Controller");
            var fileName = $"{name}_*.gz";

            var di = NewLife.Setting.Current.BackupPath.GetBasePath().AsDirectory();
            var fi = di?.GetFiles(fileName)?.OrderByDescending(e => e.Name).FirstOrDefault();
            if (fi == null || !fi.Exists) throw new XException("Backup file [{0}] not found.", fileName);

            // 异步执行恢复，阻塞等待一点时间，避免前端超时。
            var task = Task.Factory.StartNew(() =>
            {
                WriteLog(L.T("Restore"), true, L.T("Start restoring [{0}] to [{1}] ({2} bytes).", fileName, name, fi.Length.ToGMK()));
                try
                {
                    var sw = Stopwatch.StartNew();
                    var before = fact.FindCount();
                    using var fs = fi.OpenRead();
                    using var gs = new GZipStream(fs, CompressionMode.Decompress, true);
                    var read = dal.Restore(gs, fact.Table.DataTable, default);
                    var written = (Int32)(fact.FindCount() - before);
                    sw.Stop();

                    // dal.Restore 返回的是从备份包读取的行数，主键冲突时整批写入失败且异常被写入Actor吞掉，
                    // 必须核对实际写入行数，避免“提示还原成功但一行都没写回”的静默失败
                    if (read > 0 && written < read)
                    {
                        WriteLog(L.T("Restore"), false, L.T("Restore [{0}] wrote only {1:n0} of {2:n0} rows because the table already holds conflicting rows. Clear the table before restoring.", fileName, written, read));
                        return -1;
                    }

                    WriteLog(L.T("Restore"), true, L.T("Restore [{0}] ({1:n0} rows) succeeded.", fileName, written));
                    return written;
                }
                catch (Exception ex)
                {
                    WriteLog(L.T("Restore"), false, L.T("Restore [{0}] failed! {1}", fileName, ex.GetMessage()));
                    return -1;
                }
            }, TaskCreationOptions.LongRunning);

            if (task.Wait(5_000))
                return task.Result >= 0
                    ? Json(0, L.T("Restore [{0}] ({1:n0} rows) succeeded.", fileName, task.Result))
                    : Json(500, L.T("Restore [{0}] failed because the table already holds conflicting rows. Clear the table before restoring.", fileName));
            else
                return Json(0, L.T("Restore [{0}] is running in the background...", fileName));
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);

            WriteLog(L.T("Restore"), false, ex.GetMessage());

            return Json(500, null, ex);
        }
    }
    #endregion
}


