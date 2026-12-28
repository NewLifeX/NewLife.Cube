using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube.Areas.Admin.Models;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>文件管理</summary>
[DisplayName("文件")]
[EntityAuthorize(PermissionFlags.Detail)]
[FileManagerAuthorize]
[AdminArea]
[Menu(28, true, Icon = "Files", LastUpdate = "20261206")]
public class FileController : ControllerBaseX
{
    #region 构造
    private IWebHostEnvironment _env;
    private readonly String _root;

    /// <summary>构造函数</summary>
    public FileController(IWebHostEnvironment env) => _env = env;

    /// <summary>构造函数。指定根目录，仅供测试隔离临时目录</summary>
    internal FileController(IWebHostEnvironment env, String root) : this(env) => _root = root;
    #endregion

    #region 基础
    private String Root => _root ?? "../".GetCurrentPath();

    private String _realRoot;
    private String RealRoot => _realRoot ??= CanonicalizePath(Root) ?? Root;

    /// <summary>路径比较规则。Windows 不区分大小写，其它平台按区分大小写处理，避免大小写别名越过根目录</summary>
    private static StringComparison PathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>判断真实路径是否位于根目录之内。根目录自身不算在内</summary>
    private Boolean IsInsideRoot(String realPath) => !realPath.IsNullOrEmpty() && realPath.StartsWith(RealRoot.EnsureEnd(Path.DirectorySeparatorChar + ""), PathComparison);

    /// <summary>解析路径的真实物理路径，逐级展开符号链接与联接点。无法解析时返回空，调用方按越权拒绝</summary>
    private static String ResolveRealPath(String path) => ResolveRealPath(path, 0);

    private static String ResolveRealPath(String path, Int32 depth)
    {
        if (path.IsNullOrEmpty() || depth > 32) return null;

        try
        {
            var full = Path.GetFullPath(path);
            var volume = Path.GetPathRoot(full);
            if (volume.IsNullOrEmpty()) return null;

            var current = volume;
            var parts = full[volume.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var next = Path.Combine(current, part);

                String target;
                try
                {
                    target = GetLinkTarget(next);
                }
                catch (FileNotFoundException)
                {
                    target = null;
                }
                catch (DirectoryNotFoundException)
                {
                    target = null;
                }

                if (target == null)
                {
                    current = next;
                }
                else
                {
                    var linkTarget = Path.IsPathRooted(target) ? target : Path.Combine(current, target);
                    var real = ResolveRealPath(linkTarget, depth + 1);
                    if (real == null) return null;

                    current = real;
                }
            }

            return current;
        }
        catch
        {
            // 无法解析的路径一律按越权处理
            return null;
        }
    }

    /// <summary>获取路径的链接目标。不是链接返回空；是链接但无法读取目标时抛出异常</summary>
    private static String GetLinkTarget(String path)
    {
        var attrs = System.IO.File.GetAttributes(path);
        if (!attrs.Has(FileAttributes.ReparsePoint)) return null;

        var info = attrs.Has(FileAttributes.Directory) ? (FileSystemInfo)new DirectoryInfo(path) : new FileInfo(path);
        return info.LinkTarget;
    }

    /// <summary>规范化路径：展开符号链接与联接点，Windows 上同时展开 8.3 短名。失败返回空</summary>
    private static String CanonicalizePath(String path)
    {
        var real = ResolveRealPath(path);
        if (real == null) return null;

        if (!OperatingSystem.IsWindows()) return real;

        // 未存在的部分只规范化最近的已存在祖先，其余按名字拼回
        var existing = real;
        var rest = "";
        while (!System.IO.File.Exists(existing) && !Directory.Exists(existing))
        {
            var parent = Path.GetDirectoryName(existing);
            if (parent.IsNullOrEmpty()) break;

            rest = rest.IsNullOrEmpty() ? Path.GetFileName(existing) : Path.Combine(Path.GetFileName(existing), rest);
            existing = parent;
        }

        var longPath = GetLongPath(existing);
        if (longPath == null) return null;

        return rest.IsNullOrEmpty() ? longPath : Path.Combine(longPath, rest);
    }

