using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
using NewLife.Cube.ViewModels;
using XCode.Membership;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

/// <summary>数据表管理</summary>
[Area("SmartPage")]
[Menu(81, true, Icon = "Grid", LastUpdate = "20270101")]
public class ModelTableController : EntityController<ModelTable>
{
    static ModelTableController()
    {
        // 数据表和行级权限都是重要元数据，保存字段级修改审计
        LogOnChange = true;

        // 数据列是数据表的从属资源，不单独占一级菜单；点击数据表名称进入该表的字段配置
        if (ListFields.GetField("Name") is ListField name)
            name.Url = "/SmartPage/ModelColumn?tableId={Id}";
    }

    /// <summary>新增后同步资源菜单</summary>
    /// <param name="entity">数据表元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnInsert(ModelTable entity)
    {
        var rs = base.OnInsert(entity);
        SmartPageMenuService.SyncTable(entity);
        Role.CheckRole();
        return rs;
    }

    /// <summary>修改后同步资源菜单</summary>
    /// <param name="entity">数据表元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnUpdate(ModelTable entity)
    {
        var rs = base.OnUpdate(entity);
        SmartPageMenuService.SyncTable(entity);
        return rs;
    }

    /// <summary>删除后清理从属字段并隐藏资源菜单</summary>
    /// <param name="entity">数据表元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(ModelTable entity)
    {
        var rs = base.OnDelete(entity);
        if (rs > 0)
        {
            // 字段从属于数据表，父表删除后同步清理，避免留下无归属的孤立字段
            foreach (var column in ModelColumn.FindAllByTableId(entity.Id))
            {
                column.Delete();
            }
        }
        SmartPageMenuService.HideTable(entity);
        return rs;
    }
}
