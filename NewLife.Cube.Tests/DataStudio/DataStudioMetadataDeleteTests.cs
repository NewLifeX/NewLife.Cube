using System;
using NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Remoting;
using Xunit;

namespace NewLife.Cube.Tests.DataStudio;

/// <summary>数据工坊元数据父子删除回归</summary>
[Collection("DataStudio")]
public class DataStudioMetadataDeleteTests
{
    private readonly DataStudioTestFixture _fx;

    /// <summary>创建测试</summary>
    /// <param name="fx">数据工坊测试夹具</param>
    public DataStudioMetadataDeleteTests(DataStudioTestFixture fx) => _fx = fx;

    /// <summary>删除数据表时同步清理从属字段</summary>
    [Fact(DisplayName = "删除数据表：同步清理字段")]
    public void DeleteTable_CascadesColumns()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var table = new StudioTable
        {
            DatabaseId = _fx.Database.Id,
            Name = "E2E_DeleteTable_" + suffix,
            TableName = "Orders",
            DisplayName = "待删数据表",
            Enable = true,
        };
        table.Insert();
        var column = new StudioColumn
        {
            TableId = table.Id,
            Name = "OrderNo",
            DisplayName = "订单号",
            DataType = "String",
            Enable = true,
        };
        column.Insert();

        var rs = new TestTableController().Remove(table);

        Assert.True(rs > 0);
        Assert.Null(StudioTable.FindById(table.Id));
        Assert.Empty(StudioColumn.FindAllByTableId(table.Id));
    }

    /// <summary>删除页面时同步清理从属查询与 HTML 版本</summary>
    [Fact(DisplayName = "删除页面：同步清理查询与 HTML 版本")]
    public void DeletePage_CascadesQueriesAndVersions()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var page = new StudioPage
        {
            Code = "e2e-delete-page-" + suffix,
            Name = "待删页面",
            DisplayName = "待删页面",
            Kind = "custom",
            Enable = true,
        };
        page.Insert();
        var query = new StudioQuery
        {
            PageId = page.Id,
            DatabaseId = _fx.Database.Id,
            Name = "Q_" + suffix[..8],
            DisplayName = "待删查询",
            Sql = "SELECT 1 AS Value",
            Enable = true,
        };
        query.Insert();
        var version = new StudioPageVersion
        {
            PageId = page.Id,
            Version = 1,
            Content = "<p>draft</p>",
            Status = "Draft",
        };
        version.Insert();

        var rs = new TestPageController().Remove(page);

        Assert.True(rs > 0);
        Assert.Null(StudioPage.FindById(page.Id));
        Assert.Empty(StudioQuery.FindAllByPageId(page.Id));
        Assert.Empty(StudioPageVersion.FindAllByPageId(page.Id));
    }

    /// <summary>仍有数据表引用的连接禁止删除</summary>
    [Fact(DisplayName = "删除数据连接：被数据表引用时拒绝")]
    public void DeleteDatabase_ReferencedByTable_IsRejected()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var database = new StudioDatabase
        {
            Name = "E2E_RefDb_" + suffix,
            DisplayName = "被引用连接",
            Enable = true,
        };
        database.Insert();
        var table = new StudioTable
        {
            DatabaseId = database.Id,
            Name = "E2E_RefTable_" + suffix,
            TableName = "Orders",
            DisplayName = "引用连接的数据表",
            Enable = true,
        };
        table.Insert();

        var ex = Assert.Throws<ApiException>(() => new TestDatabaseController().Remove(database));

        Assert.Equal(409, ex.Code);
        Assert.NotNull(StudioDatabase.FindById(database.Id));

        // 先删数据表后可正常删除连接
        new TestTableController().Remove(table);
        Assert.True(new TestDatabaseController().Remove(database) > 0);
    }

    private sealed class TestTableController : StudioTableController
    {
        public Int32 Remove(StudioTable entity) => OnDelete(entity);
    }

    private sealed class TestPageController : StudioPageController
    {
        public Int32 Remove(StudioPage entity) => OnDelete(entity);
    }

    private sealed class TestDatabaseController : StudioDatabaseController
    {
        public Int32 Remove(StudioDatabase entity) => OnDelete(entity);
    }
}
