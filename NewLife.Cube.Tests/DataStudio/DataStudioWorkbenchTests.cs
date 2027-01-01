using System;
using System.Linq;
using System.Text.Json;
using NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;
using NewLife.Cube.DataStudio.Entity;
using Xunit;

namespace NewLife.Cube.Tests.DataStudio;

/// <summary>数据工坊工作台与连接测试接口回归</summary>
[Collection("DataStudio")]
public class DataStudioWorkbenchTests
{
    private readonly DataStudioTestFixture _fx;

    /// <summary>创建测试</summary>
    /// <param name="fx">数据工坊测试夹具</param>
    public DataStudioWorkbenchTests(DataStudioTestFixture fx) => _fx = fx;

    /// <summary>工作台概览汇总真实元数据且不泄露连接串和 SQL</summary>
    [Fact(DisplayName = "工作台：汇总元数据概况且不暴露连接串与 SQL")]
    public void Overview_AggregatesMetadata()
    {
        var response = new WorkbenchController().Overview();
        var overview = response.Data;

        Assert.Equal(0, response.Code);
        Assert.NotNull(overview);
        Assert.True(overview!.DatabaseCount >= 1);
        Assert.True(overview.TableCount >= 2);
        Assert.True(overview.PageCount >= 1);

        var database = overview.Databases.Single(e => e.Id == _fx.Database.Id);
        Assert.True(database.TableCount >= 2);
        Assert.False(database.IsManual);

        var table = overview.Tables.Single(e => e.Id == _fx.Orders.Id);
        Assert.Equal(11, table.ColumnCount);
        Assert.Equal(table.ColumnCount, table.EnabledColumnCount);

        var page = overview.Pages.Single(e => e.Id == _fx.Page.Id);
        Assert.Equal(2, page.QueryCount);
        Assert.Equal("dashboard", page.Kind);

        Assert.Contains(overview.DisabledQueries, e => e.Name == "orders_draft" && e.PageId == _fx.Page.Id);
        Assert.Equal(_fx.Page.Id, overview.DisabledQueries.First(e => e.Name == "orders_draft").PageId);
        Assert.NotEmpty(overview.Recents);
        Assert.All(overview.Recents, e => Assert.NotNull(e.Time));

        var json = JsonSerializer.Serialize(overview);
        Assert.DoesNotContain("ConnectionString", json);
        Assert.DoesNotContain("SELECT ", json);
        Assert.DoesNotContain("alpha-secret", json);
    }

    /// <summary>连接测试成功与失败都返回明确结果</summary>
    [Fact(DisplayName = "数据连接测试：成功探测与不存在连接失败")]
    public void DatabaseTest_ReturnsSuccessAndFailure()
    {
        var controller = new StudioDatabaseController();

        var ok = controller.Test(_fx.Database.Id);
        Assert.True(ok.Data?.Success);
        Assert.Null(ok.Data?.Message);
        Assert.True(ok.Data!.ElapsedMs >= 0);

        var missing = new StudioDatabase
        {
            Name = "E2E_MissingDb_" + Guid.NewGuid().ToString("N"),
            DisplayName = "不存在的连接",
            IsManual = false,
            Enable = true,
        };
        missing.Insert();
        try
        {
            var failed = controller.Test(missing.Id);
            Assert.False(failed.Data?.Success);
            Assert.Contains("not registered", failed.Data?.Message);
        }
        finally
        {
            missing.Delete();
        }
    }
}
