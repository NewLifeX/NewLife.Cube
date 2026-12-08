using System;
using System.Collections.Generic;
using NewLife.Cube.Entity;
using NewLife.Cube.ViewModels;
using XCode;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.ViewModels;

/// <summary>覆盖 <see cref="DataField.ToDictionary"/> 的关联表元数据：前端据此拼接远程搜索地址</summary>
public class DataFieldMapProviderTests
{
    [Fact(DisplayName = "ToDictionary：Admin 区域的关联实体输出 area=Admin")]
    public void ToDictionary_Outputs_Admin_Area()
    {
        var field = new SearchField
        {
            Name = "TenantId",
            MapField = "TenantId",
            MapProvider = new MapProvider { EntityType = typeof(Tenant), Key = "Id" },
        };

        var dic = field.ToDictionary();
        var provider = dic["mapProvider"] as IDictionary<String, Object>;

        Assert.NotNull(provider);
        Assert.Equal("Tenant", provider["entity"]);
        Assert.Equal("Admin", provider["area"]);
    }

    [Fact(DisplayName = "ToDictionary：Cube 区域的关联实体输出 area=Cube")]
    public void ToDictionary_Outputs_Cube_Area()
    {
        var field = new SearchField
        {
            Name = "AreaId",
            MapField = "AreaId",
            MapProvider = new MapProvider { EntityType = typeof(Area), Key = "Id" },
        };

        var dic = field.ToDictionary();
        var provider = dic["mapProvider"] as IDictionary<String, Object>;

        Assert.NotNull(provider);
        Assert.Equal("Cube", provider["area"]);
    }

    [Fact(DisplayName = "ToDictionary：未设置 MapProvider 时不输出 mapProvider")]
    public void ToDictionary_Skips_Empty_MapProvider()
    {
        var field = new SearchField { Name = "UserId" };

        var dic = field.ToDictionary();

        Assert.False(dic.ContainsKey("mapProvider"));
    }
}
