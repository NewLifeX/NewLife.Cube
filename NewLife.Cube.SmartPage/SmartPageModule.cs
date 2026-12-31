using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using NewLife.Cube.Modules;
using NewLife.Cube.SmartPage.Areas.SmartPage;
using NewLife.Cube.SmartPage.Services;

namespace NewLife.Cube.SmartPage;

/// <summary>魔方智页功能模块。引用程序集后由魔方自动发现并装配，不依赖任何前端皮肤。</summary>
[Module("SmartPage", DisplayName = "魔方智页", Order = 90)]
public class SmartPageModule : IModule
{
    /// <summary>注册服务</summary>
    /// <param name="services"></param>
    public void Add(IServiceCollection services)
    {
        services.AddHostedService<ModelDatabaseSyncService>();
        services.AddSingleton<ISmartPageAi, SmartPageAi>();
    }

    /// <summary>启用模块。注册魔方智页管理区域和菜单</summary>
    /// <param name="app"></param>
    /// <param name="env"></param>
    public void Use(IApplicationBuilder app, IWebHostEnvironment env)
    {
        AreaBase.RegisterArea<SmartPageArea>();
    }
}
