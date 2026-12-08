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
[Menu(50, true, Icon = "DataLine")]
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
            title = new { text = L.T("Area ratio by kind") },
            tooltip = new { trigger = "item" },
            legend = new { bottom = "5%", left = "center" },
            series = new Object[]
            {
                new
                {
                    name = L.T("Kind"),
                    type = "pie",
                    radius = new[] { "40%", "70%" },
                    data = groups.Select(g => new { name = g.kind, value = g.count }).ToArray(),
                },
            },
        };

        // 地图：按省级地区数量着色，城市按经纬度打点。GeoJSON 由前端离线加载，这里只给数据
        var provinces = list.Where(e => e.ParentId == 0).ToList();
        var provinceIds = provinces.Select(e => e.Id).ToHashSet();
        var cityPoints = list
            .Where(e => provinceIds.Contains(e.ParentId) && e.Longitude > 0 && e.Latitude > 0)
            .Select(e => new { name = e.Name, value = new[] { e.Longitude, e.Latitude }, count = 1 })
            .ToArray();

        var map = new
        {
            title = new { text = L.T("Area distribution on map") },
            tooltip = new { trigger = "item" },
            series = new Object[]
            {
                new
                {
                    name = L.T("Area count by kind"),
                    type = "map",
                    map = "china",
                    roam = true,
                    label = new { show = false },
                    data = provinces.Select(e => new { name = e.Name, value = 1 }).ToArray(),
                },
                new
                {
                    name = L.T("Cities"),
                    type = "effectScatter",
                    coordinateSystem = "geo",
                    data = cityPoints,
                },
            },
            geo = new
            {
                map = "china",
                roam = true,
                label = new { show = false },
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
