using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using NewLife.Cube.Web;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Cube.Controllers;

/// <summary>附件管理</summary>
[DataPermission(null, "CreateUserId={#userId}")]
[CubeArea]
[Menu(38, true, Icon = "Document")]
public class AttachmentController : EntityController<Attachment, AttachmentModel>
{
    static AttachmentController()
    {
        ListFields.RemoveField("Hash", "Url", "Source", "UpdateUserId", "UpdateIP", "Remark");
        ListFields.RemoveCreateField();

        // 分类/键/扩展名原本指向地区页做「同类筛选」，跳过去只会看到无关的地区列表，
        // 且带链接的列在界面上会额外多出一份纯文本单元格。这里改为普通展示，
        // 需要按它们筛选时走搜索区的对应条件（字段本身就是搜索项）
        foreach (var name in new[] { "Category", "Key", "Extension" })
        {
            var df = ListFields.GetField(name) as ListField;
            if (df != null) df.Url = null;
        }

        {
            var df = ListFields.GetField("Storage") as ListField;
            if (df != null) df.GetValue = e => (e as Attachment).StorageName;
        }

        {
            var df = ListFields.AddListField("cloudUrl", null, "Title");
            df.DisplayName = "Cloud URL";
            df.Target = "_blank";
            df.DataVisible = e => !(e as Attachment).IsLocalStorage();
            df.GetValue = e => AttachmentProvider.Provider.GetUrl((e as Attachment).FilePath) + "";
        }

        // 下载地址与 ViewHelper.GetAttachmentUrl 同口径：/cube/file?id={Id}{Extension}。
        // 之前写成 /cube/file/{Id}{Extension}，路由不匹配，点了没有响应
        {
            var df = ListFields.AddListField("down", null, "Title");
            df.DisplayName = "Download";
            df.Url = "/cube/file?id={Id}{Extension}";
            df.Target = "_blank";
            // 无链接时框架会用显示名兜底成纯文本，导致旁边多出一份不可点的「下载」，
            // 这里统一用字段名，保证空值时单元格彻底留空
            df.Text = "down";
        }

        {
            SearchFields.AddField("Storage");
            var sf = SearchFields.GetField("Storage") as SearchField;
            sf.DataSource = e => new Dictionary<String, String>
            {
                ["Local"] = L.T("Local disk"),
                ["Oss"] = L.T("Aliyun OSS"),
                ["Cos"] = L.T("Tencent COS"),
                ["Qiniu"] = L.T("Qiniu"),
                ["EasyIO"] = "EasyIO",
            };
        }
    }

    /// <summary>搜索</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<Attachment> Search(Pager p)
    {
        var category = p["category"];
        var key = p["key"];
        var ext = p["ext"];

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        if (p.Sort.IsNullOrEmpty()) p.Sort = AppLog._.Id.Desc();

        return Attachment.Search(category, ext, p["Q"], p["Storage"], key, start, end, p);
    }
}
