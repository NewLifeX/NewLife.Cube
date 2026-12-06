using System.Dynamic;
using NewLife.Cube.Charts;
using Xunit;

namespace XUnitTest;

/// <summary>图表集合从 ViewBag 取出后仍可追加。数组经 dynamic 不能直接当可写列表</summary>
public class EChartsCollectionTests
{
    [Fact(DisplayName = "图表数组和 dynamic 数组都能追加")]
    public void AsList_AcceptsArrayAndDynamic()
    {
        var array = new[] { new ECharts { Height = 1 }, new ECharts { Height = 2 } };
        var fromArray = EChartsCollection.AsList(array);
        fromArray.Add(new ECharts { Height = 3 });
        Assert.Equal(3, fromArray.Count);
        Assert.Equal(2, array.Length);

        dynamic bag = new ExpandoObject();
        bag.Charts2 = new[] { new ECharts { Height = 10 }, new ECharts { Height = 20 } };
        var fromDynamic = EChartsCollection.AsList(bag.Charts2);
        Assert.Equal(2, fromDynamic.Count);
        fromDynamic.Add(new ECharts());
        Assert.Equal(3, fromDynamic.Count);

        Assert.Empty(EChartsCollection.AsList(null));
        Assert.Empty(EChartsCollection.AsList("not-charts"));
    }
}
