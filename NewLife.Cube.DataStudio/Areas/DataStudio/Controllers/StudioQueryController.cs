using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Services;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;

/// <summary>数据查询管理</summary>
[Area("DataStudio")]
[Menu(82, false, Icon = "Search", LastUpdate = "20271231")]
public class StudioQueryController : EntityController<StudioQuery>
{
    static StudioQueryController()
    {
        LogOnChange = true;

        // SQL 模板、参数与字段白名单是查询编辑和审核的必需内容，列表接口不能按长文本省略
        ListFields.AddField("Sql").AddField("Parameters").AddField("Fields");
    }

    /// <summary>新增后同步查询权限菜单</summary>
    /// <param name="entity">查询元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnInsert(StudioQuery entity)
    {
        var rs = base.OnInsert(entity);
        var page = StudioPage.FindById(entity.PageId);
        if (page != null)
        {
            DataStudioMenuService.SyncPage(page);
            Role.CheckRole();
        }
        return rs;
    }

    /// <summary>修改后同步查询权限菜单</summary>
    /// <param name="entity">查询元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnUpdate(StudioQuery entity)
    {
        var rs = base.OnUpdate(entity);
        var page = StudioPage.FindById(entity.PageId);
        if (page != null) DataStudioMenuService.SyncPage(page);
        return rs;
    }

    /// <summary>删除后隐藏查询权限菜单</summary>
    /// <param name="entity">查询元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(StudioQuery entity)
    {
        var rs = base.OnDelete(entity);
        var page = StudioPage.FindById(entity.PageId);
        if (page != null) DataStudioMenuService.HideQuery(page, entity.Name);
        return rs;
    }
}
