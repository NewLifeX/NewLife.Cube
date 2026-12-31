using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>数据查询管理</summary>
[Area("SmartPage")]
[Menu(83, true, Icon = "Search")]
public class ModelQueryController : EntityController<ModelQuery>
{
    static ModelQueryController()
    {
        LogOnChange = true;
    }
}
