using System.Text.RegularExpressions;
using NewLife.Threading;

namespace NewLife.Cube.Common;

/// <summary>定时作业 Cron 工具。兜底把各种写法统一为 NewLife.Core 可解析的标准表达式</summary>
/// <remarks>
/// 标准 Cron 允许 MON..SUN 这类星期缩写、7 段带年份、日期字段写 ?，而核心解析器只认 6 段纯数字、不支持 ?。
/// 页面保存、调度器启动、默认值三处共用同一份规则，避免只有某一处归一。
/// </remarks>
public static class CronHelper
{
    /// <summary>星期英文缩写 → 数字（周日=0，对齐 Cron 的 Sunday=0）</summary>
    private static readonly Dictionary<String, String> WeekMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SUN"] = "0", ["MON"] = "1", ["TUE"] = "2", ["WED"] = "3", ["THU"] = "4", ["FRI"] = "5", ["SAT"] = "6",
    };

    /// <summary>把星期英文缩写替换为数字，兼容标准 Cron 写法（如 0 0 9 ? * MON → 0 0 9 ? * 1）</summary>
    /// <param name="expression">单条 Cron 表达式（6 字段：秒 分 时 日 月 周）</param>
    /// <returns>仅星期字段被替换后的表达式；字段数不足时原样返回</returns>
    public static String Normalize(String expression)
    {
        if (expression.IsNullOrEmpty()) return expression;

        var parts = expression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 6) return expression;

        // 星期字段允许 1-3 字母缩写、逗号列表、区间与步长，逐个 token 替换后再拼回。
        // 只匹配纯字母 token（含边界），否则数字表达式会在二次归一化时被吞掉相邻字符（1-5 变成 -5）
        parts[5] = Regex.Replace(parts[5], @"\b[A-Za-z]{3}\b", m => WeekMap.TryGetValue(m.Value, out var v) ? v : m.Value);

        // 核心解析器只认 6 段（秒 分 时 日 月 周），第 7 段年份不支持。星期缩写必须在前一步处理，7 段时不能提前跳过
        if (parts.Length > 6) parts = parts[..6];

        return String.Join(' ', parts);
    }

    /// <summary>按分号拆分多条表达式并逐条归一化，供调度器直接喂给 <see cref="Cron"/> 解析</summary>
    /// <param name="expression">可能含分号的多条 Cron 表达式</param>
    /// <returns>归一化后的表达式串，分隔符保持分号</returns>
    public static String NormalizeAll(String expression)
    {
        if (expression.IsNullOrEmpty() || !expression.Contains(';')) return Normalize(expression);

        var items = expression.Split(';');
        for (var i = 0; i < items.Length; i++) items[i] = Normalize(items[i].Trim());

        return String.Join(';', items);
    }

    /// <summary>转换为核心 Cron 可直接解析的表达式。已是标准写法时原样返回，避免无谓改写</summary>
    /// <param name="expression">单条 Cron 表达式</param>
    /// <returns>核心 Cron 可解析的标准表达式</returns>
    public static String ToStandard(String expression)
    {
        if (expression.IsNullOrEmpty()) return expression;

        // 核心 Cron 把 ? 当通配处理，需先替换成 * 再判断，避免 Quartz 写法被误认为已合法
        if (expression.Contains('?') == false && TryParse(expression, out _)) return expression;

        var normalized = Normalize(expression);
        if (normalized.Contains('?') == false && TryParse(normalized, out _)) return normalized;

        // 标准写法习惯在日期字段填 ?（如 0 0 9 ? * 1），核心 Cron 只把 ? 当通配，落成 * 更直观
        var replaced = normalized.Replace('?', '*');
        if (TryParse(replaced, out _)) return replaced;

        // 四段式（分 时 日 月）补上秒与星期；交给核心解析器再确认一次，避免返回仍然非法的表达式
        var parts = replaced.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 4)
        {
            var full = $"0 {parts[0]} {parts[1]} {parts[2]} {parts[3]} *";
            if (TryParse(full, out _)) return full;
        }

        return normalized;
    }

    /// <summary>根据作业名称和描述推断标准 Cron 表达式</summary>
    /// <param name="name">作业名称，如 AILogSummaryJob</param>
    /// <param name="description">作业描述，可能带有「每天 8 点」「每周一 9 点」等可读描述</param>
    /// <returns>核心 Cron 可解析的标准表达式；无法推断时返回每天 8 点</returns>
    /// <remarks>对历史库里既有的空/非法表达式做兜底，避免升级后调度器启动即抛异常</remarks>
    public static String FromDescription(String name, String description)
    {
        // 去掉描述里的英文，避免每周一分析 OAuth... 里的「一分析」被误当时间点
        var text = Regex.Replace($"{name} {description}", "[a-z]", "", RegexOptions.IgnoreCase);

        // 名称里以「中文数字+点」开头的时间点（如「九点巡检Job」）；一~九 多出现在「AI 安全」这类前缀中，不单独参与
        var prefix = Regex.Match((name + "").Trim(), @"^[一二两三四五六七八九十]+(?=点)").Value;
        if (prefix.Length > 0) text += $" {prefix}点";

        var hour = ExtractHour(text);

        // 候选按常见调度优先级排列，第一个可解析的胜出
        var candidates = new List<String>();
        if (text.Contains("weekly") || text.Contains("每周") || text.Contains("星期一") || text.Contains("monday"))
            candidates.Add($"0 0 {hour} * * 1");
        if (text.Contains("hourly") || text.Contains("每小时") || text.Contains("every hour"))
            candidates.Add("0 0 * * * *");
        if (text.Contains("每天") || text.Contains("daily"))
            candidates.Add($"0 0 {hour} * * *");

        // 未知描述统一按每日一次处理，成本最低且不会漏跑
        candidates.Add("0 0 8 * * *");

        return candidates.Find(e => TryParse(e, out _)) ?? "0 0 8 * * *";
    }

    /// <summary>尝试用核心 <see cref="Cron"/> 解析表达式</summary>
    /// <param name="expression">完整 Cron 表达式</param>
    /// <param name="cron">解析得到的 Cron 对象</param>
    /// <returns>解析成功且能算出下次执行时间时返回 true</returns>
    private static Boolean TryParse(String expression, out Cron cron)
    {
        cron = new Cron();
        if (expression.IsNullOrEmpty() || !cron.Parse(expression)) return false;

        // 解析通过但永远算不出下一次，等同于非法表达式
        return cron.GetNext(DateTime.Now) > DateTime.MinValue;
    }

    /// <summary>从描述中提取整点小时，默认 8 点</summary>
    /// <param name="text">已转小写的描述</param>
    /// <returns>0~23 的小时数</returns>
    private static Int32 ExtractHour(String text)
    {
        // 支持「9点」「九点」「十点」三种写法
        var match = Regex.Match(text, @"(?<!\d)(\d{1,2}|[一二两三四五六七八九十]+)\s*点");
        if (!match.Success) return 8;

        var value = match.Groups[1].Value;
        var hour = Int32.TryParse(value, out var number) ? number : ChineseNumber(value);
        return hour is >= 0 and <= 23 ? hour : 8;
    }

    /// <summary>中文数字转阿拉伯数字，最多两位，覆盖凌晨八点这类描述</summary>
    /// <param name="text">可能全是中文数字的文本</param>
    /// <returns>0~23 的数字；不是纯中文数字时返回 -1</returns>
    private static Int32 ChineseNumber(String text)
    {
        const String chars = "零一二三四五六七八九十";
        if (text.IsNullOrEmpty()) return -1;

        if (text.Length == 1)
        {
            var index = chars.IndexOf(text);
            return index is > 0 and < 10 ? index : -1;
        }

        // 处理 11~23 这类「十X」「二十X」写法
        if (text.Length == 2 && text[0] == '十')
        {
            var unit = ChineseNumber(text[1..]);
            return unit is >= 1 and <= 9 ? 10 + unit : -1;
        }

        if (text.Length is 2 or 3 && text[0] == '二' && text[1] == '十')
        {
            if (text.Length == 2) return 20;

            var unit = ChineseNumber(text[2..]);
            return unit is >= 1 and <= 3 ? 20 + unit : -1;
        }

        return -1;
    }
}
