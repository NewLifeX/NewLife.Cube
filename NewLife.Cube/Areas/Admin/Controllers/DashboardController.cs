using System.ComponentModel;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using NewLife.Log;
using NewLife.Web;
using XCode;
using XCode.Membership;
using XLog = XCode.Membership.Log;
using static XCode.Membership.Log;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>用户中心看板</summary>
/// <remarks>
/// 卡片与图表使用页面可视化区契约（见 Doc/Api/图表模块.md）：`/meta` 只声明，
/// 数据由每张卡自己的 `stats/{key}` / `chart/{key}` 取，一卡一请求。
/// 本页同时演示多个渲染器：多数图用默认的 ECharts，少数图显式声明 antv。
/// </remarks>
[AdminArea]
[Description("用户中心看板，汇总用户、日志、作业与运行状态。")]
[Menu(99, true, Icon = "DataBoard", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class DashboardController : ControllerBaseX
{
    #region 可视化区（图表与指标卡片）
    /// <summary>页面可视化声明。缺省渲染器为 ECharts，个别图声明 antv</summary>
    /// <returns>charts 与 cards 两个键</returns>
    private IDictionary<String, Object> GetVisualItems() => new Dictionary<String, Object>
    {
        ["cards"] = new List<CardItem>
        {
            new() { Key = "total", Title = L.T("Total users"), Icon = "user", Color = "#409EFF", Url = "stats/users", Layout = new() { Span = 4 } },
            new() { Key = "news", Title = L.T("New users today"), Icon = "plus", Color = "#67C23A", Url = "stats/users", Layout = new() { Span = 4 } },
            new() { Key = "online", Title = L.T("Online users"), Icon = "connection", Color = "#E6A23C", Url = "stats/users", Layout = new() { Span = 4 } },
            new() { Key = "actives", Title = L.T("Active users today"), Icon = "data-line", Color = "#F56C6C", Url = "stats/users", Layout = new() { Span = 4 } },
            new() { Key = "logs", Title = L.T("Log count"), Icon = "document", Color = "#909399", Url = "stats/logs", Layout = new() { Span = 4 } },
            new() { Key = "rate", Title = L.T("Success ratio"), Icon = "histogram", Color = "#409EFF", Url = "stats/logs", Layout = new() { Span = 4 } },
        },
        ["charts"] = new List<ChartItem>
        {
            // ECharts：双轴折线，主渲染器的强项
            new() { Key = "login", Title = L.T("Login trend (30 days)"), Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 320 }, Refresh = 120 },
            // AntV：堆叠面积，统计对比更精致
            new() { Key = "growth", Title = L.T("User growth"), Mode = ChartModes.Card, Renderer = "antv", Layout = new() { Span = 12, Height = 320 }, Refresh = 120 },
            // ECharts：环形
            new() { Key = "roles", Title = L.T("Role ratio"), Mode = ChartModes.Card, Layout = new() { Span = 8, Height = 300 }, Refresh = 300 },
            // AntV：分组柱
            new() { Key = "actions", Title = L.T("Top actions"), Mode = ChartModes.Card, Renderer = "antv", Layout = new() { Span = 8, Height = 300 }, Refresh = 300 },
            // ECharts：成功率环形
            new() { Key = "success", Title = L.T("Success ratio"), Mode = ChartModes.Card, Layout = new() { Span = 8, Height = 300 }, Refresh = 120 },
            // AntV：仪表盘，作业健康度
            new() { Key = "health", Title = L.T("Job health"), Mode = ChartModes.Card, Layout = new() { Span = 8, Height = 300 }, Refresh = 60 },
            // ECharts：采样曲线
            new() { Key = "memory", Title = L.T("Memory usage"), Mode = ChartModes.Card, Layout = new() { Span = 16, Height = 300 }, Refresh = 15 },
            // ECharts：地图放弹窗，避免首屏过重
            new() { Key = "area", Title = L.T("Area distribution on map"), Mode = ChartModes.Dialog },
        },
    };

    /// <summary>指标卡取数。按 key 分组，同一组卡片共用一次请求</summary>
    /// <param name="key">指标组标识</param>
    /// <returns>指标字典</returns>
    [DisplayName("Stats {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/stats/{key}")]
    public Object Stats(String key) => key?.ToLowerInvariant() switch
    {
        "users" => BuildUserStats(),
        "logs" => BuildLogStats(),
        var _ => throw new XException("Stats [{0}] not found.", key),
    };

    /// <summary>单张图表取数</summary>
    /// <param name="key">图表标识</param>
    /// <returns>ECharts option 或 AntV 配置</returns>
    [DisplayName("Chart {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/chart/{key}")]
    public Object Chart(String key) => key?.ToLowerInvariant() switch
    {
        "login" => BuildLoginTrend(),
        "growth" => BuildGrowthAntv(),
        "roles" => BuildRolePie(),
        "actions" => BuildTopActionsAntv(),
        "success" => BuildSuccessPie(),
        "health" => BuildHealthGaugeAntv(),
        "memory" => BuildMemoryChart(),
        "area" => BuildAreaMap(),
        var _ => throw new XException("Chart [{0}] not found.", key),
    };

    /// <summary>页面可视化声明</summary>
    /// <returns>charts 与 cards 两个键</returns>
    [DisplayName("Visual {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/meta")]
    public ApiResponse<Object> Meta() => new() { Data = GetVisualItems() };

    #region 取数实现
    private Object BuildUserStats()
    {
        using var span = DefaultTracer.Instance?.NewSpan(nameof(BuildUserStats));
        var today = DateTime.Today;

        return new Dictionary<String, Object>
        {
            ["total"] = new { value = XCode.Membership.User.Meta.Count.ToString("n0") },
            ["news"] = new { value = CountUsers(today, today.AddDays(1)).ToString("n0") },
            ["online"] = new { value = CountOnlineUsers().ToString("n0") },
            ["actives"] = new { value = CountActiveUsers(today).ToString("n0") },
        };
    }

    private static Int32 CountUsers(DateTime start, DateTime end)
    {
        try
        {
            return (Int32)XCode.Membership.User.FindCount(XCode.Membership.User._.RegisterTime.Between(start, end), null, null, 0, 0);
        }
        catch { return 0; }
    }

    private static Int32 CountOnlineUsers()
    {
        try { return UserOnline.Meta.Count; } catch { return 0; }
    }

    private static Int32 CountActiveUsers(DateTime day)
    {
        try
        {
            var start = day;
            var end = day.AddDays(1);
            return (Int32)XLog.FindCount(XLog._.CreateTime.Between(start, end) & XLog._.Action == LogActions.Login, null, null, 0, 0);
        }
        catch { return 0; }
    }

    private Object BuildLogStats()
    {
        var (start, end) = (DateTime.Today.AddDays(-7), DateTime.Today.AddDays(1));
        var total = 0;
        var fail = 0;
        try
        {
            total = (Int32)XLog.FindCount(XLog._.CreateTime.Between(start, end), null, null, 0, 0);
            fail = (Int32)XLog.FindCount(XLog._.CreateTime.Between(start, end) & XLog._.Success == false, null, null, 0, 0);
        }
        catch { /* 日志表不可用时给 0，不阻断看板 */ }

        var rate = total > 0 ? Math.Round((total - fail) * 100.0 / total, 1) : 0;
        return new Dictionary<String, Object>
        {
            ["logs"] = new { value = total.ToString("n0") },
            ["rate"] = new { value = rate.ToString("0.0") + "%", changeType = rate >= 99 ? "up" : rate >= 95 ? "warning" : "down" },
        };
    }

    /// <summary>登录趋势：近 30 天登录次数与活跃用户，双 Y 轴</summary>
    private Object BuildLoginTrend()
    {
        var (start, end) = (DateTime.Today.AddDays(-30), DateTime.Today.AddDays(1));
        var days = new List<DateTime>();
        for (var d = start; d < end; d = d.AddDays(1)) days.Add(d);

        var logins = new Dictionary<DateTime, Int32>();
        var actives = new Dictionary<DateTime, Int32>();
        try
        {
            var list = XLog.FindAll(XLog._.CreateTime.Between(start, end), null, null, 0, 0);
            foreach (var g in list.GroupBy(e => e.CreateTime.Date))
            {
                logins[g.Key] = g.Count();
                actives[g.Key] = g.Select(e => e.UserName).Where(e => !e.IsNullOrEmpty()).Distinct().Count();
            }
        }
        catch { /* 日志表不可用：给出空曲线而不是报错 */ }

        return new
        {
            tooltip = new { trigger = "axis" },
            legend = new { top = 0, data = new[] { L.T("Sign-ins"), L.T("Active") } },
            grid = new { left = "3%", right = "4%", top = 40, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = days.Select(e => e.ToString("MM-dd")).ToArray() },
            yAxis = new Object[]
            {
                new { type = "value", name = L.T("Sign-ins") },
                new { type = "value", name = L.T("Users"), position = "right" },
            },
            series = new Object[]
            {
                new { name = L.T("Sign-ins"), type = "line", smooth = true, symbolSize = 4, areaStyle = new { opacity = 0.18 }, data = days.Select(e => logins.TryGetValue(e, out var v) ? v : 0).ToArray() },
                new { name = L.T("Active"), type = "line", smooth = true, symbolSize = 4, yAxisIndex = 1, data = days.Select(e => actives.TryGetValue(e, out var v) ? v : 0).ToArray() },
            },
        };
    }

    /// <summary>用户增长：AntV 堆叠面积（新用户 / 其他）</summary>
    private Object BuildGrowthAntv()
    {
        var (start, end) = (DateTime.Today.AddDays(-30), DateTime.Today.AddDays(1));
        var data = new List<Object>();
        for (var d = start; d < end; d = d.AddDays(1))
        {
            var news = CountUsers(d, d.AddDays(1));
            data.Add(new { date = d.ToString("MM-dd"), type = L.T("New users"), value = news });
            data.Add(new { date = d.ToString("MM-dd"), type = L.T("Others"), value = Math.Max(0, CountUsers(start, d.AddDays(1)) - news) / 100.0 });
        }

        return new
        {
            type = "Area",
            options = new
            {
                data,
                xField = "date",
                yField = "value",
                seriesField = "type",
                isStack = true,
                smooth = true,
                legend = new { position = "top" },
                xAxis = new { tickCount = 8 },
            },
        };
    }

    /// <summary>角色分布：ECharts 环形</summary>
    private Object BuildRolePie()
    {
        var list = new List<Object>();
        try
        {
            var users = XCode.Membership.User.FindAll(null, null, null, 0, 0);
            foreach (var g in users.GroupBy(e => e.Role?.Name ?? L.T("Unknown")).OrderByDescending(e => e.Count()).Take(8))
            {
                list.Add(new { name = g.Key, value = g.Count() });
            }
        }
        catch { /* 用户表不可用：空饼图 */ }

        return new
        {
            tooltip = new { trigger = "item", formatter = "{b}: {c} ({d}%)" },
            legend = new { bottom = 0, type = "scroll", itemWidth = 10, itemHeight = 10, textStyle = new { fontSize = 11 } },
            series = new Object[]
            {
                new
                {
                    type = "pie",
                    radius = new[] { "38%", "62%" },
                    center = new[] { "50%", "46%" },
                    label = new { show = true, position = "inside", formatter = "{d}%", fontSize = 11 },
                    labelLine = new { show = false },
                    data = list,
                },
            },
        };
    }

    /// <summary>操作 TOP：AntV 分组柱</summary>
    private Object BuildTopActionsAntv()
    {
        var data = new List<Object>();
        try
        {
            var (start, end) = (DateTime.Today.AddDays(-7), DateTime.Today.AddDays(1));
            var list = XLog.FindAll(XLog._.CreateTime.Between(start, end), null, null, 0, 0);
            foreach (var g in list.GroupBy(e => e.Action.IsNullOrEmpty() ? L.T("Unknown") : e.Action).OrderByDescending(e => e.Count()).Take(8))
            {
                data.Add(new { action = g.Key, value = g.Count() });
            }
        }
        catch { /* 日志表不可用：空柱图 */ }

        return new
        {
            type = "Column",
            options = new
            {
                data,
                xField = "action",
                yField = "value",
                columnWidthRatio = 0.6,
                label = new { position = "top" },
                xAxis = new { label = new { autoRotate = true, autoHide = true } },
            },
        };
    }

    /// <summary>成功率：ECharts 环形</summary>
    private Object BuildSuccessPie()
    {
        var (success, fail) = (0, 0);
        try
        {
            var (start, end) = (DateTime.Today.AddDays(-7), DateTime.Today.AddDays(1));
            success = (Int32)XLog.FindCount(XLog._.CreateTime.Between(start, end) & XLog._.Success == true, null, null, 0, 0);
            fail = (Int32)XLog.FindCount(XLog._.CreateTime.Between(start, end) & XLog._.Success == false, null, null, 0, 0);
        }
        catch { /* 日志表不可用 */ }

        return new
        {
            tooltip = new { trigger = "item", formatter = "{b}: {c} ({d}%)" },
            legend = new { bottom = 0 },
            series = new Object[]
            {
                new
                {
                    type = "pie",
                    radius = new[] { "45%", "68%" },
                    label = new { show = true, position = "inside", formatter = "{d}%", fontSize = 11 },
                    labelLine = new { show = false },
                    data = new Object[]
                    {
                        new { name = L.T("Success"), value = success },
                        new { name = L.T("Failed"), value = fail },
                    },
                },
            },
        };
    }

    /// <summary>作业健康度：仪表盘（近 24 小时应执行作业的启用比例）</summary>
    private Object BuildHealthGaugeAntv()
    {
        var (total, enable) = (0, 0);
        try
        {
            var list = CronJob.FindAll(null, null, null, 0, 0);
            total = list.Count;
            enable = list.Count(e => e.Enable);
        }
        catch { /* 作业表不可用 */ }

        var percent = total > 0 ? enable * 100.0 / total : 0;

        return new
        {
            tooltip = new { formatter = "{b}: {c}%" },
            series = new Object[]
            {
                new
                {
                    type = "gauge",
                    startAngle = 210,
                    endAngle = -30,
                    min = 0,
                    max = 100,
                    progress = new { show = true, width = 14 },
                    axisLine = new { lineStyle = new { width = 14 } },
                    axisTick = new { show = false },
                    splitLine = new { length = 10, lineStyle = new { width = 1 } },
                    axisLabel = new { distance = 18, fontSize = 10 },
                    pointer = new { width = 4 },
                    detail = new
                    {
                        valueAnimation = true,
                        formatter = "{value}%",
                        fontSize = 22,
                        offsetCenter = new Object[] { 0, "60%" },
                    },
                    title = new { offsetCenter = new Object[] { 0, "88%" }, fontSize = 12 },
                    data = new[] { new { value = Math.Round(percent, 0), name = L.T("Enabled ratio") } },
                },
            },
        };
    }

    /// <summary>内存曲线：进程内采样窗口（与系统首页共用同一实现思路）</summary>
    private static Object BuildMemoryChart()
    {
        var mi = MachineInfo.Current ?? new MachineInfo();
        try { mi.Refresh(); } catch { /* 采样失败沿用上次值 */ }

        var used = Math.Round((mi.Memory - mi.AvailableMemory) / 1024.0 / 1024.0, 0);
        var total = Math.Round(mi.Memory / 1024.0 / 1024.0, 0);
        var process = Process.GetCurrentProcess();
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

    /// <summary>地区分布：各省省级行政区数量着色</summary>
    private Object BuildAreaMap()
    {
        var values = new List<Object>();
        try
        {
            var provinces = XCode.Membership.Area.FindAll(XCode.Membership.Area._.ParentId == 0, null, null, 0, 0);
            foreach (var g in provinces.GroupBy(e => e.Name))
            {
                values.Add(new { name = g.Key, value = g.Count() });
            }
        }
        catch { /* 地区表不可用 */ }

        return new
        {
            tooltip = new { trigger = "item", formatter = "{b}: {c}" },
            visualMap = new { min = 0, max = 50, left = "left", bottom = 20, text = new[] { L.T("High"), L.T("Low") }, calculable = true },
            series = new Object[]
            {
                new { name = L.T("Provinces"), type = "map", map = "china", roam = true, data = values },
            },
        };
    }
    #endregion
    #endregion
}
