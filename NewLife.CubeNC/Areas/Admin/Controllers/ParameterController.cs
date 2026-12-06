using System.ComponentModel;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>字典参数</summary>
[DataPermission(null, "UserId={#userId}")]
[DisplayName("字典参数")]
[AdminArea]
[Menu(29, true, Icon = "fa-sliders", LastUpdate = "20261206")]
public class ParameterController : EntityController<Parameter, ParameterModel>
{
    static ParameterController()
    {
        LogOnChange = true;

        ListFields.RemoveField("Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6", "UpdateUserId", "UpdateIP");
        ListFields.RemoveCreateField();
    }

    /// <summary>验证数据</summary>
    /// <param name="entity"></param>
    /// <param name="type"></param>
    /// <param name="post"></param>
    /// <returns></returns>
    protected override Boolean Valid(Parameter entity, DataObjectMethodType type, Boolean post)
    {
        // 非系统角色只能管理自己的参数：新增/修改一律归到当前用户名下，防止写入系统级（UserId=0）或他人参数
        if (type is DataObjectMethodType.Insert or DataObjectMethodType.Update)
        {
            var user = HttpContext.Items["CurrentUser"] as IUser;
            user ??= ManageProvider.User;
            if (user != null && user.Roles?.Any(e => e.IsSystem) != true) entity.UserId = user.Id;
        }

        return base.Valid(entity, type, post);
    }
}
