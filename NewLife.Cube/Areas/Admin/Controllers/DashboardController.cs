using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>用户中心看板</summary>
/// <remarks>
/// 卡片与图表使用页面可视化区契约（见 Doc/Api/图表模块.md）：`/meta` 只声明，
/// 数据由每张卡自己的 `stats/{key}` / `chart/{key}` 取，一卡一请求。
///
/// **数据全部复用各业务页已有接口**（§4.3 跨页面复用）：
/// 用户指标取 `Admin/User/stats/overview`，登录趋势取 `Admin/User/chart/logins`，
/// 角色分布取 `Admin/User/chart/roles`，用户增长取 `Admin/User/chart/growth`，
/// 访问统计取 `Admin/UserStat/chart/logins`，日志指标与图表取 `Admin/Log/...`。
/// 因此本页除运行状态（内存）外**不新增任何取数逻辑**，业务口径改动只需改原页面。
/// </remarks>
[AdminArea]
[Description("用户中心看板，汇总用户、日志与运行状态。")]
[Menu(99, true, Icon = "DataBoard", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class DashboardController : ControllerBaseX
{
    #region 可视化区（图表与指标卡片）
    /// <summary>页面可视化声明。取数地址指向各业务页既有接口，不重复实现</summary>
    /// <returns>charts 与 cards 两个键</returns>
    private IDictionary<String, Object> GetVisualItems() => new Dictionary<String, Object>
    {
        ["cards"] = new List<CardItem>
        {
            // 复用 Admin/User/stats/overview：与用户页顶部那 4 张卡同一个接口
            new() { Key = "total", Title = L.T("Total users"), Icon = "user", Color = "#409EFF", Url = "/api/Admin/User/stats/overview", Link = "/Admin/User", Layout = new() { Span = 4 }, Refresh = 120 },
            new() { Key = "news", Title = L.T("New users today"), Icon = "plus", Color = "#67C23A", Url = "/api/Admin/User/stats/overview", Link = "/Admin/User", Layout = new() { Span = 4 }, Refresh = 300 },
            new() { Key = "online", Title = L.T("Online users"), Icon = "connection", Color = "#E6A23C", Url = "/api/Admin/User/stats/overview", Link = "/Admin/UserOnline", Layout = new() { Span = 4 }, Refresh = 60 },
            new() { Key = "actives", Title = L.T("Active users today"), Icon = "data-line", Color = "#F56C6C", Url = "/api/Admin/User/stats/overview", Link = "/Admin/User", Layout = new() { Span = 4 }, Refresh = 120 },
            // 复用 Admin/Log/stats/overview：与审计日志页顶部同一接口
            new() { Key = "logs", Title = L.T("Log count"), Icon = "document", Color = "#909399", Url = "/api/Admin/Log/stats/summary", Link = "/Admin/Log", Layout = new() { Span = 4 }, Refresh = 120 },
            new() { Key = "rate", Title = L.T("Success ratio"), Icon = "histogram", Color = "#409EFF", Url = "/api/Admin/Log/stats/summary", Link = "/Admin/Log", Layout = new() { Span = 4 }, Refresh = 120 },
        },
        ["charts"] = new List<ChartItem>
        {
            // 复用 Admin/User/chart/logins：30 天登录趋势，双轴折线
            new() { Key = "login", Title = L.T("Login trend (30 days)"), Url = "/api/Admin/User/chart/logins", Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 320 }, Refresh = 300 },
            // 复用 Admin/UserStat/chart/logins：key 与其 GetChartItems 声明的 logins 一致，改名会返回 Chart [key] not found
            new() { Key = "stat", Title = L.T("User statistics"), Url = "/api/Admin/UserStat/chart/logins", Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 320 }, Refresh = 300 },
            // 复用 Admin/User/chart/roles：角色分布环形
            new() { Key = "roles", Title = L.T("Users by role"), Url = "/api/Admin/User/chart/roles", Mode = ChartModes.Card, Layout = new() { Span = 8, Height = 300 }, Refresh = 300 },
            // 复用 Admin/Log/chart/actions；本页显式换成 AntV 渲染，验证同一接口可被不同库绘制
            new() { Key = "actions", Title = L.T("Top actions"), Url = "/api/Admin/Log/chart/actions", Mode = ChartModes.Card, Renderer = "antv", Layout = new() { Span = 8, Height = 300 }, Refresh = 120 },
            // 复用 Admin/Log/chart/category：日志分类占比
            new() { Key = "category", Title = L.T("Category ratio"), Url = "/api/Admin/Log/chart/category", Mode = ChartModes.Card, Layout = new() { Span = 8, Height = 300 }, Refresh = 120 },
            // 复用 Admin/User/chart/growth：月度新增（AntV 面积）
            new() { Key = "growth", Title = L.T("User growth by month"), Url = "/api/Admin/User/chart/growth", Mode = ChartModes.Card, Renderer = "antv", Layout = new() { Span = 12, Height = 300 }, Refresh = 300 },
            new() { Key = "memory", Title = L.T("Memory usage"), Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 300 }, Refresh = 15, Builder = _ => BuildMemoryChart() },
            // 弹窗：日志按天趋势（复用 Admin/Log/chart/trend）
            new() { Key = "logTrend", Title = L.T("Log trend"), Url = "/api/Admin/Log/chart/trend", Mode = ChartModes.Dialog },
        },
    };

    /// <summary>页面可视化声明</summary>
    /// <returns>charts 与 cards 两个键</returns>
    [DisplayName("Visual {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/meta")]
    public ApiResponse<Object> Meta() => new() { Data = GetVisualItems() };

    /// <summary>本页独占图表取数（运行状态）。其余图表复用各自业务页接口</summary>
    /// <param name="key">图表标识</param>
    /// <returns>ECharts option</returns>
    [DisplayName("Chart {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/chart/{key}")]
    public Object Chart(String key) => key?.ToLowerInvariant() switch
    {
        "memory" => BuildMemoryChart(),
        var _ => throw new XException("Chart [{0}] not found.", key),
    };

    /// <summary>运行状态：内存曲线</summary>
    /// <returns>ECharts option</returns>
    private static Object BuildMemoryChart()
    {
        var mi = MachineInfo.Current ?? new MachineInfo();
        try { mi.Refresh(); } catch { /* 采样失败沿用上次值 */ }

        var used = Math.Round((mi.Memory - mi.AvailableMemory) / 1024.0 / 1024.0, 0);
        var total = Math.Round(mi.Memory / 1024.0 / 1024.0, 0);
        var now = DateTime.Now.ToString("HH:mm:ss");

        return new
        {
            tooltip = new { trigger = "axis" },
            grid = new { left = "3%", right = "4%", top = 30, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = new[] { now } },
            yAxis = new { type = "value", name = L.T("MB"), min = "dataMin - 2048", max = "dataMax + 1024" },
            series = new Object[]
            {
                new { name = L.T("Used"), type = "line", smooth = true, symbolSize = 4, areaStyle = new { opacity = 0.2 }, data = new[] { used } },
                new { name = L.T("Total"), type = "line", lineStyle = new { type = "dashed", opacity = 0.6 }, data = new[] { total } },
            },
        };
    }
    #endregion
}
