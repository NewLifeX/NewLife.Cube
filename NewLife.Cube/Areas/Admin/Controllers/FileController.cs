using System.ComponentModel;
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

    private FileInfo GetFile(String r)
    {
        if (r.IsNullOrEmpty()) return null;

        // 默认根目录
        var fi = Root.CombinePath(r).AsFile();

        var root = Root.EnsureEnd(Path.DirectorySeparatorChar + "");
        if (!fi.FullName.StartsWithIgnoreCase(root))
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

        var root = Root.EnsureEnd(Path.DirectorySeparatorChar + "");
        if (!di.FullName.StartsWithIgnoreCase(root))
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
        }
        else if (inf is DirectoryInfo di)
        {
            fi.Size = GetSize(di, 3).ToGMK();
        }

        return fi;
    }

    private Int64 GetSize(DirectoryInfo di, Int32 level)
    {
        var size = 0L;
        foreach (var item in di.GetFiles())
        {
            size += item.Length;
        }

        if (level > 1)
        {
            foreach (var item in di.GetDirectories())
            {
                size += GetSize(item, level - 1);
            }
        }

        return size;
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
        var list = new List<FileItem>();
        foreach (var item in fis)
        {
            if (item.Attributes.Has(FileAttributes.Hidden)) continue;

            var fi = GetItem(item.FullName);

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
            // 覆盖写入并截断旧内容，避免较短的新文件残留旧文件尾部
            using var fs = new FileStream(dest, FileMode.Create, FileAccess.ReadWrite);
            await file.CopyToAsync(fs);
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
                // 覆盖写入并截断旧内容，避免较短的新文件残留旧文件尾部
                using var fs = new FileStream(dest, FileMode.Create, FileAccess.ReadWrite);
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
            var dst = di.FullName.CombinePath(item.Name);
            WriteLog(L.T("Copy"), true, $"{item.Raw} => {dst}");
            if (item.Directory)
                item.Raw.AsDirectory().CopyTo(dst);
            else
                System.IO.File.Copy(item.Raw, dst, true);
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
            var dst = di.FullName.CombinePath(item.Name);
            WriteLog(L.T("Move"), true, $"{item.Raw} => {dst}");
            if (item.Directory)
                Directory.Move(item.Raw, dst);
            else
                System.IO.File.Move(item.Raw, dst);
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
            item.Raw.AsDirectory().CopyTo(dst);
        else
            System.IO.File.Copy(item.Raw, dst, true);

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
    private static void ValidDestination(FileItem item, String dst)
    {
        if (dst.EqualIgnoreCase(item.Raw)) throw new Exception(L.T("Source and target are the same."));

        if (item.Directory)
        {
            var src = item.Raw.EnsureEnd(Path.DirectorySeparatorChar + "");
            if (dst.StartsWithIgnoreCase(src)) throw new Exception(L.T("Cannot copy or move a directory into itself."));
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