namespace NewLife.Cube.Charts;

/// <summary>把 ViewBag 里的图表对象收成可追加的列表。数组不能 Add，经 dynamic 取出时也不保证是 IList</summary>
public static class EChartsCollection
{
    /// <summary>归一成新的 List。无法识别时返回空列表，不返回 null</summary>
    /// <param name="value">ViewBag.Charts 或 ViewBag.Charts2</param>
    /// <returns>可追加的图表列表</returns>
    public static List<ECharts> AsList(Object value)
    {
        if (value is List<ECharts> list) return list;
        if (value is IEnumerable<ECharts> typed) return typed.ToList();
        if (value is System.Collections.IEnumerable raw and not String)
        {
            var result = new List<ECharts>();
            foreach (var item in raw)
            {
                if (item is ECharts chart) result.Add(chart);
            }
            return result;
        }
        return [];
    }
}
