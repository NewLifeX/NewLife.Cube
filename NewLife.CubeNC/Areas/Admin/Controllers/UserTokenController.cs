using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Cube.Entity;
using NewLife.Web;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>用户令牌控制器</summary>
[DataPermission(null, "UserId={#userId}")]
[DisplayName("用户令牌")]
[Description("授权指定用户访问接口数据，支持有效期")]
[AdminArea]
[Menu(0, false)]
public class UserTokenController : EntityController<UserToken, UserTokenModel>
{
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

    /// <summary>搜索数据集</summary>
    /// <param name="p">分页和筛选。</param>
    /// <returns></returns>
    protected override IEnumerable<UserToken> Search(Pager p)
    {
        var token = p["token"];
        var userId = p["userId"].ToInt(-1);
        var enable = p["enable"]?.ToBoolean();
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        return UserToken.Search(token, userId, enable, start, end, p["q"], p);
    }

    /// <summary>验证权限</summary>
    /// <param name="entity">实体对象</param>
    /// <param name="type">操作类型</param>
    /// <param name="post">是否提交数据阶段</param>
    /// <returns></returns>
    protected override Boolean ValidPermission(UserToken entity, DataObjectMethodType type, Boolean post)
    {
        if (type == DataObjectMethodType.Insert && entity.TokenType == UserTokenTypes.Unknown)
            entity.TokenType = UserTokenTypes.Api;

        var user = ManageProvider.Provider?.Current;

        // 系统角色拥有特权
        if (user is IUser user2 && user2.Roles.Any(e => e.IsSystem)) return true;

        // 特殊处理添加操作
        if (type == DataObjectMethodType.Insert && entity.UserId <= 0)
        {
            entity.UserId = user.Id;
        }

        return entity.UserId == user.Id;
    }
}
