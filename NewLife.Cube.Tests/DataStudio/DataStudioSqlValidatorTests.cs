using System;
using System.Linq;
using NewLife.Cube.DataStudio.Services;
using NewLife.Remoting;
using XCode.DataAccessLayer;
using Xunit;

namespace NewLife.Cube.Tests.DataStudio;

/// <summary>数据工坊只读 SQL 校验测试</summary>
public class DataStudioSqlValidatorTests
{
    /// <summary>合法的只读查询可以通过</summary>
    [Theory(DisplayName = "只读 SQL：允许单条 SELECT/WITH 与字符串内的关键字")]
    [InlineData("SELECT Id, Name FROM Orders WHERE Status = @status")]
    [InlineData("WITH t AS (SELECT Id FROM Orders) SELECT * FROM t")]
    [InlineData("SELECT 'DROP TABLE x; -- not a comment' AS Text")]
    [InlineData("SELECT \"Insert\", [Update] FROM Orders")]
    public void Validate_AllowsReadOnly(String sql)
    {
        var result = DataStudioSqlValidator.Validate(sql);
        Assert.False(String.IsNullOrWhiteSpace(result));
    }

    /// <summary>写操作、多语句、注释与危险函数被拒绝</summary>
    [Theory(DisplayName = "只读 SQL：拒绝写操作、多语句、注释和危险函数")]
    [InlineData("DELETE FROM Orders")]
    [InlineData("UPDATE Orders SET Status = 'x'")]
    [InlineData("INSERT INTO Orders (Name) VALUES ('x')")]
    [InlineData("DROP TABLE Orders")]
    [InlineData("ALTER TABLE Orders ADD COLUMN x TEXT")]
    [InlineData("CREATE TABLE x (Id INTEGER)")]
    [InlineData("SELECT * FROM Orders; DELETE FROM Orders")]
    [InlineData("SELECT * FROM Orders -- comment")]
    [InlineData("SELECT * FROM Orders /* comment */")]
    [InlineData("SELECT * FROM Orders FOR UPDATE")]
    [InlineData("SELECT SLEEP(10)")]
    [InlineData("SELECT * INTO Backup FROM Orders")]
    [InlineData("EXEC sp_executesql N'select 1'")]
    [InlineData("SELECT * FROM Orders WHERE Name = 'unclosed")]
    [InlineData("SELECT (1 + 2 FROM Orders")]
    public void Validate_RejectsUnsafe(String sql)
    {
        Assert.Throws<ApiException>(() => DataStudioSqlValidator.Validate(sql));
    }

    /// <summary>提取参数并去重</summary>
    [Fact(DisplayName = "只读 SQL：提取参数名并忽略字符串内占位符")]
    public void ExtractParameters_IgnoresStrings()
    {
        var list = DataStudioSqlValidator.ExtractParameters("SELECT * FROM Orders WHERE Status = @status AND OwnerId = @ownerId AND Note <> '@fake' AND Status <> @STATUS");
        Assert.Equal(["status", "ownerId"], list.ToArray());
    }

    /// <summary>Oracle 参数前缀改写只影响字符串外的占位符</summary>
    [Fact(DisplayName = "只读 SQL：Oracle 参数前缀改写")]
    public void RewriteParameters_Oracle()
    {
        var sql = DataStudioSqlValidator.RewriteParameters("SELECT '@a', Name FROM Orders WHERE Id = @id", DatabaseType.Oracle);
        Assert.Equal("SELECT '@a', Name FROM Orders WHERE Id = :id", sql);
        Assert.Equal("SELECT @id", DataStudioSqlValidator.RewriteParameters("SELECT @id", DatabaseType.SQLite));
    }

    /// <summary>未声明参数在定义校验时报错</summary>
    [Fact(DisplayName = "只读 SQL：查询定义校验要求声明全部参数")]
    public void ValidateDefinition_RequiresDeclaredParameters()
    {
        Assert.Throws<ApiException>(() => DataStudioQueryService.ValidateDefinition("SELECT * FROM Orders WHERE Id = @id", "[]", "[]"));

        DataStudioQueryService.ValidateDefinition(
            "SELECT Id FROM Orders WHERE (@status IS NULL OR Status = @status)",
            "[{\"name\":\"status\",\"type\":\"String\"}]",
            "[{\"name\":\"Id\"}]");
    }
}
