using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using NewLife.Common;
using NewLife.Cube.AI;
using NewLife.Cube.Charts;
using NewLife.Cube.Extensions;
using NewLife.Cube.Membership;
using NewLife.Cube.ViewModels;
using NewLife.Cube.Widgets;
using NewLife.Log;
using NewLife.Reflection;
using NewLife.Serialization;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>首页</summary>
[DisplayName("首页")]
[AdminArea]
[Menu(0, false, Icon = "fa-home")]
public class IndexController : ControllerBaseX, IPageDataContext
{
    private readonly IManageProvider _provider;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly IAIService _ai;
    private readonly WidgetManager _widgetManager;

    static IndexController() => MachineInfo.RegisterAsync();

    private IndexController() => PageSetting.EnableNavbar = false;

    /// <summary>实例化</summary>
    /// <param name="manageProvider">管理器提供者，用于登录态与用户信息</param>
    /// <param name="appLifetime">应用生命周期，重启动作使用</param>
    /// <param name="ai">AI 服务，供系统诊断使用</param>
    /// <param name="widgetManager">工作台组件管理器</param>
    public IndexController(IManageProvider manageProvider, IHostApplicationLifetime appLifetime, IAIService ai, WidgetManager widgetManager) : this()
    {
        _provider = manageProvider;
        _applicationLifetime = appLifetime;
        _ai = ai;
        _widgetManager = widgetManager;
    }

    /// <summary>首页</summary>
    /// <returns>已登录时返回框架页，未登录时重定向到登录页</returns>
    [AllowAnonymous]
    public ActionResult Index()
    {
        var user = _provider.TryLogin(HttpContext);
        if (user == null) return RedirectToAction("Login", "User", new { r = Request.GetEncodedPathAndQuery() });

        ViewBag.User = _provider.Current;
        ViewBag.Config = SysConfig.Current;

        //!!! 租户切换
        var set = CubeSetting.Current;
        var tenantId = Request.Query["TenantId"].ToInt(-1);
        if (tenantId >= 0 && set.EnableTenant)
        {
            // 管理后台（AdminBackend）仅系统管理员可切换；普通用户仅能切换到其所属的有效租户
            if (tenantId.GetTenantMode() == TenantMode.AdminBackend)
            {
                if (user is IUser iu && iu.Roles.Any(e => e.IsSystem))
                {
                    HttpContext.SaveTenant(0);
                    return Redirect("/Admin");
                }
            }
            else if (TenantAccessPolicy.IsMember(tenantId, user))
            {
                var tenant = Tenant.FindById(tenantId);

                XTrace.WriteLine(L.TLog("User [{0}] switched to tenant [{1}/{2}]", user, tenant?.Name ?? L.TLog("System administrator"), tenant?.Code ?? "0"));

                // 切换租户，保存到Cookie
                HttpContext.SaveTenant(tenantId);

                return Redirect("/Admin");
            }
        }

        // 工作台页面
        var startPage = Request.GetRequestValue("page");
        if (startPage.IsNullOrEmpty()) startPage = CubeSetting.Current.StartPage;

        ViewBag.Main = startPage;

        // Tabler 为整页导航皮肤，直接进入起始页，避免 /Admin 只渲染服务器信息
        if (set.Skin.EqualIgnoreCase("Tabler") && String.IsNullOrEmpty(Request.Query["page"]) && String.IsNullOrEmpty(Request.Query["module"]))
            return Redirect(startPage);

        var module = Request.GetRequestValue("module");
        //var modules = (user as User)?.GetModules();
        ViewBag.Menus = GetMenu(module);
        // 菜单搜索数据随外壳页面下发，前端本地模糊搜索，不再额外请求接口
        if (set.EnableMenuSearch) ViewBag.MenuSearch = GetMenuSearch();

        var uAgent = Request.Headers["User-Agent"] + "";
        var isMobile = uAgent.Contains("Android") || uAgent.Contains("iPhone") || uAgent.Contains("iPad");

        return isMobile ? View("MCubeIndex") : View("CubeIndex");
    }

