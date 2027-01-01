using System;
using NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Remoting;
using Xunit;

namespace NewLife.Cube.Tests.SmartPage;

/// <summary>智页元数据父子删除回归</summary>
[Collection("SmartPage")]
public class SmartPageMetadataDeleteTests
{
    private readonly SmartPageTestFixture _fx;

    /// <summary>创建测试</summary>
    /// <param name="fx">智页测试夹具</param>
    public SmartPageMetadataDeleteTests(SmartPageTestFixture fx) => _fx = fx;

    /// <summary>删除数据表时同步清理从属字段</summary>
    [Fact(DisplayName = "删除数据表：同步清理字段")]
    public void DeleteTable_CascadesColumns()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var table = new ModelTable
        {
            DatabaseId = _fx.Database.Id,
            Name = "E2E_DeleteTable_" + suffix,
            TableName = "Orders",
            DisplayName = "待删数据表",
            Enable = true,
        };
        table.Insert();
        var column = new ModelColumn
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
        Assert.Null(ModelTable.FindById(table.Id));
        Assert.Empty(ModelColumn.FindAllByTableId(table.Id));
    }

    /// <summary>删除页面时同步清理从属查询与 HTML 版本</summary>
    [Fact(DisplayName = "删除页面：同步清理查询与 HTML 版本")]
    public void DeletePage_CascadesQueriesAndVersions()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var page = new ModelPage
        {
            Code = "e2e-delete-page-" + suffix,
            Name = "待删页面",
            DisplayName = "待删页面",
            Kind = "custom",
            Enable = true,
        };
        page.Insert();
        var query = new ModelQuery
        {
            PageId = page.Id,
            DatabaseId = _fx.Database.Id,
            Name = "Q_" + suffix[..8],
            DisplayName = "待删查询",
            Sql = "SELECT 1 AS Value",
            Enable = true,
        };
        query.Insert();
        var version = new ModelPageVersion
        {
            PageId = page.Id,
            Version = 1,
            Content = "<p>draft</p>",
            Status = "Draft",
        };
        version.Insert();

        var rs = new TestPageController().Remove(page);

        Assert.True(rs > 0);
        Assert.Null(ModelPage.FindById(page.Id));
        Assert.Empty(ModelQuery.FindAllByPageId(page.Id));
        Assert.Empty(ModelPageVersion.FindAllByPageId(page.Id));
    }

    /// <summary>仍有数据表引用的连接禁止删除</summary>
    [Fact(DisplayName = "删除数据连接：被数据表引用时拒绝")]
    public void DeleteDatabase_ReferencedByTable_IsRejected()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var database = new ModelDatabase
        {
            Name = "E2E_RefDb_" + suffix,
            DisplayName = "被引用连接",
            Enable = true,
        };
        database.Insert();
        var table = new ModelTable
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
        Assert.NotNull(ModelDatabase.FindById(database.Id));

        // 先删数据表后可正常删除连接
        new TestTableController().Remove(table);
        Assert.True(new TestDatabaseController().Remove(database) > 0);
    }

    private sealed class TestTableController : ModelTableController
    {
        public Int32 Remove(ModelTable entity) => OnDelete(entity);
    }

    private sealed class TestPageController : ModelPageController
    {
        public Int32 Remove(ModelPage entity) => OnDelete(entity);
    }

    private sealed class TestDatabaseController : ModelDatabaseController
    {
        public Int32 Remove(ModelDatabase entity) => OnDelete(entity);
    }
}
