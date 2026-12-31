using System;
using System.Collections.Generic;
using System.Linq;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
using XCode.DataAccessLayer;
using Xunit;

namespace NewLife.Cube.Tests.SmartPage;

/// <summary>行级过滤表达式测试</summary>
public class SmartPageRowFilterTests
{
    private static IList<ModelColumn> Columns() =>
    [
        new ModelColumn { Name = "TenantId", DataType = "Int32" },
        new ModelColumn { Name = "OwnerId", DataType = "Int32" },
        new ModelColumn { Name = "Status", DataType = "String" },
        new ModelColumn { Name = "Amount", DataType = "Decimal" },
        new ModelColumn { Name = "DeletedAt", DataType = "DateTime" },
    ];

    private static RowFilterContext Context(params string[] roles) => new()
    {
        UserId = 100,
        UserName = "alice",
        TenantId = 7,
        Roles = roles.ToList(),
    };

    /// <summary>AND/OR/括号、变量与字面量都参数化</summary>
    [Fact(DisplayName = "行级过滤：变量、字面量全部参数绑定")]
    public void Build_ParameterizesAllValues()
    {
        var table = new ModelTable { RowFilter = "(TenantId = {#TenantId} AND OwnerId = {#userId}) OR (Status = 'Open' AND Amount >= 100 AND DeletedAt IS NULL)" };
        var result = SmartPageRowFilter.Build(table, Columns(), Context("User"), DatabaseType.SQLite);

        Assert.Contains("@rf", result.Sql);
        Assert.DoesNotContain("alice", result.Sql);
        Assert.DoesNotContain("100", result.Sql.Replace("@rf", ""));
        Assert.Equal(7, result.Parameters["rf0"]);
        Assert.Equal(100, result.Parameters["rf1"]);
        Assert.Equal("Open", result.Parameters["rf2"]);
        Assert.Equal(100m, result.Parameters["rf3"]);
        Assert.Contains("IS NULL", result.Sql);
    }

    /// <summary>IN/NOT IN/LIKE/IS NOT NULL</summary>
    [Fact(DisplayName = "行级过滤：IN、NOT IN、LIKE 与 IS NOT NULL")]
    public void Build_Operators()
    {
        var table = new ModelTable { RowFilter = "Status IN ('Open', 'Closed') AND Status NOT IN ('Void') AND Status LIKE 'O%' AND DeletedAt IS NOT NULL" };
        var result = SmartPageRowFilter.Build(table, Columns(), Context("User"));

        Assert.Equal("Open", result.Parameters["rf0"]);
        Assert.Equal("Closed", result.Parameters["rf1"]);
        Assert.Equal("Void", result.Parameters["rf2"]);
        Assert.Equal("O%", result.Parameters["rf3"]);
        Assert.Contains("NOT IN", result.Sql);
        Assert.Contains("NOT NULL", result.Sql);
    }

    /// <summary>豁免角色跳过过滤</summary>
    [Fact(DisplayName = "行级过滤：豁免角色直接放行")]
    public void Build_SystemRolesExempt()
    {
        var table = new ModelTable { RowFilter = "OwnerId = {#userId}", SystemRoles = "Admin, Auditor" };
        var result = SmartPageRowFilter.Build(table, Columns(), Context("auditor"));
        Assert.Equal("", result.Sql);
        Assert.Empty(result.Parameters);

        var second = SmartPageRowFilter.Build(table, Columns(), Context("User"));
        Assert.NotEqual("", second.Sql);
    }

    /// <summary>未知变量、未知列和注入字符一律失败关闭</summary>
    [Theory(DisplayName = "行级过滤：非法表达式失败关闭")]
    [InlineData("OwnerId = {#password}")]
    [InlineData("NoSuchColumn = 1")]
    [InlineData("OwnerId = 1; DROP TABLE x")]
    [InlineData("OwnerId = 'unclosed")]
    [InlineData("OwnerId = @x")]
    [InlineData("OwnerId")]
    [InlineData("OwnerId = 1 AND")]
    public void Build_Invalid_FailsClosed(String expression)
    {
        var table = new ModelTable { RowFilter = expression };
        Assert.Throws<System.InvalidOperationException>(() => SmartPageRowFilter.Build(table, Columns(), Context("User")));
    }

    /// <summary>空表达式不过滤</summary>
    [Fact(DisplayName = "行级过滤：空表达式不过滤")]
    public void Build_Empty()
    {
        var result = SmartPageRowFilter.Build(new ModelTable(), Columns(), Context("User"));
        Assert.Equal("", result.Sql);
    }
}
