using System.ComponentModel;
using System.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Common;
using NewLife.Cube.Areas.Admin.Models;
using NewLife.Cube.Entity;
using NewLife.Cube.Extensions;
using NewLife.Cube.Models;
using System.Text;
using NewLife.Cube.Services;
using NewLife.Cube.ViewModels;
using NewLife.Reflection;
using NewLife.Remoting;
using NewLife.Web;
using XCode;
using XCode.Membership;
using static XCode.Membership.User;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>用户控制器</summary>
/// <remarks>实例化用户控制器</remarks>
/// <param name="verifyCode">验证码服务</param>
/// <param name="authEnhanced">增强认证服务</param>
/// <param name="passwordService"></param>
/// <param name="tenantContext">租户上下文</param>
[DataPermission(null, "Id={#userId}")]
[DisplayName("用户")]
[Description("系统基于角色授权，每个角色对不同的功能模块具备添删改查以及自定义权限等多种权限设定。")]
[AdminArea]
[Menu(100, true, Icon = "User", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class UserController(VerifyCodeService verifyCode, AuthEnhancedService authEnhanced, PasswordService passwordService, ITenantContext tenantContext) : EntityController<User, UserModel>
{
    /// <summary>初始化用户列表、新增、编辑及详情的字段配置</summary>
    static UserController()
    {
        ListFields.RemoveField("Avatar", "RoleIds", "Online", "Age", "Birthday", "LastLoginIP", "RegisterIP", "RegisterTime");
        ListFields.RemoveField("Phone", "Code", "Question", "Answer", "MailVerified", "MobileVerified");
        ListFields.RemoveField("Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6");
        ListFields.RemoveUpdateField();
        ListFields.RemoveField("Remark");

        {
            // 头像列。复刻 MVC 版：AddListField 虚拟字段 + GetValue 按行计算头像地址，纯 C# 控制，前端通用 image 渲染
            // 始终显示头像列：无本地头像文件时由 /Cube/Avatar 端点兜底生成 SVG 文字头像（端点内部处理 本地文件→远程懒加载→SVG 生成）
            var df = ListFields.AddListField("AvatarImage", null, "Id");
            df.DisplayName = "Avatar";
            df.ItemType = "image";
            df.GetValue = entity =>
            {
                var user = (entity as User)!;
                var av = user.Avatar;
                // 已是完整 URL（http/https 或绝对路径）直接透传，保留远程头像
                if (!av.IsNullOrEmpty() && av.StartsWithIgnoreCase("http://", "https://", "/")) return av;
                // 其余情况（空、裸文件名）统一指向头像端点，由端点兜底返回本地文件或生成的 SVG 文字头像
                return $"/Cube/Avatar?id={user.Id}";
            };
        }
        {
            // 名称列优先显示昵称，昵称为空时回退用户名。前端通用按 ValueField 渲染
            var df = ListFields.GetField("Name");
            df.ValueField = "DisplayName";
        }

        // 列宽收口：用户字段多，区间列会按内容自适应，邮箱/角色组等长文本会顶到上限把表格撑满、挤压短列。
        // 这里给每列定一个内容上下限（MinWidth/MaxWidth，像素），列宽严格落在区间内随内容撑开
        SetColumnWidth("AvatarImage", 64, 64);
        SetColumnWidth("Name", 100, 160);
        SetColumnWidth("DisplayName", 100, 160);
        SetColumnWidth("Sex", 64, 80);
        SetColumnWidth("Mail", 140, 200);
        SetColumnWidth("Mobile", 110, 140);
        SetColumnWidth("AreaName", 110, 180);
        SetColumnWidth("RoleName", 90, 140);
        SetColumnWidth("RoleNames", 120, 200);
        SetColumnWidth("DepartmentName", 100, 160);
        SetColumnWidth("Enable", 72, 88);
        SetColumnWidth("Logins", 80, 100);
        SetColumnWidth("LastLogin", 150, 170);
        SetColumnWidth("OnlineTime", 90, 120);

        SearchFields.RemoveField("MailVerified", "MobileVerified");

        // 登录统计与注册来源由登录流程和维护任务写入，不能作为新增/编辑表单项要求用户填写，
        // 否则非空约束会让“只填名称和性别”的正常建档卡在客户端校验。
        foreach (var fields in new[] { AddFormFields, EditFormFields })
        {
            fields.RemoveField("Logins", "LastLogin", "LastLoginIP", "RegisterIP", "RegisterTime", "OnlineTime", "Online");
        }

        {
            // 角色搜索：下拉多选。角色未以值集声明（无 LovCode），改用角色缓存作为数据源；
            // ItemType=multipleSelect 触发 DataField 下发 multiple=true，前端 LovSelect 渲染为多选下拉，多选值经逗号串 roleId=1,2 提交
            var df = SearchFields.GetField("RoleId");
            df.DataSource = _ => Role.FindAllWithCache()
                .Where(e => e.Enable)
                .OrderByDescending(e => e.Sort)
                .ToDictionary(e => e.Id, e => e.Name);
            df.ItemType = "multipleSelect";
        }

        {
            // 部门搜索：下拉多选。部门缓存作为数据源（对齐 MVC _SelectDepartment 部门选择）
            var df = SearchFields.GetField("DepartmentId");
            df.DataSource = _ => Department.FindAllWithCache().ToDictionary(e => e.Id, e => e.Name);
            df.ItemType = "multipleSelect";
        }

        {
            // 地区搜索：省市区级联选择器（3级：省/市/区）。AreaId 无数据库索引不在默认搜索字段，显式添加；
            // ItemType=area3 触发前端级联渲染，提交 areaId 由 Search 自动向下展开（省→市+区，市→区）
            SearchFields.AddField("AreaId");
            var df = SearchFields.GetField("AreaId");
            df.ItemType = "area3";
        }

        {
            // 新增表单地区字段：省市区级联选择器（4级：省/市/区/乡镇街道，对齐 MVC _Area4）。
            // 实体 Map 虚拟字段 AreaName（String/readOnly）只用于展示名，表单应直接绑定 AreaId（Int32）提交编号；
            // 移除 AreaName，重新添加 AreaId 并配 ItemType=area4 触发前端级联渲染
            AddFormFields.RemoveField("AreaName");
            AddFormFields.AddField("AreaId");
            var df = AddFormFields.GetField("AreaId");
            df.ItemType = "area4";
        }

        {
            // 编辑表单地区字段：省市区级联选择器（4级：省/市/区/乡镇街道，对齐 MVC _Area4）
            EditFormFields.RemoveField("AreaName");
            EditFormFields.AddField("AreaId");
            var df = EditFormFields.GetField("AreaId");
            df.ItemType = "area4";
        }

        // 年龄、地区及拓展字段均为选填资料；数值列的数据库非空约束不代表用户必须录入。
        // 新增与编辑统一显式设置 Required，保留原实体 Nullable 和保存校验规则。
        foreach (var fields in new[] { AddFormFields, EditFormFields })
        {
            foreach (var name in new[] { "Age", "AreaId", "Ex1", "Ex2", "Ex3" })
            {
                if (fields.GetField(name) is { } field) field.Required = false;
            }
        }

        {
            // 生日只有年月日，ItemType=date 让前端用纯日期选择器并按 yyyy-MM-dd 显示与提交
            foreach (var df in new[] { AddFormFields.GetField("Birthday"), EditFormFields.GetField("Birthday"), DetailFields.GetField("Birthday") })
            {
                if (df != null) df.ItemType = "date";
            }
        }

        {
            // 密码只写不读：新增表单保留以设置初始密码，编辑表单移除，改由修改密码/重置密码接口处理
            EditFormFields.RemoveField("Password");
        }

        // API 版不再输出 MVC 时代的四个快捷导航列（各皮肤统一走用户详情页的关联 Tab，契约见 OnGetPageUi）
        ListFields.RemoveField("Link", "Token", "Log", "OAuthLog");

        {
            // 主要角色 RoleName 通过 Map 指向 RoleId：显式数据源让前端在该字段位置渲染下拉并提交 RoleId。
            // 启用角色排前，历史已停用但仍被用户占用的角色也保留，避免编辑时角色显示为空
            var df = AddFormFields.GetField("RoleName");
            if (df != null) df.DataSource = _ => Role.FindAllWithCache().OrderByDescending(e => e.Enable).ThenByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }

        {
            var df = AddFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            AddFormFields.RemoveField("RoleNames");
        }
        //{
        //    var df = AddFormFields.GetField("RegisterTime");
        //    df.DataVisible = (e, f) => f.Name != "RegisterTime";
        //}

        {
            // 主要角色 RoleName 通过 Map 指向 RoleId：显式数据源让前端在该字段位置渲染下拉并提交 RoleId
            var df = EditFormFields.GetField("RoleName");
            if (df != null) df.DataSource = _ => Role.FindAllWithCache().OrderByDescending(e => e.Enable).ThenByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
        }

        {
            var df = EditFormFields.AddDataField("RoleIds", "RoleNames");
            df.DataSource = entity => Role.FindAllWithCache().OrderByDescending(e => e.Sort).ToDictionary(e => e.Id, e => e.Name);
            EditFormFields.RemoveField("RoleNames");
        }

        {
            AddFormFields.GroupVisible = (entity, group) => (entity as User).Id == 0 && group != "Extended" && group != L.T("Extended");
        }
    }

    /// <summary>已重载。</summary>
    /// <param name="filterContext"></param>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        // 用户表数据量大时基类会关闭 OrderByKey；主键降序是高效路径，显式恢复以对齐 MVC 列表
        PageSetting.OrderByKey = true;

        base.OnActionExecuting(filterContext);
    }

    /// <summary>
    /// 页面指标卡片声明。用户页顶部四个数字卡，点击打开对应图表。
    /// 「用户增长」「活跃用户」各自带一张图表，点卡片即看明细曲线，不占用列表空间。
    /// </summary>
    /// <returns>卡片列表</returns>
    protected override IList<CardItem> GetCardItems() =>
    [
        new() { Key = "total", Title = L.T("Total users"), Icon = "user", Color = "#409EFF", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 120 },
        new() { Key = "online", Title = L.T("Online users"), Icon = "connection", Color = "#67C23A", Url = "stats/overview", Link = "/Admin/UserOnline", Layout = new() { Span = 6 }, Refresh = 60 },
        new() { Key = "news", Title = L.T("New users today"), Icon = "user-filled", Color = "#E6A23C", Url = "stats/overview", Chart = "news", Layout = new() { Span = 6 }, Refresh = 300 },
        new() { Key = "actives", Title = L.T("Active users today"), Icon = "histogram", Color = "#909399", Url = "stats/overview", Chart = "actives", Layout = new() { Span = 6 }, Refresh = 120 },
    ];

    /// <summary>
    /// 页面图表声明。用户页以「增长与活跃」为核心，全部走图表按钮弹窗，不在列表上方常驻。
    /// 按 group 分成两个按钮：增长与活跃（登录/新增/活跃趋势）、结构分布（角色/月度增长）。
    /// </summary>
    /// <returns>图表列表</returns>
    protected override IList<ChartItem> GetChartItems() =>
    [
        new() { Key = "logins", Title = L.T("Login trend (30 days)"), Mode = ChartModes.Dialog, Group = L.T("Growth & activity"), Builder = ctx => OnGetChart(ctx) },
        new() { Key = "roles", Title = L.T("Users by role"), Mode = ChartModes.Dialog, Group = L.T("Structure"), Builder = ctx => OnGetChart(ctx) },
        new() { Key = "growth", Title = L.T("User growth by month"), Mode = ChartModes.Dialog, Group = L.T("Structure"), Builder = ctx => OnGetChart(ctx) },
        new() { Key = "news", Title = L.T("New users trend"), Mode = ChartModes.Dialog, Group = L.T("Growth & activity"), Builder = ctx => OnGetChart(ctx) },
        new() { Key = "actives", Title = L.T("Active users trend"), Mode = ChartModes.Dialog, Group = L.T("Growth & activity"), Builder = ctx => OnGetChart(ctx) },
    ];

    /// <summary>一组数字卡片的数据</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>指标字典</returns>
    protected override Object OnGetStats(StatsContext context)
    {
        var today = DateTime.Today;
        var stat = UserStat.FindByDate(today) ?? new UserStat();

        return new Dictionary<String, Object>
        {
            ["total"] = new { value = XCode.Membership.User.Meta.Count.ToString("n0") },
            ["online"] = new { value = UserOnline.Meta.Count.ToString("n0") },
            ["news"] = new { value = stat.News.ToString("n0"), changeType = stat.News > 0 ? "up" : "warning" },
            ["actives"] = new { value = stat.Actives.ToString("n0"), changeType = stat.Actives > 0 ? "up" : "warning" },
        };
    }

    /// <summary>单张图表的数据。登录趋势取近 30 天统计；角色分布与月度增长取用户表聚合</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>ECharts option；无数据返回 null</returns>
    protected override Object OnGetChart(ChartContext context)
    {
        switch (context.Key?.ToLowerInvariant())
        {
            case "roles":
                {
                    var users = XCode.Membership.User.FindAll(null, new Pager { RetrieveTotalCount = false, PageSize = 100000 }).ToList();
                    if (users.Count == 0) return null;

                    var roles = Role.FindAllWithCache().ToDictionary(e => e.Id, e => e.Name);
                    var groups = users
                        .GroupBy(e => roles.TryGetValue(e.RoleId, out var n) ? n : L.T("Unknown"))
                        .Select(g => new { name = g.Key, value = g.Count() })
                        .OrderByDescending(e => e.value).ToList();

                    return new
                    {
                        tooltip = new { trigger = "item" },
                        legend = new { bottom = "5%", left = "center", type = "scroll" },
                        series = new Object[] { new { type = "pie", radius = new[] { "42%", "68%" }, data = groups } },
                    };
                }
            case "growth":
                {
                    var users = XCode.Membership.User.FindAll(null, new Pager { RetrieveTotalCount = false, PageSize = 100000 }).ToList();
                    var groups = users
                        .Where(e => e.RegisterTime.Year > 2000)
                        .GroupBy(e => new DateTime(e.RegisterTime.Year, e.RegisterTime.Month, 1))
                        .OrderBy(e => e.Key)
                        .TakeLast(12)
                        .Select(e => new { month = e.Key.ToString("yyyy-MM"), label = e.Key.ToString("yyyy-MM"), count = e.Count() })
                        .ToList();
                    if (groups.Count == 0) return null;

                    // 声明里指定 antv 时给 G2Plot 配置，供看板等复用方直接换渲染器
                    if (String.Equals(context["renderer"], "antv", StringComparison.OrdinalIgnoreCase))
                    {
                        return new
                        {
                            type = "Column",
                            options = new
                            {
                                data = groups,
                                xField = "label",
                                yField = "count",
                                columnWidthRatio = 0.6,
                                // 12 个月份足够稀疏，标签直立显示；不画图例也不必逐柱标注数值
                                label = new { position = "top", style = new { fontSize = 11 } },
                                xAxis = new { title = new { text = L.T("Month") }, label = new { autoRotate = false } },
                                yAxis = new { title = new { text = L.T("Users") } },
                                legend = false,
                            },
                        };
                    }

                    return new
                    {
                        tooltip = new { trigger = "axis" },
                        grid = new { left = "3%", right = "4%", bottom = "3%", containLabel = true },
                        xAxis = new { type = "category", data = groups.Select(e => e.month).ToArray() },
                        yAxis = new { type = "value", name = L.T("Users") },
                        series = new Object[] { new { name = L.T("New users"), type = "bar", barMaxWidth = 36, data = groups.Select(e => e.count).ToArray() } },
                    };
                }
            case "news":
                return BuildUserTrend(static e => e.News);
            case "actives":
                return BuildUserTrend(static e => e.Actives);
            default:
                return BuildLoginTrend();
        }
    }

    /// <summary>单指标近 30 天趋势。卡片点开的明细图，只保留一条曲线，避免与主趋势图重复</summary>
    /// <param name="selector">从每日统计里取指标值</param>
    /// <returns>ECharts option；无数据返回 null</returns>
    private static Object BuildUserTrend(Func<UserStat, Int32> selector)
    {
        var start = DateTime.Today.AddDays(-30);
        var list = UserStat.SearchByDate(start, DateTime.Today, null, new Pager { RetrieveTotalCount = false, PageSize = 1000 })
            .OrderBy(e => e.Date).ToList();
        if (list.Count == 0) return null;

        return new
        {
            tooltip = new { trigger = "axis" },
            grid = new { left = "3%", right = "4%", top = 24, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = list.Select(e => e.Date.ToString("MM-dd")).ToArray(), boundaryGap = false },
            yAxis = new { type = "value", minInterval = 1, splitLine = new { lineStyle = new { type = "dashed", opacity = 0.4 } } },
            series = new Object[]
            {
                new { type = "line", smooth = true, symbolSize = 4, areaStyle = new { opacity = 0.18 }, data = list.Select(selector).ToArray() },
            },
        };
    }

    private static Object BuildLoginTrend()
    {
        var start = DateTime.Today.AddDays(-30);
        var list = UserStat.SearchByDate(start, DateTime.Today, null, new Pager { RetrieveTotalCount = false, PageSize = 1000 })
            .OrderBy(e => e.Date).ToList();
        if (list.Count == 0) return null;

        // 30 天趋势只用细网格线，主网格线会让曲线看起来被切割
        return new
        {
            tooltip = new { trigger = "axis" },
            legend = new { type = "scroll", top = 0 },
            grid = new { left = "3%", right = "4%", top = 36, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = list.Select(e => e.Date.ToString("MM-dd")).ToArray(), boundaryGap = false },
            yAxis = new Object[]
            {
                new { type = "value", name = L.T("Users"), splitLine = new { lineStyle = new { type = "dashed", opacity = 0.4 } } },
                new { type = "value", name = L.T("Total"), position = "right", splitLine = new { show = false } },
            },
            series = new Object[]
            {
                new { name = L.T("Sign-ins"), type = "line", smooth = true, data = list.Select(e => e.Logins).ToArray() },
                new { name = L.T("New users"), type = "line", smooth = true, data = list.Select(e => e.News).ToArray() },
                new { name = L.T("Active"), type = "line", smooth = true, data = list.Select(e => e.Actives).ToArray() },
                new { name = L.T("Total"), type = "line", smooth = true, yAxisIndex = 1, data = list.Select(e => e.Total).ToArray() },
            },
        };
    }

    /// <summary>页面 UI 扩展。向各皮肤下发用户卡片契约，前端据此渲染该用户的关联维度 Tab</summary>
    /// <returns></returns>
    protected override IDictionary<String, Object> OnGetPageUi()
    {
        var relations = new List<Object>
        {
            new
            {
                key = "binds",
                title = L.T("Third-party authorization"),
                icon = "link",
                entity = "Admin/UserConnect",
                query = new Dictionary<String, String> { ["userId"] = "{id}" },
                sort = "Id",
                desc = true,
                columns = new[] { "Provider", "NickName", "OpenId", "UnionId", "Enable", "UpdateTime" },
                mask = new[] { "OpenId", "UnionId" },
            },
            new
            {
                key = "tokens",
                title = L.T("Tokens"),
                icon = "key",
                entity = "Admin/UserToken",
                query = new Dictionary<String, String> { ["userId"] = "{id}" },
                sort = "Id",
                desc = true,
                columns = new[] { "Token", "Url", "Expire", "Enable", "LastTime", "LastIP" },
                mask = new[] { "Token" },
            },
            new
            {
                key = "sessions",
                title = L.T("Online sessions"),
                icon = "laptop",
                entity = "Admin/UserOnline",
                query = new Dictionary<String, String> { ["userId"] = "{id}" },
                sort = "UpdateTime",
                desc = true,
                columns = new[] { "Platform", "OS", "Brower", "Device", "Address", "OnlineTime", "UpdateTime" },
            },
            new
            {
                key = "logs",
                title = L.T("Logs"),
                icon = "file-text",
                entity = "Admin/Log",
                query = new Dictionary<String, String> { ["userId"] = "{id}" },
                sort = "Id",
                desc = true,
                columns = new[] { "Category", "Action", "Remark", "CreateTime" },
            },
            new
            {
                key = "oauth",
                title = L.T("OAuth log"),
                icon = "history",
                entity = "Admin/OAuthLog",
                query = new Dictionary<String, String> { ["userId"] = "{id}" },
                sort = "Id",
                desc = true,
                columns = new[] { "Provider", "Action", "Success", "CreateTime" },
            },
            new
            {
                key = "notices",
                title = L.T("Notification records"),
                icon = "bell",
                entity = "Admin/NotificationRecord",
                query = new Dictionary<String, String> { ["userId"] = "{id}", ["channel"] = "InApp" },
                sort = "Id",
                desc = true,
                columns = new[] { "Channel", "Title", "Success", "Read", "CreateTime" },
            },
        };

        // 多租户部署才下发租户成员维度，单租户下不显示空 Tab
        if (CubeSetting.Current.EnableTenant)
        {
            relations.Add(new
            {
                key = "tenants",
                title = L.T("Tenant members"),
                icon = "team",
                entity = "Admin/TenantUser",
                query = new Dictionary<String, String> { ["userId"] = "{id}" },
                sort = "Id",
                desc = true,
                columns = new[] { "TenantId", "RoleId", "Enable", "CreateTime" },
            });
        }

        return new Dictionary<String, Object>
        {
            ["userCard"] = new
            {
                avatarField = "Avatar",
                titleField = "DisplayName",
                subtitleField = "Name",
                relations,
            },
        };
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<User> Search(Pager p)
    {
        var id = p["id"].ToInt(-1);
        if (id > 0)
        {
            var list = new List<User>();
            var entity = FindById(id);
            if (entity != null)
            {
                // 用索引器清空密码不会标记脏字段；不能写成 Password=null，否则后续 Update 会把空密码写回数据库
                entity["Password"] = null;
                list.Add(entity);
            }
            return list;
        }

        //var roleId = p["roleId"].ToInt(-1);
        // 角色搜索多选提交 roleId=1,2（前端字段名 camelCase），兼容 roleIds 复数参数与旧字段名 roleID
        var roleIds = p["roleIds"].SplitAsInt();
        if (roleIds.Length == 0) roleIds = p["roleId"].SplitAsInt();
        if (roleIds.Length == 0) roleIds = p["roleID"].SplitAsInt();
        //var departmentId = p["departmentId"].ToInt(-1);
        var departmentIds = p["departmentId"].SplitAsInt();
        var areaIds = p["areaId"].SplitAsInt("/");
        var enable = p["enable"]?.ToBoolean();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        var key = p["q"];

        //p.RetrieveState = true;

        //return XCode.Membership.User.Search(roleId, departmentId, enable, start, end, key, p);

        //var exp = new WhereExpression();
        //if (roleId >= 0) exp &= _.RoleId == roleId | _.RoleIds.Contains("," + roleId + ",");
        //if (roleIds != null && roleIds.Length > 0) exp &= _.RoleId.In(roleIds) | _.RoleIds.Contains("," + roleIds.Join(",") + ",");
        //if (departmentId >= 0) exp &= _.DepartmentId == departmentId;
        //if (departmentIds != null && departmentIds.Length > 0) exp &= _.DepartmentId.In(departmentIds);
        //if (enable != null) exp &= _.Enable == enable.Value;
        //exp &= _.LastLogin.Between(start, end);
        //if (!key.IsNullOrEmpty()) exp &= _.Code.StartsWith(key) | _.Name.StartsWith(key) | _.DisplayName.StartsWith(key) | _.Mobile.StartsWith(key) | _.Mail.StartsWith(key);

        //var list2 = XCode.Membership.User.FindAll(exp, p);

        if (areaIds.Length > 0)
        {
            var rs = areaIds.ToList();
            var r = Area.FindByID(areaIds[areaIds.Length - 1]);
            if (r != null)
                // 城市，要下一级
                if (r.Level == 2)
                    rs.AddRange(r.Childs.Select(e => e.Id));
                // 省份，要下面两级
                else if (r.Level == 1)
                {
                    rs.AddRange(r.Childs.Select(e => e.Id));
                    foreach (var item in r.Childs)
                        rs.AddRange(item.Childs.Select(e => e.Id));
                }
            areaIds = rs.ToArray();
        }

        //if (roleId > 0) roleIds.Add(roleId);
        //if (departmentId > 0) departmentIds.Add(departmentId);

        // 性别/在线/邮箱验证/手机验证
        var sex = p["sex"].ToInt(-1);
        var online = p["online"]?.ToBoolean();
        var mailVerified = p["mailVerified"]?.ToBoolean();
        var mobileVerified = p["mobileVerified"]?.ToBoolean();

        var list2 = XCode.Membership.User.Search(roleIds, departmentIds, areaIds, enable, sex, online, mailVerified, mobileVerified, start, end, key, p);

        // 用索引器清空密码不会标记脏字段；不能写成 Password=null，否则后续 Update 会把空密码写回数据库
        foreach (var user in list2)
            user["Password"] = null;

        return list2;
    }

    /// <summary>当前登录用户是否为系统角色。非系统角色在用户页只读，资料编辑走用户中心</summary>
    /// <returns></returns>
    private static Boolean IsSystemRole()
    {
        var user = ManageProvider.User;
        return user != null && user.Roles.Any(e => e.IsSystem);
    }

    /// <summary>验证实体对象</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    protected override Boolean Valid(User entity, DataObjectMethodType type, Boolean post)
    {
        if (!post && type == DataObjectMethodType.Update)
            // 清空密码，不向浏览器输出
            //entity.Password = null;
            entity["Password"] = null;

        if (post && !IsSystemRole())
        {
            // 用户页对非系统角色只读：仅支持查看本人信息，角色/部门/启用等管理字段一律禁止写入
            //（资料编辑走用户中心 Info，租户成员角色分配走 TenantUserController）
            throw new Exception(L.T("The user page is read-only for non-system roles; edit your profile in the user center."));
        }

        if (post && (type == DataObjectMethodType.Insert || type == DataObjectMethodType.Update))
        {
            var ds = (entity as IEntity).Dirtys;
            if (ds["Password"])
                if (entity.Password.IsNullOrEmpty())
                    ds["Password"] = false;
                else if (!entity.Password.StartsWith("$"))
                    entity.Password = ManageProvider.Provider.PasswordProvider.Hash(entity.Password);

            if (!entity.RoleIds.IsNullOrEmpty())
            {
                // 角色组存库为包裹逗号，搜索按 ",id," 包含匹配。提交可能是 "1,3"，这里统一归一；无有效编号视为空。
                var ids = entity.RoleIds.SplitAsInt();
                var list = new List<Int32>();
                foreach (var id in ids)
                {
                    if (id > 0 && !list.Contains(id)) list.Add(id);
                }

                var normalized = list.Count == 0 ? null : "," + String.Join(",", list) + ",";
                if (!String.Equals(entity.RoleIds, normalized, StringComparison.Ordinal)) entity.RoleIds = normalized;
            }
        }

        return base.Valid(entity, type, post);
    }

    /// <summary>用户表格导入必须包含账号名称，用于识别新增与更新。</summary>
    protected override String[] GetRequiredImportColumns(IEntityFactory factory)
        => factory == Factory ? [nameof(XCode.Membership.User.Name)] : [];

    /// <inheritdoc />
    protected override Int32 OnMerge(IEntityFactory factory, IList<IEntity> list, ImportContext context)
        => factory == Factory && context.Fields != null
            ? MergeImportByKey(factory, list, context, nameof(XCode.Membership.User.Name))
            : base.OnMerge(factory, list, context);

    /// <summary>导入数据。批量导入绕过 Valid 直接批量写入，同样禁止非系统角色使用</summary>
    /// <param name="factory">实体工厂</param>
    /// <param name="list">新数据列表</param>
    /// <param name="context">导入上下文</param>
    /// <returns></returns>
    protected override Int32 OnImport(IEntityFactory factory, IList<IEntity> list, ImportContext context)
    {
        // 用户页对非系统角色只读：批量导入属于写入旁路，一并禁止
        if (!IsSystemRole()) throw new Exception(L.T("The user page is read-only for non-system roles; bulk import is not allowed."));

        return base.OnImport(factory, list, context);
    }

    #region 登录注销
    private LoginViewModel GetViewModel(String returnUrl)
    {
        var set = CubeSetting.Current;
        var model = new LoginViewModel
        {
            DisplayName = CubeLocalization.GetSystemName(),

            AllowLogin = set.AllowLogin,
            AllowRegister = set.AllowRegister,
            EnableSms = set.EnableSms,
            EnableMail = set.EnableMail,
            //AutoRegister = set.AutoRegister,

            LoginTip = set.LoginTip,
            ResourceUrl = set.ResourceUrl,
            ReturnUrl = returnUrl,

            //OAuthItems = ms,
        };

        // 默认登录提示，没有新用户之前
        if (model.LoginTip.IsNullOrEmpty() && XCode.Membership.User.Meta.Count <= 1)
            model.LoginTip = L.T("The first registered user becomes the administrator. The default account is admin/admin; third-party sign-in is recommended.");

        if (model.ResourceUrl.IsNullOrEmpty()) model.ResourceUrl = "/Content";
        model.ResourceUrl = model.ResourceUrl.TrimEnd('/');

        // 是否使用Sso登录
        var appId = GetRequest("ssoAppId").ToInt();
        var app = App.FindById(appId);
        if (app != null)
        {
            model.DisplayName = app + "";
            model.Logo = app.Logo;
        }

        return model;
    }

    /// <summary>登录验证：账号密码登录、手机登录、邮箱登录 </summary>
    /// <returns></returns>
    [HttpPost]
    [AllowAnonymous]
    public ApiResponse<TokenModel> Login(LoginModel model)
    {
        var res = new TokenModel();
        if (String.IsNullOrWhiteSpace(model.Username))
            return res.ToFailApiResponse(L.T("Username is required."));
        if (String.IsNullOrWhiteSpace(model.Password))
            return res.ToFailApiResponse(L.T("Password is required."));

        try
        {
            var loginResult = authEnhanced.Login(model, HttpContext);
            if (loginResult?.AccountNotActivated == true)
                return res.ToFailApiResponse(CubeCode.AccountNotActivated, loginResult.Message);
            if (loginResult?.AccountDisabled == true)
                return res.ToFailApiResponse(CubeCode.AccountDisabled, loginResult.Message);
            if (loginResult?.Data == null || loginResult.Data.AccessToken.IsNullOrEmpty())
                return res.ToFailApiResponse(loginResult?.Message); //登录失败

            res.AccessToken = loginResult.Data.AccessToken;
            res.RefreshToken = loginResult.Data.RefreshToken;
            return res.ToOkApiResponse(L.T("Login succeeded."));

        }
        catch (Exception ex)
        {
            if (ex is ApiException aex)
                return res.ToFailApiResponse(aex.Code, aex.Message);
            return res.ToFailApiResponse(ex.Message);
        }
    }

    /// <summary>刷新令牌</summary>
    /// <returns></returns>
    [HttpPost]
    [AllowAnonymous]
    public ActionResult RefreshToken(RefreshTokenModel refreshTokenModel)
    {
        var userName = refreshTokenModel.UserName;
        var refreshToken = refreshTokenModel.RefreshToken;
        var user = ManageProvider.Provider.FindByName(userName);

        var tokens = HttpContext.RefreshToken(user, refreshToken);

        // 同时返回新旧两套字段名，兼容既有客户端（CON-02）
        return Json(0, "ok", new { accessToken = tokens.AccessToken, refreshToken = tokens.RefreshToken, expireIn = tokens.ExpireIn, Token = tokens.AccessToken });
    }

    /// <summary>注销</summary>
    /// <returns></returns>
    [AllowAnonymous]
    [HttpGet]
    public ActionResult Logout()
    {
        var returnUrl = GetRequest("r");
        if (returnUrl.IsNullOrEmpty()) returnUrl = GetRequest("ReturnUrl");

        var set = CubeSetting.Current;
        if (set.LogoutAll)
        {
            // 如果是单点登录，则走单点登录注销
            var name = Session["Cube_Sso"] as String;
            if (!name.IsNullOrEmpty())
            {
                OnlineService.ClearOnline(ManageProvider.User as User);

                return Redirect($"~/Sso/Logout?name={name}&r={HttpUtility.UrlEncode(returnUrl)}");
            }
            //if (!name.IsNullOrEmpty()) return RedirectToAction("Logout", "Sso", new
            //{
            //    area = "",
            //    name,
            //    r = returnUrl
            //});
        }

        ManageProvider.Provider.Logout();

        return Json(0, "ok");
    }
    #endregion

    /// <summary>获取当前登录用户资料</summary>
    /// <returns></returns>
    [HttpGet]
    [EntityAuthorize]
    public ActionResult Info()
    {
        if (ManageProvider.User is not User user) throw new Exception(L.T("The current user is invalid."));

        user = XCode.Membership.User.FindByKeyForEdit(user.Id);
        if (user == null) throw new Exception(L.T("Invalid user id."));

        // 资料 DTO 不含密码字段，避免把凭据（哪怕是空串或哈希）下发给客户端
        var userInfo = new Models.UserInfo();
        userInfo.Copy(user);
        userInfo.SetPermission(user.Roles);
        userInfo.SetRoleNames(user.Roles);

        // 兼容旧客户端：保留新字段 roleId 的同时补齐旧字段名 roleID/departmentID/updateUserID
        return Json(0, "ok", userInfo.ToCompatDictionary());

    }

    /// <summary>导出当前登录用户的个人数据。只含本人资料，令牌截断，不含密码</summary>
    /// <returns>JSON 文件</returns>
    [HttpGet]
    [EntityAuthorize]
    public ActionResult ExportData()
    {
        if (ManageProvider.User is not User cur) throw new XException(L.T("The current user is invalid."));

        var user = XCode.Membership.User.FindByKeyForEdit(cur.Id);
        if (user == null) throw new XException(L.T("Invalid user id."));

        var json = NewLife.Serialization.JsonHelper.ToJson(PersonalDataExport.Build(user), true);
        var bytes = Encoding.UTF8.GetBytes(json);
        var fileName = $"{user.Name}-personal-data-{DateTime.Now:yyyyMMdd}.json";
        return File(bytes, "application/json; charset=utf-8", fileName);
    }

    /// <summary>更新用户资料</summary>
    /// <param name="user"></param>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize]
    public ActionResult Info(User user)
    {
        var cur = ManageProvider.User;
        if (cur == null) return RedirectToAction("Login");

        if (user.Id != cur.Id) throw new Exception(L.T("You cannot modify another user's profile."));

        // 部分更新：未回传用户名时沿用当前用户名，避免实体必填校验把「只改昵称」挡成服务端错误
        if (user.Name.IsNullOrEmpty()) user.Name = cur.Name;

        var entity = user as IEntity;
        // 自助更新：仅当用户名实际变更时才拦截。
        // 原逻辑「请求出现 Name 字段即拦」会与移动端回传当前用户名冲突，导致昵称无法保存。
        // 改为值比对：Name 与当前登录用户名一致则放行。
        if (entity.Dirtys["Name"] && !user.Name.EqualIgnoreCase(cur.Name))
            throw new Exception(L.T("The username cannot be changed."));
        if (entity.Dirtys["RoleId"]) throw new Exception(L.T("The role cannot be changed."));
        if (entity.Dirtys["Enable"]) throw new Exception(L.T("The disabled state cannot be changed."));

        // 头像上传已拆分为独立接口 Attachments（POST /Admin/User/attachments），
        // 本接口仅负责文本字段更新（昵称/邮箱/手机等）以及 avatar 字段回填。
        // 前端在上传头像后，将 Attachments 返回的文件路径回填到 avatar 字段再调用本接口持久化。
        // 资料编辑不走密码流程：清除 Password 脏标记，防止构造请求绕过密码哈希直接明文入库
        entity.Dirtys["Password"] = false;
        user.Update();

        // 回包恢复为完整实体（密码置空），保持 9/16 与旧客户端兼容的 camelCase 实体契约。
        // 客户端（含移动端）会直接把 data 合并进本地用户缓存，字段投影的 PascalCase 键匹配不上 camelCase 字段。
        user["Password"] = null;
        return Json(0, null, user);
    }

    /// <summary>上传头像。复用基类 Attachments（SaveFile 核心一致），仅做三件事：
    /// 1) 仅要求登录（覆写时标注 [EntityAuthorize]，不要求 User 实体的新增/修改权限）；
    /// 2) 强制 id 等于当前登录用户，防止越权给其它用户上传头像；
    /// 3) 仅允许图片类型（覆写 ValidateUploadFile，在基类「非空 + 危险扩展名黑名单」基础上加图片白名单）。
    /// 返回附件信息 { attId, filePath, contentType }，前端再调用 Info(avatar=filePath) 持久化头像。</summary>
    [HttpPost("/api/[area]/[controller]/attachments")]
    [EntityAuthorize]
    public override async Task<ActionResult> Attachments(IFormFile file, String id = null, String title = null)
    {
        var cur = ManageProvider.User;
        if (cur == null) return RedirectToAction("Login");

        // 强制只能为当前登录用户上传头像，避免越权
        var targetId = id.IsNullOrEmpty() ? cur.Id + "" : id;
        if (!targetId.EqualIgnoreCase(cur.Id + ""))
            return Json(CubeCode.ParamError.ToInt(), L.T("Only the signed-in user can upload an avatar."));

        return await base.Attachments(file, cur.Id + "", title);
    }

    /// <summary>头像上传校验：在基类「非空 + 危险扩展名黑名单」基础上，限制仅图片类型</summary>
    protected override Boolean ValidateUploadFile(IFormFile file, out String error)
    {
        if (!base.ValidateUploadFile(file, out error)) return false;

        var ext = Path.GetExtension(file.FileName);
        if (!ext.EqualIgnoreCase(".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tiff"))
        {
            error = L.T("Only image files can be uploaded.");
            return false;
        }
        return true;
    }

    ///// <summary>保存文件</summary>
    ///// <param name="entity">实体对象</param>
    ///// <param name="file">文件</param>
    ///// <param name="uploadPath">上传目录，默认使用UploadPath配置</param>
    ///// <param name="fileName">文件名，如若指定则忽略前面的目录</param>
    ///// <returns></returns>
    //protected override Task<Attachment> SaveFile(User entity, IFormFile file, String uploadPath, String fileName)
    //{
    //    // 修改保存目录和文件名
    //    var set = CubeSetting.Current;
    //    if (file.Name.EqualIgnoreCase("avatar")) fileName = entity.Id + Path.GetExtension(file.FileName);

    //    return base.SaveFile(entity, file, set.AvatarPath, fileName);
    //}

    /// <summary>修改密码</summary>
    /// <param name="model"></param>
    /// <returns></returns>
    [HttpPost]
    //[AllowAnonymous]
    [EntityAuthorize]
    public ActionResult<String> ChangePassword(ChangePasswordModel model)
    {
        // 前端按登录方式加密提交；SSO 登录免旧密码，普通登录必须验旧密码
        var ssoName = Session["Cube_Sso"] as String;
        var requireOldPass = ssoName.IsNullOrEmpty();

        var set = CubeSetting.Current;
        // 安全策略禁止明文传输，且未携带挑战时直接拒绝，避免密文/明文混淆后静默写坏密码
        if (model.ChallengeId.IsNullOrEmpty() && !set.AllowPlainPassword)
            throw new ArgumentException(L.T("Plain-text password transmission is not allowed. Please obtain the public key and encrypt first."));

        var decrypt = authEnhanced.DecryptChangePassword(model.ChallengeId, model.OldPassword, model.NewPassword, model.NewPassword2);
        if (!decrypt.IsSuccess) throw new ArgumentException(decrypt.Message, nameof(model.NewPassword));

        var (oldPassword, newPassword, confirmPassword) = decrypt.Data;
        model.OldPassword = oldPassword;
        model.NewPassword = newPassword;
        model.NewPassword2 = confirmPassword ?? model.NewPassword2;

        if (model.NewPassword.IsNullOrWhiteSpace()) throw new ArgumentException(L.T("New password is required."), nameof(model.NewPassword));
        if (model.NewPassword2.IsNullOrWhiteSpace()) throw new ArgumentException(L.T("Confirm password is required."), nameof(model.NewPassword2));
        if (model.NewPassword != model.NewPassword2) throw new ArgumentException(L.T("The two passwords do not match."), nameof(model.NewPassword));

        if (!passwordService.Valid(model.NewPassword)) throw new ArgumentException(L.T("Password is too weak."), nameof(model.NewPassword));

        // SSO 登录不需要知道原密码就可以修改，原则上更相信外方，同时也避免了直接第三方登录没有设置密码的尴尬
        if (requireOldPass)
        {
            if (model.OldPassword.IsNullOrWhiteSpace()) throw new ArgumentException(L.T("Current password is required."), nameof(model.OldPassword));
            if (model.NewPassword == model.OldPassword) throw new ArgumentException(L.T("The new password must be different from the current password."), nameof(model.NewPassword));
        }

        var current = ManageProvider.User;
        if (current == null) return RedirectToAction("Login");

        try
        {
            ManageProvider.Provider.ChangePassword(current.Name, model.NewPassword, requireOldPass ? model.OldPassword : null);
        }
        catch
        {
            // 原密码错误时底层可能已把新密码写入实体缓存，导致后续登录一直失败；失败后强制清缓存回到数据库状态
            XCode.Membership.User.Meta.Cache.Clear("ChangePassword failed", true);
            throw;
        }

        //ViewBag.StatusMessage = "修改成功！";
        //return Ok(ViewBag.StatusMessage);

        var res = true.ToOkApiResponse();
        return Json(res.Code, res.Message, res.Data);
        //return this.Json(0, null, "修改成功！");
    }

    /// <summary>当前登录用户修改密码的前置条件</summary>
    /// <returns>是否需要校验旧密码。SSO 登录可免旧密码，前端据此决定是否显示旧密码框</returns>
    [HttpGet]
    [EntityAuthorize]
    public ActionResult<Object> ChangePasswordPolicy()
    {
        var ssoName = Session["Cube_Sso"] as String;
        return Json(0, null, new
        {
            requireOldPass = ssoName.IsNullOrEmpty(),
            ssoName,
        });
    }

    /// <summary>用户绑定</summary>
    /// <returns></returns>
    //[AllowAnonymous]
    [EntityAuthorize]
    [HttpGet]
    public ActionResult Binds()
    {
        var user = ManageProvider.User as User;
        if (user == null) return RedirectToAction("Login");

        user = XCode.Membership.User.FindByKeyForEdit(user.Id);
        if (user == null) throw new Exception(L.T("Invalid user id."));

        // 第三方绑定
        var ucs = UserConnect.FindAllByUserId(user.Id);
        var ms = OAuthConfig.GetValids(tenantContext.TenantId, GrantTypes.AuthorizationCode);

        // 自定义接口直接回实体容易带出令牌、应用密钥等只写字段，这里显式映射为展示 DTO
        var model = new BindsModel
        {
            Name = user.Name,
            Connects = ucs.Select(e => new UserBindModel
            {
                Id = e.Id,
                Provider = e.Provider,
                OpenId = e.OpenId,
                UnionId = e.UnionId,
                NickName = e.NickName,
                Avatar = e.Avatar,
                Enable = e.Enable,
                CreateTime = e.CreateTime,
            }).ToArray(),
            OAuthItems = ms.Select(e => new OAuthPlatformModel
            {
                Id = e.Id,
                Name = e.Name,
                NickName = e.NickName,
                Logo = e.Logo,
                Enable = e.Enable,
                Visible = e.Visible,
            }).ToArray(),
        };

        return Json(0, null, model);
    }

    private Int32 ResolveRegisterTenantId()
    {
        var set = CubeSetting.Current;
        if (!set.EnableTenant) return 0;

        var appId = HttpContext.Request.Headers["X-App-Id"] + "";
        if (!appId.IsNullOrEmpty())
        {
            var config = OAuthConfig.FindByAppId(appId);
            if (config == null) throw new ArgumentException(L.T("The application [{0}] is not configured.", nameof(OAuthConfig.AppId)), nameof(appId));

            if (config.TenantId > 0)
            {
                var tenant = Tenant.FindById(config.TenantId);
                if (tenant == null || !tenant.Enable)
                    throw new ArgumentException(L.T("Tenant [{0}] does not exist or is disabled.", config.TenantId), nameof(appId));
            }

            return config.TenantId;
        }

        var tenantStr = HttpContext.Request.Headers["X-Tenant"] + "";
        if (!tenantStr.IsNullOrEmpty())
        {
            var tenant = Tenant.FindByCode(tenantStr);
            if (tenant == null || !tenant.Enable)
                throw new ArgumentException(L.T("Tenant [{0}] does not exist or is disabled.", tenantStr), nameof(tenantStr));

            return tenant.Id;
        }

        if (TenantContext.Current.GetTenantMode() == TenantMode.Tenant) return TenantContext.CurrentId;

        // 多租户模式下，注册必须携带租户信息
        throw new ArgumentException(L.T("In multi-tenant mode, registration must include X-App-Id or X-Tenant."));
    }

    /// <summary>注册</summary>
    /// <returns></returns>
    [HttpPost]
    [AllowAnonymous]
    public ActionResult Register(RegisterModel registerModel)
    {
        var email = registerModel.Email;
        var username = registerModel.Username;
        var password = registerModel.Password;
        var password2 = registerModel.Password2;

        var set = CubeSetting.Current;
        if (!set.AllowRegister) throw new Exception(L.T("Registration is disabled."));

        var tenantId = tenantContext.TenantId;
        // 注册可能来自某个租户的入口，需要在本次注册内以该租户身份落库。
        // 租户上下文的唯一正主是 DataScopeMiddleware，这里属局部覆盖：用完必须还原，避免泄漏到后续逻辑
        var oldTenant = TenantContext.Current;
        IDisposable? registerScope = null;
        try
        {
            tenantId = ResolveRegisterTenantId();
            // 注册重定向到目标租户：上下文与过滤器作用域必须同时切换。
            // 只改上下文而过滤器默认不生效，写入路径的租户归属校验会被跳过
            if (tenantId > 0)
            {
                TenantContext.Current = new TenantContext { TenantId = tenantId };
                registerScope = XCode.Membership.FilterScope.EnterTenant(tenantId);
            }

            //if (String.IsNullOrEmpty(email)) throw new ArgumentNullException("email", "邮箱地址不能为空！");
            if (String.IsNullOrEmpty(username)) throw new ArgumentNullException("username", L.T("Username is required."));
            if (String.IsNullOrEmpty(password)) throw new ArgumentNullException("password", L.T("Password is required."));
            if (String.IsNullOrEmpty(password2)) throw new ArgumentNullException("password2", L.T("Confirm password is required."));
            if (password != password2) throw new ArgumentOutOfRangeException("password2", L.T("The two passwords do not match."));

            if (!passwordService.Valid(password)) throw new ArgumentException(L.T("Password is too weak."), nameof(password));

            // 不得使用OAuth前缀
            foreach (var item in OAuthConfig.GetValids(tenantId))
            {
                if (username.StartsWithIgnoreCase($"{item.Name}_"))
                    throw new ArgumentException(nameof(username), L.T("The prefix [{0}_] is not allowed.", item.Name));
            }

            // 去重判断
            var user = FindByName(username);
            if (user != null) throw new ArgumentException(nameof(username), L.T("User [{0}] already exists.", username));

            user = FindByMail(email);
            if (user != null) throw new ArgumentException(nameof(email), L.T("Email [{0}] already exists.", email));

            var r = Role.GetOrAdd(set.DefaultRole);
            var user2 = ManageProvider.Provider.Register(username, password, r.Id, true);

            if (user2 != null && user2 is User user3)
            {
                var changed = false;
                if (!email.IsNullOrEmpty() && !email.EqualIgnoreCase(user3.Mail))
                {
                    user3.Mail = email;
                    // user3.MailVerified = true;
                    changed = true;
                }

                if (user3.RegisterIP.IsNullOrEmpty())
                {
                    user3.RegisterIP = UserHost;
                    changed = true;
                }
                if (user3.RegisterTime.Year < 2000)
                {
                    user3.RegisterTime = DateTime.Now;
                    changed = true;
                }

                if (changed) user3.Update();
            }

            // 多租户开启且解析到租户时，自动绑定用户到该租户（参考 SSO 登录的租户绑定流程）
            if (set.EnableTenant && tenantId > 0 && user2 != null)
            {
                var tenantUser = TenantUser.FindByTenantIdAndUserId(tenantId, user2.Id);
                if (tenantUser == null)
                {
                    tenantUser = new TenantUser
                    {
                        TenantId = tenantId,
                        UserId = user2.Id,
                        Enable = true,
                        CreateIP = UserHost,
                        CreateTime = DateTime.Now,
                        // 自动绑定租户时一并带默认角色，避免 TenantUser.RoleId 为 0 导致进入租户上下文后角色为空（403）
                        RoleId = ManagerProviderHelper.ResolveTenantRole(tenantId),
                    };
                    tenantUser.Insert();
                }
                else
                {
                    // 为了补偿存量用户的租户用户角色，始终启用租户用户并确保角色存在

                    tenantUser.Enable = true;
                    // 补偿：存量绑定无角色（主角色与角色组均为空）时，用租户默认角色兜底
                    if (tenantUser.RoleId <= 0 && tenantUser.RoleIds.IsNullOrEmpty()) tenantUser.RoleId = ManagerProviderHelper.ResolveTenantRole(tenantId);
                    tenantUser.Update();
                }
            }

            // 注册成功
        }
        catch (ArgumentException aex)
        {
            ModelState.AddModelError(aex.ParamName, aex.Message);
            return Json(500, aex.Message, null);//api版本发生异常时应及时返回错误信息
        }
        finally
        {
            registerScope?.Dispose();
            TenantContext.Current = oldTenant;
        }

        var model = GetViewModel(null);
        model.OAuthItems = OAuthConfig.GetVisibles(tenantId);

        return Json(0, null, model);
    }

    /// <summary>清空密码</summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPost]
    public ActionResult ClearPassword(Int32 id)
    {
        if (!ManageProvider.User.Roles.Any(e => e.IsSystem)) throw new Exception(L.T("Clearing the password requires administrator privileges."));

        // 前面表单可能已经清空密码
        var user = FindById(id);
        //user.Password = "nopass";
        user.Password = null;
        user.SaveWithoutValid();

        return Json(0, "ok");
    }

    /// <summary>吊销令牌。吊销指定用户的所有访问令牌，不依赖在线状态，适用于安全运维场景</summary>
    /// <param name="id">用户编号</param>
    /// <returns></returns>
    [DisplayName("吊销令牌")]
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPost]
    public ActionResult RevokeTokens(Int32 id)
    {
        // 吊销令牌属于安全运维操作，仅管理员可用（用户页对非系统角色只读，防跨用户令牌吊销）
        if (!IsSystemRole()) throw new Exception(L.T("Revoking tokens requires administrator privileges."));

        var user = FindById(id);
        if (user == null) return Json(1, L.T("User does not exist."));

        var count = UserToken.RevokeByUser(id);

        LogProvider.Provider.WriteLog(L.T("User"), L.T("Revoke token"), true,
            L.T("Revoked {0} tokens of user [{1}].", count, user.Name), id, user.Name);

        return Json(0, L.T("Revoked {0} tokens.", count));
    }

    #region  验证码
    /// <summary>发送验证码：手机、邮箱 </summary>
    /// <param name="model"> </param>
    /// <remarks>登录模型:Username手机号/邮箱; action:login/bind/reset/notify
    /// </remarks>
    /// <returns></returns>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ApiResponse<Int64>> SendVerifyCode(VerifyCodeModel model)
    {
        try
        {
            var ip = UserHost;
            var result = await verifyCode.SendVerifyCode(model, ip);
            return result.Id.ToOkApiResponse(L.T("Verification code sent."));
        }
        catch (Exception ex)
        {
            return 0L.ToRemotingErrorApiResponse(L.T("Send failed: {0}", ex.Message));
        }
    }


    /// <summary>验证码绑定（手机号/邮箱）</summary>
    /// <param name="model">Username为手机号，Password为验证码</param>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize]
    public ApiResponse<Boolean> BindByVerifyCode(LoginModel model)
    {
        var mobile = model.Username?.Trim() ?? "";
        var code = model.Password?.Trim() ?? "";
        var currentUser = ManageProvider.User;
        var ip = UserHost;

        var result = authEnhanced.BindByVerifyCode(mobile, code, currentUser, ip);
        return result.IsSuccess ? true.ToOkApiResponse(result.Message) : false.ToFailApiResponse(result.Message);
    }
    #endregion

    #region 手机验证码重置密码 
    /// <summary>通过手机验证码重置密码</summary>
    /// <param name="model">重置密码模型</param>
    /// <returns></returns>
    [HttpPost]
    [AllowAnonymous]
    public ApiResponse<Boolean> ResetByVerifyCode(ResetPwdModel model)
    {
        var mobile = model.Username?.Trim() ?? "";
        var code = model.Code?.Trim() ?? "";
        var newPassword = model.NewPassword?.Trim() ?? "";
        var confirmPassword = model.ConfirmPassword?.Trim() ?? "";
        var ip = UserHost;

        var result = authEnhanced.ResetPassword(mobile, code, newPassword, confirmPassword, "", ip);
        return result.IsSuccess ? true.ToOkApiResponse(result.Message) : false.ToFailApiResponse(result.Message);
    }
    #endregion

    #region 辅助
    /// <summary>设置列表列宽。同宽时固定宽度，不同宽时按内容在区间内自适应</summary>
    /// <param name="name">字段名</param>
    /// <param name="minWidth">最小宽度（像素）</param>
    /// <param name="maxWidth">最大宽度（像素），与最小宽度相同表示定宽</param>
    private static void SetColumnWidth(String name, Int32 minWidth, Int32 maxWidth)
    {
        if (ListFields.GetField(name) is not ListField field) return;

        field.MinWidth = minWidth;
        field.MaxWidth = maxWidth;
    }
    #endregion
}
