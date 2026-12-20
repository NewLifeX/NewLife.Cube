using System.ComponentModel;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Cube.Entity;
using NewLife.Cube.Extensions;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>通知记录</summary>
[DataPermission(null, "UserId={#userId}")]
[DisplayName("通知记录")]
[AdminArea]
[Menu(0, false)]
public class NotificationRecordController : ReadOnlyEntityController<NotificationRecord>
{
    static NotificationRecordController()
    {
        ListFields.RemoveField("Id");
        ListFields.RemoveUpdateField();

        ListFields.TraceUrl("TraceId");
        //{
        //    var df = ListFields.GetField("TraceId") as ListField;
        //    df.DisplayName = "跟踪";
        //    df.Url = StarHelper.BuildUrl("{TraceId}");
        //    df.DataVisible = (e, f) => !(e as NotificationRecord).TraceId.IsNullOrEmpty();
        //}

        // 行内“标记已读”，仅对当前用户可读的未读站内信显示
        {
            var df = ListFields.AddListField("op", null, "Remark");
            df.DisplayName = "Mark as read";
            df.Url = "/Admin/NotificationRecord/NotifyMarkRead?id={Id}";
            df.DataAction = "action";
            df.DataVisible = e => CanRead(e as NotificationRecord);
        }
    }

    /// <summary>当前用户是否能标记该通知已读。未读站内信：广播(UserId=0)仅系统管理员，个人消息仅本人</summary>
    /// <param name="entity">通知记录</param>
    /// <returns>是否可标记已读</returns>
    private static Boolean CanRead(NotificationRecord entity)
    {
        if (entity == null || !entity.Channel.EqualIgnoreCase("InApp") || entity.Read) return false;

        var user = ManageProvider.User;
        if (user == null) return false;
        if (entity.UserId == 0) return user.Roles.Any(e => e.IsSystem);

        return entity.UserId == user.Id;
    }

    /// <summary>已重载。</summary>
    /// <param name="filterContext"></param>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        base.OnActionExecuting(filterContext);

