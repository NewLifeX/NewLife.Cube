using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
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

    /// <summary>新增后同步查询权限菜单</summary>
    /// <param name="entity">查询元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnInsert(ModelQuery entity)
    {
        var rs = base.OnInsert(entity);
        var page = ModelPage.FindById(entity.PageId);
        if (page != null)
        {
            SmartPageMenuService.SyncPage(page);
            Role.CheckRole();
        }
        return rs;
    }

    /// <summary>修改后同步查询权限菜单</summary>
    /// <param name="entity">查询元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnUpdate(ModelQuery entity)
    {
        var rs = base.OnUpdate(entity);
        var page = ModelPage.FindById(entity.PageId);
        if (page != null) SmartPageMenuService.SyncPage(page);
        return rs;
    }

    /// <summary>删除后隐藏查询权限菜单</summary>
    /// <param name="entity">查询元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(ModelQuery entity)
    {
        var rs = base.OnDelete(entity);
        var page = ModelPage.FindById(entity.PageId);
        if (page != null) SmartPageMenuService.HideQuery(page, entity.Name);
        return rs;
    }
}
