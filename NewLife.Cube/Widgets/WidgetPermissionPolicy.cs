namespace NewLife.Cube.Widgets;

/// <summary>工作台部件角色可见性策略。</summary>
/// <remarks>策略持久化在 Parameter（UserId=0，分类 Widget.Permission）中。缺少策略行时继续使用 WidgetAttribute.Permission。</remarks>
public sealed class WidgetPermissionPolicy
{
    /// <summary>继承代码声明、所有角色、指定角色或全部隐藏。</summary>
    public String Mode { get; set; } = "inherit";

    /// <summary>指定角色模式下允许的角色编号。</summary>
    public IList<Int32> RoleIds { get; set; } = [];
}
