using System;
using NewLife.Cube.Common;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>覆盖 Cron 表达式归一化与兜底：星期英文缩写转数字、7 段降为 6 段、? 落成 *，供保存与调度两条路径共用</summary>
public class CronHelperTests
{
    [Theory(DisplayName = "归一：7 段年份被截断为 6 段")]
    [InlineData("0 0 8 * * ? *", "0 0 8 * * ?")]
    [InlineData("0 0 9 ? * MON *", "0 0 9 ? * 1")]
    public void Normalize_Drops_Year_Field(String input, String expected)
    {
        Assert.Equal(expected, CronHelper.Normalize(input));
    }

    [Theory(DisplayName = "标准写法：优先原样返回核心可解析的表达式")]
    [InlineData("0 0 8 * * *")]
    [InlineData("0 0 9 * * 1")]
    [InlineData("0 0 9 ? * MON")]
    public void ToStandard_Keeps_Parsable(String input)
    {
        var cron = new NewLife.Threading.Cron();
        Assert.True(cron.Parse(CronHelper.ToStandard(input)), input);
    }

    [Theory(DisplayName = "标准写法：缩写、7 段与 ? 均能转换为核心可解析的表达式")]
    [InlineData("0 0 9 ? * MON", "0 0 9 * * 1")]
    [InlineData("0 0 8 * * ? *", "0 0 8 * * *")]
    [InlineData("0 0 0 ? ? 1-7#1", "0 0 0 * * 1-7#1")]
    public void ToStandard_Converts(String input, String expected)
    {
        Assert.Equal(expected, CronHelper.ToStandard(input));
    }

    [Theory(DisplayName = "默认值：按描述推断标准表达式")]
    [InlineData("AISecurityReportJob", "每周一分析 OAuth 登录记录，由 AI 生成安全态势报告并推送", "0 0 8 * * 1")]
    [InlineData("AILogSummaryJob", "每天定时汇总过去 24 小时的系统日志", "0 0 8 * * *")]
    [InlineData("AISecurityReportJob", "每周一 9 点分析 OAuth 登录记录", "0 0 9 * * 1")]
    [InlineData("UnknownJob", "未知描述", "0 0 8 * * *")]
    public void FromDescription_Picks_Standard_Expression(String name, String description, String expected)
    {
        var expression = CronHelper.FromDescription(name, description);

        Assert.Equal(expected, expression);

        var cron = new NewLife.Threading.Cron();
        Assert.True(cron.Parse(expression));
    }

    [Theory(DisplayName = "归一：星期英文缩写替换为数字")]
    [InlineData("0 0 9 ? * MON", "0 0 9 ? * 1")]
    [InlineData("0 0 9 ? * mon", "0 0 9 ? * 1")]
    [InlineData("0 0 9 ? * SUN", "0 0 9 ? * 0")]
    [InlineData("0 0 9 ? * SAT", "0 0 9 ? * 6")]
    public void Normalize_Replaces_Weekday_Abbr(String input, String expected)
    {
        Assert.Equal(expected, CronHelper.Normalize(input));
    }

    [Theory(DisplayName = "归一：区间与列表逐项替换")]
    [InlineData("0 0 9 ? * MON-FRI", "0 0 9 ? * 1-5")]
    [InlineData("0 0 9 ? * MON,WED,FRI", "0 0 9 ? * 1,3,5")]
    public void Normalize_Handles_Range_And_List(String input, String expected)
    {
        Assert.Equal(expected, CronHelper.Normalize(input));
    }

    [Theory(DisplayName = "归一：数字表达式保持不变，不被二次改写")]
    [InlineData("0 0 9 ? * 1-5")]
    [InlineData("0 0 9 ? * 1,3,5")]
    [InlineData("0 0 9 ? * */2")]
    public void Normalize_Keeps_Numeric_Expression(String input)
    {
        Assert.Equal(input, CronHelper.Normalize(input));
    }

    [Fact(DisplayName = "归一：字段数不足时原样返回")]
    public void Normalize_Keeps_Short_Expression()
    {
        Assert.Equal("0 0 9", CronHelper.Normalize("0 0 9"));
    }

    [Fact(DisplayName = "归一：空串安全返回")]
    public void Normalize_Handles_Empty()
    {
        Assert.Equal("", CronHelper.Normalize(""));
        Assert.Null(CronHelper.Normalize(null!));
    }

    [Fact(DisplayName = "批量归一：分号分隔的多条逐条处理")]
    public void NormalizeAll_Handles_Semicolon()
    {
        Assert.Equal("0 0 9 ? * 1;0 0 18 ? * 5", CronHelper.NormalizeAll("0 0 9 ? * MON;0 0 18 ? * FRI"));
    }

    [Fact(DisplayName = "批量归一：单条表达式直接归一")]
    public void NormalizeAll_Handles_Single()
    {
        Assert.Equal("0 0 9 ? * 1", CronHelper.NormalizeAll("0 0 9 ? * MON"));
    }
}