    /// <summary>Windows 长路径（展开 8.3 短名）</summary>
    private static String GetLongPath(String path)
    {
        var sb = new StringBuilder(1024);
        var len = GetLongPathName(path, sb, sb.Capacity);
        if (len <= 0) return null;
        if (len > sb.Capacity)
        {
            sb.EnsureCapacity(len);
            len = GetLongPathName(path, sb, len);
            if (len <= 0) return null;
        }

        return sb.ToString(0, len);
    }

#pragma warning disable SYSLIB1054
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern Int32 GetLongPathName(String lpszShortPath, StringBuilder lpszLongPath, Int32 cchBuffer);
#pragma warning restore SYSLIB1054

    private FileInfo GetFile(String r)
    {
        if (r.IsNullOrEmpty()) return null;

        // 默认根目录
        var fi = Root.CombinePath(r).AsFile();

        // 只按规范化后的实际路径判断边界：同时覆盖符号链接、联接点与 Windows 8.3 短名
        if (!IsInsideRoot(CanonicalizePath(fi.FullName)))
        {
            WriteLog("Valid", false, L.T("File [{0}] is outside the allowed path.", fi.FullName));

            return null;
        }

        if (!fi.Exists) return null;

        return fi;
    }

    private DirectoryInfo GetDirectory(String r)
    {
        if (r.IsNullOrEmpty()) return null;

        // 默认根目录
        var di = Root.CombinePath(r).AsDirectory();

        // 只按规范化后的实际路径判断边界：同时覆盖符号链接、联接点与 Windows 8.3 短名
        if (!IsInsideRoot(CanonicalizePath(di.FullName)))
        {
            WriteLog("Valid", false, L.T("Directory [{0}] is outside the allowed path.", di.FullName));

            return null;
        }

        if (!di.Exists) return null;

        return di;
    }

    /// <summary>获取目标目录。空表示根目录；非空必须是已存在且位于根目录内的相对路径，不回退根目录</summary>
    /// <param name="r">目标目录相对路径</param>
    /// <returns></returns>
    private DirectoryInfo GetTargetDirectory(String r)
    {
        if (r.IsNullOrEmpty()) return Root.AsDirectory();

        var di = GetDirectory(r);
        if (di == null) throw new Exception(L.T("Directory not found."));

        return di;
    }

    private FileItem GetItem(String r)
    {
        var inf = GetFile(r) as FileSystemInfo ?? GetDirectory(r);
        if (inf == null) return null;

        return CreateItem(inf);
    }

    /// <summary>为已枚举的直接子项创建列表项。普通子项只需复用父目录的规范化路径；链接项仍逐项校验真实目标</summary>
    private FileItem GetListItem(FileSystemInfo inf, String realDir)
    {
        if (inf.Attributes.Has(FileAttributes.ReparsePoint)) return GetItem(inf.FullName);
        if (!IsInsideRoot(Path.Combine(realDir, inf.Name))) return null;

        return CreateItem(inf);
    }

    private FileItem CreateItem(FileSystemInfo inf)
    {
        var fi = new FileItem
        {
            Name = inf.Name,
            FullName = GetFullName(inf.FullName),
            Raw = inf.FullName,
            Directory = inf is DirectoryInfo,
            LastWrite = inf.LastWriteTime
        };

        if (inf is FileInfo)
        {
            var f = inf as FileInfo;
            if (f.Length < 1024)
                fi.Size = $"{f.Length:n0}";
            else if (f.Length < 1024 * 1024)
                fi.Size = $"{(Double)f.Length / 1024:n2}K";
            else if (f.Length < 1024 * 1024 * 1024)
                fi.Size = $"{(Double)f.Length / 1024 / 1024:n2}M";
            else if (f.Length < 1024L * 1024 * 1024 * 1024)
                fi.Size = $"{(Double)f.Length / 1024 / 1024 / 1024:n2}G";

            // 与 ACE 一致：扩展名转大写作为类型，不同大小写的同名扩展名各算一种
            fi.Type = f.Extension.Trim('.').ToUpperInvariant();
        }
        // 目录大小需要递归遍历子文件，大目录会让“列目录”变成数秒级 IO；列表只展示文件大小，目录留空。

        return fi;
    }

