using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using NewLife.Cube.AI;
using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using NewLife.Cube.Widgets;
using NewLife.Cube.Widgets.System;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Serialization;
using NewLife.Web;
using XCode;
using XCode.Membership;
using XLog = XCode.Membership.Log;
using static XCode.Membership.Log;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>首页</summary>
[DisplayName("首页")]
[AdminArea]
[Menu(0, false, Icon = "HomeFilled", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class IndexController : ControllerBaseX, IPageDataContext
{
    private readonly IManageProvider _provider;
    private readonly IWebHostEnvironment _env;
    private readonly IAIService _ai;
    private readonly WidgetManager _widgetManager;

    static IndexController() => MachineInfo.RegisterAsync();

    /// <summary>实例化</summary>
    public IndexController(IManageProvider manageProvider, IWebHostEnvironment env, IAIService ai, WidgetManager widgetManager)
    {
        _provider = manageProvider;
        _env = env;
        _ai = ai;
        _widgetManager = widgetManager;
        PageSetting.EnableNavbar = false;
    }

    #region 可视化区（图表与指标卡片）
    /// <summary>页面可视化声明。服务器信息页给出实时内存曲线与运行指标卡</summary>
    /// <returns>charts 与 cards 两个键</returns>
    private IDictionary<String, Object> GetVisualItems() => new Dictionary<String, Object>
    {
        ["charts"] = new List<ChartItem>
        {
            new() { Key = "memory", Title = L.T("Memory usage"), Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 240 }, Refresh = 15, Builder = _ => BuildMemoryChart() },
            new() { Key = "threads", Title = L.T("Threads"), Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 240 }, Refresh = 15, Builder = _ => BuildThreadChart() },
        },
        ["cards"] = new List<CardItem>
        {
            new() { Key = "cpu", Title = L.T("CPU usage"), Icon = "data-line", Color = "#409EFF", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 10 },
            new() { Key = "memory", Title = L.T("Memory usage"), Icon = "histogram", Color = "#67C23A", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 10 },
            new() { Key = "process", Title = L.T("Process memory"), Icon = "box", Color = "#E6A23C", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 10 },
            new() { Key = "uptime", Title = L.T("Uptime"), Icon = "timer", Color = "#909399", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 30 },
        },
    };

    /// <summary>运行指标取数</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>指标字典</returns>
    private Object OnGetStats(StatsContext context)
    {
        var mi = MachineInfo.Current ?? new MachineInfo();
        try { mi.Refresh(); } catch { /* 采样失败沿用上次值 */ }

        var process = Process.GetCurrentProcess();
        var cpu = Math.Round(mi.CpuRate * 100, 1);
        var memPct = mi.Memory > 0 ? Math.Round((mi.Memory - mi.AvailableMemory) * 100.0 / mi.Memory, 1) : 0;

        return new Dictionary<String, Object>
        {
            ["cpu"] = new { value = cpu.ToString("0.0") + "%", changeType = cpu > 80 ? "down" : "up" },
            ["memory"] = new { value = memPct.ToString("0.0") + "%", changeType = memPct > 85 ? "down" : "up" },
            ["process"] = new { value = (process.WorkingSet64 / 1024 / 1024).ToString("n0") + "M" },
            ["uptime"] = new { value = TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(@"d\.hh\:mm") },
        };
    }

    /// <summary>运行采样：进程启动后按秒累积内存与线程数，供曲线图取最近窗口</summary>
    /// <remarks>进程内缓冲即可满足单机监控；多实例部署时各实例只看自己的采样。</remarks>
    internal sealed class RunSampler
    {
        /// <summary>保留的最大采样点数，约 10 分钟</summary>
        public const Int32 Capacity = 600;

        private readonly Object _lock = new();
        private readonly List<(DateTime Time, Double Used, Double Total, Int32 Threads, Int32 Pool)> _points = [];

        /// <summary>最近一次采样时间</summary>
        private DateTime _last = DateTime.MinValue;

        /// <summary>采样一次并返回窗口内的点</summary>
        /// <param name="window">保留时长</param>
        /// <returns>按时间升序的采样点</returns>
        public IList<(DateTime Time, Double Used, Double Total, Int32 Threads, Int32 Pool)> Sample(TimeSpan window)
        {
            var mi = MachineInfo.Current ?? new MachineInfo();
            try { mi.Refresh(); } catch { /* 采样失败沿用上次值 */ }

            var process = Process.GetCurrentProcess();
            try { process.Refresh(); } catch { /* 采样失败沿用上次值 */ }

            var point = (
                DateTime.Now,
                Math.Round((mi.Memory - mi.AvailableMemory) / 1024.0 / 1024.0, 0),
                Math.Round(mi.Memory / 1024.0 / 1024.0, 0),
                process.Threads.Count,
                ThreadPool.ThreadCount);

            return Append(point, window);
        }

        /// <summary>追加一个采样点并返回窗口内的点。同秒去重，超出容量丢最旧</summary>
        /// <param name="point">采样点</param>
        /// <param name="window">保留时长</param>
        /// <returns>按时间升序的采样点</returns>
        public IList<(DateTime Time, Double Used, Double Total, Int32 Threads, Int32 Pool)> Append(
            (DateTime Time, Double Used, Double Total, Int32 Threads, Int32 Pool) point,
            TimeSpan window)
        {
            lock (_lock)
            {
                // 同一秒内重复取数只保留一个点，避免定时刷新把窗口挤满
                if (_points.Count == 0 || point.Time - _last >= TimeSpan.FromSeconds(1))
                {
                    _points.Add(point);
                    _last = point.Time;
                }
                var over = _points.Count - Capacity;
                if (over > 0) _points.RemoveRange(0, over);

                var start = point.Time - window;
                var list = new List<(DateTime, Double, Double, Int32, Int32)>();
                foreach (var item in _points)
                {
                    if (item.Time >= start) list.Add(item);
                }
                // 窗口为空时至少给出当前点，保证首屏有图
                if (list.Count == 0) list.Add(point);

                return list;
            }
        }

        /// <summary>采样点总数</summary>
        public Int32 Count
        {
            get { lock (_lock) return _points.Count; }
        }
    }

    private static readonly RunSampler _sampler = new();

    /// <summary>内存曲线：内存已用与总量随时间变化</summary>
    /// <returns>ECharts option</returns>
    private static Object BuildMemoryChart()
    {
        var points = _sampler.Sample(TimeSpan.FromMinutes(10));

        return new
        {
            tooltip = new { trigger = "axis" },
            grid = new { left = "3%", right = "4%", top = 30, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = points.Select(e => e.Time.ToString("HH:mm:ss")).ToArray() },
            yAxis = new { type = "value", name = L.T("MB"), min = "dataMin - 2048", max = "dataMax + 1024" },
            series = new Object[]
            {
                new { name = L.T("Used"), type = "line", smooth = true, showSymbol = points.Count < 30, symbolSize = 4, areaStyle = new { opacity = 0.2 }, data = points.Select(e => e.Used).ToArray() },
                new { name = L.T("Total"), type = "line", lineStyle = new { type = "dashed", opacity = 0.6 }, data = points.Select(e => e.Total).ToArray() },
            },
        };
    }

    /// <summary>线程曲线：进程线程数与线程池线程数随时间变化，用于观察线程池是否堆积</summary>
    /// <returns>ECharts option</returns>
    private static Object BuildThreadChart()
    {
        var points = _sampler.Sample(TimeSpan.FromMinutes(10));

        return new
        {
            tooltip = new { trigger = "axis" },
            grid = new { left = "3%", right = "4%", top = 30, bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = points.Select(e => e.Time.ToString("HH:mm:ss")).ToArray() },
            yAxis = new { type = "value", name = L.T("Threads"), minInterval = 1 },
            series = new Object[]
            {
                new { name = L.T("Threads"), type = "line", smooth = true, showSymbol = points.Count < 30, symbolSize = 4, areaStyle = new { opacity = 0.2 }, data = points.Select(e => e.Threads).ToArray() },
                new { name = L.T("ThreadPool"), type = "line", lineStyle = new { type = "dashed", opacity = 0.6 }, data = points.Select(e => e.Pool).ToArray() },
            },
        };
    }
    #endregion

    /// <summary>首页</summary>
    /// <returns>已登录时进入后台，未登录时重定向到登录页</returns>
    //[EntityAuthorize(PermissionFlags.Detail)]
    [AllowAnonymous]
    [HttpGet("/api/[area]/[controller]")]
    public ActionResult Index()
    {
        var user = ManageProvider.Provider.TryLogin(HttpContext);
        // WebAPI版实体路由带 /api 前缀，回跳地址需还原为前端路由
        if (user == null) return RedirectToAction("Login", "User", new { r = (Request.Path + "").TrimApiPrefix() });

        //ViewBag.User = ManageProvider.User;
        //ViewBag.Config = SysConfig.Current;

        //// 工作台页面
        //var startPage = Request["page"];
        //if (startPage.IsNullOrEmpty()) startPage = Setting.Current.StartPage;

        //ViewBag.Main = startPage;

        //return View();
        return Json(0, "ok");
    }

    /// <summary>服务器信息</summary>
    /// <returns>服务器信息视图</returns>
    [DisplayName("服务器信息")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public ActionResult Main()
    {
        var result = BuildServerInfo(_env.ContentRootPath, HttpContext);
        //var res = result.ToOkApiResponse();
        return Json(0, null, result);
    }

    /// <summary>收集服务器信息（供页面展示与 AI 页面上下文共用，避免重复逻辑）</summary>
    /// <param name="contentRootPath">应用内容根目录（IWebHostEnvironment.ContentRootPath）</param>
    /// <param name="context">当前 HTTP 上下文，用于获取请求与连接信息</param>
    /// <returns>服务器信息对象</returns>
    private static Object BuildServerInfo(String contentRootPath, Microsoft.AspNetCore.Http.HttpContext context)
    {
        var req = context.Request;
        var conn = context.Connection;
        var gc = $"IsServerGC={GCSettings.IsServerGC},LatencyMode={GCSettings.LatencyMode}";
        var mi = MachineInfo.Current ?? new MachineInfo();
        var process = Process.GetCurrentProcess();
        var asm = Assembly.GetExecutingAssembly();
        var att = asm.GetCustomAttribute<TargetFrameworkAttribute>();
        var ver = att?.FrameworkDisplayName ?? att?.FrameworkName;
        var addrLocal = conn.LocalIpAddress;
        var addrRemote = conn.RemoteIpAddress;
        if (addrLocal != null && addrLocal.IsIPv4MappedToIPv6) addrLocal = addrLocal.MapToIPv4();
        if (addrRemote != null && addrRemote.IsIPv4MappedToIPv6) addrRemote = addrRemote.MapToIPv4();
        var userHost = context.GetUserHost();
        var result = new
        {
            system = req.GetRawUrl()?.AbsolutePath,
            path = contentRootPath,
            host = req.Headers["Host"],
            local = addrLocal + ":" + conn.LocalPort,
            remote = addrRemote + ":" + conn.RemotePort,
            application = process.ProcessName,
            applicationTitle = asm.GetCustomAttribute<AssemblyTitleAttribute>()?.Title
                ?? asm.GetCustomAttribute<AssemblyProductAttribute>()?.Product
                ?? process.ProcessName,

            version = ver,
            os = mi.OSName,
            osVersion = mi.OSVersion,
            machineId = mi.UUID,
            machineProduct = mi.Product,
            cpu = mi.Processor + " " + Environment.ProcessorCount + L.T(" cores, usage ") + mi.CpuRate.ToString("p0") + mi.Temperature + " ℃",
            openTime = TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(@"dd\.hh\:mm\:ss"),
            serverTime = DateTime.Now,
            memory = L.T("Physical: ") + (mi.AvailableMemory / 1024 / 1024).ToString("n0") + "M/" + (mi.Memory / 1024 / 1024).ToString("n0") + "M" + L.T("    Working/Committed: ") + (process.WorkingSet64 / 1024 / 1024).ToString("n0") + "M/@" + (process.PrivateMemorySize64 / 1024 / 1024).ToString("n0") + "M   GC: " + (GC.GetTotalMemory(false) / 1024 / 1024).ToString("n0") + "M",
            processTime = process.TotalProcessorTime.TotalSeconds.ToString("N2") + L.T("s since ") + process.StartTime.ToLocalTime().ToFullString(),
            gc = gc,
            //startTime = ApplicationManager.Load().StartTime.ToLocalTime().ToFullString()
        };
        return result;
    }

    /// <summary>收集当前页面数据上下文（服务器信息），供 AI 分析当前页面。实现 <see cref="IPageDataContext"/>，get_page_context 优先调用服务端实现</summary>
    /// <returns>服务器信息 JSON</returns>
    [HttpGet]
    public Task<String> GetPageDataContextAsync()
        => Task.FromResult(BuildServerInfo(_env.ContentRootPath, HttpContext).ToJson());

    /// <summary>监控数据。工作台性能曲线轮询接口，返回CPU/内存快照</summary>
    /// <returns>CPU/内存快照 JSON</returns>
    [DisplayName("监控数据")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public ActionResult MonitorData()
    {
        var mi = MachineInfo.Current ?? new MachineInfo();

        // MachineInfo 只在 Init 时采样一次，轮询接口必须主动刷新才能得到实时曲线
        try
        {
            mi.Refresh();
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        var cpu = Math.Round(mi.CpuRate * 100, 1);
        var memPct = mi.Memory > 0 ? Math.Round((mi.Memory - mi.AvailableMemory) * 100.0 / mi.Memory, 1) : 0;

        // 图表卡轮询契约：xs 为 X 轴新点数组，series 为各系列新数据数组，前端定时追加
        return Json(0, null, new
        {
            xs = new[] { DateTime.Now.ToString("HH:mm:ss") },
            series = new[]
            {
                new[] { cpu },
                new[] { memPct },
            },
            memUsed = (mi.Memory - mi.AvailableMemory) / 1024 / 1024,
            memTotal = mi.Memory / 1024 / 1024,
        });
    }

    /// <summary>工作台数据聚合（React 皮肤首页使用）。返回 KPI、快捷入口、个人信息、系统信息。
    /// 命名与 MVC 版工作台统一为 Dashboard（视图 Index/Dashboard）</summary>
    /// <returns>工作台聚合数据 JSON</returns>
    [DisplayName("工作台数据")]
    [EntityAuthorize]
    [HttpGet]
    public ActionResult Dashboard()
    {
        var user = ManageProvider.User;

        var mi = MachineInfo.Current ?? new MachineInfo();
        var process = Process.GetCurrentProcess();

        // KPI 指标（Widget 部件驱动，与 MVC 工作台同一套内置部件，增删内置部件自动同步）。
        // 默认排序走 WidgetManager（外部业务组件在魔方内置前，KPI 簇内业务新卡自然上浮）；用户隐藏项分到 hiddenKpis，供前端恢复面板
        var roleNames = user?.Roles?.Select(e => e.Name).ToList();
        var isAdmin = user?.Roles.Any(e => e.IsSystem) == true;
        var wm = _widgetManager;
        var layout = user != null ? wm.GetLayout(user.Id) : new Dictionary<String, WidgetLayout>();
        var kpis = new List<Object>();
        var hiddenKpis = new List<Object>();
        var kpiWidgets = wm.Scan().Values.Where(e => e.WidgetType == WidgetTypes.Kpi && wm.IsVisible(e, roleNames, isAdmin) && wm.IsEnabled(e));
        foreach (var info in wm.SortByDefault(kpiWidgets))
        {
            var d = wm.GetData(info);
            var value = d?.GetType().GetProperty("Value")?.GetValue(d) ?? "";
            var trend = d?.GetType().GetProperty("Trend")?.GetValue(d) ?? "";
            var url = d?.GetType().GetProperty("Url")?.GetValue(d) ?? "";
            var item = new { name = info.Name, label = L.T(info.Title), value, trend, color = info.Color ?? "blue", url };
            if (layout.TryGetValue(info.Name, out var itemLayout) && itemLayout.Hide) hiddenKpis.Add(item);
            else kpis.Add(item);
        }

        // 快捷入口：最近访问优先，菜单补足
        var links = new List<Object>();
        var urls = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
        if (user != null)
        {
            foreach (var item in QuickLinkWidget.GetRecent(user.Id))
            {
                var menu = ManageProvider.Menu?.FindByUrl(item.Url);
                if (menu == null || !menu.Visible || menu.Url.IsNullOrEmpty() || menu.Url.StartsWith("~/")) continue;
                if (!urls.Add(menu.Url)) continue;

                links.Add(new { Name = NewLife.Cube.Membership.MenuHelper.GetDisplayName(menu), Url = menu.Url, Icon = menu.Icon });
            }
        }
        if (links.Count < 8)
        {
            foreach (var menu in XCode.Membership.Menu.FindAllWithCache().Where(e => e.Visible && !e.Url.IsNullOrEmpty() && !e.Url.StartsWith("~/") && !e.Url.EqualIgnoreCase("/Admin/Index/Dashboard")).OrderByDescending(e => e.UpdateTime).ThenByDescending(e => e.Id))
            {
                if (links.Count >= 8) break;
                if (!urls.Add(menu.Url)) continue;

                links.Add(new { Name = NewLife.Cube.Membership.MenuHelper.GetDisplayName(menu), Url = menu.Url, Icon = menu.Icon });
            }
        }

        // 个人信息
        var u = user as User;
        Object profile = u == null ? null : new
        {
            u.Name,
            u.DisplayName,
            RoleNames = u.RoleNames,
            u.Online,
            u.Logins,
            LastLogin = u.LastLogin.Year > 2000 ? u.LastLogin.ToFullString() : "",
            u.LastLoginIP,
            RegisterTime = u.RegisterTime.Year > 2000 ? u.RegisterTime.ToFullString() : "",
        };

        // 系统信息
        var sysInfo = new Dictionary<String, Object>
        {
            [L.T("OS")] = $"{mi.OSName} {mi.OSVersion}",
            [L.T("Machine")] = $"{Environment.MachineName} / {Environment.UserName}",
            [L.T("Processor")] = $"{mi.Processor}, {Environment.ProcessorCount} cores",
            [L.T("Runtime")] = Assembly.GetExecutingAssembly().GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkDisplayName,
            [L.T("Application")] = $"{process.ProcessName}, {AssemblyX.GetAssemblies(null).Count()} assemblies",
            [L.T("Start time")] = DateTime.Now.AddMilliseconds(-Environment.TickCount64).ToFullString(),
        };

        // 内容部件（KPI 以外）：可见/隐藏分开返回，排序对齐 MVC WidgetManager.GetWidgets（组配置 + 用户布局）。
        // 图表卡（Monitor）数据体量大且前端独立轮询 MonitorData，此处只下发元数据；其余类型下发 GetData 数据
        Object BuildWidgetItem(WidgetAttribute info) => new
        {
            name = info.Name,
            title = L.T(info.Title),
            icon = info.Icon,
            cols = info.Cols,
            category = L.T(info.Category),
            widgetType = info.WidgetType.ToString(),
            data = info.WidgetType == WidgetTypes.Chart ? null : wm.GetData(info),
        };

        var widgets = wm.GetWidgets(roleNames, isAdmin, user?.Id ?? 0)
            .Where(e => e.WidgetType != WidgetTypes.Kpi)
            .Select(BuildWidgetItem)
            .ToList();
        var hiddenWidgets = wm.GetHiddenWidgets(user?.Id ?? 0, roleNames, isAdmin)
            .Where(e => e.WidgetType != WidgetTypes.Kpi)
            .Select(BuildWidgetItem)
            .ToList();

        return Json(0, null, new
        {
            user = new
            {
                name = user?.Name,
                displayName = (user as IUser)?.DisplayName,
                roles = (user as IUser)?.Roles?.Select(e => e.Name).ToList(),
            },
            kpis,
            hiddenKpis,
            widgets,
            hiddenWidgets,
            quickLinks = links,
            profile,
            sysInfo,
        });
    }

    #region 工作台布局
    /// <summary>读取当前用户工作台卡片布局（排序+隐藏）。Parameter 表按用户持久化（分类 Widget.Layout，Name=config，LongValue=JSON），对齐 MVC WidgetManager</summary>
    /// <returns>卡片名到布局项的字典（{name: {sort, hide}}）</returns>
    [DisplayName("工作台布局")]
    [EntityAuthorize]
    [HttpGet]
    public ActionResult GetWidgetLayout()
    {
        var userId = ManageProvider.User?.Id ?? 0;
        var layout = _widgetManager.GetLayout(userId);
        return Json(0, null, layout);
    }

    /// <summary>保存当前用户工作台卡片布局（排序+隐藏），合并为单行 Parameter 原子保存</summary>
    /// <param name="layout">卡片名到布局项的字典（{name: {sort, hide}}）</param>
    /// <returns>保存结果 JSON</returns>
    [DisplayName("保存工作台布局")]
    [EntityAuthorize]
    [HttpPost]
    public ActionResult SaveWidgetLayout(IDictionary<String, WidgetLayout> layout)
    {
        var userId = ManageProvider.User?.Id ?? 0;
        if (userId <= 0) return Json(401, L.T("Please sign in first."));
        if (layout == null || layout.Count == 0) return Json(1, L.T("The layout is empty."));

        _widgetManager.SaveLayout(userId, layout);
        return Json(0, null, "ok");
    }

    /// <summary>重置当前用户工作台卡片布局为默认（删除布局 Parameter 行）</summary>
    /// <returns>重置结果 JSON</returns>
    [DisplayName("重置工作台布局")]
    [EntityAuthorize]
    [HttpPost]
    public ActionResult ResetWidgetLayout()
    {
        var userId = ManageProvider.User?.Id ?? 0;
        if (userId > 0) _widgetManager.ResetLayout(userId);

        return Json(0, null, "ok");
    }
    #endregion

    #region AI 诊断
    /// <summary>AI 系统诊断。根据服务器运行指标生成健康诊断报告（SSE 流式输出）</summary>
    /// <returns>SSE 流式响应，逐段输出诊断报告</returns>
    [DisplayName("AI 系统诊断")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public async Task<ActionResult> AiDiagnose()
    {
        var set = CubeSetting.Current;
        if (!set.AISwitch) return Json(500, L.T("AI is not enabled. Please enable it in system settings."));

        var mi = MachineInfo.Current ?? new MachineInfo();
        var process = Process.GetCurrentProcess();

        // 查询过去 24h 错误数
        var now = DateTime.Now;
        var start = now.AddHours(-24);
        var errorCount = XCode.Membership.Log.FindCountByCreateTime(start, now);

        var sysInfo = new
        {
            cpu = $"{mi.CpuRate:P0}",
            temperature = mi.Temperature,
            memoryAvailable = $"{mi.AvailableMemory / 1024 / 1024:N0}M",
            memoryTotal = $"{mi.Memory / 1024 / 1024:N0}M",
            workingSet = $"{process.WorkingSet64 / 1024 / 1024:N0}M",
            openTime = TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(@"dd\.hh\:mm\:ss"),
            errorCount24h = errorCount,
            os = mi.OSName,
            machineName = Environment.MachineName,
        }.ToJson();

        // SSE 方式输出
        Response.Headers["Content-Type"] = "text/event-stream; charset=utf-8";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        // 发送元数据事件
        var metaJson = new { type = "meta", model = set.AIModel, thinking = false }.ToJson();
        await Response.WriteAsync($"data: {metaJson}\n\n", HttpContext.RequestAborted);
        await Response.Body.FlushAsync(HttpContext.RequestAborted);

        await foreach (var chunk in _ai.DiagnoseSystemStreamAsync(sysInfo, HttpContext.RequestAborted))
        {
            if (chunk.IsNullOrEmpty()) continue;
            var eventJson = new { type = "text", content = chunk }.ToJson();
            await Response.WriteAsync($"data: {eventJson}\n\n", HttpContext.RequestAborted);
            await Response.Body.FlushAsync(HttpContext.RequestAborted);
        }

        // 发送结束事件
        await Response.WriteAsync($"data: {{\"type\":\"done\"}}\n\n", HttpContext.RequestAborted);
        await Response.Body.FlushAsync(HttpContext.RequestAborted);

        return new EmptyResult();
    }
    #endregion

    /// <summary>服务器变量列表</summary>
    /// <returns>服务器变量与当前请求信息 JSON</returns>
    [DisplayName("服务器变量列表")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public ActionResult ServerVarList()
    {
        var req = HttpContext.Request;
        var list = new List<dynamic>();
        foreach (var kv in req.Headers)
        {
            var key = kv.Key;
            list.Add(new { name = key, value = SensitiveText.Mask(key, kv.Value.ToString()) });
        }
        var rqlist = new List<dynamic>();
        foreach (var pi in req.GetType().GetProperties())
        {
            var type = pi.PropertyType;
            if (pi.GetIndexParameters().Length > 0 || (type != typeof(String)
                                                  && type != typeof(Uri)
                                                  && type != typeof(PathString)
                                                  && type != typeof(HostString)
                                                  && !typeof(Boolean).IsAssignableFrom(type)
                                                  && !typeof(String).IsAssignableFrom(type)))
            {
                continue;
            }
            rqlist.Add(new { name = pi.Name, value = SensitiveText.Mask(pi.Name, req.GetValue(pi) + "") });
        }
        return Json(0, null, new { server = list, requestName = req.GetType().FullName, request = rqlist });
    }
    /// <summary>进程模块列表</summary>
    /// <param name="model">All全部,OnlyUser用户</param>
    /// <returns>进程模块 JSON</returns>
    [DisplayName("进程模块列表")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public ActionResult ProcessList(String? model)
    {
        var isAll = String.Equals("All", model, StringComparison.OrdinalIgnoreCase);
        var process = Process.GetCurrentProcess();
        var result = new List<dynamic>();
        foreach (ProcessModule item in process.Modules)
        {
            try
            {
                if (isAll || item.FileVersionInfo.CompanyName != "Microsoft Corporation")
                {
                    result.Add(new
                    {
                        name = item.ModuleName,
                        companyName = item.FileVersionInfo.CompanyName,
                        productName = item.FileVersionInfo.ProductName,
                        description = item.FileVersionInfo.FileDescription,
                        version = item.FileVersionInfo.FileVersion,
                        size = item.ModuleMemorySize,
                        fileName = item.FileName
                    });
                }
            }
            catch { }
        }
        return Json(0, null, result);
    }

    /// <summary>当前请求的会话项。值按名称脱敏，没有会话时返回空列表</summary>
    /// <returns>会话项 JSON</returns>
    [DisplayName("会话列表")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public async Task<ActionResult> SessionList()
    {
        var items = new List<Object>();
        var session = HttpContext.Features.Get<ISessionFeature>()?.Session;
        if (session != null)
        {
            try
            {
                // 先加载再读 Keys。未启用会话时 Load 抛 InvalidOperationException，按空列表处理
                await session.LoadAsync();
                foreach (var key in session.Keys)
                    items.Add(new { name = key, value = SensitiveText.Mask(key, session.GetString(key)) });
            }
            catch (InvalidOperationException)
            {
            }
        }

        var extraItems = new List<Object>();
        if (HttpContext.Items["Session"] is IDictionary<String, Object> extra)
        {
            foreach (var kv in extra)
                extraItems.Add(new { name = kv.Key, value = SensitiveText.Mask(kv.Key, kv.Value + "") });
        }

        return Json(0, null, new { count = items.Count + extraItems.Count, items, extra = extraItems });
    }

    /// <summary>内存缓存概览。只返回数量，不列出缓存值</summary>
    /// <returns>缓存数量 JSON</returns>
    [DisplayName("缓存概览")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public ActionResult CacheList()
    {
        var count = 0;
        if (HttpContext.RequestServices?.GetService<IMemoryCache>() is MemoryCache cache) count = cache.Count;
        return Json(0, null, new { count });
    }

    /// <summary>程序集列表</summary>
    /// <param name="model">All 全部模块，OnlyUser 仅用户模块</param>
    /// <returns>程序集列表 JSON</returns>
    [DisplayName("程序集列表")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public ActionResult AssemblyList(String? model)
    {
        var isAll = String.Equals("All", model, StringComparison.OrdinalIgnoreCase);
        var result = new List<dynamic>();
        AssemblyX[] asms = null;
        if (isAll)
            asms = AssemblyX.GetAssemblies(null).OrderBy(e => e.Name).OrderByDescending(e => e.Compile).ToArray();
        else
            asms = AssemblyX.GetMyAssemblies().OrderBy(e => e.Name).OrderByDescending(e => e.Compile).ToArray();
        foreach (var assembly in asms)
        {
            // 词表在模块初始化时注册；接口只反射元数据，需先触发一次，标题才能按当前语言翻译
            AssemblyLocalizationHelper.EnsureLocalization(assembly.Asm);

            result.Add(new
            {
                name = assembly.Name,
                title = L.T(assembly.Title),
                description = L.T(assembly.Description),
                fileVersion = assembly.FileVersion,
                version = assembly.Version,
                compileTime = assembly.Compile.ToFullString(),
                location = assembly.Asm.Location
            });
        }
        return Json(0, null, result);
    }

    /// <summary>重启</summary>
    /// <returns>重启结果 JSON</returns>
    [DisplayName("重启")]
    [EntityAuthorize((PermissionFlags)16)]
    [HttpPost]
    public ActionResult Restart()
    {
        //try
        {
            //AppDomain.Unload(AppDomain.CurrentDomain);
            //HttpContext.User = null;
            //HttpRuntime.UnloadAppDomain();
            //HostingEnvironment.InitiateShutdown();
            //ApplicationManager.GetApplicationManager().ShutdownAll();
            // 通过修改web.config时间来重启站点，稳定可靠
            var wc = "web.config".GetFullPath();
            System.IO.File.SetLastWriteTime(wc, DateTime.Now);
        }
        //catch { }

        return RedirectToAction(nameof(Main));
    }

    /// <summary>
    /// 释放内存，参考之前的Runtime方法
    /// </summary>
    /// <returns>释放内存结果 JSON</returns>
    [DisplayName("释放内存")]
    [EntityAuthorize((PermissionFlags)16)]
    [HttpGet]
    public ActionResult MemoryFree()
    {
        try
        {
            GC.Collect();

            // 释放当前进程所占用的内存
            var p = Process.GetCurrentProcess();
            SetProcessWorkingSetSize(p.Handle, -1, -1);
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        return RedirectToAction(nameof(Main));
    }

    [DllImport("kernel32.dll")]
    static extern Boolean SetProcessWorkingSetSize(IntPtr proc, Int32 min, Int32 max);

    /// <summary>
    /// 获取菜单树
    /// </summary>
    /// <returns>菜单树 JSON</returns>
    [EntityAuthorize]
    [HttpGet]
    public ActionResult GetMenuTree(String? module) => Json(0, null, GetMenu(module));

    private IList<MenuTree> GetMenu(String module)
    {
        var fact = ManageProvider.Menu;
        var menus = NewLife.Cube.Membership.MenuHelper.FilterAvailable(fact.Root.Childs);

        // 根据模块过滤菜单
        if (module.EqualIgnoreCase("base"))
        {
            // 直接取base下级，以及所有仅有二级的菜单
            var ms = menus.FirstOrDefault(e => e.Name.EqualIgnoreCase("base"))?.Childs ?? [];
            foreach (var item in menus)
            {
                if (!item.Name.EqualIgnoreCase("base") && item.Childs.All(e => e.Childs.Count == 0))
                {
                    ms.Add(item);
                }
            }
            menus = ms;
        }
        else if (!module.IsNullOrEmpty())
        {
            menus = menus.FirstOrDefault(e => e.Name.EqualIgnoreCase(module))?.Childs ?? [];
        }
        // module 为空时不做过滤，直接返回全部根级菜单

        // 跨宿主共享菜单数据时，过滤本站点未部署控制器的菜单
        menus = NewLife.Cube.Membership.MenuHelper.FilterAvailable(menus);

        // 如果顶级只有一层，并且至少有三级目录，则提升一级
        if (menus.Count == 1 && menus[0].Childs.All(m => m.Childs.Count > 0)) { menus = menus[0].Childs; }

        var menuTree = MenuTree.GetMenuTree(pMenuTree =>
        {
            // 左侧菜单展示所有可见菜单，不按角色权限过滤
            // 权限控制在 Controller/Action 层通过 EntityAuthorizeAttribute 实现
            var parent = fact.FindByID(pMenuTree.Id);
            var subMenus = parent?.Childs?.Where(m => m.Visible).ToList() as IList<IMenu>;
            return NewLife.Cube.Membership.MenuHelper.FilterAvailable(subMenus);
        }, list =>
        {
            if (list == null || list.Count == 0) return null;
            var menuList = (from menu in list
                            select new MenuTree
                            {
                                Id = menu.Id,
                                Name = menu.Name,
                                DisplayName = NewLife.Cube.Membership.MenuHelper.GetDisplayName(menu),
                                FullName = menu.FullName,
                                Url = menu.Url,
                                Icon = menu.Icon,
                                Visible = menu.Visible,
                                Searchable = NewLife.Cube.Membership.MenuHelper.IsSearchable(menu),
                                NewWindow = menu.NewWindow,
                                ParentId = menu.ParentId,
                                Permissions = NewLife.Cube.Membership.MenuHelper.GetPermissions(menu)
                            }).ToList();
            return menuList.Count > 0 ? menuList : null;
        }, menus);

        return menuTree;
    }

    /// <summary>页面可视化声明。服务器信息页给出实时内存曲线与运行指标卡</summary>
    /// <returns>charts 与 cards 两个键</returns>
    [DisplayName("Visual {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/meta")]
    public ApiResponse<Object> VisualMeta() => new() { Data = GetVisualItems() };

    /// <summary>运行指标取数。本控制器不是实体控制器，需要自带 chart/stats 端点</summary>
    /// <param name="key">指标组标识</param>
    /// <returns>指标字典</returns>
    [DisplayName("Stats {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/stats/{key}")]
    public Object VisualStats(String key) => OnGetStats(new StatsContext(key, GetVisualQuery()));

    /// <summary>单张图表取数</summary>
    /// <param name="key">图表标识</param>
    /// <returns>ECharts option</returns>
    [DisplayName("Chart {type}")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]/chart/{key}")]
    public Object VisualChart(String key) => key.ToLowerInvariant() switch
    {
        "memory" => BuildMemoryChart(),
        "threads" => BuildThreadChart(),
        _ => throw new XException("Chart [{0}] not found.", key),
    };

    /// <summary>图表与指标共用的查询条件（与列表页同一口径）</summary>
    /// <returns>参数字典</returns>
    private IDictionary<String, String> GetVisualQuery()
    {
        var dic = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in Request.Query) dic[item.Key] = item.Value.ToString();
        return dic;
    }

}
