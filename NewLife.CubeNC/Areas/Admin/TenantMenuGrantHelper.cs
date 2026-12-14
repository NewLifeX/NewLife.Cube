using System;
using System.Linq;
using NewLife.Log;
using XCode;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>租户管理员默认菜单授权的启动期执行入口。菜单扫描完成后调用一次</summary>
public static class TenantMenuGrantHelper
{
    /// <summary>给「租户管理员」补齐默认菜单授权。角色不存在时创建；已存在的权限位不重复授权</summary>
    /// <returns>本次新增授权的菜单数量</returns>
    public static Int32 Apply()
    {
        try
        {
            using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);

            var role = Role.FindByTenantIdAndName(0, TenantMenuGrant.RoleName);
            if (role == null)
            {
                role = new Role
                {
                    Name = TenantMenuGrant.RoleName,
                    Enable = true,
                    TenantId = 0,
                };
                role.Insert();
            }

            // 菜单扫描在后台任务里进行，启动时可能尚未完成；没有菜单就先跳过，下次启动再补，不影响运行
            var menus = Menu.FindAllWithCache();
            if (menus.Count == 0) return 0;

            var current = role.Permissions.ToDictionary(e => e.Key, e => e.Value);
            var plans = TenantMenuGrant.Plan(menus.Select(e => (e.Id, (String)e.Url)).ToList(), TenantMenuGrant.DefaultUrls, current);            if (plans.Count == 0) return 0;

            foreach (var (menuId, flags) in plans) role.Set(menuId, flags);
            role.Update();

            Role.Meta.Session.ClearCache(nameof(TenantMenuGrantHelper), true);
            XTrace.WriteLine(L.TLog("[Tenant] granted {0} default menus to role [{1}]", plans.Count, role.Name));

            return plans.Count;
        }
        catch (Exception ex)
        {
            // 授权失败不能阻断启动，记录后交由管理员手工处理
            XTrace.WriteException(ex);
            return 0;
        }
    }
}
