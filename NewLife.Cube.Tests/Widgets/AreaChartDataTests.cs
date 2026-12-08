using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NewLife.Cube.Areas.Cube.Controllers;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Widgets;

/// <summary>地区图表数据单元测试。验证 OnGetCharts 按类型分组构建柱状图 + 饼图，并过滤扩展编码</summary>
public class AreaChartDataTests
{
    #region 测试控制器
    private class TestAreaController : AreaController
    {
        /// <summary>暴露 OnGetCharts 供测试（protected override 无法直接调用）</summary>
        public Object[] TestOnGetCharts(IEnumerable<Area> data) => OnGetCharts(data);
    }
    #endregion

    /// <summary>把 option 对象序列化为 JSON 便于断言（匿名对象无法强转字典）</summary>
    private static JsonElement ToJson(Object obj)
        => JsonDocument.Parse(JsonSerializer.Serialize(obj)).RootElement;

    [Fact(DisplayName = "OnGetCharts_有数据_返回柱状图与饼图且按类型分组")]
    public void OnGetCharts_HasData_ReturnsBarAndPie()
    {
        var ctrl = new TestAreaController();
        var list = new[]
        {
            new Area { Id = 1, Name = "北京", Kind = "直辖市" },
            new Area { Id = 2, Name = "上海", Kind = "直辖市" },
            new Area { Id = 3, Name = "广州", Kind = "地级市" },
        };

        var rs = ctrl.TestOnGetCharts(list);

        // 柱状图 + 饼图 + 地图（地图按 SPA-66r 补充，含省份着色与城市散点）
        Assert.Equal(3, rs.Length);

        // 柱状图：按类型数量降序，直辖市(2)在前
        var bar = ToJson(rs[0]!);
        Assert.Equal("bar", bar.GetProperty("series")[0].GetProperty("type").GetString());
        Assert.Equal("直辖市", bar.GetProperty("xAxis").GetProperty("data")[0].GetString());
        Assert.Equal(2, bar.GetProperty("series")[0].GetProperty("data")[0].GetInt32());

        // 饼图：两种类型两个扇区
        var pie = ToJson(rs[1]!);
        Assert.Equal("pie", pie.GetProperty("series")[0].GetProperty("type").GetString());
        Assert.Equal(2, pie.GetProperty("series")[0].GetProperty("data").GetArrayLength());

        // 地图：省份着色 + 城市按经纬度打点。散点依赖 geo 组件，缺了会画不出来
        var map = ToJson(rs[2]!);
        Assert.True(map.TryGetProperty("geo", out _), "地图必须提供 geo 组件，否则散点无处可画");
        var series = map.GetProperty("series");
        Assert.Equal(2, series.GetArrayLength());
        Assert.Equal("map", series[0].GetProperty("type").GetString());
        Assert.Equal("scatter", series[1].GetProperty("type").GetString());
    }

    [Fact(DisplayName = "OnGetCharts_过滤扩展编码_仅统计行政区划")]
    public void OnGetCharts_FiltersExtensionCodes()
    {
        var ctrl = new TestAreaController();
        var list = new[]
        {
            new Area { Id = 1, Name = "北京", Kind = "直辖市" },
            new Area { Id = 2000000, Name = "扩展编码", Kind = "扩展" },
        };

        var rs = ctrl.TestOnGetCharts(list);

        // 柱状图 + 饼图 + 地图（地图按 SPA-66r 补充，含省份着色与城市散点）
        Assert.Equal(3, rs.Length);

        var bar = ToJson(rs[0]!);
        // 仅统计 Id <= 999999 的行政区划，扩展编码被过滤
        Assert.Equal(1, bar.GetProperty("xAxis").GetProperty("data").GetArrayLength());
        Assert.Equal("直辖市", bar.GetProperty("xAxis").GetProperty("data")[0].GetString());
    }
}
