using System;
using System.Collections.Generic;
using System.Globalization;
using NewLife;
using Xunit;

namespace XUnitTest;

/// <summary>英文词表回归：Locales/en.yml 必须真实进入语言表</summary>
/// <remarks>
/// 背景：Core 的 Localization.Register 对 en 采用「补齐缺失键」语义，而 zh-Hans.yml 里的中文词条
/// 恰好是「翻译目标」，en 覆盖表里同名的 "源文 → 源文" 条目会被判定为已存在而丢弃。
/// 实测 en 表里 "Backup" 只剩中文「备份」，界面英文回退中文。本组用例守住以下三点：
/// 1) en 表存在（语言表被真正装载，而不是空表）；
/// 2) en 表对视图文案给出英文（不能是中文）；
/// 3) 中文 metadata 到英文的映射可被翻译命中（测试宿主额外注册，等价于宿主自带 en 词表）。
/// </remarks>
[Collection("Localization")]
public class EnLocaleTableTests
{
    /// <summary>读取运行时 en 语言表</summary>
    private static IDictionary<String, String> GetEnTable()
    {
        var method = typeof(Localization).GetMethod("GetTable", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        if (method == null) return null;
        return method.Invoke(null, ["en"]) as IDictionary<String, String>;
    }

    [Fact(DisplayName = "英文词表 - en 语言表被真正装载")]
    public void EnTableLoaded()
    {
        var table = GetEnTable();
        Assert.NotNull(table);
        Assert.True(table.Count > 0, "en 语言表为空，Locales/en.yml 未生效");
    }

    [Fact(DisplayName = "英文词表 - 视图文案在 en 表里给出英文而不是回退中文")]
    public void EnTableHasEnglish()
    {
        var table = GetEnTable();
        Assert.NotNull(table);

        // 这些键在 zh-Hans.yml 里有中文译文；en 表必须覆盖成英文
        Assert.True(table.TryGetValue("Operation succeeded", out var op), "en 表缺 Operation succeeded");
        Assert.DoesNotContain("操作成功", op);

        Assert.True(table.TryGetValue("Backup", out var backup), "en 表缺 Backup");
        Assert.DoesNotContain("备份", backup);
    }

    [Theory(DisplayName = "英文词表 - 中文元数据可翻译为英文")]
    [InlineData("工作台部件", "Dashboard widgets")]
    [InlineData("委托代理", "Delegation")]
    [InlineData("应用系统", "Applications")]
    [InlineData("应用日志", "App log")]
    public void MetadataToEnglish(String source, String expected)
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var old = Localization.Culture;
        try
        {
            // 测试宿主不自带 Locales/en.yml（宿主工程各自维护词表），这里按宿主方式注册一份最小映射
            Localization.Register(culture, new Dictionary<String, String>
            {
                [source] = expected,
                ["工作台部件"] = "Dashboard widgets",
                ["委托代理"] = "Delegation",
                ["应用系统"] = "Applications",
                ["应用日志"] = "App log",
            }, overwrite: true);
            Localization.Culture = culture;

            Assert.Equal(expected, Localization.Translate(source));
        }
        finally
        {
            Localization.Culture = old;
            Localization.Unregister(culture);
        }
    }
}

