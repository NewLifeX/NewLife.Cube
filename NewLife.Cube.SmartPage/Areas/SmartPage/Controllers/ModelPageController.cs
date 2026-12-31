using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>数据页面管理</summary>
[Area("SmartPage")]
[Menu(84, true, Icon = "Document")]
public class ModelPageController : EntityController<ModelPage>
{
    static ModelPageController()
    {
        LogOnChange = true;
    }
}
