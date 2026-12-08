using System;
using NewLife.Cube.ViewModels;
using Xunit;

namespace NewLife.Cube.Tests.ViewModels;

/// <summary>覆盖 Cron 字段自动识别：字段名以 Cron 结尾的字符串自动下发 itemType=cron，控制器无需手工标注</summary>
public class DataFieldCronTests
{
    [Fact(DisplayName = "ToDictionary：Cron 字符串字段自动输出 itemType=cron")]
    public void ToDictionary_Auto_Detects_Cron_Field()
    {
        var ff = new FormField { Name = "Cron", Type = typeof(String) };

        var dic = ff.ToDictionary();

        Assert.Equal("cron", dic["itemType"]);
    }

    [Fact(DisplayName = "ToDictionary：字段名以 Cron 结尾同样自动识别")]
    public void ToDictionary_Auto_Detects_Cron_Suffix()
    {
        var ff = new FormField { Name = "BackupCron", Type = typeof(String) };

        var dic = ff.ToDictionary();

        Assert.Equal("cron", dic["itemType"]);
    }

    [Fact(DisplayName = "ToDictionary：显式 ItemType 优先于自动识别")]
    public void ToDictionary_Explicit_ItemType_Wins()
    {
        var ff = new FormField { Name = "Cron", Type = typeof(String), ItemType = "text" };

        var dic = ff.ToDictionary();

        Assert.Equal("text", dic["itemType"]);
    }

    [Fact(DisplayName = "ToDictionary：非字符串的 Cron 字段不自动识别")]
    public void ToDictionary_Skips_Non_String_Cron()
    {
        var ff = new FormField { Name = "Cron", Type = typeof(Int32) };

        var dic = ff.ToDictionary();

        Assert.False(dic.ContainsKey("itemType"));
    }

    [Fact(DisplayName = "ToDictionary：名称不含 Cron 的字段不受影响")]
    public void ToDictionary_Skips_Unrelated_Field()
    {
        var ff = new FormField { Name = "Name", Type = typeof(String) };

        var dic = ff.ToDictionary();

        Assert.False(dic.ContainsKey("itemType"));
    }
}

