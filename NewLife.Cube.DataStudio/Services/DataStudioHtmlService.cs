using System.Text.Encodings.Web;
using System.Text.Json;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>自定义 HTML 页面版本服务。草稿、审批、发布、回滚均记录审计，发布版本不可变</summary>
public static class DataStudioHtmlService
{
    /// <summary>HTML 内容最大长度</summary>
    public const Int32 MaxContentLength = 500 * 1024;

    /// <summary>动作白名单最大数量</summary>
    public const Int32 MaxAllowList = 20;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>创建新版本草稿</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="content">HTML 内容</param>
    /// <param name="allowList">允许宿主代为调用的查询编码</param>
    /// <param name="remark">备注</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>新版本</returns>
    public static StudioPageVersion CreateDraft(StudioPage page, String? content, IEnumerable<String>? allowList, String? remark, IManageUser? user, String? ip)
    {
        EnsureCustomPage(page);
        if (content.IsNullOrWhiteSpace()) throw new ApiException(400, "HTML content is required.");
        if (content!.Length > MaxContentLength) throw new ApiException(400, "HTML content is too large.");

        var allowed = NormalizeAllowList(page, allowList);

        var version = new StudioPageVersion
        {
            PageId = page.Id,
            Version = StudioPageVersion.NextVersion(page.Id),
            Content = content,
            ActionAllowList = JsonSerializer.Serialize(allowed, _jsonOptions),
            Status = "Draft",
            Remark = remark,
            CreateUser = user?.Name,
            CreateIP = ip,
            CreateTime = DateTime.Now,
        };
        version.Insert();
        DataStudioAudit.Write("Draft", "Html", version.Id, null, new { version = version.Version, allowList = allowed, length = content.Length }, user, ip, page.Code);

        return version;
    }

    /// <summary>获取页面版本列表</summary>
    /// <param name="page">页面元数据</param>
    /// <returns>按版本倒序排列</returns>
    public static IList<StudioPageVersion> ListVersions(StudioPage page)
    {
        EnsureCustomPage(page);
        return StudioPageVersion.FindAllByPageId(page.Id).OrderByDescending(e => e.Version).ToList();
    }

    /// <summary>按版本号查找版本</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="version">版本号</param>
    /// <returns>版本；不存在返回 null</returns>
    public static StudioPageVersion? FindVersion(StudioPage page, Int32 version) =>
        StudioPageVersion.FindAllByPageId(page.Id).FirstOrDefault(e => e.Version == version);

