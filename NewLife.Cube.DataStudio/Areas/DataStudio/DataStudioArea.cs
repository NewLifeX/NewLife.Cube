using System.ComponentModel;

namespace NewLife.Cube.DataStudio.Areas.DataStudio;

/// <summary>数据工坊管理区域注册</summary>
[DisplayName("数据工坊")]
[Description("数据连接、数据表、字段、查询和页面的元数据管理")]
[Menu(58, true, Icon = "DataBoard")]
public class DataStudioArea : AreaBase
{
    /// <summary>实例化区域</summary>
    public DataStudioArea() : base("DataStudio") { }
}
