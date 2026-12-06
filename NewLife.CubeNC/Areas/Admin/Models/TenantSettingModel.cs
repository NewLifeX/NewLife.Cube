using NewLife.Cube.Membership;

namespace NewLife.Cube.Areas.Admin.Models;

/// <summary>租户配置模型。个人中心「我的租户」页展示当前用户的全部租户关系</summary>
public class TenantSettingModel
{
    /// <summary>当前用户名称</summary>
    public String UserName { get; set; }

    /// <summary>当前租户编号。0=管理后台</summary>
    public Int32 CurrentTenantId { get; set; }

    /// <summary>是否系统管理员。可返回管理后台</summary>
    public Boolean IsSystemAdmin { get; set; }

    /// <summary>当前用户所属租户信息集合</summary>
    public IList<TenantMembership> Tenants { get; set; } = [];

    /// <summary>实例化</summary>
    public TenantSettingModel() { }

    /// <summary>实例化</summary>
    /// <param name="name">当前用户名称</param>
    public TenantSettingModel(String name) => UserName = name;
}
