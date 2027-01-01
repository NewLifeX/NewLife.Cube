using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;

/// <summary>数据列管理。字段从属于数据表，不单独占用导航菜单，由数据表列表带 tableId 跳转进入</summary>
[Area("DataStudio")]
[Menu(82, false, Icon = "List", LastUpdate = "20270101")]
public class StudioColumnController : EntityController<StudioColumn>
{
    static StudioColumnController()
    {
        LogOnChange = true;
    }
}