    /// <summary>审批通过草稿版本</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="version">版本号</param>
    /// <param name="remark">审批备注</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的版本</returns>
    public static StudioPageVersion Approve(StudioPage page, Int32 version, String? remark, IManageUser? user, String? ip)
    {
        var entity = FindVersion(page, version) ?? throw new ApiException(404, String.Format("Version [{0}] was not found.", version));
        if (!String.Equals(entity.Status, "Draft", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(409, "Only draft versions can be approved.");

        entity.Status = "Approved";
        entity.ApprovedBy = user?.Name;
        entity.ApprovedTime = DateTime.Now;
        if (!remark.IsNullOrEmpty()) entity.Remark = remark;
        entity.Update();

        DataStudioAudit.Write("Approve", "Html", entity.Id, new { status = "Draft" }, new { status = "Approved", version = entity.Version }, user, ip, page.Code);
        return entity;
    }

    /// <summary>驳回草稿版本</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="version">版本号</param>
    /// <param name="remark">审批备注</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>更新后的版本</returns>
    public static StudioPageVersion Reject(StudioPage page, Int32 version, String? remark, IManageUser? user, String? ip)
    {
        var entity = FindVersion(page, version) ?? throw new ApiException(404, String.Format("Version [{0}] was not found.", version));
        if (!String.Equals(entity.Status, "Draft", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(409, "Only draft versions can be rejected.");

        entity.Status = "Rejected";
        entity.ApprovedBy = user?.Name;
        entity.ApprovedTime = DateTime.Now;
        if (!remark.IsNullOrEmpty()) entity.Remark = remark;
        entity.Update();

        DataStudioAudit.Write("Reject", "Html", entity.Id, new { status = "Draft" }, new { status = "Rejected", version = entity.Version }, user, ip, page.Code);
        return entity;
    }

    /// <summary>发布已审批版本</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="version">版本号</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>发布后的版本</returns>
    public static StudioPageVersion Publish(StudioPage page, Int32 version, IManageUser? user, String? ip)
    {
        var entity = RequireApproved(page, version);
        if (page.PublishedVersionId == entity.Id && page.Enable) throw new ApiException(409, "This version is already published.");

        var before = new { page.PublishedVersionId, page.PublishedVersion, page.Enable };
        page.PublishedVersionId = entity.Id;
        page.PublishedVersion = entity.Version;
        page.Enable = true;
        page.Update();
        DataStudioMenuService.SyncPage(page);

        DataStudioAudit.Write("Publish", "Html", entity.Id, before, new { page.PublishedVersionId, page.PublishedVersion, page.Enable }, user, ip, page.Code);
        return entity;
    }

    /// <summary>回滚到历史已审批版本</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="version">目标版本号</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <returns>目标版本</returns>
    public static StudioPageVersion Rollback(StudioPage page, Int32 version, IManageUser? user, String? ip)
    {
        var entity = RequireApproved(page, version);
        if (page.PublishedVersionId == entity.Id) throw new ApiException(409, "This version is already published.");

        var before = new { page.PublishedVersionId, page.PublishedVersion, page.Enable };
        page.PublishedVersionId = entity.Id;
        page.PublishedVersion = entity.Version;
        page.Enable = true;
        page.Update();
        DataStudioMenuService.SyncPage(page);

        DataStudioAudit.Write("Rollback", "Html", entity.Id, before, new { page.PublishedVersionId, page.PublishedVersion, page.Enable }, user, ip, page.Code);
        return entity;
    }

    /// <summary>下线页面</summary>
    /// <param name="page">页面元数据</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    public static void Offline(StudioPage page, IManageUser? user, String? ip)
    {
        if (!page.Enable) return;

        page.Enable = false;
        page.Update();
        DataStudioMenuService.HidePage(page);
        DataStudioAudit.Write("Offline", "Html", page.Id, new { enable = true }, new { enable = false }, user, ip, page.Code);
    }

    /// <summary>获取已发布版本的运行时内容</summary>
    /// <param name="page">页面元数据</param>
    /// <returns>运行时载荷</returns>
    public static Dictionary<String, Object?> GetRuntime(StudioPage page)
    {
        EnsureCustomPage(page);
        if (!page.Enable) throw new ApiException(404, "Page is disabled.");
        if (page.PublishedVersionId <= 0) throw new ApiException(404, "Page has no published version.");

        var version = StudioPageVersion.FindById(page.PublishedVersionId);
        if (version == null || version.PageId != page.Id || !String.Equals(version.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(404, "Published version is unavailable.");

        // 只允许调用当前仍启用的查询
        var enabled = StudioQuery.FindAllByPageId(page.Id).Where(e => e.Enable).Select(e => e.Name).ToList();
        var allowList = ParseAllowList(version.ActionAllowList).Where(e => enabled.Any(x => x.EqualIgnoreCase(e))).ToList();

        return new Dictionary<String, Object?>
        {
            ["code"] = page.Code,
            ["name"] = page.Name ?? page.Code,
            ["displayName"] = page.DisplayName ?? page.Name ?? page.Code,
            ["version"] = version.Version,
            ["content"] = version.Content,
            ["actionAllowList"] = allowList,
            ["layout"] = DataStudioPageService.ParseJsonObject(page.Layout),
        };
    }

    /// <summary>解析动作白名单 JSON 数组</summary>
    /// <param name="json">JSON 文本</param>
    /// <returns>白名单</returns>
    public static IList<String> ParseAllowList(String? json)
    {
        var list = new List<String>();
        if (json.IsNullOrWhiteSpace()) return list;
        try
        {
            using var doc = JsonDocument.Parse(json!);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return list;
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String) continue;
                var name = item.GetString();
                if (!name.IsNullOrWhiteSpace() && !list.Any(e => e.EqualIgnoreCase(name))) list.Add(name!);
            }
        }
        catch (JsonException) { }
        return list;
    }

    private static List<String> NormalizeAllowList(StudioPage page, IEnumerable<String>? allowList)
    {
        var result = new List<String>();
        if (allowList == null) return result;

        var enabled = StudioQuery.FindAllByPageId(page.Id).Where(e => e.Enable).ToList();
        foreach (var name in allowList)
        {
            if (name.IsNullOrWhiteSpace()) continue;
            var query = enabled.FirstOrDefault(e => e.Name.EqualIgnoreCase(name))
                ?? throw new ApiException(400, String.Format("Allowed query [{0}] does not exist or is disabled.", name));
            if (!result.Any(e => e.EqualIgnoreCase(query.Name)))
            {
                result.Add(query.Name);
                if (result.Count > MaxAllowList) throw new ApiException(400, "Action allow list is too long.");
            }
        }
        return result;
    }

    private static StudioPageVersion RequireApproved(StudioPage page, Int32 version)
    {
        var entity = FindVersion(page, version) ?? throw new ApiException(404, String.Format("Version [{0}] was not found.", version));
        if (!String.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(409, "Only approved versions can be published.");
        return entity;
    }

    private static void EnsureCustomPage(StudioPage page)
    {
        if (page == null) throw new ArgumentNullException(nameof(page));
        if (!String.Equals(DataStudioPageService.NormalizeKind(page.Kind), DataStudioPageService.KindCustom, StringComparison.OrdinalIgnoreCase))
            throw new ApiException(400, "Page is not a custom HTML page.");
    }
}
