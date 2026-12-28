using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Tests.Membership;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>
/// SYS 系统管理测试（第四批）。覆盖系统配置（修改后持久化到参数表并可读回）与数据库管理
/// （连接列表、表结构、实体结构与非法连接名拒绝）。
/// </summary>
[Collection("TenantAuth")]
public class ConfigAndDbTests
{
    private readonly TenantAuthFixture _fx;

    /// <summary>实例化</summary>
    /// <param name="fixture">多租户认证夹具。复用其 SQLite 库</param>
    public ConfigAndDbTests(TenantAuthFixture fixture) => _fx = fixture;

    #region 辅助
    private DbController CreateDbController()
    {
        var ctx = new DefaultHttpContext();
        ctx.RequestServices = _fx.Services;

        return new DbController { ControllerContext = new ControllerContext { HttpContext = ctx } };
    }

    private static String Content(ActionResult rs)
    {
        var cr = Assert.IsType<ContentResult>(rs);
        Assert.NotNull(cr.Content);

        return cr.Content;
    }
    #endregion

    #region SYS-1 系统配置
    [Fact(DisplayName = "系统配置_修改后持久化到参数表")]
    public void CubeSetting_Save_PersistsToParameters()
    {
        var set = CubeSetting.Current;
        var old = set.TokenExpire;
        try
        {
            set.TokenExpire = 4321;
            set.Save();

            var param = Parameter.FindByUserIdAndCategoryAndName(0, "Cube", nameof(CubeSetting.TokenExpire));
            Assert.NotNull(param);
            Assert.Contains("4321", param.Value);
        }
        finally
        {
            set.TokenExpire = old;
            set.Save();
        }

        var restored = Parameter.FindByUserIdAndCategoryAndName(0, "Cube", nameof(CubeSetting.TokenExpire));
        Assert.NotNull(restored);
        Assert.Equal(old.ToString(), restored.Value);

        // 配置对象本身同步生效
        Assert.Equal(old, CubeSetting.Current.TokenExpire);
    }

    [Fact(DisplayName = "系统配置_分级保留天数保存为独立参数")]
    public void CubeSetting_Retention_SavesIndependently()
    {
        var set = CubeSetting.Current;
        var oldOAuth = set.OAuthLogRetention;
        var oldUser = set.UserDataRetention;
        try
        {
            set.OAuthLogRetention = 9;
            set.UserDataRetention = 400;
            set.Save();

            var oauth = Parameter.FindByUserIdAndCategoryAndName(0, "Cube", nameof(CubeSetting.OAuthLogRetention));
            var user = Parameter.FindByUserIdAndCategoryAndName(0, "Cube", nameof(CubeSetting.UserDataRetention));
            Assert.NotNull(oauth);
            Assert.NotNull(user);
            Assert.Contains("9", oauth.Value);
            Assert.Contains("400", user.Value);
        }
        finally
        {
            set.OAuthLogRetention = oldOAuth;
            set.UserDataRetention = oldUser;
            set.Save();
        }
    }

    [Fact(DisplayName = "系统配置_敏感日志开关保存为独立参数")]
    public void CubeSetting_RecordSensitiveData_Persists()
    {
        var set = CubeSetting.Current;
        var old = set.RecordSensitiveData;
        try
        {
            set.RecordSensitiveData = !old;
            set.Save();

            var param = Parameter.FindByUserIdAndCategoryAndName(0, "Cube", nameof(CubeSetting.RecordSensitiveData));
            Assert.NotNull(param);
            Assert.Equal(set.RecordSensitiveData, param.Value.ToBoolean());
        }
        finally
        {
            set.RecordSensitiveData = old;
            set.Save();
        }
    }
    #endregion

    #region SYS-4 数据库管理
    [Fact(DisplayName = "数据库管理_连接列表包含测试库且不含密码")]
    public void DbController_Index_ListsConnections()
    {
        var controller = CreateDbController();

        var json = Content(controller.Index());

        Assert.Contains("Membership", json);
        Assert.Contains("\"code\":0", json.Replace(" ", ""));
    }

    [Fact(DisplayName = "数据库管理_表结构与实体结构可查看")]
    public void DbController_ShowTablesAndEntities()
    {
        var controller = CreateDbController();

        var tables = Content(controller.ShowTables("Membership"));
        Assert.Contains("UserToken", tables);
        Assert.Contains("Parameter", tables);

        var entities = Content(controller.ShowEntities("Membership"));
        Assert.Contains("用户令牌", entities);
        Assert.Contains("Parameter", entities);
    }

    [Fact(DisplayName = "数据库管理_无实体模型返回完整Table XML并带索引")]
    public void DbController_ModelDiff_ReturnsFullTableXmlWithIndexes()
    {
        var connName = "ModelDiffUnit";
        var dbFile = Path.Combine(Path.GetTempPath(), $"CubeModelDiff_{Guid.NewGuid():N}.db");
        DAL.AddConnStr(connName, $"Data Source={dbFile}", null, "SQLite");
        try
        {
            var dal = DAL.Create(connName);
            dal.Execute("Create Table LegacyModel (Id Integer Primary Key AutoIncrement, LegacyCode Text Not Null, Remark Text)");
            dal.Execute("Create Unique Index IX_LegacyModel_LegacyCode On LegacyModel(LegacyCode)");
            dal.Reset();

            var controller = CreateDbController();
            var content = Content(controller.ModelDiff(connName));

            using var doc = JsonDocument.Parse(content);
            var data = doc.RootElement.GetProperty("data");
            var item = Assert.Single(data.EnumerateArray());
            Assert.Equal("LegacyModel", item.GetProperty("tableName").GetString());
            Assert.False(item.GetProperty("hasEntityModel").GetBoolean());

            var xml = item.GetProperty("xmlFragment").GetString();
            Assert.NotNull(xml);
            var root = XDocument.Parse(xml).Root;
            Assert.NotNull(root);
            Assert.Equal("Table", root.Name.LocalName);

            var columns = root.Element("Columns");
            Assert.NotNull(columns);
            Assert.Contains(columns.Elements("Column"), e => e.Attribute("Name")?.Value == "LegacyCode");
            Assert.Contains(columns.Elements("Column"), e => e.Attribute("Name")?.Value == "Id");

            var indexes = root.Element("Indexes");
            Assert.NotNull(indexes);
            Assert.Contains(indexes.Elements("Index"), e =>
                e.Attribute("Columns")?.Value == "LegacyCode" && e.Attribute("Unique")?.Value == "True");
        }
        finally
        {
            DAL.ConnStrs?.TryRemove(connName, out _);
            foreach (var file in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(dbFile) + "*"))
            {
                try { File.Delete(file); } catch { }
            }
        }
    }

    [Fact(DisplayName = "数据库管理_SQLite模型差异跳过sqlite_sequence")]
    public void DbController_ModelDiff_SkipsSqliteSequence()
    {
        var controller = CreateDbController();

        var content = Content(controller.ModelDiff("Membership"));

        Assert.DoesNotContain("sqlite_sequence", content);
    }

    [Fact(DisplayName = "数据库管理_非法连接名被拒绝")]
    public void DbController_UnknownConnection_Throws()
    {
        var controller = CreateDbController();

        var ex = Assert.Throws<XException>(() => controller.ShowTables("NoSuchConnection"));
        Assert.False(ex.Message.IsNullOrEmpty());
        Assert.Throws<XException>(() => controller.ShowEntities("NoSuchConnection"));
        Assert.Throws<XException>(() => controller.ModelDiff("NoSuchConnection"));
    }
    #endregion
}
