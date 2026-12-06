namespace NewLife.Cube.Membership;

/// <summary>当前用户的租户成员关系。用于个人中心展示与租户切换</summary>
public class TenantMembership
{
    /// <summary>租户编号</summary>
    public Int32 TenantId { get; set; }

    /// <summary>租户编码</summary>
    public String Code { get; set; }

    /// <summary>租户名称</summary>
    public String Name { get; set; }

    /// <summary>成员关系是否启用</summary>
    public Boolean Enable { get; set; }

    /// <summary>租户是否启用</summary>
    public Boolean TenantEnable { get; set; }

    /// <summary>租户内角色名称</summary>
    public String RoleNames { get; set; }

    /// <summary>加入时间</summary>
    public DateTime JoinTime { get; set; }

    /// <summary>是否当前租户</summary>
    public Boolean IsCurrent { get; set; }

    /// <summary>是否可切换。成员启用且租户启用；系统管理员只看租户是否启用</summary>
    public Boolean CanSwitch { get; set; }
}
