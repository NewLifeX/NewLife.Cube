using System;
using NewLife.Cube;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>JSON 文本助手测试</summary>
public class JsonTextHelperTests
{
    [Fact(DisplayName = "格式化_对象缩进并保留中文")]
    public void FormatObject()
    {
        var rs = JsonTextHelper.Format("""{"name":"魔方","items":[1,2]}""");

        Assert.Contains("\"name\": \"魔方\"", rs);
        Assert.Contains("  \"items\": [", rs);
    }

    [Fact(DisplayName = "压缩_去掉多余空白")]
    public void CompactObject()
    {
        var rs = JsonTextHelper.Compact("""
            {
              "name": "魔方",
              "items": [ 1, 2 ]
            }
            """);

        Assert.Equal("""{"name":"魔方","items":[1,2]}""", rs);
    }

    [Fact(DisplayName = "非法JSON_格式化与压缩均原样返回")]
    public void InvalidKeepsOriginal()
    {
        const String text = """{"name": "魔方",}""";

        Assert.False(JsonTextHelper.IsValid(text));
        Assert.Equal(text, JsonTextHelper.Format(text));
        Assert.Equal(text, JsonTextHelper.Compact(text));
    }

    [Fact(DisplayName = "空值合法_输出空字符串")]
    public void EmptyIsValid()
    {
        Assert.True(JsonTextHelper.IsValid(""));
        Assert.True(JsonTextHelper.IsValid("   "));
        Assert.Equal("", JsonTextHelper.Format(""));
        Assert.Equal("", JsonTextHelper.Compact("   "));
    }

    [Fact(DisplayName = "字面量null_合法并保留")]
    public void LiteralNull()
    {
        Assert.True(JsonTextHelper.IsValid("null"));
        Assert.Equal("null", JsonTextHelper.Format("null"));
        Assert.Equal("null", JsonTextHelper.Compact("null"));
    }

    [Fact(DisplayName = "单行摘要_压缩并截断")]
    public void PreviewTruncates()
    {
        var rs = JsonTextHelper.Preview("""{"name":"魔方","items":[1,2]}""", 10);

        Assert.Equal("""{"name":"魔…""", rs);
    }

    [Fact(DisplayName = "非法JSON摘要_保留原文并替换换行")]
    public void PreviewInvalid()
    {
        var rs = JsonTextHelper.Preview("{\"name\":\n}", 120);

        Assert.Equal("{\"name\": }", rs);
    }
}
