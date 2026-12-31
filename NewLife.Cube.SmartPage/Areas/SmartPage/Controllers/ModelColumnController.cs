using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>数据列管理</summary>
[Area("SmartPage")]
[Menu(82, true, Icon = "List")]
public class ModelColumnController : EntityController<ModelColumn>
{
    static ModelColumnController()
    {
        LogOnChange = true;
    }
}
