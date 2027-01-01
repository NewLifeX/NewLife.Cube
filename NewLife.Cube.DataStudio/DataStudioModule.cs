using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using NewLife.Cube.Modules;
using NewLife.Cube.DataStudio.Areas.DataStudio;
using NewLife.Cube.DataStudio.Services;

namespace NewLife.Cube.DataStudio;

/// <summary>数据工坊功能模块。引用程序集后由魔方自动发现并装配，不依赖任何前端皮肤。</summary>
[Module("DataStudio", DisplayName = "数据工坊", Order = 90)]
public class DataStudioModule : IModule
{
    /// <summary>注册服务</summary>
    /// <param name="services"></param>
    public void Add(IServiceCollection services)
    {
        services.AddHostedService<StudioDatabaseSyncService>();
        services.AddSingleton<IDataStudioAi, DataStudioAi>();
    }

    /// <summary>启用模块。注册数据工坊管理区域和菜单</summary>
    /// <param name="app"></param>
    /// <param name="env"></param>
    public void Use(IApplicationBuilder app, IWebHostEnvironment env)
    {
        AreaBase.RegisterArea<DataStudioArea>();
    }
}
