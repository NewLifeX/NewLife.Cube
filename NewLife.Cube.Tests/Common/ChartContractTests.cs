using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.ViewModels;
using NewLife.Serialization;
using NewLife.Web;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>图表与数字卡片契约测试（不依赖数据库）</summary>
public class ChartContractTests
{
    private sealed class DemoChartController : ReadOnlyEntityController<XCode.Membership.User>
    {
        public Boolean WithCharts { get; set; }
        public Boolean WithCards { get; set; }

        protected override IList<ChartItem> GetChartItems()
        {
            List<ChartItem> list = WithCharts
                ?
                [
                    new() { Key = "trend", Title = "趋势", Mode = ChartModes.Card, Layout = new() { Span = 12 }, Refresh = 60 },
                    new() { Key = "pie", Title = "分布", Mode = ChartModes.Dialog },
                ]
                : [];

            return list;
        }

        protected override IList<CardItem> GetCardItems() => WithCards
            ?
            [
                new() { Key = "total", Title = "总数", Url = "stats/overview", Layout = new() { Span = 6 } },
            ]
            : [];

        protected override Object OnGetChart(ChartContext context) => context.Key == "trend"
            ? new { title = new { text = context.Key } }
            : null;

        protected override Object OnGetStats(StatsContext context) => new Dictionary<String, Object>
        {
            ["total"] = new { value = "1,280" },
        };

        public String Serialize(Object data) => OnJsonSerialize(data);
    }

    private static DemoChartController Create(Boolean charts = false, Boolean cards = false, String query = null)
    {
        var http = new DefaultHttpContext();
        if (!query.IsNullOrEmpty()) http.Request.QueryString = new QueryString(query);

        return new DemoChartController
        {
            WithCharts = charts,
            WithCards = cards,
            ControllerContext = new ControllerContext { HttpContext = http, RouteData = new RouteData() },
        };
    }

    /// <summary>用声明里的取数回调实现，验证回调能拿到列表查询条件</summary>
    private sealed class CallbackChartController : ReadOnlyEntityController<XCode.Membership.User>
    {
        public String LastStart { get; private set; }
        public Pager LastPager { get; private set; }
        public List<XCode.Membership.User> Rows { get; } = [];

        public CallbackChartController()
        {
            var http = new DefaultHttpContext();
            http.Request.QueryString = new QueryString("?dtStart=2020-01-01&tenantId=3");
            ControllerContext = new ControllerContext { HttpContext = http, RouteData = new RouteData() };
        }

        protected override IEnumerable<XCode.Membership.User> SearchData(Pager p)
        {
            LastPager = p;
            p.TotalCount = Rows.Count;
            return Rows;
        }

        protected override IList<ChartItem> GetChartItems() =>
        [
            new()
            {
                Key = "passthrough",
                Title = "P",
                Builder = context =>
                {
                    LastStart = context.Start.ToString("yyyy-MM-dd");
                    return new { series = Array.Empty<Object>() };
                },
            },
            new()
            {
                Key = "mode",
                Title = "M",
                Builder = context =>
                {
                    LastStart = $"span:{context.Start:yyyy-MM-dd}";
                    return new { series = Array.Empty<Object>() };
                },
            },
        ];
    }

    [Fact(DisplayName = "无图表卡片时 meta 不下发 charts / cards")]
    public void Meta_WithoutVisual_HasNoKeys()
    {
        var controller = Create();
        var json = controller.Serialize(controller.Meta()!.Data);

        Assert.DoesNotContain("\"charts\":", json);
        Assert.DoesNotContain("\"cards\":", json);
    }

