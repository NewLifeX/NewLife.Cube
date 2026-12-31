using System;
using System.Collections.Generic;
using System.Linq;
using NewLife.Cube.SmartPage.Entity;
using NewLife.Cube.SmartPage.Services;
using NewLife.Remoting;
using Xunit;

namespace NewLife.Cube.Tests.SmartPage;

/// <summary>SQL 查询运行时测试</summary>
[Collection("SmartPage")]
public class SmartPageQueryServiceTests
{
    private readonly SmartPageTestFixture _fx;

    /// <summary>实例化</summary>
    public SmartPageQueryServiceTests(SmartPageTestFixture fixture) => _fx = fixture;

    /// <summary>执行、字段白名单、行数上限与缓存</summary>
    [Fact(DisplayName = "查询运行时：参数绑定、字段白名单、行数上限与缓存")]
    public void Run_ReturnsRowsAndUsesCache()
    {
        SmartPageQueryService.ClearCache();
        SmartPageQueryLimiter.Reset();

        var result = SmartPageQueryService.Run(_fx.Query, new Dictionary<String, Object?>(), _fx.Admin);
        Assert.Equal(2, result.Rows.Count);
        Assert.Equal(2, result.Total);
        Assert.True(result.Truncated);
        Assert.Equal(5, result.Fields.Count);
        Assert.Contains(result.Fields, f => f.Name == "OrderNo" && f.Label == "订单号");
        Assert.DoesNotContain("Secret", result.Rows[0].Keys);
        Assert.Equal("SO-001", result.Rows[0]["OrderNo"]);
        Assert.False(result.Cached);

        var second = SmartPageQueryService.Run(_fx.Query, new Dictionary<String, Object?>(), _fx.Admin);
        Assert.True(second.Cached);
        Assert.Equal(0, second.ElapsedMs);

        SmartPageQueryService.ClearCache();
        var filtered = SmartPageQueryService.Run(_fx.Query, new Dictionary<String, Object?> { ["status"] = "Open" }, _fx.Admin);
        Assert.Equal(2, filtered.Total);
        Assert.False(filtered.Truncated);
        Assert.All(filtered.Rows, row => Assert.Equal("Open", row["Status"]));
    }

    /// <summary>内存分页</summary>
    [Fact(DisplayName = "查询运行时：分页返回指定区间")]
    public void Run_Paging()
    {
        SmartPageQueryService.ClearCache();
        SmartPageQueryLimiter.Reset();

        var page = SmartPageQueryService.Run(_fx.Query, null, _fx.Admin, 2, 1);
        Assert.Single(page.Rows);
        Assert.Equal("SO-002", page.Rows[0]["OrderNo"]);
        Assert.Equal(2, page.Total);
        Assert.True(page.Truncated);
        Assert.Equal(2, page.PageIndex);
        Assert.Equal(1, page.PageSize);
    }

    /// <summary>缺少必填参数、未知参数与参数注入</summary>
    [Fact(DisplayName = "查询运行时：缺少必填参数报错，未知参数拒绝，参数值不参与 SQL 解析")]
    public void Run_ParameterGuards()
    {
        SmartPageQueryLimiter.Reset();
        var query = new ModelQuery
        {
            Id = 90001,
            DatabaseId = _fx.Database.Id,
            Name = "byOrderNo",
            Sql = "SELECT Id, OrderNo FROM Orders WHERE OrderNo = @orderNo",
            Parameters = "[{\"name\":\"orderNo\",\"type\":\"String\",\"required\":true}]",
            Fields = "[{\"name\":\"OrderNo\"}]",
            CacheSeconds = 0,
        };

        var missing = Assert.Throws<ApiException>(() => SmartPageQueryService.Run(query, null, _fx.Admin));
        Assert.Equal(400, missing.Code);

        var unknown = Assert.Throws<ApiException>(() => SmartPageQueryService.Run(query, new Dictionary<String, Object?> { ["orderNo"] = "SO-001", ["extra"] = "x" }, _fx.Admin));
        Assert.Equal(400, unknown.Code);

        var injected = SmartPageQueryService.Run(query, new Dictionary<String, Object?> { ["orderNo"] = "SO-001' OR 1=1 --" }, _fx.Admin);
        Assert.Empty(injected.Rows);

        var normal = SmartPageQueryService.Run(query, new Dictionary<String, Object?> { ["orderNo"] = "SO-001" }, _fx.Admin);
        Assert.Single(normal.Rows);
        Assert.Equal("SO-001", normal.Rows[0]["OrderNo"]);
    }

