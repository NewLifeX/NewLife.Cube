using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Net;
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
        Assert.Equal("Trace", trace.Header);
        Assert.Equal("_blank", trace.Target);
        Assert.True(trace.Url.IsNullOrEmpty());
        Assert.True(trace.Text.IsNullOrEmpty());
        Assert.NotNull(trace.DataVisible);
        Assert.False(trace.DataVisible!(new XLog { TraceId = "" }));
        Assert.True(trace.DataVisible!(new XLog { TraceId = "abc" }));
    }

    [Fact(DisplayName = "日志列表：下发 CreateIP 与后端计算的 CreateAddress")]
    public void ListFields_ExposeIPAndAddress()
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(LogController).TypeHandle);

        var prop = typeof(LogController).GetProperty(
            "ListFields",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        var fields = Assert.IsType<FieldCollection>(prop!.GetValue(null));

        var names = fields.Select(e => e.Name).ToList();
        var ipIndex = names.FindIndex(name => name.EqualIgnoreCase("CreateIP"));
        var addressIndex = names.FindIndex(name => name.EqualIgnoreCase("CreateAddress"));
        Assert.True(ipIndex >= 0 && addressIndex > ipIndex);

        var ip = Assert.IsType<ListField>(fields.GetField("CreateIP"));
        Assert.Equal("IP address", ip.DisplayName);
        Assert.Equal("IP address", ip.Header);

        var address = Assert.IsType<ListField>(fields.GetField("CreateAddress"));
        Assert.Equal("Physical address", address.DisplayName);
        Assert.Equal("Physical address", address.Header);
        Assert.Equal(typeof(String), address.Type);
        Assert.NotNull(address.GetValue);

        var prev = NetHelper.IpResolver;
        try
        {
            NetHelper.IpResolver = new StubIpResolver();
            Assert.Equal("测试物理地址", address.GetValue!(new XLog { CreateIP = "8.8.8.8" }));
        }
        finally
        {
            NetHelper.IpResolver = prev;
        }
    }

    [Fact(DisplayName = "日志列表：固定字段读取顺序，隐藏关联列并使用详细内容列头")]
    public void ListFields_FollowAuditReadOrder()
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(LogController).TypeHandle);

        var prop = typeof(LogController).GetProperty(
            "ListFields",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        var fields = Assert.IsType<FieldCollection>(prop!.GetValue(null));

        Assert.Equal(
            ["Category", "Action", "Success", "Remark", "TraceId", "UserName", "CreateIP", "CreateAddress", "CreateTime"],
            fields.Select(e => e.Name));
        Assert.Null(fields.GetField("LinkId"));

        var remark = Assert.IsType<ListField>(fields.GetField("Remark"));
        Assert.Equal("Detail content", remark.DisplayName);
        Assert.Equal("Detail content", remark.Header);
        Assert.Equal(260, remark.MinWidth);
        Assert.Equal(300, remark.MaxWidth);

        var trace = Assert.IsType<ListField>(fields.GetField("TraceId"));
        Assert.Equal("Trace", trace.Header);
    }

    [Fact(DisplayName = "日志列表：列宽区间让详情列收窄，1440 视口九列可同屏")]
    public void ListFields_WidthRangesKeepDetailCompact()
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(LogController).TypeHandle);

        var prop = typeof(LogController).GetProperty(
            "ListFields",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        var fields = Assert.IsType<FieldCollection>(prop!.GetValue(null));
        var widths = fields.Select(e => Assert.IsType<ListField>(e)).ToList();

        Assert.Equal([84, 88, 84, 260, 60, 92, 110, 124, 80], widths.Select(e => e.MinWidth));
        Assert.Equal([140, 140, 104, 300, 100, 130, 140, 150, 160], widths.Select(e => e.MaxWidth));

        var remark = widths.Single(e => e.Name == "Remark");
        Assert.InRange(remark.MinWidth, 240, 300);
        Assert.InRange(remark.MaxWidth, 280, 360);

        // 选择列 46、行操作列 84 是 Vue CubeTableGrid 的固定占位；1440 视口内容宽约 1158。
        // 其余列按最小宽、详情按最大宽也放得下，保证长详情不会把后段列挤出视口。
        var budget = widths.Where(e => e.Name != "Remark").Sum(e => e.MinWidth) + remark.MaxWidth + 46 + 84;
        Assert.True(budget <= 1158, $"审计日志列宽预算 {budget}px 超过 1440 视口内容宽度 1158px");
    }

    private sealed class StubIpResolver : IIPResolver
    {
        public String GetAddress(IPAddress addr) => "测试物理地址";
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
