using NewLife.Cube.ViewModels;

namespace NewLife.Cube.Areas.Admin.Models;

/// <summary>登录页租户上下文。登录页匿名访问，视图只消费此快照，不再自行查询租户表</summary>
public class LoginTenantContext
{
    /// <summary>当前租户编号。0 表示未指定租户</summary>
    public Int32 Id { get; set; }

    /// <summary>当前租户编码</summary>
    public String? Code { get; set; }

    /// <summary>当前租户名称</summary>
    public String? TenantName { get; set; }

    /// <summary>是否在登录页显示当前租户</summary>
    public Boolean ShowTenant { get; set; }

    /// <summary>是否在登录页提供租户切换下拉</summary>
    public Boolean TenantSwitch { get; set; }

    /// <summary>可切换的启用租户列表</summary>
    public IList<TenantOptionModel> Tenants { get; set; } = [];
}
