namespace NewLife.Cube.Areas.Admin.Models;

/// <summary>文件项</summary>
public class FileItem : ICubeModel
{
    /// <summary>连接名</summary>
    public String Name { get; set; }

    /// <summary>全路径</summary>
    public String FullName { get; set; }

    /// <summary>原始路径</summary>
    public String Raw { get; set; }

    /// <summary>是否目录</summary>
    public Boolean Directory { get; set; }

    /// <summary>文件大小字符串；目录不统计，留空</summary>
    public String Size { get; set; }

    /// <summary>最后写入时间</summary>
    public DateTime LastWrite { get; set; }

    /// <summary>文件类型（扩展名大写、不同大小写作为独立类型，与 ACE 一致；目录为空）</summary>
    public String Type { get; set; }
}
