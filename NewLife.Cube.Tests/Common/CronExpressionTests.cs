using System;
using NewLife.Cube.Common;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>覆盖 Cron 表达式归一化：星期英文缩写转数字，供保存与调度两条路径共用</summary>
public class CronExpressionTests
{
    [Theory(DisplayName = "归一：星期英文缩写替换为数字")]
    [InlineData("0 0 9 ? * MON", "0 0 9 ? * 1")]
    [InlineData("0 0 9 ? * mon", "0 0 9 ? * 1")]
    [InlineData("0 0 9 ? * SUN", "0 0 9 ? * 0")]
    [InlineData("0 0 9 ? * SAT", "0 0 9 ? * 6")]
    public void Normalize_Replaces_Weekday_Abbr(String input, String expected)
    {
        Assert.Equal(expected, CronExpression.Normalize(input));
    }

    [Theory(DisplayName = "归一：区间与列表逐项替换")]
    [InlineData("0 0 9 ? * MON-FRI", "0 0 9 ? * 1-5")]
    [InlineData("0 0 9 ? * MON,WED,FRI", "0 0 9 ? * 1,3,5")]
    public void Normalize_Handles_Range_And_List(String input, String expected)
    {
        Assert.Equal(expected, CronExpression.Normalize(input));
    }

    [Theory(DisplayName = "归一：数字表达式保持不变，不被二次改写")]
    [InlineData("0 0 9 ? * 1-5")]
    [InlineData("0 0 9 ? * 1,3,5")]
    [InlineData("0 0 9 ? * */2")]
    public void Normalize_Keeps_Numeric_Expression(String input)
    {
        Assert.Equal(input, CronExpression.Normalize(input));
    }

    [Fact(DisplayName = "归一：字段数不足时原样返回")]
    public void Normalize_Keeps_Short_Expression()
    {
        Assert.Equal("0 0 9", CronExpression.Normalize("0 0 9"));
    }

    [Fact(DisplayName = "归一：空串安全返回")]
    public void Normalize_Handles_Empty()
    {
        Assert.Equal("", CronExpression.Normalize(""));
        Assert.Null(CronExpression.Normalize(null!));
    }

    [Fact(DisplayName = "批量归一：分号分隔的多条逐条处理")]
    public void NormalizeAll_Handles_Semicolon()
    {
        Assert.Equal("0 0 9 ? * 1;0 0 18 ? * 5", CronExpression.NormalizeAll("0 0 9 ? * MON;0 0 18 ? * FRI"));
    }

    [Fact(DisplayName = "批量归一：单条表达式直接归一")]
    public void NormalizeAll_Handles_Single()
    {
        Assert.Equal("0 0 9 ? * 1", CronExpression.NormalizeAll("0 0 9 ? * MON"));
    }
}
