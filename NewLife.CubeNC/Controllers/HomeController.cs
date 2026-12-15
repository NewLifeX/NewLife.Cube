using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.ViewModels;

namespace NewLife.Cube.Controllers;

/// <summary>主页面</summary>
//[AllowAnonymous]
public class CubeHomeController : ControllerBaseX
{
    /// <summary>主页面</summary>
    /// <returns></returns>
    public ActionResult Index()
    {
        ViewBag.Message = L.T("Home");

        return View();
    }

    /// <summary>错误</summary>
    /// <returns></returns>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        // 正式环境中，错误页避免返回500错误码
        HttpContext.Response.StatusCode = 200;

        var model = HttpContext.Items["Exception"] as ErrorModel;
        if (IsJsonRequest)
        {
            if (model?.Exception != null) return Json(500, null, model.Exception);
        }

        return View("Error", model);
    }

    /// <summary>状态页。兜底渲染无异常的状态码页面</summary>
    /// <returns>状态卡片视图</returns>
    /// <remarks>
    /// 仅在路由未命中且配置了 <c>UseStatusCodePagesWithReExecute</c> 时由状态码页中间件调用。
    /// 中间件已把原始状态码写入响应，此处只负责内容渲染，不再改写状态码。
    /// </remarks>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status()
    {
        // 路径形如 /CubeHome/Status/404，取最后一段识别 403/404/429
        var path = HttpContext.Request.Path + "";
        var code = path.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()?.ToInt() ?? 404;
        code = code is 403 or 404 or 429 ? code : 404;

        ViewBag.StatusCode = code;
        ViewData["StatusRetryAfter"] = HttpContext.Response.Headers.RetryAfter + "";

        return View("Status");
    }
}