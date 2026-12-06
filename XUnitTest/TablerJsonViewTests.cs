using System;
using System.IO;
using Xunit;

namespace XUnitTest;

/// <summary>Tabler 只读 JSON 限高样式已接到共享局部视图</summary>
public class TablerJsonViewTests
{
    [Fact(DisplayName = "Tabler 只读 JSON 使用限高样式")]
    public void ReadonlyJson_UsesCappedClass()
    {
        var root = FindRepoRoot();
        var css = File.ReadAllText(Path.Combine(root, "NewLife.CubeNC", "wwwroot", "Content", "tabler", "css", "cube-tabler.css"));
        var view = File.ReadAllText(Path.Combine(root, "NewLife.CubeNC", "Views", "Shared", "_Form_Json.cshtml"));
        var tabler = File.ReadAllText(Path.Combine(root, "NewLife.CubeNC", "Views", "Tabler", "_Form_Json.cshtml"));

        Assert.Contains(".cube-json-view", css);
        Assert.Contains("max-height: 320px", css);
        Assert.Contains("cube-json-view", view);
        Assert.Contains("cube-json-view", tabler);
    }

    static String FindRepoRoot()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var dir = new DirectoryInfo(start);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "魔方.slnx"))) return dir.FullName;
                dir = dir.Parent;
            }
        }
        throw new DirectoryNotFoundException("未找到仓库根目录");
    }
}
