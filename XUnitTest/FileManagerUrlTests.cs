using System;
using System.IO;
using NewLife.Cube.Areas.Admin.Models;
using Xunit;

namespace XUnitTest;

/// <summary>文件管理路径与 URL 辅助测试</summary>
public class FileManagerUrlTests
{
    [Fact(DisplayName = "路径规范化：当前平台目录分隔符统一为正斜杠")]
    public void NormalizePath_UsesForwardSlash()
    {
        var path = "OpAI" + Path.DirectorySeparatorChar + "Data";

        Assert.Equal("OpAI/Data", FileManagerUrl.NormalizePath(path));
        Assert.Equal("OpAI/Data", FileManagerUrl.NormalizePath("OpAI/Data"));
        Assert.Equal("", FileManagerUrl.NormalizePath(null));
    }

    [Fact(DisplayName = "路径编码：保留目录层次并转义空格、中文和查询符号")]
    public void EncodePath_EscapesUnsafeCharacters()
    {
        const String path = "资料 2026/#1&a=b?.txt";

        var encoded = FileManagerUrl.EncodePath(path);

        Assert.Equal("%E8%B5%84%E6%96%99%202026/%231%26a%3Db%3F.txt", encoded);
        Assert.Equal(path, Uri.UnescapeDataString(encoded));
        Assert.DoesNotContain("%2F", encoded);
    }

    [Fact(DisplayName = "路径编码：查询参数不直接输出反斜杠")]
    public void EncodePath_DoesNotOutputRawBackslash()
    {
        var encoded = FileManagerUrl.EncodePath("OpAI\\Data");

        Assert.DoesNotContain("\\", encoded);
        if (Path.DirectorySeparatorChar == '\\') Assert.Equal("OpAI/Data", encoded);
    }

    [Fact(DisplayName = "路径编码：空路径返回空查询值")]
    public void EncodePath_Empty()
    {
        Assert.Equal("", FileManagerUrl.EncodePath(null));
        Assert.Equal("", FileManagerUrl.EncodePath(""));
    }
}
