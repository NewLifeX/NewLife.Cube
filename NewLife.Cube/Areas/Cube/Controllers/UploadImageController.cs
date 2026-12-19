using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Models;
using NewLife.Cube.Services;
using XCode.Membership;

namespace NewLife.Cube.Areas.Cube.Controllers;

/// <summary>图片上传。保存后仅以该单独分类公开读取，不改变附件库的访问策略。</summary>
[DisplayName("Image upload")]
[Menu(0, false)]
public class UploadImageController : ControllerBaseX
{
    /// <summary>上传图片并返回可公开访问的地址。</summary>
    /// <param name="file">待上传的图片。</param>
    /// <param name="kind">可选的界面分类，用于区分配置页和已有编辑器上传的图片。</param>
    /// <returns>含服务端 filePath 的成功响应，校验或保存失败时返回错误。</returns>
    [HttpPost("/api/Cube/UploadImage/Upload")]
    [EntityAuthorize(PermissionFlags.Insert)]
    public async Task<ActionResult> Upload(IFormFile file, String kind = null)
    {
        try
        {
            var (url, id) = await UploadImageService.SaveAsync(file, kind);
            return Json(0, null, new { filePath = url, attId = id });
        }
        catch (ArgumentException ex)
        {
            return Json(CubeCode.ParamError.ToInt(), ex.Message);
        }
    }
}
