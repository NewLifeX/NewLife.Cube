using System;
using System.IO;
using System.Linq;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>
/// CI 门禁测试。发布流水线（publish/publish-beta）只负责构建、打包、推送，
/// 测试门禁统一由 test.yml 承担（push/PR 触发，多平台矩阵 + 前端 i18n + E2E）。
/// 这里守护"测试工作流真的会跑后端测试"，防止调整流水线时把测试门禁整体删掉。
/// </summary>
public class CiGateTests
{
    private static String? FindWorkflowDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, ".github", "workflows");
            if (Directory.Exists(path)) return path;

            dir = dir.Parent;
        }

        return null;
    }

    private static String ReadWorkflow(String dir, String name)
    {
        var file = Path.Combine(dir, name);
        Assert.True(File.Exists(file), $"缺少工作流 {name}");

        return File.ReadAllText(file);
    }

    [Fact(DisplayName = "CI_测试工作流覆盖两个后端测试工程")]
    public void TestWorkflow_CoversBackendTests()
    {
        var dir = FindWorkflowDir();
        if (dir == null) return;

        var yml = ReadWorkflow(dir, "test.yml");

        Assert.Contains("XUnitTest/XUnitTest.csproj", yml);
        Assert.Contains("NewLife.Cube.Tests/NewLife.Cube.Tests.csproj", yml);
        Assert.Contains("dotnet test", yml);
    }

    [Fact(DisplayName = "发布门禁_共享包发布前运行前端包测试")]
    public void NpmPublishWorkflow_RunsPackageTests()
    {
        var dir = FindWorkflowDir();
        if (dir == null) return;

        var yml = ReadWorkflow(dir, "publish-npm.yml");

        Assert.Contains("pnpm", yml);
        Assert.Contains("test", yml);
    }

    [Fact(DisplayName = "CI_存在独立测试工作流")]
    public void TestWorkflow_Exists()
    {
        var dir = FindWorkflowDir();
        if (dir == null) return;

        var yml = ReadWorkflow(dir, "test.yml");

        Assert.True(yml.Contains("dotnet test") || yml.Contains("test:unit"), "测试工作流应包含后端或前端测试步骤");
    }

    [Fact(DisplayName = "发布工作流_统一打包五个NuGet包")]
    public void PublishWorkflows_PackAllPackages()
    {
        var dir = FindWorkflowDir();
        if (dir == null) return;

        var root = Directory.GetParent(dir)!.Parent!.FullName;
        var script = File.ReadAllText(Path.Combine(root, "scripts", "pack-nuget.mjs"));

        foreach (var name in new[] { "publish.yml", "publish-beta.yml" })
        {
            var yml = ReadWorkflow(dir, name);

            Assert.Contains("scripts/pack-nuget.mjs", yml);
            Assert.Contains(name == "publish.yml" ? "--channel stable" : "--channel beta", yml);
        }

        // 发布工程清单已集中到 pack-nuget.mjs，工作流只调用脚本，避免两处清单漂移。
        foreach (var project in new[]
        {
            "NewLife.Cube/NewLife.Cube.csproj",
            "NewLife.CubeNC/NewLife.CubeNC.csproj",
            "NewLife.Cube.Swagger/NewLife.Cube.Swagger.csproj",
            "NewLife.Cube.Vue/NewLife.Cube.Vue.csproj",
            "NewLife.Cube.DataStudio/NewLife.Cube.DataStudio.csproj",
        })
        {
            Assert.Contains(project, script);
        }
        Assert.Contains("['NewLife.Cube', 'NewLife.Cube.Core', 'NewLife.Cube.Swagger', 'NewLife.Cube.Vue', 'NewLife.Cube.DataStudio']", script);
        Assert.Contains("未找到 NuGet 包", script);
        Assert.Contains("未找到符号包", script);
        Assert.Contains("'--version-suffix'", script);
        Assert.Contains("'--no-build'", script);

        // 前端必须先构建，再打包 Vue，否则会把空 wwwroot 发出去
        var frontend = script.IndexOf("'build:vue'", StringComparison.Ordinal);
        var pack = script.IndexOf("'pack'", StringComparison.Ordinal);
        Assert.True(frontend >= 0 && pack > frontend, "pack-nuget.mjs 中 Vue 前端构建应早于打包");
    }

    [Fact(DisplayName = "稳定版发布_创建GitHub Release并校验标签")]
    public void PublishWorkflow_CreatesGitHubRelease()
    {
        var dir = FindWorkflowDir();
        if (dir == null) return;

        var yml = ReadWorkflow(dir, "publish.yml");

        Assert.Contains("contents: write", yml);
        Assert.Contains("release create", yml);
        Assert.Contains("--verify-tag", yml);
        Assert.Contains("gh \"${args[@]}\"", yml);
        Assert.Contains("VersionPrefix", yml);
        Assert.Contains("GITHUB_REF_NAME", yml);
    }
}