    /// <summary>未声明参数与写操作 SQL 被拒绝</summary>
    [Fact(DisplayName = "查询运行时：SQL 未声明参数或写操作一律拒绝")]
    public void Run_SqlGuards()
    {
        SmartPageQueryLimiter.Reset();
        var undeclared = new ModelQuery
        {
            Id = 90002,
            DatabaseId = _fx.Database.Id,
            Name = "badParams",
            Sql = "SELECT Id FROM Orders WHERE Id = @id",
            Parameters = "[]",
            Fields = "[]",
        };
        var ex1 = Assert.Throws<ApiException>(() => SmartPageQueryService.Run(undeclared, new Dictionary<String, Object?> { ["id"] = 1 }, _fx.Admin));
        Assert.Equal(400, ex1.Code);

        var destructive = new ModelQuery
        {
            Id = 90003,
            DatabaseId = _fx.Database.Id,
            Name = "badSql",
            Sql = "DELETE FROM Orders",
            Parameters = "[]",
            Fields = "[]",
        };
        var ex2 = Assert.Throws<ApiException>(() => SmartPageQueryService.Run(destructive, null, _fx.Admin));
        Assert.Equal(400, ex2.Code);

        var resource = SmartPageDataService.Resolve("Orders");
        Assert.Equal(3, SmartPageDataService.List(resource, null, _fx.Admin).Page.TotalCount);
    }

    /// <summary>每分钟限流</summary>
    [Fact(DisplayName = "查询运行时：用户限流返回 429")]
    public void Run_RateLimit()
    {
        SmartPageQueryService.ClearCache();
        SmartPageQueryLimiter.Reset();
        var oldMinute = SmartPageQueryLimiter.PerUserPerMinute;
        var oldConcurrent = SmartPageQueryLimiter.MaxConcurrentPerQuery;
        try
        {
            SmartPageQueryLimiter.PerUserPerMinute = 1;
            SmartPageQueryLimiter.MaxConcurrentPerQuery = 0;

            var query = new ModelQuery
            {
                Id = 90004,
                DatabaseId = _fx.Database.Id,
                Name = "rateTest",
                Sql = "SELECT Id, OrderNo FROM Orders",
                Parameters = "[]",
                Fields = "[{\"name\":\"OrderNo\"}]",
                CacheSeconds = 0,
            };
            var first = SmartPageQueryService.Run(query, null, _fx.Limited);
            Assert.Equal(3, first.Rows.Count);

            var ex = Assert.Throws<ApiException>(() => SmartPageQueryService.Run(query, null, _fx.Limited));
            Assert.Equal(429, ex.Code);
        }
        finally
        {
            SmartPageQueryLimiter.PerUserPerMinute = oldMinute;
            SmartPageQueryLimiter.MaxConcurrentPerQuery = oldConcurrent;
            SmartPageQueryLimiter.Reset();
        }
    }

    /// <summary>页面定义按用户裁剪且不暴露 SQL</summary>
    [Fact(DisplayName = "页面定义：不包含 SQL，包含参数声明与布局")]
    public void PageDefinition_HidesSql()
    {
        var definition = SmartPagePageService.BuildDefinition(_fx.Page, _fx.Admin);
        Assert.Equal("orders-board", definition["code"]);
        Assert.Equal("dashboard", definition["kind"]);
        Assert.NotNull(definition["layout"]);

        var queries = Assert.IsAssignableFrom<IList<Dictionary<String, Object?>>>(definition["queries"]);
        var query = Assert.Single(queries);
        Assert.Equal("orders", query["name"]);
        Assert.False(query.ContainsKey("sql"));
        var parameters = Assert.IsAssignableFrom<IList<Dictionary<String, Object?>>>(query["parameters"]);
        Assert.Contains(parameters, p => Equals(p["name"], "status"));

        var json = System.Text.Json.JsonSerializer.Serialize(definition);
        Assert.DoesNotContain("SELECT Id", json);
    }
}
