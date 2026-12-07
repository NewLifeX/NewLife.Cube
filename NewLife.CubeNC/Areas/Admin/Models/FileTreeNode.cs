namespace NewLife.Cube.Areas.Admin.Models;

/// <summary>文件目录树节点。用于文件管理左侧目录导航</summary>
public class FileTreeNode
{
    /// <summary>目录名称</summary>
    public String Name { get; set; }

    /// <summary>相对根目录的路径，空字符串表示根目录</summary>
    public String Path { get; set; }

    /// <summary>层级。根为 0</summary>
    public Int32 Level { get; set; }

    /// <summary>是否当前目录</summary>
    public Boolean Active { get; set; }

    /// <summary>是否当前目录的祖先，用于自动展开</summary>
    public Boolean Open { get; set; }
}
