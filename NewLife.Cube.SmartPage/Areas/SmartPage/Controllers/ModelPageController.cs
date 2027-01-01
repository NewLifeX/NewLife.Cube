using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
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

    /// <summary>新增后同步页面菜单</summary>
    /// <param name="entity">页面元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnInsert(ModelPage entity)
    {
        var rs = base.OnInsert(entity);
        SmartPageMenuService.SyncPage(entity);
        Role.CheckRole();
        return rs;
    }

    /// <summary>修改后同步页面菜单</summary>
    /// <param name="entity">页面元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnUpdate(ModelPage entity)
    {
        var rs = base.OnUpdate(entity);
        SmartPageMenuService.SyncPage(entity);
        return rs;
    }

    /// <summary>删除后清理从属查询与版本并隐藏页面菜单</summary>
    /// <param name="entity">页面元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(ModelPage entity)
    {
        var rs = base.OnDelete(entity);
        if (rs > 0)
        {
            // 查询和 HTML 版本从属于页面，页面删除后同步清理，避免孤立元数据继续占用权限或无法维护
            foreach (var query in ModelQuery.FindAllByPageId(entity.Id))
            {
                query.Delete();
            }
            foreach (var version in ModelPageVersion.FindAllByPageId(entity.Id))
            {
                version.Delete();
            }
        }
        SmartPageMenuService.HidePage(entity);
        return rs;
    }
}
