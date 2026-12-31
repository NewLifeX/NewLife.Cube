namespace NewLife.Cube.Areas.Admin.Models;

/// <summary>文件管理路径与 URL 辅助</summary>
public static class FileManagerUrl
{
    /// <summary>将当前平台的目录分隔符统一为正斜杠</summary>
    /// <param name="path">相对路径</param>
    /// <returns>使用正斜杠的相对路径</returns>
    public static String NormalizePath(String? path)
    {
        if (path.IsNullOrEmpty()) return "";

        return Path.DirectorySeparatorChar == '\\' ? path.Replace('\\', '/') : path;
    }

    /// <summary>编码文件管理查询参数中的相对路径。目录分隔符保留正斜杠，其余字符按路径段转义，不直接输出反斜杠</summary>
    /// <param name="path">相对路径</param>
    /// <returns>可直接拼入查询串的路径</returns>
    public static String EncodePath(String? path)
    {
        if (path.IsNullOrEmpty()) return "";

        var normalized = NormalizePath(path);
        return String.Join("/", normalized.Split('/').Select(Uri.EscapeDataString));
    }
}
