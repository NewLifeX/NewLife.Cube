using System.Globalization;
using Xunit;

namespace NewLife.Cube.Tests.Common;

[Collection("ConfigLocalization")]
public class LogLocalizationTests
{
    [Fact(DisplayName = "日志本地化_数据保留日志按日志语言翻译")]
    public void DataRetentionLogsUseLogLanguage()
    {
        var oldCulture = Localization.Culture;
        var oldLogCulture = Localization.LogCulture;
        try
        {
            // 请求界面语言与日志语言相互独立，数据保留后台日志固定跟随日志语言
            Localization.Culture = CultureInfo.GetCultureInfo("en-US");
            Localization.LogCulture = CultureInfo.GetCultureInfo("zh-CN");
            Assert.Contains("zh-CN", CubeLocalization.SupportedCultures);

            Assert.Equal("数据保留 OAuthLog.User：已删除 0 行（早于 [2025-12-27 23:02:00]），上限 10,000",
                Localization.TranslateForLog("DataRetention {0}: deleted {1:n0} rows before [{2}], budget {3:n0}",
                    "OAuthLog.User", 0, "2025-12-27 23:02:00", 10000));
            Assert.Equal("数据保留 OAuthLog.User：已删除 10,000 行（早于 [2025-12-27 23:02:00]），上限 10,000（已达上限）",
                Localization.TranslateForLog("DataRetention {0}: deleted {1:n0} rows before [{2}], budget {3:n0} (capped)",
                    "OAuthLog.User", 10000, "2025-12-27 23:02:00", 10000));
            Assert.Equal("数据保留 UserToken：删除 12 行后失败：database is locked",
                Localization.TranslateForLog("DataRetention {0}: failed after deleting {1:n0} rows: {2}",
                    "UserToken", 12, "database is locked"));
            Assert.Equal(@"删除早于 [2025-12-27 23:02:00] 的备份文件：D:\Backup\Cube.zip",
                Localization.TranslateForLog("Deleting backup file dated before [{0}]: {1}",
                    "2025-12-27 23:02:00", @"D:\Backup\Cube.zip"));
        }
        finally
        {
            Localization.Culture = oldCulture;
            Localization.LogCulture = oldLogCulture;
        }
    }
}
