using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>数据表管理</summary>
[Area("SmartPage")]
[Menu(81, true, Icon = "Grid")]
public class ModelTableController : EntityController<ModelTable>
{
    static ModelTableController()
    {
        // 数据表和行级权限都是重要元数据，保存字段级修改审计
        LogOnChange = true;
    }
}
