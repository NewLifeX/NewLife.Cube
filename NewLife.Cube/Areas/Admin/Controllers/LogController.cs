using System.ComponentModel;
using NewLife.Cube.ViewModels;
using NewLife.Net;
using NewLife.Web;
using XCode;
using XCode.Membership;
using XLog = XCode.Membership.Log;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>审计日志控制器</summary>
[DataPermission(null, "CreateUserId={#userId}")]
[DisplayName("审计日志")]
[Description("系统内重要操作均记录日志，便于审计。任何人都不能删除、修改或伪造操作日志。")]
[AdminArea]
[Menu(70, true, Icon = "Timer", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class LogController : ReadOnlyEntityController<XLog>
{
    static LogController()
    {
        // 日志列表需要显示详细信息，不需要显示用户编号
        ListFields.AddDataField("Remark", null, "Action");
        // 性能追踪列不在默认列表内，先补进列表，后面的列配置才会生效
        ListFields.AddDataField("TraceId", null, "UserName");
        ListFields.RemoveField("Id");
        //FormFields.RemoveField("Remark");

        // 精简列表：去掉扩展字段与冗余的用户相关字段；保留「成功/失败」作为日志结论列
        ListFields.RemoveField("Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6", "CreateUserId", "CreateUser", "CreateUserName");

        // 日志的行宽重心在「详细内容」，但详情列不能把其它列挤出视口：
        // 1440 视口内容宽约 1158，九列最小宽 + 选择列 46 + 操作列 84 需 ≤ 1158；
        // 超出上限后单行省略，悬停 title 可看全文，操作列仍保留查看详情入口。
        if (ListFields.GetField("Category") is ListField categoryField)
        {
            categoryField.MinWidth = 84;
            categoryField.MaxWidth = 140;
        }
        if (ListFields.GetField("Remark") is ListField remarkField)
        {
            remarkField.DisplayName = "Detail content";
            remarkField.Header = "Detail content";
            remarkField.MinWidth = 260;
            remarkField.MaxWidth = 300;
        }
        if (ListFields.GetField("Action") is ListField actionField)
        {
            actionField.MinWidth = 88;
            actionField.MaxWidth = 140;
        }
        if (ListFields.GetField("CreateTime") is ListField timeField)
        {
            timeField.MinWidth = 80;
            timeField.MaxWidth = 160;
        }

        // 日志结论列：成功/失败决定本次操作是否有效，审计时比操作类型更先看它
        {
            var df = ListFields.GetField("Success") as ListField;
            if (df != null)
            {
                df.DisplayName = "Result";
                // 真实字段名参与 SPA 结论列识别（Success 是布尔语义，Kind 才是成功/失败文案），
                // 显示名不动以保持 MVC 表格表头
                df.Description = "Whether the operation succeeded; failed operations usually carry the error reason";
                // 列表按 GetClass 给单元格着色（success/danger），文案交给前端按布尔值本地化
                df.GetClass = e => (e as XLog).Success ? "success" : "danger";
                // 日志结论列要看结论本身，不是可切换的开关：直接给出成功/失败文字
                df.ItemType = "outcome";
                // 结论只有两三个字；给区间让列宽稳定在徽章宽度，避免被压成竖排
                df.MinWidth = 84;
                df.MaxWidth = 104;
            }
        }

        // 性能追踪：TraceId → 星尘 TraceUrl 超链接（对齐 MVC StarHelper.TraceUrl）。TraceId 为空时整行隐藏该单元格
        {
            var df = ListFields.GetField("TraceId") as ListField;
            if (df != null)
            {
                // 保留英文源文，由请求期本地化输出当前语言的列头/链接文字；
                // TraceUrl 也由 Meta 按请求时的星尘地址生成，避免静态构造时 StarWeb 尚未解析。
                df.DisplayName = "Trace";
                df.Header = "Trace";
                df.Target = "_blank";
                df.DataVisible = e => !(e as XLog).TraceId.IsNullOrEmpty();

                df.MinWidth = 60;
                df.MaxWidth = 100;
            }
        }

        if (ListFields.GetField("UserName") is ListField userNameField)
        {
            userNameField.MinWidth = 92;
            userNameField.MaxWidth = 130;
        }

        // 审计日志的 IP 与物理地址（对齐 MVC 列表的 IPToAddress 展示）。
        // 物理地址是后端派生字段，随列表行数据下发，前端直接展示，不引入 IP 库或第三方查询。
        {
            var ip = ListFields.AddDataField("CreateIP", "TraceId") as ListField;
            if (ip != null)
            {
                ip.DisplayName = "IP address";
                ip.Header = "IP address";
                ip.MinWidth = 110;
                ip.MaxWidth = 140;
            }

            var address = ListFields.AddDataField("CreateAddress", "TraceId") as ListField;
            if (address != null)
            {
                address.DisplayName = "Physical address";
                address.Header = "Physical address";
                address.Type = typeof(String);
                address.GetValue = e => e is XLog log ? log.CreateIP.IPToAddress() : String.Empty;
                address.MinWidth = 124;
                address.MaxWidth = 150;
            }
        }

        // 搜索字段显式配置，受后台控制（默认只显示有索引的列）
        SearchFields.RemoveField("LinkId");
        SearchFields.AddField("CreateTime");

        // 类别/操作取值来自日志表实际数据，运行时生成下拉选项；操作同时补上框架内置动作，空库也有选项
        SearchFields.AddDataField("Category").DataSource = _ => new Dictionary<String, String>(XLog.FindAllCategoryName());
        SearchFields.AddDataField("Action").DataSource = _ =>
        {
            var dic = new Dictionary<String, String> { [LogActions.Add] = LogActions.Add, [LogActions.Update] = LogActions.Update, [LogActions.Delete] = LogActions.Delete, [LogActions.Login] = LogActions.Login, [LogActions.AutoLogin] = LogActions.AutoLogin, [LogActions.Register] = LogActions.Register, [LogActions.ChangePassword] = LogActions.ChangePassword };
            foreach (var item in XLog.FindAllActionName()) dic[item.Key] = item.Value;
            return dic;
        };

        // 用户编号用虚拟文本字段（标量参数 userid），真实 CreateUserId 字段会渲染成范围输入，不适合单值查询。
        // ItemType=user 表示大基数关联：MVC 使用 _SelectUser 模糊选择，三代皮肤使用远程用户搜索，提交用户编号。
        var userField = SearchFields.AddDataField("UserId", null, "Success");
        userField.DisplayName = "User";
        userField.Description = "Search by user name, nickname or mobile";
        userField.ItemType = "user";
        SearchFields.AddDataField("Q", "Category", null).DisplayName = "Keyword";

        //{
        //    var df = ListFields.GetField("TraceId") as ListField;
        //    df.DisplayName = "跟踪";
        //    df.Url = StarHelper.BuildUrl("{TraceId}");
        //    df.DataVisible = (e, f) => !(e as XLog).TraceId.IsNullOrEmpty();
        //}
        {
            // 今天的时间不显示日期
            var df = ListFields.GetField("CreateTime") as ListField;
            df.GetValue = e => (e as XLog).CreateTime.ToFullString("").TrimPrefix(DateTime.Today.ToString("yyyy-MM-dd "));
        }

        // 审计日志列表列序按阅读动线固定：类别→操作→成功→详细内容→追踪→用户名→IP→物理地址→时间。
        // 关联索引 LinkId 不参与列表展示，仍可用于入口筛选与搜索参数。
        ListFields.RemoveField("LinkId");
        var listOrder = new[] { "Category", "Action", "Success", "Remark", "TraceId", "UserName", "CreateIP", "CreateAddress", "CreateTime" };
        var ordered = new List<DataField>();
        foreach (var name in listOrder)
        {
            var field = ListFields.GetField(name);
            if (field != null) ordered.Add(field);
        }
        ListFields.Clear();
        ListFields.AddRange(ordered);
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<XLog> Search(Pager p)
    {
        var category = p["category"];
        // React 搜索区按字段名提交 action，MVC 老界面提交 act，两者都兼容
        var action = p["action"] ?? p["act"];
        var success = p["success"]?.ToBoolean();
        var linkid = p["linkid"].ToInt(-1);
        var userid = p["userid"].ToInt(-1);
        if (userid < 0) userid = p["createuserid"].ToInt(-1);
        // 时间范围：React 按字段名提交 CreateTime[0]/[1]，MVC 老界面提交 dtStart/dtEnd，两者都兼容
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        if (start.Year < 2000) start = p["CreateTime[0]"].ToDateTime();
        if (end.Year < 2000) end = p["CreateTime[1]"].ToDateTime();
        var key = p["Q"];

        // 默认排序
        if (p.Sort.IsNullOrEmpty()) p.OrderBy = "Id Desc";

        // 附近日志
        if (key.IsNullOrEmpty() && userid < 0 && category.IsNullOrEmpty() && start.Year < 2000 && end.Year < 2000)
        {
            var id = p["id"].ToLong();
            var act = p["act"];
            if (act == "near" && id > 0)
            {
                var range = p["range"].ToInt();
                if (range <= 0) range = 10;

                // 雪花Id，抽取时间
                var snow = XLog.Meta.Factory.Snow;
                if (snow.TryParse(id, out var time, out var _, out var _))
                {
                    start = time.AddSeconds(-range);
                    end = time.AddSeconds(range);

                    return XLog.FindAllByTimeRange(start, end, p);
                }
            }
        }

        return XLog.Search(category, action, linkid, success, userid, start, end, key, p);
    }

    /// <summary>页面指标卡。上方看体量与成功率；下方按类别给出分布摘要，翻完明细后回看结构</summary>
    /// <returns>卡片列表</returns>
    protected override IList<CardItem> GetCardItems() =>
    [
        new() { Key = "total", Title = L.T("Log count"), Icon = "document", Color = "#409EFF", Url = "stats/overview", Layout = new() { Span = 6 } },
        new() { Key = "users", Title = L.T("Users"), Icon = "user", Color = "#67C23A", Url = "stats/overview", Layout = new() { Span = 6 } },
        new() { Key = "fail", Title = L.T("Failed"), Icon = "circle-close", Color = "#F56C6C", Url = "stats/overview", Layout = new() { Span = 6 } },
        new() { Key = "rate", Title = L.T("Success ratio"), Icon = "histogram", Color = "#E6A23C", Url = "stats/overview", Layout = new() { Span = 6 } },

        // 下方：类别维度摘要，点卡片即按该类别筛选列表
        new() { Key = "catUser", Title = L.T("User actions"), Icon = "user", Color = "#409EFF", Url = "stats/category", Link = "/Admin/Log?category=用户", Layout = new() { Span = 8 }, Zone = ChartZones.Bottom },
        new() { Key = "catSystem", Title = L.T("System actions"), Icon = "setting", Color = "#909399", Url = "stats/category", Link = "/Admin/Log?category=系统", Layout = new() { Span = 8 }, Zone = ChartZones.Bottom },
        new() { Key = "catOther", Title = L.T("Other actions"), Icon = "more", Color = "#E6A23C", Url = "stats/category", Link = "/Admin/Log", Layout = new() { Span = 8 }, Zone = ChartZones.Bottom },
    ];

    /// <summary>页面图表声明。操作 TOP 与分类占比常驻，趋势放弹窗</summary>
    /// <returns>图表列表</returns>
    protected override IList<ChartItem> GetChartItems() =>
    [
        // 操作 Top10 与分类占比曾以常驻卡片放在列表上方，把审计日志列表挤出首屏，
        // 现在统一收进「操作与分类」按钮，点开才看图
        new() { Key = "actions", Title = L.T("Top actions"), Mode = ChartModes.Dialog, Group = L.T("Actions and categories") },
        new() { Key = "category", Title = L.T("Category ratio"), Mode = ChartModes.Dialog, Group = L.T("Actions and categories") },
        new() { Key = "trend", Title = L.T("Log trend"), Mode = ChartModes.Dialog },
    ];

    /// <summary>指标卡取数</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>指标字典</returns>
    protected override Object OnGetStats(StatsContext context)
    {
        var list = LoadChartLogs(context);
        var total = list.Count;
        var fail = list.Count(e => !e.Success);
        var users = list.Where(e => !e.UserName.IsNullOrEmpty()).Select(e => e.UserName).Distinct().Count();
        var rate = total > 0 ? Math.Round((total - fail) * 100.0 / total, 1) : 0;

        if (String.Equals(context.Key, "overview", StringComparison.OrdinalIgnoreCase))
            return BuildOverviewStats(total, users, fail, rate);

        if (String.Equals(context.Key, "summary", StringComparison.OrdinalIgnoreCase))
        {
            // 日志专属分组：键名与用户页 overview 区分开，避免两个接口合并时互相覆盖
            return new Dictionary<String, Object>
            {
                ["logs"] = new { value = total.ToString("n0") },
                ["rate"] = new { value = rate.ToString("0.0") + "%", changeType = rate >= 99 ? "up" : rate >= 95 ? "warning" : "down" },
            };
        }

        if (String.Equals(context.Key, "category", StringComparison.OrdinalIgnoreCase))
        {
            // 下方卡片：按类别拆分，供列表看完明细后回看结构
            var byCategory = list
                .GroupBy(e => e.Category.IsNullOrEmpty() ? "" : e.Category)
                .ToDictionary(g => g.Key, g => g.Count());

            var user = byCategory.Where(e => e.Key == "用户").Sum(e => e.Value);
            var system = byCategory.Where(e => e.Key == "系统").Sum(e => e.Value);
            var other = total - user - system;

            return new Dictionary<String, Object>
            {
                ["catUser"] = new { value = user.ToString("n0") },
                ["catSystem"] = new { value = system.ToString("n0") },
                ["catOther"] = new { value = (other < 0 ? 0 : other).ToString("n0") },
            };
        }

        return new Dictionary<String, Object>
        {
            ["total"] = new { value = total.ToString("n0") },
            ["users"] = new { value = users.ToString("n0") },
            ["fail"] = new { value = fail.ToString("n0"), changeType = fail > 0 ? "down" : "up" },
            ["rate"] = new { value = rate.ToString("0.0") + "%", changeType = rate >= 99 ? "up" : rate >= 95 ? "warning" : "down" },
        };
    }

    /// <summary>单张图表取数</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>ECharts option；无数据返回 null</returns>
    protected override Object OnGetChart(ChartContext context)
    {
        var list = LoadChartLogs(context);
        var declared = GetChartItems().Any(e => e.Key.EqualIgnoreCase(context.Key));
        if (!declared) return null;

        // 空数据仍返回合法选项，由前端显示「暂无图表数据」，不能与未知图表混为同一响应。
        var option = context.Key?.ToLowerInvariant() switch
        {
            // 声明里指定了 antv（如看板复用本接口）时返回 G2Plot 配置，否则给 ECharts option
            "actions" when IsRenderer(context, "antv") => BuildTopActionsAntv(list),
            "actions" => BuildTopActions(list),
            "category" when IsRenderer(context, "chartjs") => BuildCategoryChartJs(list),
            "category" => BuildCategoryPie(list),
            "trend" when IsRenderer(context, "chartjs") => BuildTrendChartJs(list),
            "trend" => BuildTrend(list),
            _ => null,
        };
        return list.Count == 0 || option == null ? new { series = Array.Empty<Object>(), title = new { text = L.T("No chart data") } } : option;
    }
    /// <summary>审计日志顶部指标卡，与卡片声明的 stats/overview 对应</summary>
    /// <param name="total">日志总数</param>
    /// <param name="users">用户数</param>
    /// <param name="fail">失败数</param>
    /// <param name="rate">成功率</param>
    /// <returns>指标字典</returns>
    private static Dictionary<String, Object> BuildOverviewStats(Int32 total, Int32 users, Int32 fail, Double rate) =>
        new()
        {
            ["total"] = new { value = total.ToString("n0") },
            ["users"] = new { value = users.ToString("n0") },
            ["fail"] = new { value = fail.ToString("n0"), changeType = fail > 0 ? "down" : "up" },
            ["rate"] = new { value = rate.ToString("0.0") + "%", changeType = rate >= 99 ? "up" : rate >= 95 ? "warning" : "down" },
        };

    /// <summary>请求是否要求指定渲染器的配置。声明写 renderer 时前端会带同名查询参数</summary>
    /// <param name="context">查询上下文</param>
    /// <param name="name">渲染器名</param>
    /// <returns>是否匹配</returns>
    private static Boolean IsRenderer(ChartContext context, String name) =>
        String.Equals(context["renderer"], name, StringComparison.OrdinalIgnoreCase);

    /// <summary>分类占比的 Chart.js 环形配置</summary>
    /// <param name="list">日志列表</param>
    /// <returns>Chart.js 配置：type + data + options</returns>
    private static Object BuildCategoryChartJs(List<XLog> list)
    {
        var groups = list
            // 分类本应是短标签；混进来的长句（历史脏数据/描述文本）会撑爆图例，直接归到"其它"
            .GroupBy(e => e.Category.IsNullOrEmpty() ? L.T("Unknown") : e.Category.Trim().Length > 12 ? L.T("Others") : e.Category.Trim())
            .Select(g => new { name = g.Key, value = g.Count() })
            .OrderByDescending(e => e.value).Take(6).ToList();

        return new
        {
            type = "doughnut",
            data = new
            {
                labels = groups.Select(e => e.name).ToArray(),
                datasets = new Object[] { new { data = groups.Select(e => e.value).ToArray() } },
            },
            options = new
            {
                plugins = new
                {
                    legend = new
                    {
                        position = "bottom",
                        // 分类名可能很长，压缩字号与间距，避免图例把圆环挤小或溢出
                        labels = new { boxWidth = 10, boxHeight = 10, padding = 8, font = new { size = 11 } },
                    },
                },
                layout = new { padding = new { top = 4, bottom = 4 } },
            },
        };
    }

    /// <summary>按天趋势的 Chart.js 折线配置</summary>
    /// <param name="list">日志列表</param>
    /// <returns>Chart.js 配置</returns>
    private static Object BuildTrendChartJs(List<XLog> list)
    {
        var days = list
            .GroupBy(e => e.CreateTime.Date)
            .OrderBy(e => e.Key)
            .Select(g => new { Date = g.Key, Total = g.Count(), Fail = g.Count(e => !e.Success) })
            .ToList();

        return new
        {
            type = "line",
            data = new
            {
                labels = days.Select(e => e.Date.ToString("MM-dd")).ToArray(),
                datasets = new Object[]
                {
                    new { label = L.T("Count"), data = days.Select(e => e.Total).ToArray(), borderWidth = 2, tension = 0.35, fill = true },
                    new { label = L.T("Failed"), data = days.Select(e => e.Fail).ToArray(), borderWidth = 2, tension = 0.35 },
                },
            },
            options = new
            {
                interaction = new { mode = "index", intersect = false },
                plugins = new { legend = new { position = "top" } },
                scales = new { y = new { beginAtZero = true } },
            },
        };
    }

    /// <summary>按请求的查询条件取最近一段日志，供卡片与图表复用</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>日志列表</returns>
    private static List<XLog> LoadChartLogs(ChartContext context)
    {
        var start = context.Start;
        var end = context.End;
        if (start.Year < 2000) start = DateTime.Today.AddDays(-7);
        if (end.Year < 2000) end = DateTime.Today.AddDays(1);

        return XLog.Search(context["category"], context["action"], -1, null, -1, start, end, context.Keyword, new Pager { PageSize = 20000 }).ToList();
    }

    /// <summary>操作 TOP10 横向柱图（AntV G2Plot 配置）</summary>
    /// <param name="list">日志列表</param>
    /// <returns>G2Plot 配置：type + options</returns>
    private static Object BuildTopActionsAntv(List<XLog> list)
    {
        var groups = list
            .GroupBy(e => e.Action.IsNullOrEmpty() ? L.T("Unknown") : e.Action)
            .Select(g => new { action = g.Key, value = g.Count() })
            .OrderByDescending(e => e.value).Take(10).ToList();

        return new
        {
            type = "Bar",
            options = new
            {
                data = groups,
                xField = "value",
                yField = "action",
                // 分类已落在 Y 轴上，再按 action 分色会让图例与轴标签重复
                legend = false,
                bar = new { style = new { radius = new[] { 0, 4, 4, 0 } } },
                label = new { position = "right", style = new { fontSize = 11 } },
                xAxis = new { title = new { text = L.T("Count") } },
            },
        };
    }

    /// <summary>操作 TOP10 横向柱图</summary>
    /// <param name="list">日志列表</param>
    /// <returns>ECharts option</returns>
    private static Object BuildTopActions(List<XLog> list)
    {
        var groups = list
            .GroupBy(e => e.Action.IsNullOrEmpty() ? L.T("Unknown") : e.Action)
            .Select(g => new { name = g.Key, value = g.Count() })
            .OrderByDescending(e => e.value).Take(10).ToList();

        return new
        {
            tooltip = new { trigger = "axis", axisPointer = new { type = "shadow" } },
            grid = new { left = "3%", right = "6%", top = 20, bottom = "3%", containLabel = true },
            xAxis = new { type = "value", name = L.T("Count"), minInterval = 1 },
            yAxis = new { type = "category", data = groups.Select(e => e.name).Reverse().ToArray() },
            series = new Object[]
            {
                new
                {
                    type = "bar",
                    barMaxWidth = 16,
                    itemStyle = new { borderRadius = new[] { 0, 3, 3, 0 } },
                    label = new { show = true, position = "right", fontSize = 11 },
                    data = groups.Select(e => e.value).Reverse().ToArray(),
                },
            },
        };
    }

    /// <summary>分类占比环形图</summary>
    /// <param name="list">日志列表</param>
    /// <returns>ECharts option</returns>
    private static Object BuildCategoryPie(List<XLog> list)
    {
        var groups = list
            .GroupBy(e => e.Category.IsNullOrEmpty() ? L.T("Unknown") : e.Category)
            .Select(g => new { name = g.Key, value = g.Count() })
            .OrderByDescending(e => e.value).ToList();

        return new
        {
            tooltip = new { trigger = "item", formatter = "{b}: {c} ({d}%)" },
            legend = new { type = "scroll", bottom = 0, left = "center", itemWidth = 10, itemHeight = 10, textStyle = new { fontSize = 11 } },
            series = new Object[]
            {
                new
                {
                    type = "pie",
                    radius = new[] { "38%", "62%" },
                    center = new[] { "50%", "46%" },
                    // 分类数少，扇区内直接标占比即可读，不再画外部引线
                    label = new { show = true, position = "inside", formatter = "{d}%", fontSize = 11 },
                    labelLine = new { show = false },
                    minAngle = 2,
                    data = groups.Select(g => new { g.name, g.value }).ToArray(),
                },
            },
        };
    }

    /// <summary>按天趋势：日志量与失败数双序列</summary>
    /// <param name="list">日志列表</param>
    /// <returns>ECharts option</returns>
    private static Object BuildTrend(List<XLog> list)
    {
        var days = list
            .GroupBy(e => e.CreateTime.Date)
            .OrderBy(e => e.Key)
            .Select(g => new { Date = g.Key, Total = g.Count(), Fail = g.Count(e => !e.Success) })
            .ToList();

        return new
        {
            tooltip = new { trigger = "axis" },
            legend = new { top = 0, data = new[] { L.T("Count"), L.T("Failed") } },
            grid = new { left = "3%", right = "4%", top = 36, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = days.Select(e => e.Date.ToString("MM-dd")).ToArray() },
            yAxis = new { type = "value", name = L.T("Count"), minInterval = 1 },
            series = new Object[]
            {
                new { name = L.T("Count"), type = "line", smooth = true, symbolSize = 4, areaStyle = new { opacity = 0.18 }, data = days.Select(e => e.Total).ToArray() },
                new { name = L.T("Failed"), type = "line", smooth = true, symbolSize = 4, data = days.Select(e => e.Fail).ToArray() },
            },
        };
    }
}