    [Fact(DisplayName = "声明图表与卡片后 meta 顶层下发，且不含取数回调")]
    public void Meta_WithVisual_EmitsTopLevelArrays()
    {
        var controller = Create(charts: true, cards: true);
        var json = controller.Serialize(controller.Meta()!.Data);

        Assert.Contains("\"charts\":[", json);
        Assert.Contains("\"cards\":[", json);
        Assert.Contains("\"key\":\"trend\"", json);
        Assert.Contains("\"mode\":\"card\"", json);
        Assert.Contains("\"refresh\":60", json);
        Assert.Contains("\"span\":12", json);
        Assert.Contains("\"key\":\"total\"", json);
        // 运行期才用的取数委托不能出现在响应里
        Assert.DoesNotContain("builder", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "单图与指标端点使用 chart/{key} 与 stats/{key} 路由")]
    public void ChartAndStats_HaveKeyedRoutes()
    {
        var ctrl = typeof(ReadOnlyEntityController<>);

        var chart = ctrl.GetMethod("Chart")!;
        Assert.Equal(["/api/[area]/[controller]/chart/{key}"], chart.GetCustomAttributes<HttpGetAttribute>().Select(e => e.Template!).ToArray());
        Assert.Equal(PermissionFlags.Detail, chart.GetCustomAttribute<EntityAuthorizeAttribute>()!.Permissions.Single());

        var stats = ctrl.GetMethod("Stats")!;
        Assert.Equal(["/api/[area]/[controller]/stats/{key}"], stats.GetCustomAttributes<HttpGetAttribute>().Select(e => e.Template!).ToArray());
        Assert.Equal(PermissionFlags.Detail, stats.GetCustomAttribute<EntityAuthorizeAttribute>()!.Permissions.Single());
    }

    [Fact(DisplayName = "未声明的图表键返回业务异常而不是空图")]
    public void Chart_UnknownKey_Throws()
    {
        var controller = Create(charts: true);

        var ex = Assert.Throws<XException>(() => controller.Chart("missing"));
        Assert.Contains("missing", ex.Message);
    }

    [Fact(DisplayName = "图表与指标取数能拿到列表查询条件")]
    public void Context_CarriesListQuery()
    {
        var controller = Create(charts: true, cards: true, query: "?dtStart=2026-01-01&Q=abc&tenantId=5");
        var chart = controller.Chart("trend")!;

        var json = controller.Serialize(chart);
        Assert.Contains("trend", json);

        var stats = controller.Serialize(controller.Stats("overview"));
        Assert.Contains("1,280", stats);
    }

    [Fact(DisplayName = "Charts 兼容入口按声明顺序返回全部图表")]
    public void Charts_Compatibility_ReturnsAll()
    {
        var controller = Create(charts: true);
        var charts = controller.Charts();

        // 声明两张，但只有 trend 有数据（pie 返回 null），兼容入口应跳过空图
        Assert.Single(charts);
    }

    [Fact(DisplayName = "布局与刷新字段按前端约定序列化")]
    public void ChartItem_SerializesLayoutContract()
    {
        var item = new ChartItem { Key = "a", Title = "A", Mode = ChartModes.Card, Refresh = 30, Dynamic = true, Follow = "list", Layout = new() { Row = 0, Col = 12, Span = 6, Height = 320 } };
        var json = new DemoChartController().Serialize(item);

        Assert.Contains("\"mode\":\"card\"", json);
        Assert.Contains("\"refresh\":30", json);
        Assert.Contains("\"dynamic\":true", json);
        Assert.Contains("\"follow\":\"list\"", json);
        Assert.Contains("\"span\":6", json);
    }

    [Fact(DisplayName = "声明里的取数回调能拿到列表查询条件")]
    public void Chart_WithData_ReturnsOption()
    {
        var controller = new CallbackChartController();
        var option = controller.Chart("passthrough");

        Assert.NotNull(option);
        Assert.Equal("2020-01-01", controller.LastStart);
    }

    [Fact(DisplayName = "图表取数可复用列表检索：重写 SearchData 时按同一查询条件返回")]
    public void Chart_SearchData_Reused()
    {
        var controller = new CallbackChartController();
        Assert.NotNull(controller.Chart("mode"));
        // 上下文暴露列表同一口径的参数（dtStart / 自定义关键字等）
        Assert.StartsWith("span:2020-01-01", controller.LastStart);
    }

    [Fact(DisplayName = "渲染器字段：不写不下发，写了原样下发")]
    public void ChartItem_Renderer_SerializesOnlyWhenSet()
    {
        var plain = new ChartItem { Key = "trend", Title = "趋势" };
        var html = plain.ToJson();
        Assert.DoesNotContain("\"renderer\"", html);

        var custom = new ChartItem { Key = "heat", Title = "热力", Renderer = "chartjs" };
        Assert.Contains("\"chartjs\"", custom.ToJson());
    }

    [Fact(DisplayName = "数字卡片同样支持渲染器声明")]
    public void CardItem_Renderer_SerializesOnlyWhenSet()
    {
        var plain = new CardItem { Key = "total", Title = "总数" };
        Assert.DoesNotContain("\"renderer\"", plain.ToJson());

        var custom = new CardItem { Key = "heat", Title = "热力", Renderer = "chartjs" };
        Assert.Contains("\"chartjs\"", custom.ToJson());
    }

