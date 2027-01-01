using System.Linq;
using NewLife.Cube.SmartPage.Entity;
using Xunit;

namespace NewLife.Cube.Tests.SmartPage;

/// <summary>魔方智页元数据表回归。独立后端包维护五张元数据表</summary>
public class SmartPageMetadataTests
{
    /// <summary>数据连接：自动同步只保存连接名，只有手工连接保存连接字符串</summary>
    [Fact(DisplayName = "数据连接：保存连接名和手工连接字段")]
    public void ModelDatabase_HasExpectedColumns()
    {
        var table = ModelDatabase.Meta.Table;
        Assert.Equal("SmartPageDatabase", table.TableName);
        Assert.NotNull(table.FindByName("Name"));
        Assert.NotNull(table.FindByName("IsManual"));
        Assert.NotNull(table.FindByName("DbType"));
        Assert.NotNull(table.FindByName("ConnectionString"));
        Assert.Contains(table.DataTable.Indexes, index => index.Unique && index.Columns.ToArray().SequenceEqual(["Name"]));
    }

    /// <summary>数据表：行级权限由数据表元数据自己声明</summary>
    [Fact(DisplayName = "数据表：包含行级权限字段和所属连接")]
    public void ModelTable_HasExpectedColumns()
    {
        var table = ModelTable.Meta.Table;
        Assert.Equal("SmartPageTable", table.TableName);
        Assert.NotNull(table.FindByName("DatabaseId"));
        Assert.NotNull(table.FindByName("Name"));
        Assert.NotNull(table.FindByName("TableName"));
        Assert.NotNull(table.FindByName("RowFilter"));
        Assert.NotNull(table.FindByName("SystemRoles"));
        Assert.Contains(table.DataTable.Indexes, index => index.Unique && index.Columns.ToArray().SequenceEqual(["DatabaseId", "Name"]));
    }

    /// <summary>数据列：显示与搜索配置属于字段元数据</summary>
    [Fact(DisplayName = "数据列：包含显示、搜索和必填配置")]
    public void ModelColumn_HasExpectedColumns()
    {
        var table = ModelColumn.Meta.Table;
        Assert.Equal("SmartPageColumn", table.TableName);
        Assert.NotNull(table.FindByName("TableId"));
        Assert.NotNull(table.FindByName("Name"));
        Assert.NotNull(table.FindByName("ShowInList"));
        Assert.NotNull(table.FindByName("ShowInSearch"));
        Assert.NotNull(table.FindByName("IsRequired"));
        Assert.NotNull(table.FindByName("IsReadOnly"));
        Assert.Contains(table.DataTable.Indexes, index => index.Unique && index.Columns.ToArray().SequenceEqual(["TableId", "Name"]));
    }

    /// <summary>查询与页面：SQL 模板属于查询，不属于数据表</summary>
    [Fact(DisplayName = "查询与页面：SQL 模板独立于数据表")]
    public void ModelQueryAndPage_HaveExpectedColumns()
    {
        var query = ModelQuery.Meta.Table;
        Assert.Equal("ModelQuery", query.TableName);
        Assert.NotNull(query.FindByName("PageId"));
        Assert.NotNull(query.FindByName("DatabaseId"));
        Assert.NotNull(query.FindByName("Sql"));
        Assert.NotNull(query.FindByName("Parameters"));
        Assert.NotNull(query.FindByName("Fields"));

        var page = ModelPage.Meta.Table;
        Assert.Equal("ModelPage", page.TableName);
        Assert.NotNull(page.FindByName("Code"));
        Assert.NotNull(page.FindByName("Kind"));
        Assert.NotNull(page.FindByName("Layout"));
        Assert.Contains(page.DataTable.Indexes, index => index.Unique && index.Columns.ToArray().SequenceEqual(["Code"]));
    }

}
