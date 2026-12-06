using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using NewLife;

namespace NewLife.Cube;

/// <summary>JSON 文本助手。供视图格式化、压缩与摘要输出 Json 字段内容</summary>
/// <remarks>只处理严格 JSON，不接受注释与尾逗号；空字符串视为合法空值</remarks>
public static class JsonTextHelper
{
    /// <summary>最大格式化长度。超过该长度直接返回原文，避免超大字段格式化拖慢页面</summary>
    public const Int32 MaxFormatLength = 1024 * 1024;

    private static readonly JsonSerializerOptions _indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions _compact = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonDocumentOptions _document = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
    };

    /// <summary>判断文本是否为合法 JSON。空字符串视为合法</summary>
    /// <param name="text">JSON 文本</param>
    /// <returns>是否合法</returns>
    public static Boolean IsValid(String text) => TryParse(text, out _);

    /// <summary>尝试解析 JSON 文本。空字符串视为合法，节点返回空</summary>
    /// <param name="text">JSON 文本</param>
    /// <param name="node">解析后的节点。文本为 null、空或 JSON null 时为空</param>
    /// <returns>是否合法</returns>
    public static Boolean TryParse(String text, out JsonNode node)
    {
        node = null;
        if (text.IsNullOrWhiteSpace()) return true;

        try
        {
            node = JsonNode.Parse(text, documentOptions: _document);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>格式化 JSON 文本。非法文本原样返回，空字符串返回空</summary>
    /// <param name="text">JSON 文本</param>
    /// <returns>两空格缩进的 JSON 文本</returns>
    public static String Format(String text)
    {
        if (text.IsNullOrWhiteSpace()) return "";
        if (text.Length > MaxFormatLength) return text;
        if (!TryParse(text, out var node)) return text;
        if (node == null) return "null";

        try
        {
            return node.ToJsonString(_indented);
        }
        catch (Exception)
        {
            return text;
        }
    }

    /// <summary>压缩 JSON 文本。非法文本原样返回，空字符串返回空</summary>
    /// <param name="text">JSON 文本</param>
    /// <returns>无多余空白的 JSON 文本</returns>
    public static String Compact(String text)
    {
        if (text.IsNullOrWhiteSpace()) return "";
        if (text.Length > MaxFormatLength) return text;
        if (!TryParse(text, out var node)) return text;
        if (node == null) return "null";

        try
        {
            return node.ToJsonString(_compact);
        }
        catch (Exception)
        {
            return text;
        }
    }

    /// <summary>生成单行摘要。合法 JSON 先压缩，非法文本原样处理</summary>
    /// <param name="text">JSON 文本</param>
    /// <param name="maxLength">最大长度</param>
    /// <returns>单行摘要</returns>
    public static String Preview(String text, Int32 maxLength = 120)
    {
        if (text.IsNullOrWhiteSpace()) return "";
        if (maxLength <= 0) return "";

        var line = Compact(text)?.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ') ?? "";
        if (line.Length > maxLength) line = line[..maxLength] + "…";

        return line;
    }
}
