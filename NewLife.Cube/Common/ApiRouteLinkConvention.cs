using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace NewLife.Cube;

/// <summary>API 路由与同名 MVC 动作共存时，禁止 API 路由参与链接生成</summary>
/// <remarks>
/// MVC 兼容层把 API 动作（enableSelect / disableSelect / attachments 等）链接进实体控制器，与既有 MVC 动作同名。
/// 链接生成优先属性路由，视图里的 Url.Action 会生成仅接受 POST 的 /api 地址，
/// 而工具栏按钮按 GET 发起请求，最终得到 405。
/// 这里对存在同名 MVC 动作的 API 路由关闭链接生成，让 Url.Action 回落到 MVC 动作本身。
/// 只影响链接生成，不影响 /api 路由的请求匹配。
/// </remarks>
internal sealed class ApiRouteLinkConvention : IApplicationModelConvention
{
    /// <summary>应用约定</summary>
    /// <param name="application">应用模型</param>
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers) Apply(controller);
    }

    private static void Apply(ControllerModel controller)
    {
        // 收集拥有传统路由（无属性路由）的动作名
        var names = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
        foreach (var action in controller.Actions)
        {
            if (action.Selectors.Any(e => e.AttributeRouteModel == null)) names.Add(action.ActionName);
        }
        if (names.Count == 0) return;

        // 同名 API 动作不再参与链接生成
        foreach (var action in controller.Actions)
        {
            if (!names.Contains(action.ActionName)) continue;

            foreach (var selector in action.Selectors)
            {
                var route = selector.AttributeRouteModel;
                if (route?.Template == null) continue;
                if (!route.Template.TrimStart('/').StartsWith("api/", StringComparison.OrdinalIgnoreCase)) continue;

                route.SuppressLinkGeneration = true;
            }
        }
    }
}