    /// <summary>工作台。聚合注册的工作台组件（Widget）渲染仪表盘首页，所有登录用户可访问，组件内按角色过滤</summary>
    /// <returns>工作台视图</returns>
    [DisplayName("工作台")]
    // 工作台是登录后的首页，普通用户也需访问；组件内容由 WidgetManager 按角色过滤
    [EntityAuthorize]
    [Menu(10, true, Icon = "fa-home", LastUpdate = "20260827")]
    public ActionResult Dashboard()
    {
        var user = _provider.Current as IUser;
        var roleNames = user?.Roles?.Select(e => e.Name).ToList();
        // 系统角色（IsSystem）可见系统监控组件，普通用户仅看个人工作台
        var isAdmin = user?.Roles.Any(e => e.IsSystem) == true;

        // 按用户排序与全局启停过滤，返回组件元数据
        var widgets = _widgetManager.GetWidgets(roleNames, isAdmin, user?.Id ?? 0);

        // 预取组件数据，并收集图表组件以触发布局加载 echarts.min.js
        var charts = new List<ECharts>();
        var list = new List<(WidgetAttribute Info, Object Data)>();
        foreach (var info in widgets)
        {
            var data = _widgetManager.GetData(info);
            list.Add((info, data));

            if (data is ECharts chart)
                charts.Add(chart);
            else if (data is IEnumerable<ECharts> charts2)
                charts.AddRange(charts2);
        }

        ViewBag.Widgets = list;
        ViewBag.Charts = charts;
        ViewBag.IsAdmin = isAdmin;
        // 用户已隐藏的组件（恢复面板用）
        ViewBag.HiddenWidgets = _widgetManager.GetHiddenWidgets(user?.Id ?? 0, roleNames, isAdmin);

        // 工作台作为整页导航外壳（如 Tabler）的落地页时，同样需要下发菜单搜索数据
        if (CubeSetting.Current.EnableMenuSearch) ViewBag.MenuSearch = GetMenuSearch();

        return View();
    }

    /// <summary>保存工作台组件排序（按用户存 Parameter 表，分类 Widget.Layout 单行 JSON）</summary>
    /// <param name="order">组件名数组，按显示顺序</param>
    /// <returns>保存结果 JSON</returns>
    [DisplayName("保存排序")]
    [EntityAuthorize]
    [HttpPost]
    public ActionResult SaveOrder(String[] order)
    {
        var user = _provider.Current as IUser;
        if (user == null) return Json(401, "未登录");

        if (order == null || order.Length == 0) return Json(0, null, "无排序数据");

        // 按显示顺序生成排序值，合并进用户布局（保留隐藏状态）
        var layout = _widgetManager.GetLayout(user.Id);
        for (var i = 0; i < order.Length; i++)
        {
            var name = order[i];
            if (name.IsNullOrEmpty()) continue;

            layout[name] = new WidgetLayout { Sort = i, Hide = false };
        }

        _widgetManager.SaveLayout(user.Id, layout);

        return Json(0, null, "排序已保存");
    }

    /// <summary>隐藏或恢复工作台组件（用户级布局，恢复后回到原排序位置）</summary>
    /// <param name="name">组件名</param>
    /// <param name="hide">是否隐藏</param>
    /// <returns>隐藏/恢复结果 JSON</returns>
    [DisplayName("隐藏组件")]
    [EntityAuthorize]
    [HttpPost]
    public ActionResult HideWidget(String name, Boolean hide)
    {
        var user = _provider.Current as IUser;
        if (user == null) return Json(401, "未登录");
        if (name.IsNullOrEmpty()) return Json(500, null, "缺少组件名");

        _widgetManager.SetHidden(user.Id, name, hide);

        return Json(0, null, hide ? "已隐藏" : "已恢复");
    }

