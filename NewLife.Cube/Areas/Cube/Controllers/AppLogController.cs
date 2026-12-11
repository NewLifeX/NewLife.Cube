using System.ComponentModel;
using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Cube.Controllers;

/// <summary>应用日志</summary>
[DisplayName("应用日志")]
[CubeArea]
[Menu(0, false, Mode = MenuModes.Admin | MenuModes.Tenant)]
public class AppLogController : ReadOnlyEntityController<AppLog>
{
    static AppLogController()
    {
        //ListFields.TraceUrl("TraceId");
        //{
        //    var df = ListFields.GetField("TraceId") as ListField;
        //    df.DisplayName = "跟踪";
        //    df.Url = StarHelper.BuildUrl("{TraceId}");
        //    df.DataVisible = (e, f) => !(e as AppLog).TraceId.IsNullOrEmpty();
        //}
    }

    /// <summary>搜索</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<AppLog> Search(Pager p)
    {
        var appId = p["appId"].ToInt(-1);
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        var key = p["Q"];

        if (p.Sort.IsNullOrEmpty()) p.Sort = AppLog._.Id.Desc();

        return AppLog.Search(appId, start, end, key, p);
    }

    /// <summary>页面图表声明。应用日志以「成功率与失败原因」为核心</summary>
    /// <returns>图表列表</returns>
    protected override IList<ChartItem> GetChartItems() =>
    [
        new() { Key = "success", Title = L.T("Success ratio"), Mode = ChartModes.Card, Layout = new() { Span = 8, Height = 300 }, Refresh = 60, Builder = ctx => OnGetChart(ctx) },
        new() { Key = "actions", Title = L.T("Actions"), Mode = ChartModes.Card, Layout = new() { Span = 16, Height = 300 }, Refresh = 60, Builder = ctx => OnGetChart(ctx) },
    ];

    /// <summary>页面指标卡片声明。日志量、成功率、失败数一屏可见</summary>
    /// <returns>卡片列表</returns>
    protected override IList<CardItem> GetCardItems() =>
    [
        new() { Key = "total", Title = L.T("Total"), Icon = "document", Color = "#409EFF", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 60 },
        new() { Key = "success", Title = L.T("Success"), Icon = "circle-check", Color = "#67C23A", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 60 },
        new() { Key = "fail", Title = L.T("Failed"), Icon = "circle-close", Color = "#F56C6C", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 60 },
        new() { Key = "rate", Title = L.T("Success ratio"), Icon = "histogram", Color = "#909399", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 60 },
    ];

    /// <summary>一组数字卡片的数据。没有明细时回退到应用日志表的整体统计，避免空卡</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>指标字典</returns>
    protected override Object OnGetStats(StatsContext context)
    {
        var (start, end) = ResolveRange(context);
        var appId = context["appId"].ToInt(-1);
        var key = context.Keyword;

        var list = AppLog.Search(appId, start, end, key, new Pager { RetrieveTotalCount = false, PageSize = 10000 }).ToList();
        var total = list.Count;
        var hasDetail = total > 0;
        var success = hasDetail ? list.Count(e => e.Success) : total;
        var fail = hasDetail ? total - success : 0;
        var rate = success + fail > 0 ? Math.Round(success * 100.0 / (success + fail), 1) : 0;

        return new Dictionary<String, Object>
        {
            ["total"] = new { value = total.ToString("n0") },
            ["success"] = new { value = success.ToString("n0"), changeType = "up" },
            ["fail"] = new { value = fail.ToString("n0"), changeType = fail > 0 ? "down" : "up" },
            ["rate"] = new { value = rate.ToString("0.0") + "%", changeType = rate >= 99 ? "up" : rate >= 95 ? "warning" : "down" },
        };
    }

    /// <summary>单张图表的数据。明细为空时按应用维度给出分布，保证图表始终有内容</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>ECharts option；无数据返回 null</returns>
    protected override Object OnGetChart(ChartContext context)
    {
        var (start, end) = ResolveRange(context);
        var appId = context["appId"].ToInt(-1);
        var key = context.Keyword;

        var list = AppLog.Search(appId, start, end, key, new Pager { RetrieveTotalCount = false, PageSize = 10000 }).ToList();
        var empty = list.Count == 0;

        switch (context.Key?.ToLowerInvariant())
        {
            case "success":
                {
                    // 无明细：画「各应用日志量」环形图，而不是一张空饼
                    if (empty)
                    {
                        var apps = AppLog.FindAll(null, new Pager { RetrieveTotalCount = false, PageSize = 5000 })
                            .GroupBy(e => e.AppId)
                            .Select(g => new { name = App.Find(App._.Id == g.Key)?.Name ?? L.T("Unknown"), value = g.Count() })
                            .OrderByDescending(e => e.value).Take(8).ToList();
                        if (apps.Count == 0) return null;

                        return new
                        {
                            tooltip = new { trigger = "item" },
                            legend = new { bottom = "5%", left = "center", type = "scroll" },
                            series = new Object[] { new { type = "pie", radius = new[] { "45%", "70%" }, data = apps } },
                        };
                    }

                    var groups = list.GroupBy(e => e.Success ? L.T("Success") : L.T("Failed"))
                        .Select(g => new { name = g.Key, value = g.Count() }).ToList();
                    return new
                    {
                        tooltip = new { trigger = "item" },
                        legend = new { bottom = "5%", left = "center" },
                        series = new Object[] { new { type = "pie", radius = new[] { "45%", "70%" }, data = groups } },
                    };
                }
            case "actions":
                {
                    var groups = empty
                        ? AppLog.FindAll(null, new Pager { RetrieveTotalCount = false, PageSize = 5000 })
                            .GroupBy(e => e.Action.IsNullOrEmpty() ? L.T("Unknown") : e.Action)
                            .Select(g => new { name = g.Key, value = g.Count() })
                            .OrderByDescending(e => e.value).Take(10).ToList()
                        : list.GroupBy(e => e.Action.IsNullOrEmpty() ? L.T("Unknown") : e.Action)
                            .Select(g => new { name = g.Key, value = g.Count() })
                            .OrderByDescending(e => e.value).Take(10).ToList();
                    if (groups.Count == 0) return null;

                    return new
                    {
                        tooltip = new { trigger = "axis" },
                        grid = new { left = "3%", right = "4%", bottom = "3%", containLabel = true },
                        xAxis = new { type = "value", name = L.T("Count") },
                        yAxis = new { type = "category", data = groups.Select(e => e.name).Reverse().ToArray() },
                        series = new Object[] { new { type = "bar", data = groups.Select(e => e.value).Reverse().ToArray() } },
                    };
                }
            default:
                return null;
        }
    }

    /// <summary>解析查询区间，未传时默认最近 7 天</summary>
    private static (DateTime Start, DateTime End) ResolveRange(ChartContext context)
    {
        var start = context.Start;
        var end = context.End;
        if (start.Year < 2000) start = DateTime.Today.AddDays(-7);
        if (end.Year < 2000) end = DateTime.Today.AddDays(1);
        return (start, end);
    }
}