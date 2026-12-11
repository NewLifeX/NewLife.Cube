using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode;
using XCode.Membership;
using static XCode.Membership.Area;

namespace NewLife.Cube.Areas.Cube.Controllers;

/// <summary>地区</summary>
[DisplayName("地区")]
[CubeArea]
[Menu(50, true, Icon = "DataLine", Mode = MenuModes.Admin | MenuModes.Tenant)]
public class AreaController : EntityController<Area, AreaModel>
{
    static AreaController()
    {
        LogOnChange = true;

        ListFields.RemoveCreateField();
        ListFields.RemoveRemarkField();

        {
            var df = ListFields.GetField("ParentId") as ListField;
            df.Url = "/Cube/Area?Id={ParentId}";
        }
        {
            var df = ListFields.AddDataField("sub", "Level") as ListField;
            df.DisplayName = "Children";
            df.Url = "/Cube/Area?parentId={Id}";
        }

        //AddFormFields.AddField("Id");
    }

    private static Int32 _inited;
    /// <summary>初始化地区数据</summary>
    public static void InitAreaData()
    {
        if (_inited == 0 && Interlocked.CompareExchange(ref _inited, 1, 0) == 0)
        {
            // 异步初始化数据
            //if (Area.Meta.Count == 0) ThreadPoolX.QueueUserWorkItem(() => Area.FetchAndSave());
            // 必须同步初始化，否则无法取得当前登录用户信息
            //if (Area.Meta.Count == 0) Area.FetchAndSave();
            if (Area.Meta.Count == 0)
            {
                Task.Factory.StartNew(() =>
                {
                    // 先加载民政部数据，然后导入旧版数据
                    FetchAndSave(null);

                    var url = NewLife.Setting.Current.PluginServer.TrimSuffix("/");
                    Area.Import(url + "/Area.csv.gz", true, 4, true);
                }, TaskCreationOptions.LongRunning);
            }
        }
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<Area> Search(Pager p)
    {
        InitAreaData();

        var id = p["id"].ToInt(-1);
        if (id < 0) id = p["q"].ToInt(-1);
        if (id > 0)
        {
            var ss = new List<Area>();
            var entity = FindById(id);
            if (entity != null) ss.Add(entity);
            return ss;
        }

        Boolean? enable = null;
        if (!p["enable"].IsNullOrEmpty()) enable = p["enable"].ToBoolean();

        var idstart = p["idStart"].ToInt(-1);
        var idend = p["idEnd"].ToInt(-1);

        var parentid = p["parentid"].ToInt(-1);
        if (parentid < 0)
        {
            var areaId = p["AreaId"];
            parentid = ("-1/" + areaId).SplitAsInt("/").LastOrDefault();
        }

        var level = p["Level"].ToInt(-1);
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        // 地区默认升序
        if (p.Sort.IsNullOrEmpty()) p.OrderBy = "Id Asc";

        return Area.Search(parentid, level, idstart, idend, enable, p["q"], start, end, p);
    }

    /// <summary>页面图表声明。地区页以类型分布为主，柱状图与饼图各一张</summary>
    /// <returns>图表列表</returns>
    protected override IList<ChartItem> GetChartItems() =>
    [
        new() { Key = "kind", Title = L.T("Area count by kind"), Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 300 }, Builder = ctx => OnGetCharts(null)[0] },
        new() { Key = "ratio", Title = L.T("Area ratio by kind"), Mode = ChartModes.Card, Layout = new() { Span = 12, Height = 300 }, Builder = ctx => OnGetCharts(null)[1] },
        new() { Key = "map", Title = L.T("Area distribution on map"), Mode = ChartModes.Dialog, Builder = ctx => OnGetCharts(null)[2] },
    ];

    /// <summary>页面指标卡片声明。行政区划规模一屏可见</summary>
    /// <returns>卡片列表</returns>
    protected override IList<CardItem> GetCardItems() =>
    [
        new() { Key = "provinces", Title = L.T("Provinces"), Icon = "histogram", Color = "#409EFF", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 600 },
        new() { Key = "cities", Title = L.T("Cities"), Icon = "connection", Color = "#67C23A", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 600 },
        new() { Key = "counties", Title = L.T("Counties"), Icon = "list", Color = "#E6A23C", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 600 },
        new() { Key = "total", Title = L.T("Total"), Icon = "document", Color = "#909399", Url = "stats/overview", Layout = new() { Span = 6 }, Refresh = 600 },
    ];

