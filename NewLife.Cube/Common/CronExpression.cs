using System.Text.RegularExpressions;

namespace NewLife.Cube.Common;

/// <summary>为 Cron 表达式做输入规范化。只替换星期英文缩写，不修改 NewLife.Core 的解析器</summary>
/// <remarks>
/// 标准 Cron 允许 MON..SUN 这类星期缩写，而核心解析器只认数字。
/// 页面保存、调度器启动两头都要用同一份规则，因此独立成公共工具，避免只有保存路径归一、调度路径仍用原文。
/// </remarks>
public static class CronExpression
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
}
