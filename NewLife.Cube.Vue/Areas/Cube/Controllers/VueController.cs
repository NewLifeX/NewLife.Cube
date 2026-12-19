using System.ComponentModel;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewLife.Configuration;
using NewLife.Cube.Areas.Cube;
using NewLife.Cube.Models;
using NewLife.Cube.ViewModels;

namespace NewLife.Cube.Vue.Areas.Cube.Controllers;

/// <summary>Vue 皮肤设置控制器</summary>
[DisplayName("Vue skin settings")]
[CubeArea]
[Menu(31, true, Icon = "Picture", LastUpdate = "20261219")]
public class VueController : ConfigController<VueSetting>
{
    /// <summary>匿名读取登录背景；不暴露写入、元数据或任何其他皮肤配置。</summary>
    /// <returns>成功时含 loginBackground 地址，清空后返回空地址。</returns>
    [AllowAnonymous]
    [HttpGet("/api/Cube/Vue/LoginBackground")]
    public ActionResult GetLoginBackground()
    {
        var value = Config<VueSetting>.Current.LoginBackground?.Trim();
        var valid = !value.IsNullOrEmpty() && value.Length <= 2048 && ValidImageUrl(value);
        return Json(0, null, new { loginBackground = valid ? value : "" });
    }

    private static readonly Regex _imageUrl = new(@"^(?:https://|/(?!/))[^\s""'\\<>]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>仅接受 HTTPS 或站点图片地址，避免把任意本地方案写入 CSS 背景。</summary>
    /// <param name="obj">待验证的 Vue 皮肤设置。</param>
    protected override void ValidateEntry(VueSetting obj)
    {
        var url = obj.LoginBackground?.Trim() ?? "";
        if (url.Length > 2048 || url.Length > 0 && !ValidImageUrl(url))
            throw new XException(url.Length > 2048
                ? CubeLocalization.T("Image URL is too long.")
                : CubeLocalization.T("Enter an HTTPS or site image URL."));
        obj.LoginBackground = url;
    }

    private static Boolean ValidImageUrl(String url) => url.Length > 1 && _imageUrl.IsMatch(url)
        && !url.Any(e => Char.IsControl(e) || Char.IsWhiteSpace(e)) && !url.Contains('"') && !url.Contains('\'');

    /// <summary>将登录背景显示为带缩略图的图片上传控件。</summary>
    /// <param name="kind">视图种类。</param>
    /// <returns>编辑字段列表。</returns>
    protected override IList<DataField> OnGetFields(ViewKinds kind)
    {
        var fields = base.OnGetFields(kind);
        var field = fields.FirstOrDefault(e => e.Name == nameof(VueSetting.LoginBackground));
        if (field != null)
        {
            field.ItemType = "image";
            field.Properties["Accept"] = ".png,.jpg,.jpeg,.gif,.webp,.bmp,.avif";
        }
        return fields;
    }
}
