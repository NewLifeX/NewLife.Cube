using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>OAuth配置</summary>
[AdminArea]
[Menu(0, false)]
public class OAuthConfigController : EntityController<OAuthConfig, OAuthConfigModel>
{
    static OAuthConfigController()
    {
        LogOnChange = true;

        ListFields.RemoveField("Secret", "Logo", "AuthUrl", "AccessUrl", "UserUrl", "Remark");

        // 授权类型/授权地址等是长字符串：列宽在 120~260 之间随内容撑开，超出才省略，避免整列只剩半截
        foreach (var name in new[] { "GrantType", "AppId", "Server", "Scope", "AppUrl", "FieldMap" })
        {
            if (ListFields.GetField(name) is not ListField field) continue;
            field.MinWidth = 120;
            field.ColumnMaxWidth = 260;
        }
        // 恢复租户列：Map 外键按菜单地址生成跨 Area 链接（Issue #66）
        var df = ListFields.AddListField("TenantName", null, "Provider");
        if (df != null)
        {
            df.DisplayName = "Tenant";
            df.GetValue = e => (e as OAuthConfig)?.TenantName;
            df.MapField = "TenantId";
            df.MapProvider = new MapProvider { EntityType = typeof(Tenant), Key = "Id" };
        }
    }
}