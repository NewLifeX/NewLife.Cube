using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;

/// <summary>数据连接管理</summary>
[Area("DataStudio")]
[Menu(80, true, Icon = "DataBoard")]
public class StudioDatabaseController : EntityController<StudioDatabase>
{
    static StudioDatabaseController()
    {
        // 连接是重要元数据，保存字段级修改审计；连接串字段已标记为密码并自动脱敏
        LogOnChange = true;
    }

    /// <summary>删除前校验是否仍被数据表引用</summary>
    /// <param name="entity">数据连接元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(StudioDatabase entity)
    {
        var tables = StudioTable.FindAllByDatabaseId(entity.Id);
        if (tables.Count > 0)
            throw new ApiException(409, String.Format("Database connection [{0}] is referenced by {1} data table(s). Delete or move the tables first.", entity.Name, tables.Count));

        return base.OnDelete(entity);
    }
}