    private String GetFullName(String r) => r.TrimPrefix(Root).TrimPrefix(Root.TrimEnd(Path.DirectorySeparatorChar));
    #endregion

    #region 列表&删除
    /// <summary>文件管理主视图</summary>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpGet("/api/[area]/[controller]")]
    public ActionResult Index(String? r, String? sort, String? message = "")
    {
        var di = GetDirectory(r) ?? Root.AsDirectory();

        //// 计算当前路径
        //var fd = di.FullName;
        //if (fd.StartsWith(Root)) fd = fd[Root.Length..];
        //ViewBag.Current = fd;

        // 遍历所有子目录
        var fis = di.GetFileSystemInfos();
        var realDir = CanonicalizePath(di.FullName) ?? di.FullName;
        var list = new List<FileItem>();
        foreach (var item in fis)
        {
            if (item.Attributes.Has(FileAttributes.Hidden)) continue;

            var fi = GetListItem(item, realDir);
            if (fi == null)
            {
                // 解析失败（越界链接等）不静默丢弃，按仓库日志约定记录后跳过
                WriteLog("List", false, L.T("Skipped inaccessible item: {0}", item.Name));
                continue;
            }

            list.Add(fi);
        }

        // 排序，目录优先
        list = sort switch
        {
            "size" => list.OrderByDescending(e => e.Size).ThenBy(e => e.Name).ToList(),
            "lastwrite" => list.OrderByDescending(e => e.LastWrite).ThenBy(e => e.Name).ToList(),
            _ => list.OrderByDescending(e => e.Directory).ThenBy(e => e.Name).ToList(),
        };

        // 在开头插入上一级目录
        var root = Root.TrimEnd(Path.DirectorySeparatorChar);
        if (!di.FullName.EqualIgnoreCase(Root, root))
            if (di.Parent != null)
                list.Insert(0, new FileItem
                {
                    Name = "../",
                    Directory = true,
                    FullName = GetFullName(di.Parent.FullName)
                });

        //// 剪切板
        //ViewBag.Clip = GetClip();
        //// 提示信息
        //ViewBag.Message = message;

        //return View("Index", list);
        return Json(0, "ok", list);
    }

    /// <summary>删除</summary>
    /// <param name="r"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Delete)]
    [HttpPost]
    public ActionResult Delete(String r)
    {
        var p = "";

        var fi = GetFile(r);
        if (fi != null)
        {
            p = GetFullName(fi.Directory.FullName);
            WriteLog(L.T("Delete"), true, fi.FullName);
            fi.Delete();
        }
        else
        {
            var di = GetDirectory(r);
            if (di == null) throw new Exception(L.T("File or directory not found."));

            p = GetFullName(di.Parent.FullName);
            WriteLog(L.T("Delete"), true, di.FullName);
            di.Delete(true);
        }

        return RedirectToAction("Index", new { r = p });
    }

