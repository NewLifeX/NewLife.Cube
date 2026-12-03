using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using NewLife.Cube.Services;
using NewLife.Model;

namespace NewLife.Cube.Tabler;

/// <summary>Tabler服务。Tabler 皮肤已内置到 NewLife.Cube.Core，本包保留为兼容 shim</summary>
public static class TablerService
{
    /// <summary>使用魔方UI</summary>
    /// <param name="app"></param>
    /// <param name="env"></param>
    /// <returns></returns>
    public static IApplicationBuilder UseTabler(this IApplicationBuilder app, IWebHostEnvironment env)
    {
        // 视图与静态资源由 NewLife.Cube.Core 提供，这里只保留皮肤注册，兼容旧项目调用
        var ui = ModelExtension.GetService<UIService>(app.ApplicationServices);
        if (ui != null)
        {
            ui.AddTheme("Tabler");
            ui.AddSkin("Tabler");
        }

        return app;
    }
}