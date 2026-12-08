using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>用户在线控制器</summary>
[DataPermission(null, "UserId={#userId}")]
[Description("查看当前在线用户，支持强制下线。")]
[AdminArea]
[Menu(98, true, Icon = "Connection", LastUpdate = "20261205")]
public class UserOnlineController : EntityController<UserOnline, UserOnlineModel>
{
    static UserOnlineController()
    {
        ListFields.RemoveField("UserId", "SessionId", "Status", "LastError", "CreateIP", "CreateTime", "AppVersion", "AppPlatform", "TenantId", "TenantName");

        //ListFields.TraceUrl("TraceId");

        {
            var df = ListFields.GetField("Name") as ListField;
            //df.DisplayName = "跟踪";
            df.Url = "/Admin/User?id={UserId}";
            df.DataVisible = e => (e as UserOnline).UserId > 0;
        }

        // 客户端：平台与版本合成一列，AppId 单独展示，避免与操作系统的「平台」混淆
        var cf = ListFields.AddListField("ClientName", null, "Platform");
        if (cf != null)
        {
            cf.DisplayName = "Client";
            cf.Header = "Client";
            cf.GetValue = e => (e as UserOnline)?.ClientName;
        }

        // 租户：按 Map 外键展示租户名
        var tf = ListFields.AddListField("TenantName", null, "Name");
        if (tf != null)
        {
            tf.Header = "Tenant";
            tf.GetValue = e => (e as UserOnline)?.TenantName;
            tf.MapField = "TenantId";
            tf.MapProvider = new MapProvider { EntityType = typeof(Tenant), Key = "Id" };
        }

        // 默认搜索项只含索引列与整型映射列，AppId 需显式补充；已存在时不重复添加
        if (SearchFields.GetField("AppId") == null) SearchFields.AddField("AppId");
        if (SearchFields.GetField("TenantId") == null) SearchFields.AddField("TenantId");

        // 用户编号是大基数关联：用远程模糊选择，提交用户编号；租户改为下拉，避免手输编号
        {
            var df = SearchFields.GetField("UserId");
            if (df != null)
            {
                df.DisplayName = "User";
                df.Description = "Search by user name, nickname or mobile";
                df.ItemType = "user";
            }
        }
        {
            var df = SearchFields.GetField("TenantId");
            if (df != null)
            {
                df.MapField = "TenantId";
                df.MapProvider = new MapProvider { EntityType = typeof(Tenant), Key = "Id" };
            }
        }
    }

    /// <summary>
    /// 实例化
    /// </summary>
    public UserOnlineController() => PageSetting.EnableAdd = false;

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<UserOnline> Search(Pager p)
    {
        var userid = p["UserId"].ToInt(-1);
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        var tenantId = p["TenantId"].ToInt(-1);
        var appId = p["AppId"] + "";
        if (p.Sort.EqualIgnoreCase("ClientName")) p.Sort = UserOnline.__.AppPlatform;

        // 强制当前用户
        if (userid < 0)
        {
            var user = ManageProvider.User;
            if (!user.Roles.Any(e => e.IsSystem)) userid = user.Id;
        }

        return UserOnline.Search(userid, null, tenantId, appId, start, end, p["Q"], p);
    }

    /// <summary>验证数据</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    protected override Boolean Valid(UserOnline entity, DataObjectMethodType type, Boolean post)
    {
        if (!post) return base.Valid(entity, type, post);

        return type switch
        {
            DataObjectMethodType.Update or DataObjectMethodType.Insert => throw new Exception(L.T("Adding or modifying records is not allowed.")),
            _ => base.Valid(entity, type, post),
        };
    }

    #region 强制下线
    /// <summary>强制指定用户下线。吊销该用户所有令牌并清除其会话，保留在线记录用于审计</summary>
    /// <param name="id">在线记录编号</param>
    /// <returns></returns>
    [DisplayName("强制下线")]
    [EntityAuthorize(PermissionFlags.Delete)]
    [HttpPost]
    public ActionResult Kick(Int32 id)
    {
        var online = UserOnline.FindById(id);
        if (online == null) return Json(1, L.T("The online record does not exist."));

        // 1. 吊销该用户所有令牌（API/JWT 即时失效）
        var count = UserToken.RevokeByUser(online.UserId);

        // 2. 清除 Session 会话（MVC 用户即时下线）
        if (!online.SessionId.IsNullOrEmpty())
            SessionProvider.Instance.RemoveSession(online.SessionId);

        // 3. 标记记录为已强制下线，不删除（保留审计数据）
        online.Status = L.T("Forced offline");
        online.SaveAsync(3_000);

        // 4. 审计日志
        LogProvider.Provider.WriteLog(L.T("User online"), L.T("Force offline"), true,
            L.T("User [{0}] was forced offline and {1} tokens were revoked.", online.Name, count), online.UserId, online.Name);

        return Json(0, L.T("Forced offline; revoked {0} tokens.", count));
    }
    #endregion
}
