using NewLife;
using System.Text.Json.Serialization;

namespace NewLife.Cube.ViewModels;

/// <summary>页面可视化区的布局。24 栅格，与前端 Grid 对齐</summary>
public class ChartLayout
{
    /// <summary>起始行。缺省时前端按声明顺序自动流式排版</summary>
    public Int32 Row { get; set; } = -1;

    /// <summary>起始列（0~23）。缺省时前端自动流式排版</summary>
    public Int32 Col { get; set; } = -1;

    /// <summary>占格数。24 为整行、12 为半行、8 为三分之一、6 为四分之一；缺省 8</summary>
    public Int32 Span { get; set; }

    /// <summary>高度（px）。缺省由前端按卡片类型决定</summary>
    public Int32 Height { get; set; }

    /// <summary>数字卡片是否渲染在工具栏（小卡片）。默认 true；显式 false 时按 Zone 留在上方/下方</summary>
    public Boolean Toolbar { get; set; } = true;
}

/// <summary>图表形态</summary>
public static class ChartModes
{
    /// <summary>列表页「图表」按钮 + 弹窗。默认</summary>
    public const String Dialog = "dialog";

    /// <summary>页面内常驻卡片</summary>
    public const String Card = "card";
}

/// <summary>可视化区位置</summary>
public static class ChartZones
{
    /// <summary>列表上方。默认</summary>
    public const String Top = "top";

    /// <summary>列表下方。用于摘要、说明或次级指标</summary>
    public const String Bottom = "bottom";
}

/// <summary>页面图表声明。只描述「有哪些图、长什么样、从哪取数」，不含图表数据</summary>
public class ChartItem
{
    /// <summary>标识。页面内唯一，同时是缺省取数路径段</summary>
    public String Key { get; set; }

    /// <summary>标题。多语言在控制器用 L.T 给出，前端不维护文案</summary>
    public String Title { get; set; }

    /// <summary>取数地址。缺省按 {type}/chart/{key} 推导；可写全路径供其他页面复用</summary>
    public String Url { get; set; }

    /// <summary>形态：dialog / card。默认 dialog</summary>
    public String Mode { get; set; } = ChartModes.Dialog;

    /// <summary>布局。仅 card 模式有效</summary>
    public ChartLayout Layout { get; set; }

    /// <summary>自动刷新间隔（秒）。0 或空表示不刷新</summary>
    public Int32 Refresh { get; set; }

    /// <summary>数据可能分多批返回（动态图）</summary>
    public Boolean Dynamic { get; set; }

    /// <summary>跟随列表页搜索条件重取。取 "list" 时不传则为不跟随</summary>
    public String Follow { get; set; }

    /// <summary>所在区域。top 显示在列表上方（默认），bottom 显示在列表下方</summary>
    public String Zone { get; set; }

    /// <summary>
    /// 独立的按钮分组。只在同页需要多个图表按钮时使用：同组声明合成一个按钮，按钮文案取组内第一张图标题。
    /// 为空时与其它弹窗类图表共用一个「图表」按钮。
    /// </summary>
    public String Group { get; set; }

    /// <summary>
    /// 渲染器。缺省用页面默认渲染器（ECharts）。
    /// 只有该图必须用别的库才能画时才写；写了会缩小接口适用范围。
    /// </summary>
    public String Renderer { get; set; }

    /// <summary>运行时内部的取数回调，不序列化给前端</summary>
    [JsonIgnore]
    internal Func<ChartContext, Object> Builder { get; set; }
}

/// <summary>数字卡片声明。列表页上方的指标卡</summary>
public class CardItem
{
    /// <summary>标识。卡片组内唯一，也是取数响应对象的键</summary>
    public String Key { get; set; }

    /// <summary>标题。多语言在控制器用 L.T 给出</summary>
    public String Title { get; set; }

    /// <summary>图标名，前端映射为图标组件</summary>
    public String Icon { get; set; }

    /// <summary>强调色</summary>
    public String Color { get; set; }

    /// <summary>取数地址。通常是 {type}/stats/{group}，同一组的卡片共用</summary>
    public String Url { get; set; }

    /// <summary>点击跳转地址，支持 {id} 与 {cards.xxx.value} 占位符</summary>
    public String Link { get; set; }

    /// <summary>
    /// 点击打开的图表标识（同页 GetChartItems 的 Key）。
    /// 设置后点击卡片弹出该图表，优先于 Link，用于「卡片点开看趋势」的场景。
    /// </summary>
    public String Chart { get; set; }

    /// <summary>布局。24 栅格</summary>
    public ChartLayout Layout { get; set; }

    /// <summary>自动刷新间隔（秒）</summary>
    public Int32 Refresh { get; set; }

    /// <summary>静态卡固定值，不取数时使用</summary>
    public String Value { get; set; }

    /// <summary>所在区域。top 显示在列表上方（默认），bottom 显示在列表下方</summary>
    public String Zone { get; set; }

    /// <summary>
    /// 渲染器。缺省用页面默认渲染器（ECharts）。
    /// 只有该卡必须用别的库才能画时才写；写了会缩小接口适用范围。
    /// </summary>
    public String Renderer { get; set; }

    /// <summary>运行时内部的取数回调，不序列化给前端</summary>
    [JsonIgnore]
    internal Func<StatsContext, Object> Builder { get; set; }
}

/// <summary>图表取数时的查询上下文。由基类按请求参数构造，取数逻辑据此查询</summary>
public class ChartContext
{
    /// <summary>图表标识</summary>
    public String Key { get; }

    /// <summary>当前请求的查询条件，与列表页 Search 同一口径（dtStart/dtEnd/Q/自定义字段等）</summary>
    public IDictionary<String, String> Params { get; }

    /// <summary>构造</summary>
    /// <param name="key">图表标识</param>
    /// <param name="parameters">请求查询参数</param>
    public ChartContext(String key, IDictionary<String, String> parameters)
    {
        Key = key;
        Params = parameters ?? new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>取请求参数原始值</summary>
    /// <param name="name">参数名</param>
    /// <returns>参数值；不存在时返回 null</returns>
    public String this[String name] => Params.TryGetValue(name, out var v) ? v : null;

    /// <summary>开始时间（dtStart），未传时为 DateTime.MinValue</summary>
    public DateTime Start => this["dtStart"].ToDateTime();

    /// <summary>结束时间（dtEnd），未传时为 DateTime.MinValue</summary>
    public DateTime End => this["dtEnd"].ToDateTime();

    /// <summary>关键字（Q/q）</summary>
    public String Keyword => this["Q"].IsNullOrEmpty() ? this["q"] : this["Q"];
}

/// <summary>指标卡片取数时的查询上下文</summary>
public class StatsContext : ChartContext
{
    /// <summary>构造</summary>
    /// <param name="key">指标组标识</param>
    /// <param name="parameters">请求查询参数</param>
    public StatsContext(String key, IDictionary<String, String> parameters) : base(key, parameters) { }
}
