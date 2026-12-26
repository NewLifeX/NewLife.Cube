using System.ComponentModel;
using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode.Membership;
using static NewLife.Cube.Entity.UserStat;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>访问统计控制器</summary>
[AdminArea]
[Description("用户访问统计，展示登录、注册、活跃等指标趋势。")]
[Menu(97, true, Icon = "TrendCharts", LastUpdate = "20261205", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class UserStatController : ReadOnlyEntityController<UserStat>
{
    static UserStatController()
    {
        ListFields.RemoveField("CreateTime", "UpdateTime", "Remark");
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p">分页与搜索参数</param>
    /// <returns>用户统计列表</returns>
    protected override IEnumerable<UserStat> Search(Pager p)
    {
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        p.RetrieveState = true;

        return SearchByDate(start, end, p["Q"], p);
    }

    /// <summary>
    /// 页面图表声明。全部走图表按钮弹窗，卡片点击后打开对应明细图，
    /// 列表上方不再常驻大图（原来主折线与箱线图把列表挤到屏幕下方）。
    /// </summary>
    /// <returns>图表列表</returns>
    protected override IList<ChartItem> GetChartItems() =>
    [
        new() { Key = "logins", Title = L.T("User statistics"), Mode = ChartModes.Dialog, Group = L.T("Stats trend"), Builder = ctx => OnGetChart(ctx) },
        new() { Key = "news", Title = L.T("New users"), Mode = ChartModes.Dialog, Group = L.T("Stats trend"), Builder = ctx => OnGetChart(ctx) },
        new() { Key = "actives", Title = L.T("Active users"), Mode = ChartModes.Dialog, Group = L.T("Stats trend"), Builder = ctx => OnGetChart(ctx) },
        // peak 是 logins 的兼容别名（OnGetChart 里两者都取 index 0）。必须显式声明，
        // 否则 /chart/peak 在声明表里查不到会抛「Chart [peak] not found」；
        // 但它不进「统计趋势」分组，避免在同一个弹窗里和 logins 重复出图
        new() { Key = "peak", Title = L.T("Peak online trend"), Mode = ChartModes.Dialog, Builder = ctx => OnGetChart(ctx) },
        new() { Key = "box", Title = L.T("User box plot (demo only)"), Mode = ChartModes.Dialog, Builder = ctx => OnGetChart(ctx) },
        new() { Key = "candle", Title = L.T("User candlestick (demo only)"), Mode = ChartModes.Dialog, Builder = ctx => OnGetChart(ctx) },
    ];

    /// <summary>
    /// 页面指标卡声明。点击卡片打开对应图表：登录/新增/活跃各看趋势，峰值打开箱线图。
    /// </summary>
    /// <returns>卡片列表</returns>
    protected override IList<CardItem> GetCardItems() =>
    [
        new() { Key = "logins", Title = L.T("Sign-ins (30d)"), Icon = "data-line", Color = "#409EFF", Url = "stats/kpi", Chart = "logins", Layout = new() { Span = 6 }, Refresh = 300 },
        new() { Key = "actives", Title = L.T("Active (30d)"), Icon = "user", Color = "#67C23A", Url = "stats/kpi", Chart = "actives", Layout = new() { Span = 6 }, Refresh = 300 },
        new() { Key = "news", Title = L.T("New users (30d)"), Icon = "plus", Color = "#E6A23C", Url = "stats/kpi", Chart = "news", Layout = new() { Span = 6 }, Refresh = 300 },
        new() { Key = "peak", Title = L.T("Peak online (30d)"), Icon = "histogram", Color = "#909399", Url = "stats/kpi", Chart = "box", Layout = new() { Span = 6 }, Refresh = 300 },
    ];

    /// <summary>顶部指标卡取数：近 30 天累计与峰值</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>指标字典</returns>
    protected override Object OnGetStats(StatsContext context)
    {
        // 统计页的卡片固定看近 30 天累计，不跟随列表日期筛选（列表默认也是近 30 天）
        var parameters = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase)
        {
            ["dtStart"] = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd"),
            ["dtEnd"] = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"),
        };
        var list = LoadChartData(new ChartContext(context.Key, parameters));

        return new Dictionary<String, Object>
        {
            ["logins"] = new { value = list.Sum(e => e.Logins).ToString("n0") },
            ["actives"] = new { value = list.Sum(e => e.Actives).ToString("n0") },
            ["news"] = new { value = list.Sum(e => e.News).ToString("n0") },
            ["peak"] = new { value = (list.Count > 0 ? list.Max(e => e.MaxOnline) : 0).ToString("n0") },
        };
    }

    /// <summary>单张图表数据。按声明 key 只构建被请求的那一张</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>ECharts option；无数据返回 null</returns>
    protected override Object OnGetChart(ChartContext context)
    {
        var data = LoadChartData(context);
        if (data.Count == 0) return null;

        var index = context.Key?.ToLowerInvariant() switch
        {
            "trend" or "logins" or "peak" => 0,
            "box" => 1,
            "candle" => 2,
            "news" => 3,
            "actives" => 4,
            _ => -1,
        };
        if (index < 0) return null;

        var charts = OnGetCharts(data);
        return index < charts.Length ? charts[index] : null;
    }

    /// <summary>按请求的日期区间取图表数据。未传区间时默认近 30 天</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>按日期升序的统计列表</returns>
    private static List<UserStat> LoadChartData(ChartContext context)
    {
        var start = context.Start;
        var end = context.End;
        if (start.Year < 2000) start = DateTime.Today.AddDays(-30);
        if (end.Year < 2000) end = DateTime.Today;

        return SearchByDate(start, end, context.Keyword, new Pager { PageSize = 1000 }).OrderBy(e => e.Date).ToList();
    }

    /// <summary>构建图表数据。对齐 MVC 版工作台：主折线图（多系列三Y轴）+ 箱线图 + K线图</summary>
    /// <param name="data">搜索得到的数据列表</param>
    /// <returns>ECharts 配置数组，每个元素为 option 对象</returns>
    protected override Object[] OnGetCharts(IEnumerable<UserStat> data)
    {
        var list = data?.OrderBy(e => e.Date).ToList() ?? [];
        // 无日期参数时 Search 查空，兜底查询近 30 天保证图表默认有数据
        if (list.Count == 0)
            list = SearchByDate(DateTime.Today.AddDays(-30), DateTime.Today, null, new Pager { PageSize = 1000 }).OrderBy(e => e.Date).ToList();
        if (list.Count == 0) return [];

        // X 轴：日期
        var dates = list.Select(e => e.Date.ToString("MM-dd")).ToArray();

        // 主折线图：9 个统计系列 + 总数（右轴）+ 在线时间（右轴带平均线/最大最小）
        Object[] kpiSeries =
        [
            new { name = L.T("Sign-ins"), type = "line", data = list.Select(e => e.Logins).ToArray() },
            new { name = L.T("OAuth sign-ins"), type = "line", data = list.Select(e => e.OAuths).ToArray() },
            new { name = L.T("Peak online"), type = "line", data = list.Select(e => e.MaxOnline).ToArray() },
            new { name = L.T("Active"), type = "line", data = list.Select(e => e.Actives).ToArray() },
            new { name = L.T("Active (7d)"), type = "line", data = list.Select(e => e.ActivesT7).ToArray() },
            new { name = L.T("Active (30d)"), type = "line", data = list.Select(e => e.ActivesT30).ToArray() },
            new { name = L.T("New users"), type = "line", data = list.Select(e => e.News).ToArray() },
            new { name = L.T("Registered (7d)"), type = "line", data = list.Select(e => e.NewsT7).ToArray() },
            new { name = L.T("Registered (30d)"), type = "line", data = list.Select(e => e.NewsT30).ToArray() },
            new { name = L.T("Total"), type = "line", yAxisIndex = 1, smooth = true, data = list.Select(e => e.Total).ToArray() },
            new
            {
                name = L.T("Online time"),
                type = "line",
                yAxisIndex = 2,
                smooth = true,
                data = list.Select(e => e.OnlineTime).ToArray(),
                markLine = new { data = new[] { new { type = "average", name = "Avg" } } },
                markPoint = new { data = new[] { new { type = "max", name = "Max" }, new { type = "min", name = "Min" } } },
            },
        ];

        var chart = new
        {
            // 卡片本身就带标题，图内不再重复；顶部空间全部留给图例
            tooltip = new { trigger = "axis" },
            legend = new
            {
                type = "scroll",
                top = 8,
                data = new[] { L.T("Sign-ins"), L.T("OAuth sign-ins"), L.T("Peak online"), L.T("Active"), L.T("Active (7d)"), L.T("Active (30d)"), L.T("New users"), L.T("Registered (7d)"), L.T("Registered (30d)"), L.T("Total"), L.T("Online time") },
                // 11 条序列同屏必然交叉，默认只勾核心 4 条；其余由图例点选展开。
                // ECharts 的 selected 未列出的项默认仍是显示，所以必须显式写全
                selected = new Dictionary<String, Boolean>
                {
                    [L.T("Sign-ins")] = true,
                    [L.T("OAuth sign-ins")] = false,
                    [L.T("Peak online")] = false,
                    [L.T("Active")] = true,
                    [L.T("Active (7d)")] = false,
                    [L.T("Active (30d)")] = false,
                    [L.T("New users")] = true,
                    [L.T("Registered (7d)")] = false,
                    [L.T("Registered (30d)")] = false,
                    [L.T("Total")] = true,
                    [L.T("Online time")] = false,
                },
            },
            // 图例占顶部 48px；grid 再让出空间，否则会压在一起看不清
            grid = new { left = "3%", right = "4%", top = 56, bottom = "3%", containLabel = true },
            toolbox = new
            {
                // 卡片里空间有限，11 条序列的图例已占满顶部；工具条关掉，避免与图例、右轴标题互相压叠
                show = false,
                right = 8,
                top = 4,
                feature = new
                {
                    mark = new { show = true },
                    dataView = new { show = true },
                    magicType = new { show = true, type = new[] { "line", "bar", "stack" } },
                    restore = new { show = true },
                    saveAsImage = new { show = true },
                }
            },
            xAxis = new { type = "category", data = dates },
            yAxis = new Object[]
            {
                new { type = "value", name = L.T("Users") },
                // 轴名放到轴末端（nameLocation=end），不与顶部图例抢位置
                new { type = "value", name = L.T("Total"), position = "right", nameLocation = "end" },
                new { type = "value", name = L.T("Duration"), position = "right", offset = 40, nameLocation = "end", axisLabel = new { formatter = L.T("{value}s") } },
            },
            series = kpiSeries,
        };

        // 箱线图：每日 5 个统计维度（对齐 MVC BoxplotItem）
        var box = new
        {
            title = new { text = L.T("User box plot (demo only)"), left = "center", top = 8 },
            tooltip = new { trigger = "item" },
            legend = new { type = "scroll", top = 32, data = new[] { L.T("User box plot (demo only)") } },
            xAxis = new { type = "category", data = dates },
            yAxis = new { type = "value", name = L.T("Value") },
            series = new Object[]
            {
                new
                {
                    name = L.T("User box plot (demo only)"),
                    type = "boxplot",
                    data = list.Select(e => new Object[] { e.News, e.Actives, e.NewsT7, e.ActivesT7, e.NewsT30 }).ToArray(),
                }
            },
        };

        // K线图：开=活跃 收=7天注册 低=新用户 高=7天活跃（对齐 MVC CandlestickItem）
        var candle = new
        {
            title = new { text = L.T("User candlestick (demo only)"), left = "center", top = 8 },
            tooltip = new { trigger = "item" },
            legend = new { type = "scroll", top = 32, data = new[] { L.T("User candlestick (demo only)") } },
            xAxis = new { type = "category", data = dates },
            yAxis = new { type = "value", name = L.T("Value") },
            series = new Object[]
            {
                new
                {
                    name = L.T("User candlestick (demo only)"),
                    type = "candlestick",
                    data = list.Select(e => new Object[] { e.Actives, e.NewsT7, e.News, e.ActivesT7 }).ToArray(),
                }
            },
        };

        // 卡片点开的单指标趋势各用一张图，避免同组弹窗出现标题不同、内容却相同的曲线
        return
        [
            chart,
            box,
            candle,
            BuildMetricTrend(list, L.T("New users"), static e => e.News),
            BuildMetricTrend(list, L.T("Active users"), static e => e.Actives),
        ];
    }

    /// <summary>卡片点开的单指标趋势。只保留一条曲线，避免与主趋势图或同组其它卡片重复</summary>
    /// <param name="list">按日期升序的统计列表</param>
    /// <param name="name">系列名称</param>
    /// <param name="selector">从每日统计里取指标值</param>
    /// <returns>ECharts option</returns>
    private static Object BuildMetricTrend(List<UserStat> list, String name, Func<UserStat, Int32> selector)
    {
        var dates = list.Select(e => e.Date.ToString("MM-dd")).ToArray();

        return new
        {
            tooltip = new { trigger = "axis" },
            grid = new { left = "3%", right = "4%", top = 24, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = dates, boundaryGap = false },
            yAxis = new { type = "value", minInterval = 1, splitLine = new { lineStyle = new { type = "dashed", opacity = 0.4 } } },
            series = new Object[]
            {
                new { name, type = "line", smooth = true, symbolSize = 4, areaStyle = new { opacity = 0.18 }, data = list.Select(selector).ToArray() },
            },
        };
    }
}
