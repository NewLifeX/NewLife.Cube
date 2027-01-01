using System;
using System.Collections.Generic;
using System.Linq;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Services;
using NewLife.Remoting;
using XCode.Membership;
using Xunit;
using XLog = XCode.Membership.Log;

namespace NewLife.Cube.Tests.DataStudio;

/// <summary>标准数据工坊数据引擎测试</summary>
[Collection("DataStudio")]
public class DataStudioDataServiceTests
{
    private readonly DataStudioTestFixture _fx;

    /// <summary>实例化</summary>
    public DataStudioDataServiceTests(DataStudioTestFixture fixture) => _fx = fixture;

    private static Dictionary<String, String> Query(params (String Key, String Value)[] items)
    {
        var dic = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items) dic[item.Key] = item.Value;
        return dic;
    }

    /// <summary>敏感字段按角色脱敏</summary>
    [Fact(DisplayName = "数据引擎：敏感字段按角色脱敏")]
    public void List_MasksSensitiveFields()
    {
        var resource = DataStudioDataService.Resolve("Orders");
        var limited = DataStudioDataService.List(resource, Query(("pageSize", "10")), _fx.Limited);
        Assert.Equal(3, limited.Page.TotalCount);
        Assert.Equal(3, limited.Data.Count);
        Assert.All(limited.Data, row => Assert.Equal(DataStudioDataService.SensitiveMask, row["Secret"]));

        var admin = DataStudioDataService.List(resource, Query(("pageSize", "10")), _fx.Admin);
        Assert.Contains(admin.Data, row => Equals(row["Secret"], "alpha-secret"));
    }

    /// <summary>搜索、关键字、时间区间、排序与非法排序</summary>
    [Fact(DisplayName = "数据引擎：搜索、关键字、时间区间与排序")]
    public void List_FiltersAndSort()
    {
        var resource = DataStudioDataService.Resolve("Orders");

        var byKeyword = DataStudioDataService.List(resource, Query(("q", "华东")), _fx.Admin);
        Assert.Single(byKeyword.Data);
        Assert.Equal("SO-001", byKeyword.Data[0]["OrderNo"]);

        var byStatus = DataStudioDataService.List(resource, Query(("status", "Open")), _fx.Admin);
        Assert.Equal(2, byStatus.Page.TotalCount);

        var byDate = DataStudioDataService.List(resource, Query(("dtStart", "2026-12-29"), ("dtEnd", "2026-12-29")), _fx.Admin);
        Assert.Single(byDate.Data);
        Assert.Equal("SO-002", byDate.Data[0]["OrderNo"]);

        var bySort = DataStudioDataService.List(resource, Query(("sort", "Amount"), ("desc", "true"), ("pageSize", "10")), _fx.Admin);
        Assert.Equal("SO-001", bySort.Data[0]["OrderNo"]);

        var byPaging = DataStudioDataService.List(resource, Query(("pageIndex", "2"), ("pageSize", "2")), _fx.Admin);
        Assert.Single(byPaging.Data);
        Assert.Equal(3, byPaging.Page.TotalCount);

        var ex = Assert.Throws<ApiException>(() => DataStudioDataService.List(resource, Query(("sort", "Id; DROP TABLE Orders")), _fx.Admin));
        Assert.Equal(400, ex.Code);
    }

    /// <summary>行级过滤在列表、详情、导出中生效</summary>
    [Fact(DisplayName = "数据引擎：行级过滤限制列表、详情与导出")]
    public void RowFilter_AppliesEverywhere()
    {
        var resource = DataStudioDataService.Resolve("SecretOrders");

        var limited = DataStudioDataService.List(resource, Query(("pageSize", "10")), _fx.Limited);
        Assert.Single(limited.Data);
        Assert.Equal("MY-001", limited.Data[0]["OrderNo"]);
        Assert.Equal(DataStudioDataService.SensitiveMask, limited.Data[0]["Secret"]);

        var admin = DataStudioDataService.List(resource, Query(("pageSize", "10")), _fx.Admin);
        Assert.Equal(2, admin.Page.TotalCount);

        var other = _fx.Admin == null ? null : DataStudioDataService.List(resource, Query(("pageSize", "10")), _fx.Limited)
            .Data.Select(e => e["Id"]).FirstOrDefault();
        Assert.NotNull(other);
        var ownId = Convert.ToString(other);
        var own = DataStudioDataService.Get(resource, ownId!, _fx.Limited);
        Assert.Equal("MY-001", own["OrderNo"]);

        var adminRows = DataStudioDataService.List(resource, Query(("pageSize", "10")), _fx.Admin);
        var otherId = Convert.ToString(adminRows.Data.First(e => Equals(e["OrderNo"], "OTHER-001"))["Id"]);
        var ex = Assert.Throws<ApiException>(() => DataStudioDataService.Get(resource, otherId!, _fx.Limited));
        Assert.Equal(404, ex.Code);

        var export = DataStudioDataService.Export(resource, Query(), _fx.Limited);
        Assert.Single(export);
        Assert.Equal("MY-001", export[0]["OrderNo"]);
        Assert.Equal(DataStudioDataService.SensitiveMask, export[0]["Secret"]);
    }

    /// <summary>行级过滤在新增与修改中复核并回滚</summary>
    [Fact(DisplayName = "数据引擎：新增与修改后复核行级可见性并回滚")]
    public void RowFilter_GuardsWrites()
    {
        var resource = DataStudioDataService.Resolve("SecretOrders");

        var data = new Dictionary<String, Object?>
        {
            ["OrderNo"] = "SHOULD-FAIL",
            ["OwnerId"] = 200,
            ["Remark"] = "越权写入",
        };
        var ex = Assert.Throws<ApiException>(() => DataStudioDataService.Insert(resource, data, _fx.Limited));
        Assert.Equal(403, ex.Code);
        Assert.DoesNotContain(DataStudioDataService.List(resource, Query(("pageSize", "50")), _fx.Admin).Data, row => Equals(row["OrderNo"], "SHOULD-FAIL"));

        var created = DataStudioDataService.Insert(resource, new Dictionary<String, Object?>
        {
            ["OrderNo"] = "MY-002",
            ["OwnerId"] = 100,
            ["Secret"] = "new-secret",
            ["Remark"] = "本人写入",
        }, _fx.Limited);
        Assert.Equal("MY-002", created["OrderNo"]);
        Assert.Equal(DataStudioDataService.SensitiveMask, created["Secret"]);

        var id = Convert.ToString(created["Id"]);
        var changeOwner = Assert.Throws<ApiException>(() => DataStudioDataService.Update(resource, id!, new Dictionary<String, Object?> { ["OwnerId"] = 200 }, _fx.Limited));
        Assert.Equal(403, changeOwner.Code);
        Assert.Equal("MY-002", DataStudioDataService.Get(resource, id!, _fx.Limited)["OrderNo"]);

        // 无权限用户不能写入或修改敏感字段
        Assert.Null(DataStudioDataService.Get(resource, id!, _fx.Admin)["Secret"]);
        DataStudioDataService.Update(resource, id!, new Dictionary<String, Object?> { ["Secret"] = "admin-secret" }, _fx.Admin);
        DataStudioDataService.Update(resource, id!, new Dictionary<String, Object?> { ["Remark"] = "已修改", ["Secret"] = "hacked" }, _fx.Limited);
        var after = DataStudioDataService.Get(resource, id!, _fx.Admin);
        Assert.Equal("已修改", after["Remark"]);
        Assert.Equal("admin-secret", after["Secret"]);

        DataStudioDataService.Delete(resource, id!, _fx.Limited);
        Assert.Throws<ApiException>(() => DataStudioDataService.Get(resource, id!, _fx.Admin));
    }

    /// <summary>CRUD 白名单、必填、类型、主键与批量删除</summary>
    [Fact(DisplayName = "数据引擎：字段白名单、必填与类型校验、主键保护")]
    public void Crud_ValidationAndWhitelist()
    {
        var resource = DataStudioDataService.Resolve("Orders");

        var missing = Assert.Throws<ApiException>(() => DataStudioDataService.Insert(resource, new Dictionary<String, Object?> { ["CustomerName"] = "缺少订单号" }, _fx.Admin));
        Assert.Equal(400, missing.Code);

        var badType = Assert.Throws<ApiException>(() => DataStudioDataService.Insert(resource, new Dictionary<String, Object?>
        {
            ["OrderNo"] = "SO-BAD",
            ["Amount"] = "not-a-number",
        }, _fx.Admin));
        Assert.Equal(400, badType.Code);

        var created = DataStudioDataService.Insert(resource, new Dictionary<String, Object?>
        {
            ["OrderNo"] = "SO-100",
            ["CustomerName"] = "新客户",
            ["Amount"] = "123.45",
            ["Status"] = "Open",
            ["IsPaid"] = "false",
            ["OwnerId"] = 100,
            ["Secret"] = "secret-100",
            ["HiddenReadOnly"] = "should-not-write",
            ["UnknownField"] = "ignored",
        }, _fx.Admin);
        var id = Convert.ToString(created["Id"]);
        Assert.Equal("SO-100", created["OrderNo"]);
        Assert.False(created.ContainsKey("HiddenReadOnly"));

        var pkChange = Assert.Throws<ApiException>(() => DataStudioDataService.Update(resource, id!, new Dictionary<String, Object?> { ["Id"] = 999 }, _fx.Admin));
        Assert.Equal(400, pkChange.Code);

        var emptyRequired = Assert.Throws<ApiException>(() => DataStudioDataService.Update(resource, id!, new Dictionary<String, Object?> { ["OrderNo"] = "" }, _fx.Admin));
        Assert.Equal(400, emptyRequired.Code);

        var updated = DataStudioDataService.Update(resource, id!, new Dictionary<String, Object?>
        {
            ["Status"] = "Closed",
            ["Remark"] = "已关闭",
            ["HiddenReadOnly"] = "ignored",
        }, _fx.Admin);
        Assert.Equal("Closed", updated["Status"]);
        Assert.Equal("已关闭", updated["Remark"]);

        var deleted = DataStudioDataService.Delete(resource, id!, _fx.Admin);
        Assert.Equal("SO-100", deleted["OrderNo"]);
        var gone = Assert.Throws<ApiException>(() => DataStudioDataService.Delete(resource, id!, _fx.Admin));
        Assert.Equal(404, gone.Code);
    }

    /// <summary>批量删除只删除可见且存在的记录</summary>
    [Fact(DisplayName = "数据引擎：批量删除与不存在记录")]
    public void DeleteAll_Works()
    {
        var resource = DataStudioDataService.Resolve("SecretOrders");
        var list = DataStudioDataService.List(resource, Query(("pageSize", "50")), _fx.Admin).Data;
        var id = Convert.ToString(list.First(e => Equals(e["OrderNo"], "OTHER-001"))["Id"]);

        // 普通用户删除他人记录直接 404，不做静默忽略
        var ex = Assert.Throws<ApiException>(() => DataStudioDataService.DeleteAll(resource, [id!], _fx.Limited));
        Assert.Equal(404, ex.Code);

        var count = DataStudioDataService.DeleteAll(resource, [id!], _fx.Admin);
        Assert.Equal(1, count);
        Assert.DoesNotContain(DataStudioDataService.List(resource, Query(("pageSize", "50")), _fx.Admin).Data, row => Equals(row["OrderNo"], "OTHER-001"));
    }

    /// <summary>审计写入日志表</summary>
    [Fact(DisplayName = "数据引擎：审计日志写入系统日志")]
    public void Audit_WritesLog()
    {
        var marker = "audit-" + Guid.NewGuid().ToString("N");
        DataStudioAudit.Write(marker, "DataStudioTest", 123, new { before = 1 }, new { after = 2 }, _fx.Admin, "127.0.0.1");

        var logs = XLog.FindAll(XLog._.Category == "DataStudioTest").Where(e => e.Action == marker).ToList();
        Assert.Single(logs);
        Assert.Contains("after", logs[0].Remark);
        Assert.Equal("sp_admin", logs[0].CreateUser);
    }
}