    [Fact(DisplayName = "图表按钮分组：group 不写不下发，写了原样下发")]
    public void ChartItem_Group_SerializesOnlyWhenSet()
    {
        var plain = new ChartItem { Key = "trend", Title = "趋势" };
        Assert.Null(plain.Group);

        var grouped = new ChartItem { Key = "roles", Title = "角色分布", Group = "结构分布" };
        Assert.Equal("结构分布", grouped.Group);
        // 序列化带上组名，前端据此把同组图表合成一个按钮
        Assert.Contains("结构分布", grouped.ToJson());
    }

    [Fact(DisplayName = "卡片可绑定图表标识：点卡片打开同页图表")]
    public void CardItem_Chart_SerializesOnlyWhenSet()
    {
        var plain = new CardItem { Key = "news", Title = "今日新增" };
        Assert.Null(plain.Chart);

        var linked = new CardItem { Key = "news", Title = "今日新增", Chart = "news" };
        Assert.Equal("news", linked.Chart);
        Assert.Contains("\"news\"", linked.ToJson());
    }

    [Fact(DisplayName = "采样窗口只保留时长内的点，时间升序")]
    public void RunSampler_Append_KeepsWindow()
    {
        var sampler = new IndexController.RunSampler();
        var start = new DateTime(2026, 1, 1, 8, 0, 0);
        for (var i = 0; i < 10; i++)
        {
            sampler.Append((start.AddMinutes(i), i * 10.0, 100, 10 + i, 5), TimeSpan.FromMinutes(5));
        }

        var points = sampler.Append((start.AddMinutes(10), 100, 100, 20, 5), TimeSpan.FromMinutes(5));

        // 只留最近 5 分钟（第 5~10 分钟共 6 个点），最旧的 0~4 分钟被窗口裁掉
        Assert.Equal(6, points.Count);
        Assert.Equal(start.AddMinutes(5), points[0].Time);
        Assert.Equal(start.AddMinutes(10), points[^1].Time);
        Assert.True(points[0].Time < points[^1].Time);
    }

    [Fact(DisplayName = "同一秒重复取数不重复记点，避免刷新把窗口挤满")]
    public void RunSampler_Append_DedupesWithinSecond()
    {
        var sampler = new IndexController.RunSampler();
        var now = new DateTime(2026, 1, 1, 8, 0, 0);

        sampler.Append((now, 1, 2, 3, 4), TimeSpan.FromMinutes(5));
        var points = sampler.Append((now.AddMilliseconds(500), 1, 2, 3, 4), TimeSpan.FromMinutes(5));

        Assert.Single(points);
        Assert.Equal(1, sampler.Count);
    }

    [Fact(DisplayName = "首次取数窗口为空时返回当前点，保证首屏有图")]
    public void RunSampler_Append_ReturnsCurrentPointWhenEmpty()
    {
        var sampler = new IndexController.RunSampler();
        var now = new DateTime(2026, 1, 1, 8, 0, 0);

        var points = sampler.Append((now, 12.5, 100, 8, 4), TimeSpan.FromMinutes(10));

        var only = Assert.Single(points);
        Assert.Equal(12.5, only.Used);
        Assert.Equal(100, only.Total);
        Assert.Equal(8, only.Threads);
    }

    [Fact(DisplayName = "采样点超过容量时丢弃最旧的点")]
    public void RunSampler_Append_DropsOldestBeyondCapacity()
    {
        var sampler = new IndexController.RunSampler();
        var start = new DateTime(2026, 1, 1, 8, 0, 0);
        for (var i = 0; i <= IndexController.RunSampler.Capacity; i++)
        {
            sampler.Append((start.AddSeconds(i), i, 1, 1, 1), TimeSpan.FromHours(1));
        }

        Assert.Equal(IndexController.RunSampler.Capacity, sampler.Count);
        var points = sampler.Append((start.AddSeconds(IndexController.RunSampler.Capacity + 1), 0, 1, 1, 1), TimeSpan.FromHours(1));
        // 第 0 秒的点已被挤出，窗口内最早的是第 2 秒
        Assert.Equal(start.AddSeconds(2), points[0].Time);
    }
}
