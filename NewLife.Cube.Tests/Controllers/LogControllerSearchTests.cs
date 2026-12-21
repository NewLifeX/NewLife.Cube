using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NewLife.Cube.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode;
using XLog = XCode.Membership.Log;
using Xunit;

namespace NewLife.Cube.Tests.Controllers;

/// <summary>日志搜索字段契约测试</summary>
public class LogControllerSearchTests
{
    [Fact(DisplayName = "日志搜索：类别/操作为下拉，用户字段走大基数模糊选择")]
    public void SearchFields_ExposeDropdownsAndUserPicker()
    {
        // 字段配置写在控制器静态构造中；反射读取基类静态属性不会触发子类静态构造，先显式执行
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(LogController).TypeHandle);

        var prop = typeof(LogController).GetProperty(
            "SearchFields",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.NotNull(prop);

        var fields = Assert.IsType<FieldCollection>(prop!.GetValue(null));

        var category = Assert.IsType<SearchField>(fields.GetField("Category"));
        Assert.NotNull(category.DataSource);

        var action = Assert.IsType<SearchField>(fields.GetField("Action"));
        Assert.NotNull(action.DataSource);

        var user = Assert.IsType<SearchField>(fields.GetField("UserId"));
        Assert.Equal("user", user.ItemType);
        Assert.Equal("User", user.DisplayName);
        Assert.Equal("user", user.ToDictionary()["itemType"]);

        var keyword = Assert.IsType<SearchField>(fields.GetField("Q"));
        Assert.Equal("Q", keyword.Name);
    }

    [Fact(DisplayName = "日志列表：TraceId 链接文字与地址交给请求期生成，不写死中文")]
    public void ListFields_TraceIdDefersLinkToRequest()
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(LogController).TypeHandle);

        var prop = typeof(LogController).GetProperty(
            "ListFields",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.NotNull(prop);

        var fields = Assert.IsType<FieldCollection>(prop!.GetValue(null));
        var trace = Assert.IsType<ListField>(fields.GetField("TraceId"));
        Assert.Equal("Trace", trace.DisplayName);
        Assert.Equal("_blank", trace.Target);
        Assert.True(trace.Url.IsNullOrEmpty());
        Assert.True(trace.Text.IsNullOrEmpty());
        Assert.NotNull(trace.DataVisible);
        Assert.False(trace.DataVisible!(new XLog { TraceId = "" }));
        Assert.True(trace.DataVisible!(new XLog { TraceId = "abc" }));
    }

    private sealed class EmptyLogController : LogController
    {
        protected override IEnumerable<XLog> Search(Pager p) => [];
        protected override Object OnGetStats(StatsContext context) => base.OnGetStats(context);
        public Object StatsWithQuery(String key, String query)
        {
            var http = new DefaultHttpContext();
            http.Request.QueryString = new QueryString(query);
            ControllerContext = new ControllerContext { HttpContext = http, RouteData = new RouteData() };
            return Stats(key);
        }
    }

    [Fact(DisplayName = "审计日志：overview 返回所有指标，空数据图表与未知图表可区分")]
    public void Visual_OverviewAndCharts_MatchDeclarationsAndEmptyReads()
    {
        var controller = new EmptyLogController();
        var cards = Assert.IsAssignableFrom<IList<CardItem>>(typeof(LogController).GetMethod("GetCardItems", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(controller, null));
        Assert.Equal(["total", "users", "fail", "rate"], cards.Take(4).Select(e => e.Key));
        Assert.All(cards.Take(4), e => Assert.Equal("stats/overview", e.Url));
        var stats = Assert.IsAssignableFrom<IDictionary<String, Object>>(controller.StatsWithQuery("overview", "?category=not-a-real-category"));
        Assert.Equal(cards.Take(4).Select(e => e.Key).Order(), stats.Keys.Order());

        var charts = Assert.IsAssignableFrom<IList<ChartItem>>(typeof(LogController).GetMethod("GetChartItems", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(controller, null));
        Assert.Equal(["actions", "category", "trend"], charts.Select(e => e.Key));
        var empty = controller.Chart("trend");
        Assert.NotNull(empty);
        Assert.NotNull(empty.GetType().GetProperty("series")?.GetValue(empty));
        Assert.Throws<XException>(() => controller.Chart("missing"));
    }
}
