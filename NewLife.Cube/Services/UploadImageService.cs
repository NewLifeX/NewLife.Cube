using NewLife.Cube.Entity;
using NewLife.Cube.Web;

namespace NewLife.Cube.Services;

/// <summary>图片上传服务。校验图片签名并写入独立附件分类，不对外开放普通附件。</summary>
public static class UploadImageService
{
    // A file picker's MIME type is advisory; check the bytes before accepting an image.
    private static readonly HashSet<String> _extensions = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".avif" };

    /// <summary>校验并保存上传图片，返回无需登录即可加载的图片地址。</summary>
    /// <param name="file">上传的文件；必须小于等于全局上传大小上限。</param>
    /// <param name="kind">非空时作为分类后缀，供不同界面及已有 HTML 编辑器隔离使用；仅接受字母数字。</param>
    /// <returns>保存后的图片地址及其附件编号。</returns>
    public static async Task<(String Url, Int64 AttId)> SaveAsync(Microsoft.AspNetCore.Http.IFormFile file, String kind = null)
    {
        if (file == null || file.Length <= 0) throw new ArgumentException(L.T("No file was received"), nameof(file));

        var set = CubeSetting.Current;
        if (set.UploadMaxSize > 0 && file.Length > set.UploadMaxSize * 1024L * 1024L)
            throw new ArgumentException(L.T("The file size must not exceed {0} MB.", set.UploadMaxSize), nameof(file));

        if (kind != null && (kind.Length > 32 || kind.Any(c => c > 127 || !Char.IsLetterOrDigit(c))))
            throw new ArgumentException(L.T("Invalid image category."), nameof(kind));

        var name = Path.GetFileName(file.FileName ?? "").Trim();
        var ext = Path.GetExtension(name).ToLowerInvariant();
        if (name.IsNullOrEmpty() || name == "." || name == ".." || name.Length > 128 || !_extensions.Contains(ext))
            throw new ArgumentException(L.T("Only image files can be uploaded."), nameof(file));

        await using var opened = file.OpenReadStream();
        Stream data = opened;
        if (!opened.CanSeek)
        {
            var copy = new MemoryStream();
            await opened.CopyToAsync(copy);
            data = copy;
        }
        await using (data)
        {
            data.Position = 0;
            var head = new Byte[256];
            var count = await data.ReadAsync(head, 0, head.Length);
            var contentType = Detect(head.AsSpan(0, count), ext);
            if (contentType == null) throw new ArgumentException(L.T("Only image files can be uploaded."), nameof(file));
            data.Position = 0;

            var att = new Attachment
            {
                Category = kind.IsNullOrEmpty() ? "UploadImage" : "UploadImage_" + kind,
                ContentType = contentType,
                FileName = name,
                Size = file.Length,
                Enable = true,
                UploadTime = DateTime.Now,
            };
            if (!await att.SaveFile(data, null, name)) throw new InvalidOperationException("Failed to save image.");
            // SaveFile may be served from a local-memory cache in tests; use the stored metadata for public reads.
            att.Category = kind.IsNullOrEmpty() ? "UploadImage_editor" : "UploadImage_" + kind;
            att.Save();
            return (ViewHelper.GetAttachmentUrl(att), att.Id);
        }
    }

    private static String Detect(ReadOnlySpan<Byte> data, String ext)
    {
        if (data.StartsWith((ReadOnlySpan<Byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "image/png";
        if (data.StartsWith((ReadOnlySpan<Byte>)[0xFF, 0xD8, 0xFF])) return "image/jpeg";
        if (data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8)) return "image/gif";
        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data.Slice(8, 4).SequenceEqual("WEBP"u8)) return "image/webp";
        if (data.StartsWith("BM"u8)) return "image/bmp";
        if (data.Length >= 12 && data.Slice(4, 4).SequenceEqual("ftyp"u8)
            && (data.Slice(8, 4).SequenceEqual("avif"u8) || data.Slice(8, 4).SequenceEqual("avis"u8))) return "image/avif";
        return null;
    }
}
