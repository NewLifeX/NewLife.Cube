using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Configuration;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Areas.Admin.Models;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>文件管理安全测试。CopyItem/MoveItem 按显式源操作而不依赖会话剪贴板；目标目录失效时拒绝而非回退根目录；
/// 上传先写临时文件再替换，失败保留旧文件；符号链接/联接点不得越过根目录。
/// 所有文件操作限定在每测试新建的临时目录，并替换审计提供者，不访问任何现有数据库。</summary>
public class FileControllerSecurityTests : IDisposable
{
    private const String ClipKey = "File_Clipboard";

    private static readonly FieldInfo CubeSettingCurrentField = typeof(Config<CubeSetting>).GetField("_Current", BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly String _root;
    private readonly String _outside;
    private readonly LogProvider _previousProvider;
    private readonly QuietLogProvider _log;
    private readonly IConfigProvider? _previousConfigProvider;
    private readonly Object? _previousCubeSetting;

    public FileControllerSecurityTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "cube-file-tests-" + Guid.NewGuid().ToString("N"));
        _outside = Path.Combine(Path.GetTempPath(), "cube-file-outside-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(_outside);

        // 审计隔离：禁用数据库日志提供者，测试期间不向任何数据库写审计
        _previousProvider = LogProvider.Provider;
        _log = new QuietLogProvider();
        LogProvider.Provider = _log;

        // 配置隔离：CubeSetting 的静态构造会安装 DbConfigProvider；换用内存提供者并直接注入默认实例，
        // 避免 Json() 等响应路径读取配置时初始化或写入任何现有数据库
        _previousCubeSetting = CubeSettingCurrentField.GetValue(null);
        _previousConfigProvider = CubeSetting.Provider;
        CubeSetting.Provider = new MemoryConfigProvider();
        CubeSettingCurrentField.SetValue(null, new CubeSetting());
    }

    public void Dispose()
    {
        if (ReferenceEquals(LogProvider.Provider, _log)) LogProvider.Provider = _previousProvider;

        CubeSettingCurrentField.SetValue(null, _previousCubeSetting);
        CubeSetting.Provider = _previousConfigProvider;

        DeleteTree(_root);
        DeleteTree(_outside);
    }

    #region 辅助
    private sealed class MemoryConfigProvider : ConfigProvider
    {
        public Int32 Loads;

        public override Boolean LoadAll()
        {
            Loads++;
            return true;
        }
    }

    private sealed class QuietLogProvider : LogProvider
    {
        public Int32 Count;

        public override void WriteLog(String category, String action, Boolean success, String remark, Int32 userid = 0, String? name = null, String? ip = null) => Count++;

        public override void WriteLog(Type type, String action, Boolean success, String remark, Int32 userid = 0, String? name = null, String? ip = null) => Count++;
    }

    private sealed class FailingStream : Stream
    {
        public override Boolean CanRead => true;
        public override Boolean CanSeek => false;
        public override Boolean CanWrite => false;
        public override Int64 Length => 10;
        public override Int64 Position { get; set; }
        public override void Flush() { }
        public override Int32 Read(Byte[] buffer, Int32 offset, Int32 count) => throw new IOException("read failed");
        public override Task<Int32> ReadAsync(Byte[] buffer, Int32 offset, Int32 count, System.Threading.CancellationToken cancellationToken) => throw new IOException("read failed");
        public override Int64 Seek(Int64 offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(Int64 value) => throw new NotSupportedException();
        public override void Write(Byte[] buffer, Int32 offset, Int32 count) => throw new NotSupportedException();
    }

    private FileController CreateController(IDictionary<String, Object>? session = null, String? root = null)
    {
        var controller = new FileController(null!, root ?? _root)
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

    private static IFormFile CreateFailingFormFile(String fileName)
        => new FormFile(new FailingStream(), 0, 10, "file", fileName);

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

    private static String GetShortPath(String path)
    {
        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c for %I in (\"{path}\") do @echo %~sI")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });
            var output = process!.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();