    /// <summary>一组数字卡片的数据。按 ParentId 层级统计省级/城市/区县数量</summary>
    /// <param name="context">查询上下文</param>
    /// <returns>指标字典</returns>
    protected override Object OnGetStats(StatsContext context)
    {
        var all = Area.FindAllWithCache()?.Where(e => e.Id <= 999999).ToList() ?? [];
        var provinces = all.Count(e => e.ParentId == 0);
        var provIds = all.Where(e => e.ParentId == 0).Select(e => e.Id).ToHashSet();
        var cities = all.Count(e => provIds.Contains(e.ParentId));
        var cityIds = all.Where(e => provIds.Contains(e.ParentId)).Select(e => e.Id).ToHashSet();
        var counties = all.Count(e => cityIds.Contains(e.ParentId));

        return new Dictionary<String, Object>
        {
            ["provinces"] = new { value = provinces.ToString("n0") },
            ["cities"] = new { value = cities.ToString("n0") },
            ["counties"] = new { value = counties.ToString("n0") },
            ["total"] = new { value = all.Count.ToString("n0") },
        };
    }

    /// <summary>构建图表数据。按地区类型统计数量，柱状图 + 饼图演示图表能力</summary>
    /// <param name="data">搜索得到的数据列表；为空时兜底取全量缓存</param>
    /// <returns>ECharts 配置数组，每个元素为 option 对象。无数据时返回空数组</returns>
    protected override Object[] OnGetCharts(IEnumerable<Area> data)
    {
        var list = data?.Where(e => e.Id <= 999999).ToList() ?? [];
        if (list.Count == 0) list = Area.FindAllWithCache()?.Where(e => e.Id <= 999999).ToList() ?? [];
        if (list.Count == 0) return [];

        // 按类型分组统计数量（仅统计国家行政区划编码，排除扩展编码）
        var groups = list
            .GroupBy(e => e.Kind ?? "")
            .Select(g => new { kind = g.Key, count = g.Count() })
            .OrderByDescending(g => g.count)
            .ToList();

        var names = groups.Select(g => g.kind).ToArray();

        var bar = new
        {
            title = new { text = L.T("Area count by kind") },
            tooltip = new { trigger = "axis" },
            legend = new { data = new[] { L.T("Count") } },
            grid = new { left = "3%", right = "4%", bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = names },
            yAxis = new { type = "value", name = L.T("Count") },
            series = new Object[]
            {
                new { name = L.T("Count"), type = "bar", data = groups.Select(g => g.count).ToArray() },
            },
        };

        var pie = new
        {
            title = new { text = L.T("Area ratio by kind"), left = "center", top = 4, textStyle = new { fontSize = 13 } },
            tooltip = new { trigger = "item", formatter = "{b}: {c} ({d}%)" },
            legend = new { type = "scroll", bottom = 0, left = "center", itemWidth = 10, itemHeight = 10, textStyle = new { fontSize = 11 } },
            series = new Object[]
            {
                new
                {
                    name = L.T("Kind"),
                    type = "pie",
                    radius = new[] { "38%", "62%" },
                    center = new[] { "50%", "46%" },
                    // 类型多达 10 余种且数值高度不均衡：外部引线标注必然互相压盖。
                    // 扇区内只标注 ≥5% 的占比，名称靠图例与 tooltip 识别，保证任何宽度下都可读
                    label = new
                    {
                        show = true,
                        position = "inside",
                        formatter = "{d}%",
                        fontSize = 11,
                    },
                    labelLine = new { show = false },
                    minAngle = 2,
                    data = groups.Select(g => new
                    {
                        name = g.kind,
                        value = g.count,
                        label = new { show = g.count * 100.0 / list.Count >= 5 },
                    }).ToArray(),
                },
            },
        };

        // 地图：按省级地区数量着色，城市按经纬度打点。GeoJSON 由前端离线加载，这里只给数据。
        // 省份数量用 visualMap 着色，否则所有省份都是同一底色，看不出分布
        var provinces = list.Where(e => e.ParentId == 0).ToList();
        var provinceIds = provinces.Select(e => e.Id).ToHashSet();

        // 省级行政区数量按省聚合（以省名为键，便于前端对齐 GeoJSON 简称）
        var provinceValues = provinces
            .GroupBy(e => e.Name)
            .Select(g => new { name = g.Key, value = g.Count() })
            .ToArray();

        var cityPoints = list
            .Where(e => provinceIds.Contains(e.ParentId) && e.Longitude > 0 && e.Latitude > 0)
            .Select(e => new { name = e.Name, value = new[] { e.Longitude, e.Latitude }, count = 1 })
            .ToArray();

        var map = new
        {
            title = new { text = L.T("Area distribution on map"), left = "center", top = 8 },
            tooltip = new { trigger = "item" },
            // 散点声明了 coordinateSystem=geo，必须有 geo 组件承载底图，否则散点无处可画
            geo = new
            {
                map = "china",
                roam = true,
                label = new { show = false },
                itemStyle = new { areaColor = "#f5f5f5", borderColor = "#cccccc" },
                emphasis = new { label = new { show = true }, itemStyle = new { areaColor = "#a7c7e7" } },
            },
            visualMap = new
            {
                min = 0,
                max = Math.Max(1, provinceValues.Select(e => e.value).DefaultIfEmpty(1).Max()),
                left = "5%",
                bottom = "5%",
                text = new[] { L.T("High"), L.T("Low") },
                calculable = true,
                inRange = new { color = new[] { "#e0f3f8", "#08519c" } },
            },
            series = new Object[]
            {
                new
                {
                    name = L.T("Provinces"),
                    // 底图由 geo 组件绘制，map series 只负责按数量着色
                    geoIndex = 0,
                    type = "map",
                    label = new { show = false },
                    itemStyle = new { areaColor = "transparent", borderColor = "#cccccc" },
                    emphasis = new { label = new { show = true } },
                    data = provinceValues,
                },
                new
                {
                    name = L.T("Cities"),
                    type = "scatter",
                    coordinateSystem = "geo",
                    geoIndex = 0,
                    // 点过大城市点会遮住地图，过小又看不见；缩放后可悬停看名称
                    symbolSize = 6,
                    itemStyle = new { color = "#e6a23c", borderColor = "#fff", borderWidth = 1 },
                    emphasis = new { label = new { show = true, formatter = "{b}" }, scale = 1.6 },
                    data = cityPoints,
                },
            },
        };

        return [bar, pie, map];
    }