        // 指定了用户
        var userid = GetRequest("userId").ToInt(-1);
        if (userid > 0)
        {
            PageSetting.NavView = "_User_Nav";
            PageSetting.EnableNavbar = false;
        }
    }

    /// <summary>搜索</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<NotificationRecord> Search(Pager p)
    {
        var tenantId = p["tenantId"].ToInt(-1);
        var bizId = p["bizId"];
        var channel = p["channel"];
        var userId = p["userId"].ToInt(-1);
        var category = p["category"];
        var level = p["level"];
        var read = p["read"]?.ToBoolean();
        var handled = p["handled"]?.ToBoolean();
        var success = p["success"]?.ToBoolean();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        var key = p["Q"];

        // 消息中心状态/时间快捷筛选
        var status = p["status"];
        if (status.EqualIgnoreCase("unread")) read = false;
        else if (status.EqualIgnoreCase("read")) read = true;
        else if (status.EqualIgnoreCase("handled")) handled = true;

        if (start.Year < 2000 && end.Year < 2000)
        {
            var range = p["range"];
            if (range.EqualIgnoreCase("today"))
            {
                start = DateTime.Today;
                end = DateTime.Today.AddDays(1);
            }
            else if (range.EqualIgnoreCase("7d"))
            {
                start = DateTime.Today.AddDays(-6);
                end = DateTime.Today.AddDays(1);
            }
            else if (range.EqualIgnoreCase("30d"))
            {
                start = DateTime.Today.AddDays(-29);
                end = DateTime.Today.AddDays(1);
            }
        }

        if (p.Sort.IsNullOrEmpty()) p.Sort = NotificationRecord._.Id.Desc();

        // 消息中心（channel=InApp 且未指定用户或指定当前用户本人）按当前用户可见范围查询，与铃铛未读数保持一致；
        // 指定其他 userId 时保持管理端按用户审计的原有语义
        if (channel.EqualIgnoreCase(NotificationChannels.InApp))
        {
            var (curUserId, admin, _) = GetCurrentUser();
            if (userId < 0 || (userId == curUserId && curUserId > 0))
                return NotificationRecord.GetInAppPage(curUserId, admin, category, read, handled, start, end, key, p);
        }

        return NotificationRecord.SearchBy(tenantId, bizId, channel, userId, category, level, read, handled, success, start, end, key, p);
    }

    /// <summary>列表页视图。站内信入口使用消息中心布局</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override ActionResult IndexView(Pager p)
    {
        var result = base.IndexView(p);

        if (p["channel"].EqualIgnoreCase(NotificationChannels.InApp) && result is ViewResult view)
        {
            var (userId, admin, _) = GetCurrentUser();

            // 管理员查看指定用户的记录时，保持与 UserToken 等用户子页一致的管理端列表与 _User_Nav 导航条；
            // 只有当前用户本人的消息中心才使用带资料卡侧栏的 Inbox 布局
            var targetId = p["userId"].ToInt(-1);
            if (targetId >= 0 && targetId != userId) return result;

            var counts = NotificationRecord.CountUnreadByCategory(userId, admin);

            // 页签分类取字段缓存与未读分类的并集，保证只有历史已读的分类也能筛选
            var categories = new List<String>();
            foreach (var item in NotificationRecord.GetCategoryList().Keys)
            {
                if (!item.IsNullOrEmpty() && !categories.Contains(item, StringComparer.OrdinalIgnoreCase)) categories.Add(item);
            }
            foreach (var item in counts.Keys)
            {
                if (!item.IsNullOrEmpty() && !categories.Contains(item, StringComparer.OrdinalIgnoreCase)) categories.Add(item);
            }

            // 页签按设计稿顺序排列，其余分类按名称追加
            var order = new Dictionary<String, Int32>(StringComparer.OrdinalIgnoreCase)
            {
                ["System"] = 1,
                ["Business"] = 2,
                ["Approval"] = 3,
                ["Security"] = 4,
                ["Team"] = 5,
                ["Marketing"] = 6,
            };
            categories = categories.OrderBy(e => order.TryGetValue(e, out var n) ? n : 99).ThenBy(e => e).ToList();

            ViewBag.NotifyCategoryCounts = counts;
            ViewBag.NotifyCategories = categories;
            ViewBag.NotifyUnreadTotal = counts.Values.Sum();
            ViewBag.Title = L.T("Message center");

            view.ViewName = "Inbox";
        }

        return result;
    }

    #region 站内信未读
    /// <summary>当前用户未读站内信数。广播消息(UserId=0)仅系统管理员计入</summary>
    /// <returns>JSON 未读数</returns>
    public ActionResult NotifyCount()
    {
        var (userId, admin, _) = GetCurrentUser();
        var count = NotificationRecord.CountUnread(userId, admin);

        return Json(0, null, new { count });
    }

    /// <summary>当前用户最近的未读站内信，用于导航栏铃铛下拉</summary>
    /// <param name="size">条数。默认8</param>
    /// <returns>JSON 未读列表</returns>
    public ActionResult NotifyRecent(Int32 size = 8)
    {
        var (userId, admin, _) = GetCurrentUser();
        var list = NotificationRecord.GetRecentUnread(userId, admin, size);
        var rs = list.Select(e => new
        {
            e.Id,
            e.BizId,
            e.Shared,
            e.Title,
            e.Content,
            e.Category,
            e.Level,
            e.Link,
            e.CreateTime,
            Broadcast = e.UserId == 0,
        });

        return Json(0, null, rs);
    }

    /// <summary>标记站内信已读</summary>
    /// <param name="id">通知编号</param>
    /// <param name="bizId">业务消息编号。非空时按业务消息批量标记</param>
    /// <param name="channel">触发已读的渠道</param>
    /// <returns>JSON 结果</returns>
    [HttpPost]
    public ActionResult NotifyMarkRead(Int64 id, String bizId = null, String channel = "InApp")
    {
        var (userId, admin, name) = GetCurrentUser();
        var tenantId = TenantContext.CurrentId;

        var entity = !bizId.IsNullOrEmpty()
            ? NotificationRecord.MarkReadByBizId(bizId, userId, name, tenantId, channel)
            : NotificationRecord.MarkRead(id, userId, name, admin);
        if (entity == null) return Json(500, "Record not found or no permission to mark as read");

        return Json(0, "Read", new { entity.Id, entity.BizId, entity.Read, entity.ReadChannel });
    }

    /// <summary>全部标记已读</summary>
    /// <returns>JSON 结果</returns>
    [HttpPost]
    public ActionResult NotifyMarkAllRead()
    {
        var (userId, admin, name) = GetCurrentUser();
        var count = NotificationRecord.MarkAllRead(userId, name, admin);

        return Json(0, L.T("Marked {0} as read", count));
    }

    /// <summary>批量标记站内信已读</summary>
    /// <param name="ids">通知编号，逗号分隔</param>
    /// <returns>JSON 结果</returns>
    [HttpPost]
    public ActionResult NotifyMarkReadBatch(String ids)
    {
        var (userId, admin, name) = GetCurrentUser();
        var count = 0;
        foreach (var id in ParseIds(ids))
        {
            if (NotificationRecord.MarkRead(id, userId, name, admin) != null) count++;
        }

        return Json(0, null, new { count });
    }

    /// <summary>批量处理站内信</summary>
    /// <param name="ids">通知编号，逗号分隔</param>
    /// <param name="result">处理结果摘要</param>
    /// <returns>JSON 结果</returns>
    [HttpPost]
    public ActionResult NotifyHandleBatch(String ids, String result = null)
    {
        var (userId, admin, name) = GetCurrentUser();
        var count = 0;
        foreach (var id in ParseIds(ids))
        {
            if (NotificationRecord.Handle(id, userId, name, admin, result) != null) count++;
        }

        return Json(0, null, new { count });
    }

    /// <summary>批量删除站内信</summary>
    /// <param name="ids">通知编号，逗号分隔</param>
    /// <returns>JSON 结果</returns>
    [HttpPost]
    public ActionResult NotifyDeleteBatch(String ids)
    {
        var (userId, admin, _) = GetCurrentUser();
        var count = 0;
        foreach (var id in ParseIds(ids))
        {
            count += NotificationRecord.SoftDelete(id, userId, admin);
        }

        return Json(0, null, new { count });
    }

    /// <summary>解析逗号分隔的通知编号</summary>
    /// <param name="ids">通知编号</param>
    /// <returns>编号数组</returns>
    private static Int64[] ParseIds(String ids)
    {
        if (ids.IsNullOrEmpty()) return [];

        return ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Trim().ToLong())
            .Where(e => e > 0)
            .Distinct()
            .ToArray();
    }

    /// <summary>获取当前登录用户编号、是否系统管理员与名称</summary>
    /// <returns>三元组</returns>
    private (Int32 userId, Boolean admin, String name) GetCurrentUser()
    {
        var user = ManageProvider.User;
        var userId = user?.Id ?? 0;
        var admin = user != null && user.Roles.Any(e => e.IsSystem);

        return (userId, admin, user + "");
    }
    #endregion
}