    /// <summary>新建文件夹</summary>
    /// <param name="r">父目录相对路径，空表示根目录</param>
    /// <param name="name">文件夹名称，不允许包含路径分隔符</param>
    /// <returns>统一 Json 响应，data 为新目录相对路径</returns>
    [EntityAuthorize(PermissionFlags.Insert)]
    [HttpPost]
    public ActionResult Mkdir(String r, String name)
    {
        // 兼容前端两种提交方式：查询字符串（[ApiController] 默认）与 multipart/form 表单
        if (r == null && Request.HasFormContentType) r = Request.Form["r"];
        if (name == null && Request.HasFormContentType) name = Request.Form["name"];

        if (name.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(name), L.T("Folder name is required."));
        if (name.Contains('/') || name.Contains('\\') || name.Contains("..")) throw new Exception(L.T("Invalid folder name: {0}", name));

        DirectoryInfo di;
        if (r.IsNullOrEmpty())
            di = Root.AsDirectory();
        else
            di = GetDirectory(r);
        if (di == null || !di.Exists) throw new Exception(L.T("Directory not found."));

        var target = di.FullName.CombinePath(name).AsDirectory();
        var root = Root.EnsureEnd(Path.DirectorySeparatorChar + "");
        if (!target.FullName.StartsWithIgnoreCase(root)) throw new Exception(L.T("Directory [{0}] is outside the allowed path.", target.FullName));
        if (target.Exists) throw new Exception(L.T("Directory already exists: {0}", name));

        target.Create();
        WriteLog(L.T("Create folder"), true, target.FullName);

        return Json(0, L.T("Folder [{0}] created.", name), GetFullName(target.FullName));
    }