    /// <summary>重置用户工作台布局为默认（删除布局配置，恢复出厂排序与显示）</summary>
    /// <returns>重置结果 JSON</returns>
    [DisplayName("重置布局")]
    [EntityAuthorize]
    [HttpPost]
    public ActionResult ResetLayout()
    {
        var user = _provider.Current as IUser;
        if (user == null) return Json(401, "未登录");

        _widgetManager.ResetLayout(user.Id);

        return Json(0, null, "布局已重置");
    }

    /// <summary>监控数据。工作台性能曲线轮询接口，返回CPU/内存快照</summary>
    /// <returns>CPU/内存快照 JSON</returns>
    [DisplayName("监控数据")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public ActionResult MonitorData()
    {
        var mi = MachineInfo.Current ?? new MachineInfo();
        var process = Process.GetCurrentProcess();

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
        // 内存使用率百分比，与曲线单 Y 轴（0~100%）同尺度
        var memPct = mi.Memory > 0 ? Math.Round((mi.Memory - mi.AvailableMemory) * 100.0 / mi.Memory, 1) : 0;

        // 图表卡轮询契约：xs 为 X 轴新点数组，series 为各系列新数据数组，固定视图定时追加
        return Json(new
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

    /// <summary>服务器信息</summary>
    /// <param name="id">子页标识：processmodules/assembly/session/cache/servervar，空则概览页</param>
    /// <returns>服务器信息视图</returns>
    [DisplayName("服务器信息")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [Menu(0, false, Icon = "fa-home", LastUpdate = "20260827")]
    public ActionResult Main(String id)
    {
        ViewBag.Act = id;
        ViewBag.Config = SysConfig.Current;

        var myAsms = GetMyAssemblies().OrderBy(e => e.Name).OrderByDescending(e => e.Compile).ToArray();
        var asms = AssemblyX.GetAssemblies(null).OrderBy(e => e.Name).OrderByDescending(e => e.Compile).ToArray();

        // 组件词表在模块初始化时注册；本页只反射元数据，需先触发一次，L.T 才能取到标题与描述的译文
        AssemblyLocalizationHelper.EnsureLocalization(myAsms);
        AssemblyLocalizationHelper.EnsureLocalization(asms);

        ViewBag.MyAsms = myAsms;
        ViewBag.Asms = asms;

        return ((id + "").ToLower()) switch
        {
            "processmodules" => View("ProcessModules"),
            "assembly" => View("Assembly"),
            "session" => View("Session"),
            "cache" => View("Cache"),
            "servervar" => View("ServerVar"),
            _ => View(),
        };
    }

    /// <summary>收集当前页面数据上下文（服务器信息），供 AI 分析当前页面。实现 <see cref="IPageDataContext"/>，get_page_context 优先调用服务端实现</summary>
    /// <returns>服务器信息 JSON</returns>
    public Task<String> GetPageDataContextAsync()
    {
        var mi = MachineInfo.Current ?? new MachineInfo();
        var process = Process.GetCurrentProcess();
        var asm = Assembly.GetExecutingAssembly();
        var att = asm.GetCustomAttribute<TargetFrameworkAttribute>();
        var ver = att?.FrameworkDisplayName ?? att?.FrameworkName;
        var data = new
        {
            page = "服务器信息",
            application = process.ProcessName,
            applicationTitle = Environment.CommandLine,
            version = ver,
            os = mi.OSName,
            osVersion = mi.OSVersion,
            machineId = mi.UUID,
            machineProduct = mi.Product,
            cpu = mi.Processor + Environment.ProcessorCount + "核心 使用率" + mi.CpuRate.ToString("p0") + mi.Temperature + " ℃",
            openTime = TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(@"dd\.hh\:mm\:ss"),
            serverTime = DateTime.Now,
            memory = "物理：" + (mi.AvailableMemory / 1024 / 1024).ToString("n0") + "M/" + (mi.Memory / 1024 / 1024).ToString("n0") + "M    工作/提交: " + (process.WorkingSet64 / 1024 / 1024).ToString("n0") + "M/@" + (process.PrivateMemorySize64 / 1024 / 1024).ToString("n0") + "M   GC: " + (GC.GetTotalMemory(false) / 1024 / 1024).ToString("n0") + "M",
            processTime = process.TotalProcessorTime.TotalSeconds.ToString("N2") + "秒 启动于" + process.StartTime.ToLocalTime().ToFullString(),
        }.ToJson();
        return Task.FromResult(data);
    }

    #region AI 诊断
    /// <summary>AI 系统诊断。根据服务器运行指标生成健康诊断报告（SSE 流式输出）</summary>
    /// <returns>SSE 流式响应，逐段输出诊断报告</returns>
    [DisplayName("AI 系统诊断")]
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet]
    public async Task<ActionResult> AiDiagnose()
    {
        var set = CubeSetting.Current;
        if (!set.AISwitch) return Json(500, null, "AI 未启用，请在系统设置中开启");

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

    /// <summary>获取当前应用程序的所有程序集，不包括系统程序集，仅限本目录</summary>
    /// <returns>本目录下的应用程序集列表</returns>
    public static List<AssemblyX> GetMyAssemblies()
    {
        var list = new List<AssemblyX>();
        var hs = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
        var cur = AppDomain.CurrentDomain.BaseDirectory.CombinePath("../").GetFullPath();
        foreach (var asmx in AssemblyX.GetAssemblies())
        {
            // 加载程序集列表很容易抛出异常，全部屏蔽
            try
            {
                if (asmx.FileVersion.IsNullOrEmpty()) continue;

                var file = asmx.Asm.Location;
                if (file.IsNullOrEmpty()) continue;

                if (file.StartsWith("file:///"))
                {
                    file = file.TrimPrefix("file:///");
                    if (Path.DirectorySeparatorChar == '\\')
                        file = file.Replace('/', '\\');
                    else
                        file = file.Replace('\\', '/').EnsureStart("/");
                }
                if (!file.StartsWithIgnoreCase(cur)) continue;

                if (!hs.Contains(file))
                {
                    hs.Add(file);
                    list.Add(asmx);
                }
            }
            catch { }
        }
        return list;
    }

    /// <summary>重启</summary>
    /// <returns>重启结果</returns>
    [DisplayName("重启")]
    [EntityAuthorize((PermissionFlags)16)]
    public ActionResult Restart()
    {
        //var manager = ApplicationManager.Load();

        try
        {
            var p = Process.GetCurrentProcess();
            var fileName = p.MainModule.FileName;
            var args = Environment.CommandLine.TrimPrefix(Path.ChangeExtension(fileName, ".dll")).Trim();
            args += " -delay";

            WriteLog("Restart", true, $"fileName={fileName} args={args}");

            Process.Start(fileName, args);

            ThreadPool.QueueUserWorkItem(s =>
            {
                Thread.Sleep(100);

                // 本进程退出
                //manager.Stop();
                Thread.Sleep(200);
                //p.Kill();
                Environment.Exit(0);
            });
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);

            //manager.Restart();
        }

        return JsonRefresh("Restarted successfully", 2);
    }

    /// <summary>
    /// 释放内存，参考之前的Runtime方法
    /// </summary>
    /// <returns>释放内存结果</returns>
    [DisplayName("释放内存")]
    [EntityAuthorize((PermissionFlags)32)]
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
    private static extern Boolean SetProcessWorkingSetSize(IntPtr proc, Int32 min, Int32 max);

    /// <summary>
    /// 获取菜单树
    /// </summary>
    /// <returns>菜单树 JSON</returns>
    [EntityAuthorize]
    public ActionResult GetMenuTree(String module) => Ok(data: GetMenu(module));

    private IList<MenuTree> GetMenu(String module)
    {
        var user = _provider.Current as IUser;

        var fact = ManageProvider.Menu;
        var menus = MenuHelper.FilterAvailable(fact.Root.Childs);
        if (user?.Role != null)
        {
            menus = MenuHelper.FilterAvailable(fact.GetMySubMenus(fact.Root.Id, user, true));
        }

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
        else
        {
            // 去掉三级菜单，仅显示二级菜单。如果没有可用菜单，则取第一个有可访问子菜单的模块来显示
            var ms = menus.Where(e => e.Childs.All(x => x.Childs.Count == 0)).ToList() as IList<IMenu>;
            if (ms.Count == 0)
            {
                foreach (var item in menus)
                {
                    ms = MenuHelper.FilterAvailable(fact.GetMySubMenus(item.Id, user, true));
                    if (ms.Count > 0) break;
                }
            }

            menus = ms;
        }

        // 跨宿主共享菜单数据时，过滤本站点未部署控制器的菜单
        menus = MenuHelper.FilterAvailable(menus);

        // 如果顶级只有一层，并且至少有三级目录，则提升一级
        if (menus.Count == 1 && menus[0].Childs.All(m => m.Childs.Count > 0)) { menus = menus[0].Childs; }

        var menuTree = MenuTree.GetMenuTree(m => MenuHelper.FilterAvailable(fact.GetMySubMenus(m.Id, user, true)), list =>
        {
            // GetMySubMenus 在极端情况下可能返回 null，LINQ from 会 NRE；统一按空集合处理
            if (list == null) return null;

            var menuList = (from menu in list
                                // where m.Visible
                            select new MenuTree
                            {
                                Id = menu.Id,
                                Name = menu.Name,
                                DisplayName = NewLife.Cube.Membership.MenuHelper.GetDisplayName(menu),
                                Remark = menu.Remark,
                                FullName = menu.FullName,
                                Url = menu.Url,
                                Icon = menu.Icon,
                                Visible = menu.Visible,
                                Searchable = menu.IsSearchable(),
                                NewWindow = menu.NewWindow,
                                ParentId = menu.ParentId,
                                Permissions = NewLife.Cube.Membership.MenuHelper.GetPermissions(menu)
                            }).ToList();
            return menuList.Count > 0 ? menuList : null;
        }, menus);

        // 多租户开启时，按当前模式过滤菜单树（租户模式隐藏纯Admin菜单，管理后台隐藏纯Tenant菜单），与视图层 FilterByTenant 保持一致。
        // FilterByTenant 已对 null 容错；此处再归一为空列表，避免视图/JSON 拿到 null。
        if (CubeSetting.Current.EnableTenant)
            menuTree = MenuHelper.FilterByTenant(menuTree, TenantContext.Current.GetTenantMode() == TenantMode.Tenant);

        return menuTree ?? [];
    }

    /// <summary>构建菜单搜索数据。与左侧导航同源过滤，随外壳页面下发，由前端本地模糊搜索</summary>
    /// <returns>可搜索菜单列表，永不返回 null</returns>
    private IList<MenuSearchItem> GetMenuSearch()
    {
        var user = _provider.Current as IUser;
        var fact = ManageProvider.Menu;
        var set = CubeSetting.Current;
        var isTenant = TenantContext.CurrentId > 0;

        IList<IMenu> GetMenus(Int32 parentId)
        {
            IList<IMenu> menus;
            if (user?.Role != null)
                menus = fact.GetMySubMenus(parentId, user, true);
            else if (parentId > 0)
                menus = fact.FindByID(parentId)?.Childs;
            else
                menus = fact.Root.Childs;

            menus = MenuHelper.FilterAvailable(menus);
            if (set.EnableTenant) menus = menus.Where(e => MenuHelper.CheckVisible(e, isTenant)).ToList();

            return menus;
        }

        var list = GetMenus(fact.Root.Id);
        var modules = user.GetModules();

        return MenuHelper.BuildSearchMenus(list, m => GetMenus(m.Id), modules, url => Url.Content(url));
    }
}
