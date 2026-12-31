using System.ComponentModel;

namespace NewLife.Cube.SmartPage.Areas.SmartPage;

/// <summary>魔方智页管理区域注册</summary>
[DisplayName("魔方智页")]
[Description("数据连接、数据表、字段、查询和页面的元数据管理")]
[Menu(58, true, Icon = "DataBoard")]
public class SmartPageArea : AreaBase
{
    /// <summary>实例化区域</summary>
    public SmartPageArea() : base("SmartPage") { }
}