    /// <summary>重命名文件或目录</summary>
    /// <param name="r">待重命名文件或目录的相对路径</param>
    /// <param name="name">新名称，不允许包含路径分隔符</param>
    /// <returns>统一 Json 响应，data 为新相对路径</returns>
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPost]
    public ActionResult Rename(String r, String name)
    {
        // 兼容前端两种提交方式：查询字符串与 multipart/form 表单
        if (r == null && Request.HasFormContentType) r = Request.Form["r"];
        if (name == null && Request.HasFormContentType) name = Request.Form["name"];

        if (name.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(name), L.T("Name is required."));
        if (name.Contains('/') || name.Contains('\\') || name.Contains("..")) throw new Exception(L.T("Invalid name: {0}", name));

        String parent;
        String oldName;
        var fi = GetFile(r);
        if (fi != null)
        {
            parent = fi.Directory.FullName;
            oldName = fi.Name;
        }
        else
        {
            var di = GetDirectory(r);
            if (di == null || di.Parent == null) throw new Exception(L.T("File or directory not found."));

            parent = di.Parent.FullName;
            oldName = di.Name;
        }

        var target = parent.CombinePath(name);
        var root = Root.EnsureEnd(Path.DirectorySeparatorChar + "");
        if (!target.StartsWithIgnoreCase(root)) throw new Exception(L.T("Path [{0}] is outside the allowed path.", target));
        if (System.IO.File.Exists(target) || System.IO.Directory.Exists(target)) throw new Exception(L.T("Target already exists: {0}", name));

        if (fi != null)
            fi.MoveTo(target);
        else
            Directory.Move(parent.CombinePath(oldName), target);

        WriteLog(L.T("Rename"), true, $"{oldName} => {name}");

        return Json(0, L.T("Renamed to [{0}].", name), GetFullName(target));
    }
    #endregion

    #region 压缩与解压缩
    /// <summary>压缩文件</summary>
    /// <param name="r"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Insert)]
    [HttpPost]
    public ActionResult Compress(String r)
    {
        var p = "";

        var fi = GetFile(r);
        if (fi != null)
        {
            p = GetFullName(fi.Directory.FullName);
            var dst = $"{fi.Name}_{DateTime.Now:yyyyMMddHHmmss}.zip";
            dst = fi.Directory.FullName.CombinePath(dst);
            WriteLog(L.T("Compress"), true, $"{fi.FullName} => {dst}");
            fi.Compress(dst);
        }
        else
        {
            var di = GetDirectory(r);
            if (di == null) throw new Exception(L.T("File or directory not found."));

            p = GetFullName(di.Parent.FullName);
            var dst = $"{di.Name}_{DateTime.Now:yyyyMMddHHmmss}.zip";
            dst = di.Parent.FullName.CombinePath(dst);
            WriteLog(L.T("Compress"), true, $"{di.FullName} => {dst}");
            di.Compress(dst);
        }

        return RedirectToAction("Index", new { r = p });
    }

    /// <summary>解压缩</summary>
    /// <param name="r"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPost]
    public ActionResult Decompress(String r)
    {
        var fi = GetFile(r);
        if (fi == null) throw new Exception(L.T("File not found."));

        var p = GetFullName(fi.Directory.FullName);
        WriteLog(L.T("Extract"), true, fi.FullName);
        fi.Extract(fi.Directory.FullName, true);

        return RedirectToAction("Index", new { r = p });
    }
    #endregion

    #region 上传下载
    /// <summary>上传文件</summary>
    /// <param name="r"></param>
    /// <param name="file"></param>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize(PermissionFlags.Insert)]
    public async Task<ActionResult> Upload(String r, IFormFile file)
    {
        if (file != null)
        {
            var di = GetTargetDirectory(r);

            // 防目录穿越：仅取文件名，丢弃客户端可控的路径部分
            var name = Path.GetFileName(file.FileName);
            var dest = di.FullName.CombinePath(name);
            WriteLog(L.T("Upload"), true, dest);

            dest.EnsureDirectory(true);
            //System.IO.File.WriteAllBytes(dest, file.OpenReadStream().ReadBytes(-1));
            await SaveUploadedFileAsync(dest, file);
        }

        return RedirectToAction("Index", new { r });
    }

    /// <summary>上传文件</summary>
    /// <param name="r"></param>
    /// <param name="file"></param>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize(PermissionFlags.Insert)]
    public async Task<ActionResult> UploadLayui(String r, IFormFile file)
    {
        try
        {
            if (file != null)
            {
                var di = GetTargetDirectory(r);

                // 防目录穿越：仅取文件名，丢弃客户端可控的路径部分
                var name = Path.GetFileName(file.FileName);
                var dest = di.FullName.CombinePath(name);
                WriteLog(L.T("Upload"), true, dest);

                dest.EnsureDirectory(true);
                //System.IO.File.WriteAllBytes(dest, file.OpenReadStream().ReadBytes(-1));
                await SaveUploadedFileAsync(dest, file);
            }
            return Json(0, L.T("Upload succeeded."), r.EnsureStart("/").EnsureEnd("/")  + file.FileName);
        }
        catch (Exception ex)
        {
            WriteLog(L.T("Upload failed"), false, ex + "");
            return Json(500, L.T("Upload failed."));
        }
    }

    /// <summary>把上传内容先写入同目录唯一临时文件，完整成功后再原子替换目标，失败保留旧文件并清理临时文件</summary>
    /// <param name="dest">目标文件完整路径</param>
    /// <param name="file">上传文件</param>
    /// <returns></returns>
    private static async Task SaveUploadedFileAsync(String dest, IFormFile file)
    {
        var dir = Path.GetDirectoryName(dest);
        var temp = Path.Combine(dir, $".{Path.GetFileName(dest)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await file.CopyToAsync(fs);
                fs.Flush(true);
            }

            // 同目录改名覆盖，替换链接本身而不是写入链接目标
            System.IO.File.Move(temp, dest, true);
        }
        catch
        {
            try
            {
                if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp);
            }
            catch
            {
                // 临时文件清理失败不掩盖原始异常
            }

            throw;
        }
    }

    /// <summary>上传头像</summary>
    /// <param name="file"></param>
    /// <returns></returns>
    [HttpPost]
    [EntityAuthorize(PermissionFlags.Insert)]
    public async Task<ActionResult> UploadAvatar(IFormFile file)
    {

        // 判断文件是否属于图片
        if (!file.ContentType.Contains("image"))
        {
            return Json(500, L.T("Only image files can be uploaded."));
        }

        try
        {
            var set = CubeSetting.Current;
            var r = set.AvatarPath.EnsureEnd("/");
            var root = _env.ContentRootPath;
            var path = root.CombinePath(set.AvatarPath);

            if (file != null)
            {
                var di = path.AsDirectory();
                if (di == null) throw new Exception(L.T("Directory not found."));

                // 防目录穿越：仅取文件名，丢弃客户端可控的路径部分
                var name = Path.GetFileName(file.FileName);
                var dest = di.FullName.CombinePath(name);
                WriteLog(L.T("Upload"), true, dest);

                dest.EnsureDirectory(true);
                //System.IO.File.WriteAllBytes(dest, file.OpenReadStream().ReadBytes(-1));
                using var fs = new FileStream(dest, FileMode.OpenOrCreate, FileAccess.ReadWrite);
                await file.CopyToAsync(fs);
            }
            return Json(0, L.T("Upload succeeded."), r.EnsureStart("/").EnsureEnd("/")  + file.FileName);
        }
        catch (Exception ex)
        {
            WriteLog(L.T("Upload failed"), false, ex + "");
            return Json(500, L.T("Upload failed."));
        }
    }


    /// <summary>下载文件</summary>
    /// <param name="r"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpPost]
    public ActionResult Download(String r)
    {
        var fi = GetFile(r);
        if (fi == null) throw new Exception(L.T("File not found."));

        WriteLog(L.T("Download"), true, fi.FullName);

        return PhysicalFile(fi.FullName, "application/octet-stream", fi.Name, true);
    }
    #endregion

    #region 复制粘贴
    private const String CLIPKEY = "File_Clipboard";
    private List<FileItem> GetClip()
    {
        var list = Session[CLIPKEY] as List<FileItem>;
        if (list == null) Session[CLIPKEY] = list = new List<FileItem>();

        return list;
    }

    /// <summary>复制文件到剪切板</summary>
    /// <param name="r"></param>
    /// <param name="f"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpPost]
    public ActionResult Copy(String r, String f)
    {
        var fi = GetItem(f);
        if (fi == null) throw new Exception(L.T("File or directory not found."));

        var list = GetClip();
        if (!list.Any(e => e.Raw == fi.Raw)) list.Add(fi);

        //return RedirectToAction("Index", new { r });
        return Index(r, null);
    }

    /// <summary>从剪切板移除</summary>
    /// <param name="r"></param>
    /// <param name="f"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpPost]
    public ActionResult CancelCopy(String r, String f)
    {
        var fi = GetItem(f);
        if (fi == null) throw new Exception(L.T("File or directory not found."));

        var list = GetClip();
        list.RemoveAll(e => e.Raw == fi.Raw);

        //return RedirectToAction("Index", new { r });
        return Index(r, null);
    }

    /// <summary>粘贴文件到当前目录</summary>
    /// <param name="r"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Insert)]
    [HttpPost]
    public ActionResult Paste(String r)
    {
        var di = GetTargetDirectory(r);

        var list = GetClip();
        foreach (var item in list)
        {
            // 执行时重新验证源与最终目标，剪贴板可能残留旧路径或链接已被替换
            var current = GetItem(item.Raw);
            if (current == null) throw new Exception(L.T("File or directory not found."));

            var dst = di.FullName.CombinePath(current.Name);
            ValidDestination(current, dst);

            WriteLog(L.T("Copy"), true, $"{current.Raw} => {dst}");
            if (current.Directory)
                CopyDirectory(current.Raw.AsDirectory(), dst);
            else
                CopyFileSafe(current.Raw, dst);
        }
        list.Clear();

        return Index(r, null);
    }

    /// <summary>移动文件到当前目录</summary>
    /// <param name="r"></param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Insert)]
    [HttpPost]
    public ActionResult Move(String r)
    {
        var di = GetTargetDirectory(r);

        var list = GetClip();
        foreach (var item in list)
        {
            // 执行时重新验证源与最终目标，剪贴板可能残留旧路径或链接已被替换
            var current = GetItem(item.Raw);
            if (current == null) throw new Exception(L.T("File or directory not found."));

            var dst = di.FullName.CombinePath(current.Name);
            ValidDestination(current, dst);

            WriteLog(L.T("Move"), true, $"{current.Raw} => {dst}");
            if (current.Directory)
                Directory.Move(current.Raw, dst);
            else
                System.IO.File.Move(current.Raw, dst);
        }
        list.Clear();

        return Index(r, null);
    }

    /// <summary>复制指定文件或目录到目标目录</summary>
    /// <param name="r">目标目录相对路径，空表示根目录</param>
    /// <param name="f">源文件或目录相对路径，不能为空</param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Insert)]
    [HttpPost]
    public ActionResult CopyItem(String r, String f)
    {
        var di = GetTargetDirectory(r);

        var item = GetItem(f);
        if (item == null) throw new Exception(L.T("File or directory not found."));

        var dst = di.FullName.CombinePath(item.Name);
        ValidDestination(item, dst);

        WriteLog(L.T("Copy"), true, $"{item.Raw} => {dst}");
        if (item.Directory)
            CopyDirectory(item.Raw.AsDirectory(), dst);
        else
            CopyFileSafe(item.Raw, dst);

        return Index(r, null);
    }

    /// <summary>移动指定文件或目录到目标目录</summary>
    /// <param name="r">目标目录相对路径，空表示根目录</param>
    /// <param name="f">源文件或目录相对路径，不能为空</param>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Insert)]
    [HttpPost]
    public ActionResult MoveItem(String r, String f)
    {
        var di = GetTargetDirectory(r);

        var item = GetItem(f);
        if (item == null) throw new Exception(L.T("File or directory not found."));

        var dst = di.FullName.CombinePath(item.Name);
        ValidDestination(item, dst);

        WriteLog(L.T("Move"), true, $"{item.Raw} => {dst}");
        if (item.Directory)
            Directory.Move(item.Raw, dst);
        else
            System.IO.File.Move(item.Raw, dst);

        return Index(r, null);
    }

    /// <summary>校验复制或移动的目标位置，禁止覆盖自身以及把目录复制或移动到自身子目录</summary>
    /// <param name="item">源文件或目录</param>
    /// <param name="dst">目标完整路径</param>
    private void ValidDestination(FileItem item, String dst)
    {
        var source = CanonicalizePath(item.Raw);
        var target = CanonicalizePath(dst);
        // 目标（含已存在的链接目标）必须解析到根目录之内
        if (source == null || target == null || !IsInsideRoot(target)) throw new Exception(L.T("Path [{0}] is outside the allowed path.", dst));

        if (source.Equals(target, PathComparison)) throw new Exception(L.T("Source and target are the same."));

        if (item.Directory)
        {
            var root = source.EnsureEnd(Path.DirectorySeparatorChar + "");
            if (target.StartsWith(root, PathComparison)) throw new Exception(L.T("Cannot copy or move a directory into itself."));
        }
    }

    /// <summary>递归复制目录，保留空目录。目标已存在时先在临时目录完成合并再整体替换，失败保留原目标</summary>
    /// <param name="source">源目录</param>
    /// <param name="dest">目标目录</param>
    private static void CopyDirectory(DirectoryInfo source, String dest)
    {
        var parent = Path.GetDirectoryName(dest);
        var name = Path.GetFileName(dest);
        var temp = Path.Combine(parent, $".{name}.{Guid.NewGuid():N}.tmp");

        // 源树快照，先拒绝链接；目标位于源内时也不会边复制边枚举
        var dirs = new List<String>();
        var files = new List<String>();
        CollectFiles(source, source.FullName, dirs, files);

        String backup = null;
        try
        {
            Directory.CreateDirectory(temp);

            // 目标已存在时先完整复制到临时目录；目标树中的链接一律拒绝，避免覆盖越界
            if (Directory.Exists(dest))
            {
                if (System.IO.File.GetAttributes(dest).Has(FileAttributes.ReparsePoint)) throw new Exception(L.T("Symbolic link is not supported: {0}", name));

                var destInfo = new DirectoryInfo(dest);
                var destDirs = new List<String>();
                var destFiles = new List<String>();
                CollectFiles(destInfo, destInfo.FullName, destDirs, destFiles);

                foreach (var item in destDirs)
                {
                    Directory.CreateDirectory(Path.Combine(temp, item));
                }
                foreach (var item in destFiles)
                {
                    var dst = Path.Combine(temp, item);
                    dst.EnsureDirectory(true);
                    System.IO.File.Copy(Path.Combine(destInfo.FullName, item), dst, false);
                }
            }

            foreach (var item in dirs)
            {
                Directory.CreateDirectory(Path.Combine(temp, item));
            }
            foreach (var item in files)
            {
                var dst = Path.Combine(temp, item);
                dst.EnsureDirectory(true);
                System.IO.File.Copy(Path.Combine(source.FullName, item), dst, true);
            }

            // 整体替换：先备份原目标，替换失败恢复；成功后再删除备份
            if (Directory.Exists(dest))
            {
                backup = Path.Combine(parent, $".{name}.{Guid.NewGuid():N}.bak");
                Directory.Move(dest, backup);
            }

            try
            {
                Directory.Move(temp, dest);
            }
            catch
            {
                if (backup != null)
                {
                    try
                    {
                        Directory.Move(backup, dest);
                    }
                    catch
                    {
                        // 恢复失败时保留备份目录，避免丢失原目标
                    }
                }

                throw;
            }

            if (backup != null)
            {
                try
                {
                    DeleteDirectorySafe(backup);
                }
                catch
                {
                    // 备份清理失败不影响复制结果
                }
            }
        }
        catch
        {
            try
            {
                if (Directory.Exists(temp)) DeleteDirectorySafe(temp);
            }
            catch
            {
                // 清理失败不掩盖原始异常
            }

            throw;
        }
    }

    /// <summary>复制文件到目标。先写同目录临时文件再替换，失败保留旧目标并清理临时文件</summary>
    private static void CopyFileSafe(String source, String dest)
    {
        var dir = Path.GetDirectoryName(dest);
        var temp = Path.Combine(dir, $".{Path.GetFileName(dest)}.{Guid.NewGuid():N}.tmp");
        try
        {
            System.IO.File.Copy(source, temp, true);
            System.IO.File.Move(temp, dest, true);
        }
        catch
        {
            try
            {
                if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp);
            }
            catch
            {
                // 清理失败不掩盖原始异常
            }

            throw;
        }
    }

    /// <summary>递归删除目录，链接与联接点只删除链接本身，绝不进入目标</summary>
    private static void DeleteDirectorySafe(String path)
    {
        if (!Directory.Exists(path)) return;

        try
        {
            if (System.IO.File.GetAttributes(path).Has(FileAttributes.ReparsePoint))
            {
                Directory.Delete(path, false);
                return;
            }
        }
        catch
        {
            return;
        }

        foreach (var item in Directory.EnumerateFileSystemEntries(path))
        {
            try
            {
                var attrs = System.IO.File.GetAttributes(item);
                if (!attrs.Has(FileAttributes.Directory))
                {
                    System.IO.File.Delete(item);
                }
                else if (attrs.Has(FileAttributes.ReparsePoint))
                {
                    Directory.Delete(item, false);
                }
                else
                {
                    DeleteDirectorySafe(item);
                }
            }
            catch
            {
                // 单个条目删除失败时继续清理其余条目
            }
        }

        Directory.Delete(path, false);
    }

    /// <summary>收集源目录下的相对目录与文件，遇到符号链接或联接点直接拒绝，避免复制到根目录之外</summary>
    private static void CollectFiles(DirectoryInfo dir, String root, List<String> dirs, List<String> files)
    {
        foreach (var item in dir.EnumerateFileSystemInfos())
        {
            var rel = Path.GetRelativePath(root, item.FullName);
            if (item.Attributes.Has(FileAttributes.ReparsePoint)) throw new Exception(L.T("Symbolic link is not supported: {0}", rel));

            if (item is DirectoryInfo di)
            {
                dirs.Add(rel);
                CollectFiles(di, root, dirs, files);
            }
            else
            {
                files.Add(rel);
            }
        }
    }

    /// <summary>清空剪切板</summary>
    /// <returns></returns>
    [EntityAuthorize(PermissionFlags.Detail)]
    [HttpPost]
    public ActionResult ClearClipboard(String r)
    {
        var list = GetClip();
        list.Clear();

        return Index(r, null);
    }
    #endregion
}