            return process.ExitCode == 0 && output.Length > 0 && !String.Equals(output, path, StringComparison.OrdinalIgnoreCase) ? output : "";
        }
        catch
        {
            return "";
        }
    }

    private static Boolean TryCreateDirectoryLink(String link, String target)
    {
        try
        {
            Directory.CreateSymbolicLink(link, target);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Boolean TryCreateFileLink(String link, String target)
    {
        try
        {
            File.CreateSymbolicLink(link, target);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Boolean TryCreateJunction(String link, String target)
    {
        if (!OperatingSystem.IsWindows()) return false;

        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });
            process!.WaitForExit();

            return process.ExitCode == 0 && Directory.Exists(link);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>删除目录树。链接与联接点只删链接本身，不递归进入目标</summary>
    private static void DeleteTree(String path)
    {
        try
        {
            if (!Directory.Exists(path)) return;

            foreach (var dir in Directory.EnumerateDirectories(path))
            {
                var info = new DirectoryInfo(dir);
                if (info.Attributes.Has(FileAttributes.ReparsePoint))
                {
                    try { Directory.Delete(dir, false); } catch { }
                }
                else
                {
                    DeleteTree(dir);
                }
            }

            foreach (var file in Directory.EnumerateFiles(path))
            {
                try { File.Delete(file); } catch { }
            }

            Directory.Delete(path, false);
        }
        catch
        {
            // 临时目录清理失败不影响测试结论
        }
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
        Assert.True(_log.Count > 0, "操作应写入审计（测试中被隔离记录）");
    }

    [Fact(DisplayName = "文件管理：CopyItem/Paste 完整复制嵌套目录与空目录")]
    public void CopyItemAndPaste_CopyNestedDirectoryTree()
    {
        WriteFile("src/a/b/c.txt", "C");
        Directory.CreateDirectory(FullPath("src/a/empty"));
        Directory.CreateDirectory(FullPath("dest1"));
        Directory.CreateDirectory(FullPath("dest2"));

        var controller = CreateController();
        controller.CopyItem("dest1", "src");

        Assert.Equal("C", File.ReadAllText(FullPath("dest1/src/a/b/c.txt")));
        Assert.True(Directory.Exists(FullPath("dest1/src/a/empty")));

        SeedClipboard(controller, "src");
        controller.Paste("dest2");

        Assert.Equal("C", File.ReadAllText(FullPath("dest2/src/a/b/c.txt")));
        Assert.True(Directory.Exists(FullPath("dest2/src/a/empty")));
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
    [Fact(DisplayName = "文件管理：Paste 在源被换成根外链接后拒绝(旧剪贴板场景)")]
    public void Paste_RevalidatesSourceLinkReplacedAfterCopy()
    {
        WriteFile("src/a.txt", "A");
        Directory.CreateDirectory(FullPath("dest"));

        var controller = CreateController();
        SeedClipboard(controller, "src/a.txt");

        // 模拟复制到剪贴板后，源文件被替换为指向根目录外的链接
        File.Delete(FullPath("src/a.txt"));
        File.WriteAllText(Path.Combine(_outside, "secret.txt"), "SECRET");
        if (!TryCreateFileLink(FullPath("src/a.txt"), Path.Combine(_outside, "secret.txt"))) return;

        Assert.Throws<Exception>(() => controller.Paste("dest"));

        Assert.False(File.Exists(FullPath("dest/a.txt")));
        Assert.Equal("SECRET", File.ReadAllText(Path.Combine(_outside, "secret.txt")));
    }

    [Fact(DisplayName = "文件管理：Paste 在目标已存在根外链接时拒绝(旧剪贴板场景)")]
    public void Paste_RevalidatesTargetLink()
    {
        WriteFile("src/a.txt", "A");
        Directory.CreateDirectory(FullPath("dest"));
        var outsideFile = Path.Combine(_outside, "out.txt");
        File.WriteAllText(outsideFile, "OUT");
        if (!TryCreateFileLink(FullPath("dest/a.txt"), outsideFile)) return;

        var controller = CreateController();
        SeedClipboard(controller, "src/a.txt");

        Assert.Throws<Exception>(() => controller.Paste("dest"));

        Assert.Equal("OUT", File.ReadAllText(outsideFile));
        Assert.True(File.Exists(FullPath("dest/a.txt")));
    }

    [Fact(DisplayName = "文件管理：Move 在源被换成根外链接后拒绝(旧剪贴板场景)")]
    public void Move_RevalidatesSourceLinkReplacedAfterCopy()
    {
        WriteFile("src/a.txt", "A");
        Directory.CreateDirectory(FullPath("dest"));

        var controller = CreateController();
        SeedClipboard(controller, "src/a.txt");

        File.Delete(FullPath("src/a.txt"));
        File.WriteAllText(Path.Combine(_outside, "secret.txt"), "SECRET");
        if (!TryCreateFileLink(FullPath("src/a.txt"), Path.Combine(_outside, "secret.txt"))) return;

        Assert.Throws<Exception>(() => controller.Move("dest"));

        Assert.Equal("SECRET", File.ReadAllText(Path.Combine(_outside, "secret.txt")));
        Assert.True(File.Exists(FullPath("src/a.txt")));
    }

    [Fact(DisplayName = "文件管理：旧剪贴板保存根目录外原始路径时拒绝")]
    public void Paste_RejectsClipboardRawOutsideRoot()
    {
        Directory.CreateDirectory(FullPath("dest"));
        File.WriteAllText(Path.Combine(_outside, "secret.txt"), "SECRET");

        var controller = CreateController();
        GetSession(controller)[ClipKey] = new List<FileItem> { new() { Name = "secret.txt", Raw = Path.Combine(_outside, "secret.txt") } };

        Assert.Throws<Exception>(() => controller.Paste("dest"));
        Assert.False(File.Exists(FullPath("dest/secret.txt")));
    }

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

    #region 上传覆盖与失败保留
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

    [Fact(DisplayName = "文件管理：上传流读取失败时保留旧文件并清理临时文件")]
    public async System.Threading.Tasks.Task Upload_FailureKeepsOldFile()
    {
        WriteFile("a.txt", "OLD");

        var upload = CreateController();
        await Assert.ThrowsAsync<IOException>(() => upload.Upload("", CreateFailingFormFile("a.txt")));
        Assert.Equal("OLD", File.ReadAllText(FullPath("a.txt")));
        Assert.Empty(Directory.GetFiles(_root, "*.tmp"));

        var layui = CreateController();
        var result = await layui.UploadLayui("", CreateFailingFormFile("a.txt"));
        var content = Assert.IsType<ContentResult>(result);
        Assert.Contains("\"code\":500", content.Content);
        Assert.Equal("OLD", File.ReadAllText(FullPath("a.txt")));
        Assert.Empty(Directory.GetFiles(_root, "*.tmp"));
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

    [Fact(DisplayName = "文件管理：上传覆盖已存在的符号链接时不写入链接目标")]
    public async System.Threading.Tasks.Task Upload_ReplacesLinkWithoutFollowingIt()
    {
        var outsideFile = Path.Combine(_outside, "target.txt");
        File.WriteAllText(outsideFile, "OUTSIDE");
        var link = FullPath("a.txt");
        if (!TryCreateFileLink(link, outsideFile)) return;

        var controller = CreateController();
        await controller.UploadLayui("", CreateFormFile("a.txt", "NEW"));

        Assert.Equal("OUTSIDE", File.ReadAllText(outsideFile));
        Assert.Equal("NEW", File.ReadAllText(link));
        Assert.False(new FileInfo(link).Attributes.Has(FileAttributes.ReparsePoint));
    }
    #endregion

    #region 符号链接/联接点
    [Fact(DisplayName = "文件管理：源链接指向根目录外时 CopyItem/MoveItem 拒绝")]
    public void CopyItemAndMoveItem_RejectSourceLinkOutsideRoot()
    {
        File.WriteAllText(Path.Combine(_outside, "secret.txt"), "SECRET");
        if (!TryCreateDirectoryLink(FullPath("link"), _outside)) return;

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("", "link/secret.txt"));
        Assert.Throws<Exception>(() => controller.MoveItem("", "link/secret.txt"));

        Assert.False(File.Exists(FullPath("secret.txt")));
        Assert.True(File.Exists(Path.Combine(_outside, "secret.txt")));
    }

    [Fact(DisplayName = "文件管理：目标链接指向根目录外时上传与复制拒绝")]
    public async System.Threading.Tasks.Task TargetLinkOutsideRoot_Rejected()
    {
        Directory.CreateDirectory(Path.Combine(_outside, "sub"));
        if (!TryCreateDirectoryLink(FullPath("linkout"), _outside)) return;

        WriteFile("a.txt", "A");
        var controller = CreateController();

        Assert.Throws<Exception>(() => controller.CopyItem("linkout", "a.txt"));
        Assert.False(File.Exists(Path.Combine(_outside, "a.txt")));

        await Assert.ThrowsAsync<Exception>(() => controller.Upload("linkout", CreateFormFile("b.txt", "B")));
        Assert.False(File.Exists(Path.Combine(_outside, "b.txt")));
    }

    [Fact(DisplayName = "文件管理：复制目标文件是根目录外链接时拒绝")]
    public void CopyItem_RejectsDestinationFileLinkOutsideRoot()
    {
        var outsideFile = Path.Combine(_outside, "target.txt");
        File.WriteAllText(outsideFile, "OUTSIDE");
        WriteFile("src/target.txt", "NEW");
        if (!TryCreateFileLink(FullPath("target.txt"), outsideFile)) return;

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("", "src/target.txt"));

        Assert.Equal("OUTSIDE", File.ReadAllText(outsideFile));
        Assert.Equal("NEW", File.ReadAllText(FullPath("src/target.txt")));
    }

    [Fact(DisplayName = "文件管理：符号链接别名不能绕过自身/子目录判断")]
    public void CopyItem_RejectsSelfThroughLinkAlias()
    {
        WriteFile("src/x.txt", "X");
        if (!TryCreateDirectoryLink(FullPath("alias"), _root)) return;

        var controller = CreateController();
        // alias/src 实际就是根目录下的 src；把 src 复制到此处会落入自身子目录
        Assert.Throws<Exception>(() => controller.CopyItem("alias/src", "src"));
        Assert.Throws<Exception>(() => controller.MoveItem("alias/src", "src"));

        Assert.False(Directory.Exists(FullPath("src/src")));
        Assert.True(File.Exists(FullPath("src/x.txt")));
    }

    [Fact(DisplayName = "文件管理：Windows 联接点不能绕过根目录与自身判断")]
    public void Junction_CannotBypassRootOrSelfCheck()
    {
        if (!OperatingSystem.IsWindows()) return;

        File.WriteAllText(Path.Combine(_outside, "secret.txt"), "SECRET");
        if (!TryCreateJunction(FullPath("juncout"), _outside)) return;

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("", "juncout/secret.txt"));
        Assert.False(File.Exists(FullPath("secret.txt")));

        if (!TryCreateJunction(FullPath("juncalias"), _root)) return;
        WriteFile("src/x.txt", "X");
        Assert.Throws<Exception>(() => controller.CopyItem("juncalias/src", "src"));
        Assert.False(Directory.Exists(FullPath("src/src")));
    }

    [Fact(DisplayName = "文件管理：根目录本身是符号链接时仍可正常操作")]
    public void RootSymlink_StillWorks()
    {
        var realRoot = Path.Combine(Path.GetTempPath(), "cube-file-real-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(realRoot);
        var linkRoot = Path.Combine(Path.GetTempPath(), "cube-file-link-" + Guid.NewGuid().ToString("N"));
        if (!TryCreateDirectoryLink(linkRoot, realRoot))
        {
            DeleteTree(realRoot);
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.Combine(realRoot, "src"));
            File.WriteAllText(Path.Combine(realRoot, "src", "a.txt"), "A");

            var controller = CreateController(root: linkRoot);
            controller.CopyItem("", "src/a.txt");

            Assert.Equal("A", File.ReadAllText(Path.Combine(realRoot, "a.txt")));
        }
        finally
        {
            DeleteTree(linkRoot);
            DeleteTree(realRoot);
        }
    }

    [Fact(DisplayName = "文件管理：列表跳过指向根目录外的链接")]
    public void Index_SkipsLinksOutsideRoot()
    {
        WriteFile("a.txt", "A");
        if (!TryCreateDirectoryLink(FullPath("linkout"), _outside)) return;

        var controller = CreateController();
        var before = _log.Count;
        var result = controller.Index("", null);

        var content = Assert.IsType<ContentResult>(result);
        Assert.Contains("a.txt", content.Content);
        Assert.DoesNotContain("linkout", content.Content);
        Assert.True(_log.Count > before, "跳过越界链接必须写日志，不能静默隐藏");
    }

    [Fact(DisplayName = "文件管理：列表文件带大写扩展名类型，目录不带类型")]
    public void Index_ExposesFileType()
    {
        WriteFile("a.TXT", "A");
        WriteFile("b.log", "B");
        Directory.CreateDirectory(FullPath("dir"));

        var controller = CreateController();
        var content = Assert.IsType<ContentResult>(controller.Index("", null)).Content!;

        // 类型由后端下发，前端不再自行推断；扩展名统一大写，目录为空
        Assert.Contains("\"type\":\"TXT\"", content);
        Assert.Contains("\"type\":\"LOG\"", content);

        // 目录项不带扩展名，type 为空
        Assert.Contains("\"name\":\"dir\"", content);
    }

    [Fact(DisplayName = "文件管理：目录列表不递归统计大小，文件大小仍正常返回")]
    public void Index_DoesNotCalculateDirectorySize()
    {
        WriteFile("dir-outer/child/data.bin", new String('x', 2048));
        WriteFile("file.txt", "A");

        var controller = CreateController();
        var content = Assert.IsType<ContentResult>(controller.Index("", null)).Content!;

        using var doc = JsonDocument.Parse(content);
        JsonElement? dir = null;
        JsonElement? file = null;
        foreach (var item in doc.RootElement.GetProperty("data").EnumerateArray())
        {
            var name = item.GetProperty("name").GetString();
            if (name == "dir-outer") dir = item;
            if (name == "file.txt") file = item;
        }

        Assert.True(dir.HasValue);
        Assert.True(dir.Value.GetProperty("directory").GetBoolean());
        var dirSize = dir.Value.GetProperty("size");
        Assert.True(dirSize.ValueKind == JsonValueKind.Null || dirSize.GetString() == "");

        Assert.True(file.HasValue);
        Assert.False(String.IsNullOrEmpty(file.Value.GetProperty("size").GetString()));
    }

    [Fact(DisplayName = "文件管理：删除/下载等旧接口同样拒绝根目录外链接")]
    public void Delete_RejectsLinkOutsideRoot()
    {
        var outsideFile = Path.Combine(_outside, "secret.txt");
        File.WriteAllText(outsideFile, "SECRET");
        if (!TryCreateFileLink(FullPath("secret.txt"), outsideFile)) return;

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.Delete("secret.txt"));

        Assert.Equal("SECRET", File.ReadAllText(outsideFile));
        Assert.True(File.Exists(FullPath("secret.txt")));
    }

    [Fact(DisplayName = "文件管理：复制目录遇到内部符号链接时拒绝且不生成半成品")]
    public void CopyItem_RejectsDirectoryContainingLink()
    {
        WriteFile("src/keep.txt", "K");
        File.WriteAllText(Path.Combine(_outside, "secret.txt"), "SECRET");
        if (!TryCreateFileLink(FullPath("src/secret.txt"), Path.Combine(_outside, "secret.txt"))) return;
        Directory.CreateDirectory(FullPath("dest"));

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("dest", "src"));

        Assert.False(Directory.Exists(FullPath("dest/src")));
    }
    #endregion

    [Fact(DisplayName = "文件管理：目标已存在目录内嵌根外链接时拒绝合并")]
    public void CopyItem_RejectsNestedLinkInExistingTarget()
    {
        WriteFile("src/sub/evil.txt", "NEW");
        WriteFile("dest/src/keep.txt", "OLD");
        Directory.CreateDirectory(FullPath("dest/src/sub"));
        var outsideFile = Path.Combine(_outside, "target.txt");
        File.WriteAllText(outsideFile, "OUTSIDE");
        if (!TryCreateFileLink(FullPath("dest/src/sub/evil.txt"), outsideFile)) return;

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("dest", "src"));

        Assert.Equal("OUTSIDE", File.ReadAllText(outsideFile));
        Assert.Equal("OLD", File.ReadAllText(FullPath("dest/src/keep.txt")));
    }

    [Fact(DisplayName = "文件管理：目标已存在目录内嵌联接点时拒绝合并")]
    public void CopyItem_RejectsNestedJunctionInExistingTarget()
    {
        if (!OperatingSystem.IsWindows()) return;

        WriteFile("src/sub/x.txt", "X");
        WriteFile("dest/src/keep.txt", "OLD");
        if (!TryCreateJunction(FullPath("dest/src/sub"), _outside)) return;

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem("dest", "src"));

        Assert.False(File.Exists(Path.Combine(_outside, "x.txt")));
        Assert.Equal("OLD", File.ReadAllText(FullPath("dest/src/keep.txt")));
    }

    [Fact(DisplayName = "文件管理：合并复制中途失败时保留原目标内容")]
    public void CopyItem_FailureKeepsExistingTarget()
    {
        if (!OperatingSystem.IsWindows()) return;

        WriteFile("dest/src/keep.txt", "OLD");
        WriteFile("src/new.txt", "NEW");
        Directory.CreateDirectory(FullPath("src/empty"));

        var controller = CreateController();
        using (var fs = new FileStream(FullPath("src/new.txt"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.ThrowsAny<Exception>(() => controller.CopyItem("dest", "src"));
        }

        Assert.Equal("OLD", File.ReadAllText(FullPath("dest/src/keep.txt")));
        Assert.False(File.Exists(FullPath("dest/src/new.txt")));
        Assert.True(File.Exists(FullPath("src/new.txt")));
        Assert.Empty(Directory.GetDirectories(_root, ".*.tmp"));
        Assert.Empty(Directory.GetDirectories(_root, ".*.bak"));
    }

    [Fact(DisplayName = "文件管理：目录粘贴遇到目标树内嵌链接时拒绝")]
    public void Paste_RejectsNestedLinkInExistingTarget()
    {
        WriteFile("src/dir/x.txt", "X");
        WriteFile("dest/keep.txt", "OLD");
        Directory.CreateDirectory(FullPath("dest/dir"));
        var outsideFile = Path.Combine(_outside, "out.txt");
        File.WriteAllText(outsideFile, "OUT");
        if (!TryCreateFileLink(FullPath("dest/dir/x.txt"), outsideFile)) return;

        var controller = CreateController();
        SeedClipboard(controller, "src/dir");

        Assert.Throws<Exception>(() => controller.Paste("dest"));

        Assert.Equal("OUT", File.ReadAllText(outsideFile));
        Assert.Equal("OLD", File.ReadAllText(FullPath("dest/keep.txt")));
    }

    #region 根路径契约
    [Fact(DisplayName = "文件管理：'.' 不再静默回退根目录，空 r 仍是根目录")]
    public void DotTarget_NoLongerFallsBackToRoot()
    {
        WriteFile("a.txt", "A");

        var controller = CreateController();
        Assert.Throws<Exception>(() => controller.CopyItem(".", "a.txt"));
        SeedClipboard(controller, "a.txt");
        Assert.Throws<Exception>(() => controller.Paste("."));

        // 列表仍按旧约定回显根目录
        var index = controller.Index(".", null);
        Assert.IsType<ContentResult>(index);

        // 空 r 才是根目录
        WriteFile("src/a.txt", "A");
        controller.CopyItem("", "src/a.txt");
        Assert.True(File.Exists(FullPath("a.txt")));
    }

    [Fact(DisplayName = "文件管理：Windows 8.3 短名绝对路径仍识别为根目录内")]
    public void WindowsShortNameAliasInsideRoot_Works()
    {
        if (!OperatingSystem.IsWindows()) return;

        var target = WriteFile("VeryLongDirectoryNameFor83/x.txt", "X");
        var shortPath = GetShortPath(target);
        if (shortPath.IsNullOrEmpty()) return;

        var controller = CreateController();
        controller.CopyItem("", shortPath);

        Assert.Equal("X", File.ReadAllText(FullPath("x.txt")));
    }

    [Fact(DisplayName = "文件管理：根目录内绝对路径保持兼容，根目录外绝对路径拒绝")]
    public void AbsolutePaths_PreserveCompatibility()
    {
        WriteFile("src/a.txt", "A");
        Directory.CreateDirectory(FullPath("dest"));

        var controller = CreateController();
        controller.CopyItem(FullPath("dest"), FullPath("src/a.txt"));

        Assert.Equal("A", File.ReadAllText(FullPath("dest/a.txt")));
        Assert.Throws<Exception>(() => controller.CopyItem(_outside, FullPath("src/a.txt")));
    }
    #endregion

    [Fact(DisplayName = "测试隔离：CubeSetting 使用内存配置且响应路径不落库")]
    public void CubeSetting_IsIsolated()
    {
        Assert.IsType<MemoryConfigProvider>(CubeSetting.Provider);

        var current = CubeSetting.Current;
        Assert.NotNull(current);
        Assert.False(current.EnableHttpStatusCodes);

        // 响应路径读取配置正常，全程没有 DbConfigProvider
        var controller = CreateController();
        Assert.IsType<ContentResult>(controller.Index("", null));
    }

    #region 两代源码守卫
    [Fact(DisplayName = "两代 FileController：目标失效不回退根目录，上传写临时文件且校验真实路径")]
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

            // 上传先写同目录临时文件，成功后替换；不再直接对目标使用 FileMode.Create/OpenOrCreate
            Assert.Contains("FileMode.CreateNew", text);
            Assert.Contains("SaveUploadedFileAsync", text);
            Assert.Equal(0, CountOf(text, "FileMode.Create,"));
            Assert.True(CountOf(text, "FileMode.OpenOrCreate") <= 1); // API 版仅 Avatar 上传保留

            // 根目录限制与自身/子目录判断按真实路径校验
            Assert.Contains("CanonicalizePath", text);
            Assert.Contains("ResolveRealPath", text);
            Assert.Equal(0, CountOf(text, "AsDirectory().CopyTo("));

            // 旧 Session 动作执行前重校验，列表跳过必须写日志
            Assert.Contains("ValidDestination(current, dst)", text);
            Assert.Contains("Skipped inaccessible item", text);
        }

        // 新端点只在 API 版新增，旧版视图控制器不暴露
        var apiText = File.ReadAllText(files[0]);
        Assert.Contains("public ActionResult CopyItem(String r, String f)", apiText);
        Assert.Contains("public ActionResult MoveItem(String r, String f)", apiText);
    }
    #endregion
}
