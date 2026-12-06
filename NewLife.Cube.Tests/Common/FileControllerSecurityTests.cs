using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Areas.Admin.Models;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>文件管理安全测试。CopyItem/MoveItem 按显式源操作而不依赖会话剪贴板；目标目录失效时拒绝而非回退根目录；
/// 上传覆盖同名短文件必须截断旧内容。所有文件操作限定在每测试新建的临时目录，不触碰仓库 Bin/Data。</summary>
public class FileControllerSecurityTests : IDisposable
{
    private const String ClipKey = "File_Clipboard";

    private readonly String _root;

    public FileControllerSecurityTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "cube-file-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }
        catch
        {
            // 临时目录清理失败不影响测试结论
        }
    }

    #region 辅助
    private FileController CreateController(IDictionary<String, Object>? session = null)
    {
        var controller = new FileController(null!, _root)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        // Session 为 public 属性、setter 私有，这里注入独立字典，避免依赖进程级状态
        typeof(ControllerBaseX).GetProperty(nameof(ControllerBaseX.Session))!.SetValue(controller, session ?? new Dictionary<String, Object>());

        return controller;
    }

    private static IDictionary<String, Object> GetSession(FileController controller)
        => (IDictionary<String, Object>)typeof(ControllerBaseX).GetProperty(nameof(ControllerBaseX.Session))!.GetValue(controller)!;

    private String FullPath(String relative) => Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));

    private String WriteFile(String relative, String content)
    {
        var path = FullPath(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);

        return path;
    }

    private void SeedClipboard(FileController controller, params String[] relativePaths)
    {
        var list = new List<FileItem>();
        foreach (var relative in relativePaths)
        {
            var full = FullPath(relative);
            list.Add(new FileItem
            {
                Name = Path.GetFileName(full),
                Raw = full,
                Directory = Directory.Exists(full),
            });
        }
        GetSession(controller)[ClipKey] = list;
    }

    private static IFormFile CreateFormFile(String fileName, String content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", fileName);
    }

    private static String FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "魔方.slnx"))) return dir.FullName;

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Repository root not found");
    }

    private static Int32 CountOf(String text, String value)
    {
        var count = 0;
        for (var idx = text.IndexOf(value, StringComparison.Ordinal); idx >= 0; idx = text.IndexOf(value, idx + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
    #endregion

    #region CopyItem/MoveItem
    [Fact(DisplayName = "文件管理：CopyItem 精确复制指定源到根目录")]
    public void CopyItem_CopiesExactSource_ToRoot()
    {
        WriteFile("a/report.txt", "A");
        WriteFile("b/report.txt", "B");

        var controller = CreateController();
        controller.CopyItem("", "a/report.txt");

        Assert.Equal("A", File.ReadAllText(FullPath("report.txt")));
        Assert.Equal("A", File.ReadAllText(FullPath("a/report.txt")));
        Assert.Equal("B", File.ReadAllText(FullPath("b/report.txt")));
    }

    [Fact(DisplayName = "文件管理：CopyItem 复制目录树到指定目标目录")]
    public void CopyItem_CopiesDirectory()
    {
        WriteFile("src/dir/x.txt", "X");
        Directory.CreateDirectory(FullPath("dest"));

        var controller = CreateController();
        controller.CopyItem("dest", "src/dir");

        Assert.Equal("X", File.ReadAllText(FullPath("dest/dir/x.txt")));
        Assert.True(File.Exists(FullPath("src/dir/x.txt")));
    }

    [Fact(DisplayName = "文件管理：MoveItem 只移动显式指定源，忽略会话剪贴板(跨标签并发)")]
    public void MoveItem_IgnoresSessionClipboard()
    {
        WriteFile("tabA/a.txt", "A");
        WriteFile("tabA/b.txt", "B");
        Directory.CreateDirectory(FullPath("tabB"));

        var controller = CreateController();

        // 标签 A 已把 a.txt 放入剪贴板；旧方案 Move 会移动剪贴板内容
        SeedClipboard(controller, "tabA/a.txt");

        controller.MoveItem("tabB", "tabA/b.txt");

        Assert.True(File.Exists(FullPath("tabA/a.txt")));
        Assert.False(File.Exists(FullPath("tabA/b.txt")));
        Assert.True(File.Exists(FullPath("tabB/b.txt")));
        Assert.False(File.Exists(FullPath("tabB/a.txt")));

        // 显式移动不消费剪贴板，标签 A 后续粘贴仍可用
        var clip = Assert.IsType<List<FileItem>>(GetSession(controller)[ClipKey]);
        Assert.Single(clip);
    }

    [Fact(DisplayName = "文件管理：目标目录不存在时 CopyItem/MoveItem 明确报错且不回退根目录")]
    public void CopyItemAndMoveItem_RejectMissingTarget_WithoutRootFallback()
    {
        WriteFile("src/a.txt", "A");

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("missing", "src/a.txt"));
        Assert.Throws<Exception>(() => controller.MoveItem("missing", "src/a.txt"));

        Assert.False(File.Exists(FullPath("a.txt")));
        Assert.True(File.Exists(FullPath("src/a.txt")));
    }

    [Fact(DisplayName = "文件管理：目标目录越界时 CopyItem/MoveItem 拒绝")]
    public void CopyItemAndMoveItem_RejectTargetOutsideRoot()
    {
        WriteFile("src/a.txt", "A");

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("..", "src/a.txt"));
        Assert.Throws<Exception>(() => controller.MoveItem("..", "src/a.txt"));

        Assert.True(File.Exists(FullPath("src/a.txt")));
    }

    [Fact(DisplayName = "文件管理：CopyItem/MoveItem 源不存在时报错")]
    public void CopyItemAndMoveItem_RejectMissingSource()
    {
        Directory.CreateDirectory(FullPath("dest"));

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("dest", "nope.txt"));
        Assert.Throws<Exception>(() => controller.MoveItem("dest", "nope.txt"));
    }

    [Fact(DisplayName = "文件管理：目录不允许复制或移动到自身子目录")]
    public void CopyItem_RejectsDirectoryIntoItself()
    {
        WriteFile("src/dir/x.txt", "X");

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("src/dir", "src/dir"));
        Assert.Throws<Exception>(() => controller.MoveItem("src/dir", "src/dir"));

        Assert.False(Directory.Exists(FullPath("src/dir/dir")));
        Assert.True(File.Exists(FullPath("src/dir/x.txt")));
    }
    #endregion

    #region 旧版 Paste/Move
    [Fact(DisplayName = "文件管理：Paste/Move 目标失效时报错且不清空剪贴板、不回退根目录")]
    public void PasteAndMove_RejectMissingTarget_WithoutRootFallback()
    {
        WriteFile("src/a.txt", "A");
        WriteFile("src/b.txt", "B");

        var paste = CreateController();
        SeedClipboard(paste, "src/a.txt");
        Assert.Throws<Exception>(() => paste.Paste("missing"));
        Assert.False(File.Exists(FullPath("a.txt")));
        Assert.Single(Assert.IsType<List<FileItem>>(GetSession(paste)[ClipKey]));

        var move = CreateController();
        SeedClipboard(move, "src/b.txt");
        Assert.Throws<Exception>(() => move.Move("missing"));
        Assert.False(File.Exists(FullPath("b.txt")));
        Assert.True(File.Exists(FullPath("src/b.txt")));
        Assert.Single(Assert.IsType<List<FileItem>>(GetSession(move)[ClipKey]));
    }

    [Fact(DisplayName = "文件管理：Paste/Move 合法目标保持原有行为")]
    public void PasteAndMove_KeepValidTargetBehavior()
    {
        WriteFile("src/a.txt", "A");
        WriteFile("src/b.txt", "B");
        Directory.CreateDirectory(FullPath("dest"));

        var paste = CreateController();
        SeedClipboard(paste, "src/a.txt");
        paste.Paste("dest");
        Assert.Equal("A", File.ReadAllText(FullPath("dest/a.txt")));
        Assert.True(File.Exists(FullPath("src/a.txt")));

        var move = CreateController();
        SeedClipboard(move, "src/b.txt");
        move.Move("dest");
        Assert.Equal("B", File.ReadAllText(FullPath("dest/b.txt")));
        Assert.False(File.Exists(FullPath("src/b.txt")));
    }

    [Fact(DisplayName = "文件管理：旧 public 方法签名与权限位保持不变")]
    public void OldPublicActions_KeepSignaturesAndPermissions()
    {
        Assert.Equal(PermissionFlags.Insert, GetPermission(nameof(FileController.Paste)));
        Assert.Equal(PermissionFlags.Insert, GetPermission(nameof(FileController.Move)));
        Assert.Equal(PermissionFlags.Insert, GetPermission(nameof(FileController.Upload)));
        Assert.Equal(PermissionFlags.Insert, GetPermission(nameof(FileController.UploadLayui)));
        Assert.Equal(PermissionFlags.Detail, GetPermission(nameof(FileController.Copy)));
        Assert.Equal(PermissionFlags.Detail, GetPermission(nameof(FileController.CancelCopy)));
        Assert.Equal(PermissionFlags.Detail, GetPermission(nameof(FileController.ClearClipboard)));

        // 新增端点沿用 Insert 授权并只接受 POST
        Assert.Equal(PermissionFlags.Insert, GetPermission(nameof(FileController.CopyItem)));
        Assert.Equal(PermissionFlags.Insert, GetPermission(nameof(FileController.MoveItem)));
        Assert.NotNull(typeof(FileController).GetMethod(nameof(FileController.CopyItem), [typeof(String), typeof(String)]));
        Assert.NotNull(typeof(FileController).GetMethod(nameof(FileController.MoveItem), [typeof(String), typeof(String)]));
        Assert.NotNull(typeof(FileController).GetMethod(nameof(FileController.Paste), [typeof(String)]));
        Assert.NotNull(typeof(FileController).GetMethod(nameof(FileController.Move), [typeof(String)]));
        Assert.NotNull(typeof(FileController).GetMethod(nameof(FileController.Upload), [typeof(String), typeof(IFormFile)]));
        Assert.NotNull(typeof(FileController).GetMethod(nameof(FileController.UploadLayui), [typeof(String), typeof(IFormFile)]));

        Assert.NotNull(typeof(FileController).GetCustomAttribute<FileManagerAuthorizeAttribute>());
    }

    private static PermissionFlags GetPermission(String action)
    {
        var method = typeof(FileController).GetMethod(action)!;
        Assert.NotNull(method.GetCustomAttribute<HttpPostAttribute>());

        return method.GetCustomAttribute<EntityAuthorizeAttribute>()!.Permission;
    }
    #endregion

    #region 上传覆盖
    [Fact(DisplayName = "文件管理：UploadLayui 覆盖同名文件时截断旧内容")]
    public async System.Threading.Tasks.Task UploadLayui_OverwriteTruncates()
    {
        WriteFile("a.txt", "0123456789ABCDEFGHIJ");

        var controller = CreateController();
        var result = await controller.UploadLayui("", CreateFormFile("a.txt", "abc"));

        Assert.IsType<ContentResult>(result);
        Assert.Equal("abc", File.ReadAllText(FullPath("a.txt")));
    }

    [Fact(DisplayName = "文件管理：Upload 覆盖同名文件时截断旧内容")]
    public async System.Threading.Tasks.Task Upload_OverwriteTruncates()
    {
        WriteFile("a.txt", "0123456789ABCDEFGHIJ");

        var controller = CreateController();
        var result = await controller.Upload("", CreateFormFile("a.txt", "abc"));

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("abc", File.ReadAllText(FullPath("a.txt")));
    }

    [Fact(DisplayName = "文件管理：上传到不存在目录时报错且不回退根目录")]
    public async System.Threading.Tasks.Task Upload_RejectsMissingTarget_WithoutRootFallback()
    {
        var controller = CreateController();
        await Assert.ThrowsAsync<Exception>(() => controller.Upload("missing", CreateFormFile("a.txt", "A")));
        Assert.False(File.Exists(FullPath("a.txt")));

        var layui = CreateController();
        var result = await layui.UploadLayui("missing", CreateFormFile("b.txt", "B"));
        var content = Assert.IsType<ContentResult>(result);
        Assert.Contains("\"code\":500", content.Content);
        Assert.False(File.Exists(FullPath("b.txt")));
    }
    #endregion

    #region 两代源码守卫
    [Fact(DisplayName = "两代 FileController：目标失效不回退根目录，上传改用截断写入")]
    public void BothGenerations_GuardAgainstRootFallbackAndUploadTruncation()
    {
        var root = FindRepositoryRoot();
        var files = new[]
        {
            Path.Combine(root, "NewLife.Cube", "Areas", "Admin", "Controllers", "FileController.cs"),
            Path.Combine(root, "NewLife.CubeNC", "Areas", "Admin", "Controllers", "FileController.cs"),
        };

        foreach (var file in files)
        {
            Assert.True(File.Exists(file), file);

            var text = File.ReadAllText(file);
            // 旧代码在 Upload/UploadLayui/Paste/Move 使用 GetDirectory(r) ?? Root.AsDirectory() 静默回退根目录。
            // 修复后仅 Index 列表保留该回退（非法路径回显根目录），其余动作必须走 GetTargetDirectory
            Assert.Equal(1, CountOf(text, "GetDirectory(r) ?? Root.AsDirectory()"));
            Assert.Contains("GetTargetDirectory(r)", text);
            // Upload 与 UploadLayui 都必须使用 FileMode.Create 覆盖截断；API 版仅 Avatar 上传允许保留 OpenOrCreate
            Assert.Equal(2, CountOf(text, "FileMode.Create"));
            Assert.True(CountOf(text, "FileMode.OpenOrCreate") <= 1);
        }

        // 新端点只在 API 版新增，旧版视图控制器不暴露
        var apiText = File.ReadAllText(files[0]);
        Assert.Contains("public ActionResult CopyItem(String r, String f)", apiText);
        Assert.Contains("public ActionResult MoveItem(String r, String f)", apiText);
    }
    #endregion
}
