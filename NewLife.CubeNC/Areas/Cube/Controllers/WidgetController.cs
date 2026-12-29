using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Widgets;
using XCode.Membership;

namespace NewLife.Cube.Areas.Cube.Controllers;

/// <summary>工作台部件管理。列出所有注册部件，系统管理员可启用/禁用（Parameter 表全局配置）</summary>
/// <remarks>实例化</remarks>
/// <param name="widgetManager">工作台组件管理器</param>
[DisplayName("工作台部件")]
[CubeArea]
[Menu(60, true, Icon = "fa-th-large", LastUpdate = "20260827")]
public class WidgetController(WidgetManager widgetManager) : ControllerBaseX
{
    /// <summary>部件列表</summary>
    public ActionResult Index()
    {
        var admin = CheckAdmin();
        if (admin != null) return admin;

        var list = widgetManager.Scan().Values.OrderBy(e => e.Sort).ToList();

        // 预计算启用状态供视图渲染（视图不直接访问 DI 服务）
        ViewBag.Widgets = list;
        ViewBag.Enabled = list.ToDictionary(e => e.Name, e => widgetManager.IsEnabled(e));
        // 组顺序（影响默认排序，未配置时为内置约定）
        ViewBag.GroupOrder = String.Join(",", widgetManager.GetGroupOrder());

        // 各组内默认顺序：有配置用配置，无配置用部件 Sort 兜底
        var groups = list.Select(e => e.Category)
            .Where(e => !e.IsNullOrEmpty())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var groupItems = new Dictionary<String, IList<String>>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in groups)
        {
            var cfg = widgetManager.GetGroupItemOrder(g);
            groupItems[g] = cfg ?? list.Where(e => e.Category == g).OrderBy(e => e.Sort).Select(e => e.Name).ToList();
        }
        ViewBag.GroupItems = groupItems;

        return View();
    }

    /// <summary>保存组件分组顺序（逗号分隔组名，Parameter 全局配置，UserId=0）。未列出的组排到最后并按名称排序</summary>
    /// <param name="request">分组顺序请求</param>
    /// <returns></returns>
    [HttpPost]
    public ActionResult SaveGroupOrder([FromBody] WidgetGroupOrderRequest request)
    {
        var admin = CheckAdmin();
        if (admin != null) return admin;

        var groups = request?.Groups;
        var list = (groups + "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        widgetManager.SetGroupOrder(list);

        return Json(0, null, L.T("Group order saved."));
    }

    /// <summary>保存指定组内的默认部件顺序（逗号分隔部件名，Parameter 全局配置，UserId=0）。未列出的新部件自动排到组内末尾</summary>
    /// <param name="request">组内排序请求</param>
    /// <returns></returns>
    [HttpPost]
    public ActionResult SaveGroupItemOrder([FromBody] WidgetGroupItemOrderRequest request)
    {
        var admin = CheckAdmin();
        if (admin != null) return admin;

        var group = request?.Group;
        var names = request?.Names;
        var list = (names + "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        widgetManager.SetGroupItemOrder(group, list);

        return Json(0, null, L.T("Item order saved."));
    }

    /// <summary>启用或禁用部件（Parameter 表 UserId=0，分类 Widget.Enable）</summary>
    /// <param name="request">部件启用状态请求</param>
    /// <returns></returns>
    [HttpPost]
    public ActionResult Enable([FromBody] WidgetEnableRequest request)
    {
        var admin = CheckAdmin();
        if (admin != null) return admin;

        var name = request?.Name ?? "";
        var enable = request?.Enable == true;
        widgetManager.SetEnabled(name, enable);

        return Json(0, null, enable ? L.T("Enabled") : L.T("Disabled"));
    }

    private ActionResult CheckAdmin()
    {
        var user = ManageProvider.User;
        if (user == null || !user.Roles.Any(e => e.IsSystem)) return Json(403, L.T("For system administrators only!"));
        return null;
    }
}

/// <summary>部件启用状态请求</summary>
public sealed class WidgetEnableRequest
{
    /// <summary>部件名</summary>
    public String Name { get; set; }

    /// <summary>是否启用</summary>
    public Boolean Enable { get; set; }
}

/// <summary>分组顺序请求</summary>
public sealed class WidgetGroupOrderRequest
{
    /// <summary>逗号分隔的分组名</summary>
    public String Groups { get; set; }
}

/// <summary>组内排序请求</summary>
public sealed class WidgetGroupItemOrderRequest
{
    /// <summary>分组名</summary>
    public String Group { get; set; }

    /// <summary>逗号分隔的部件名</summary>
    public String Names { get; set; }
}

