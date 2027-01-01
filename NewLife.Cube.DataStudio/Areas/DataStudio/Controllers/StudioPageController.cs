using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Services;
using System.ComponentModel;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;

/// <summary>数据页面管理</summary>
[Area("DataStudio")]
[DisplayName("查询与看板")]
[Description("数据页面与只读查询模板")]
[Menu(83, true, Icon = "DataLine", LastUpdate = "20271231")]
public class StudioPageController : EntityController<StudioPage>
{
    static StudioPageController()
    {
        LogOnChange = true;

        // 看板布局 JSON 是页面编辑的必需内容，列表接口不能按长文本省略
        ListFields.AddField("Layout");
    }

    /// <summary>新增后同步页面菜单</summary>
    /// <param name="entity">页面元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnInsert(StudioPage entity)
    {
        var rs = base.OnInsert(entity);
        DataStudioMenuService.SyncPage(entity);
        Role.CheckRole();
        return rs;
    }

    /// <summary>修改后同步页面菜单</summary>
    /// <param name="entity">页面元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnUpdate(StudioPage entity)
    {
        var rs = base.OnUpdate(entity);
        DataStudioMenuService.SyncPage(entity);
        return rs;
    }

    /// <summary>删除后清理从属查询与版本并隐藏页面菜单</summary>
    /// <param name="entity">页面元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(StudioPage entity)
    {
        var rs = base.OnDelete(entity);
        if (rs > 0)
        {
            // 查询和 HTML 版本从属于页面，页面删除后同步清理，避免孤立元数据继续占用权限或无法维护
            foreach (var query in StudioQuery.FindAllByPageId(entity.Id))
            {
                query.Delete();
            }
            foreach (var version in StudioPageVersion.FindAllByPageId(entity.Id))
            {
                version.Delete();
            }
        }
        DataStudioMenuService.HidePage(entity);
        return rs;
    }
}
