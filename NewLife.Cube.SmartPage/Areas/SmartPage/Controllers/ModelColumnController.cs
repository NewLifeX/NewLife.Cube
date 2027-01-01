using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>数据列管理。字段从属于数据表，不单独占用导航菜单，由数据表列表带 tableId 跳转进入</summary>
[Area("SmartPage")]
[Menu(82, false, Icon = "List", LastUpdate = "20270101")]
public class ModelColumnController : EntityController<ModelColumn>
{
    static ModelColumnController()
    {
        LogOnChange = true;
    }
}