    ///// <summary>
    ///// 中国地图
    ///// </summary>
    ///// <returns></returns>
    //public ActionResult Map()
    //{
    //    PageSetting.EnableNavbar = false;

    //    return View("Map");
    //}

    /// <summary>中国地图数据：省级 + 有经纬度城市散点，供 React 地图模式渲染（对齐 MVC Map.cshtml）</summary>
    /// <returns>省份与城市经纬度列表</returns>
    [HttpGet("/api/[area]/[controller]/Map")]
    [EntityAuthorize(PermissionFlags.Detail)]
    public ActionResult Map()
    {
        InitAreaData();

        // 缓存一次全量加载，避免逐省查询子级（对齐 MVC Root.Childs 语义）
        var all = Area.FindAllWithCache();

        // 省级（父级为根 0）且有经纬度
        var provinces = all.Where(e => e.ParentId == 0 && (e.Longitude != 0 || e.Latitude != 0)).ToList();
        var provIds = provinces.Select(e => e.Id).ToHashSet();

        // 城市（省直下）且有经纬度
        var cities = all.Where(e => provIds.Contains(e.ParentId) && e.Longitude > 0 && e.Latitude > 0).ToList();

        return Json(0, null, new
        {
            provinces = provinces.Select(e => new { e.Name, e.Longitude, e.Latitude, e.Kind }),
            cities = cities.Select(e => new { e.Name, e.Longitude, e.Latitude }),
        });
    }
}
