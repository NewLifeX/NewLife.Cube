using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>数据连接管理</summary>
[Area("SmartPage")]
[Menu(80, true, Icon = "DataBoard")]
public class ModelDatabaseController : EntityController<ModelDatabase>
{
    static ModelDatabaseController()
    {
        // 连接是重要元数据，保存字段级修改审计；连接串字段已标记为密码并自动脱敏
        LogOnChange = true;
    }
}
