using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Services;
using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.DataStudio;

/// <summary>数据工坊 AI 建议、自定义 HTML 与 DDL 审批测试</summary>
[Collection("DataStudio")]
public class DataStudioAiAndHtmlTests
{
    private readonly DataStudioTestFixture _fx;

    /// <summary>实例化</summary>
    public DataStudioAiAndHtmlTests(DataStudioTestFixture fixture) => _fx = fixture;

    private sealed class FakeAi : IDataStudioAi
    {
        public Boolean Enabled { get; set; } = true;
        public String Model => "fake-model";
        public Func<String, String, String> Reply { get; set; } = (_, _) => "";
        public Int32 Calls { get; private set; }

        public Task<String> ChatAsync(String prompt, String data, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(Reply(prompt, data));
        }
    }

    private static JsonElement Json(String text)
    {
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }

    private StudioPage NewCustomPage(out String queryName)
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var page = new StudioPage
        {
            Code = "custom" + suffix,
            Name = "自定义页" + suffix,
            DisplayName = "自定义页",
            Kind = "custom",
            Enable = true,
        };
        page.Insert();

        queryName = "q" + suffix;
        var query = new StudioQuery
        {
            PageId = page.Id,
            DatabaseId = _fx.Database.Id,
            TableId = _fx.Orders.Id,
            Name = queryName,
            DisplayName = "列表查询",
            Sql = "SELECT Id, OrderNo FROM Orders ORDER BY Id",
            Parameters = "[]",
            Fields = "[{\"name\":\"Id\"},{\"name\":\"OrderNo\"}]",
            MaxRows = 10,
            Enable = true,
        };
        query.Insert();
        return page;
    }

    /// <summary>元数据建议：白名单过滤、逐项接受、审计与幂等</summary>
    [Fact(DisplayName = "AI 元数据：生成记录、白名单过滤与逐项接受")]
    public async Task Metadata_SuggestAndAccept()
    {
        var ai = new FakeAi
        {
            Reply = (_, _) => "```json\n{\"table\":{\"displayName\":\"销售订单\"},\"columns\":[{\"name\":\"CustomerName\",\"displayName\":\"客户名称\",\"description\":\"下单客户\",\"showInList\":true,\"showInSearch\":true,\"itemType\":\"input\",\"width\":\"160px\"},{\"name\":\"NoSuchColumn\",\"displayName\":\"非法\"},{\"name\":\"Amount\",\"displayName\":\"订单金额\",\"itemType\":\"bad type!\",\"width\":\"9999px\"}]}\n```",
        };

        var columns = StudioColumn.FindAllByTableId(_fx.Orders.Id);
        var suggestion = await DataStudioAiService.SuggestMetadataAsync(ai, _fx.Orders, columns, "请优化订单字段", _fx.Admin, "127.0.0.1");
        Assert.Equal("metadata", suggestion.Kind);
        Assert.Equal("Pending", suggestion.Status);
        Assert.Equal("fake-model", suggestion.Model);
        Assert.Equal(64, suggestion.PromptHash.Length);
        Assert.DoesNotContain("NoSuchColumn", suggestion.ResultJson);
        Assert.DoesNotContain("bad type!", suggestion.ResultJson);
        Assert.DoesNotContain("9999px", suggestion.ResultJson);

        var accepted = DataStudioAiService.Accept(suggestion.Id, Json("{\"columns\":[\"CustomerName\"],\"applyTable\":true}"), _fx.Admin, "127.0.0.1");
        Assert.Equal("Accepted", accepted.Status);
        Assert.Equal("sp_admin", accepted.ReviewedBy);

        var table = StudioTable.FindById(_fx.Orders.Id)!;
        Assert.Equal("销售订单", table.DisplayName);
        var customer = StudioColumn.FindByTableIdAndName(_fx.Orders.Id, "CustomerName")!;
        Assert.Equal("客户名称", customer.DisplayName);
        Assert.Equal("下单客户", customer.Description);
        Assert.Equal("input", customer.ItemType);
        Assert.Equal("160px", customer.Width);
        // 未选择的字段不应用
        var amount = StudioColumn.FindByTableIdAndName(_fx.Orders.Id, "Amount")!;
        Assert.Equal("金额", amount.DisplayName);

        var again = Assert.Throws<ApiException>(() => DataStudioAiService.Accept(suggestion.Id, null, _fx.Admin, "127.0.0.1"));
        Assert.Equal(409, again.Code);

        // 清理表显示名，避免影响其他测试
        table.DisplayName = "订单";
        table.Update();
        customer.DisplayName = "客户";
        customer.Description = null;
        customer.ItemType = null;
        customer.Width = null;
        customer.Update();
    }

    /// <summary>AI 调用失败或输出非法时记录 Failed</summary>
    [Fact(DisplayName = "AI 元数据：非法输出记录失败记录并拒绝")]
    public async Task Metadata_InvalidOutput_RecordsFailure()
    {
        var ai = new FakeAi { Reply = (_, _) => "这不是 JSON" };
        var columns = StudioColumn.FindAllByTableId(_fx.Orders.Id);

        var ex = await Assert.ThrowsAsync<ApiException>(() => DataStudioAiService.SuggestMetadataAsync(ai, _fx.Orders, columns, "bad-" + Guid.NewGuid().ToString("N")[..6], _fx.Admin, "127.0.0.1"));
        Assert.Equal(400, ex.Code);

        var failed = StudioAiSuggestion.FindAllByKindAndTargetId("metadata", _fx.Orders.Id).Where(e => e.Status == "Failed").ToList();
        Assert.NotEmpty(failed);
    }

    /// <summary>AI 调用异常（超时）不落建议且抛出 502/504</summary>
    [Fact(DisplayName = "AI 元数据：模型异常返回网关错误")]
    public async Task Metadata_AiError()
    {
        var ai = new FakeAi { Reply = (_, _) => throw new InvalidOperationException("provider down") };
        var columns = StudioColumn.FindAllByTableId(_fx.Orders.Id);

        var ex = await Assert.ThrowsAsync<ApiException>(() => DataStudioAiService.SuggestMetadataAsync(ai, _fx.Orders, columns, "x", _fx.Admin, "127.0.0.1"));
        Assert.Equal(502, ex.Code);
    }

    /// <summary>配额限制</summary>
    [Fact(DisplayName = "AI 配额：每日上限触发 429")]
    public async Task Quota_DailyLimit()
    {
        var oldDay = DataStudioAiQuota.PerUserPerDay;
        var oldMinute = DataStudioAiQuota.PerUserPerMinute;
        try
        {
            DataStudioAiQuota.PerUserPerDay = 1;
            DataStudioAiQuota.PerUserPerMinute = 0;
            var user = new User { Id = 777, Name = "quota_" + Guid.NewGuid().ToString("N")[..8], RoleId = 1, Enable = true };
            var ai = new FakeAi { Reply = (_, _) => "{\"table\":{\"displayName\":\"配额测试\"},\"columns\":[]}" };
            var columns = StudioColumn.FindAllByTableId(_fx.Orders.Id);

            await DataStudioAiService.SuggestMetadataAsync(ai, _fx.Orders, columns, "quota", user, "127.0.0.1");
            var ex = Assert.Throws<ApiException>(() => DataStudioAiQuota.Check(user));
            Assert.Equal(429, ex.Code);

            var status = DataStudioAiQuota.Status(user);
            Assert.Equal(1, status["dayUsed"]);
            Assert.Equal(0, status["dayRemaining"]);
        }
        finally
        {
            DataStudioAiQuota.PerUserPerDay = oldDay;
            DataStudioAiQuota.PerUserPerMinute = oldMinute;
        }
    }

    /// <summary>SQL 草稿：只允许停用查询，接受后仍为停用</summary>
    [Fact(DisplayName = "AI SQL：建议校验、停用查询限制与人工接受")]
    public async Task Sql_SuggestAndAccept()
    {
        var ai = new FakeAi
        {
            Reply = (_, _) => "{\"sql\":\"SELECT Id, OrderNo FROM Orders WHERE (@status IS NULL OR Status = @status) ORDER BY Id\",\"parameters\":[{\"name\":\"status\",\"type\":\"String\",\"required\":false,\"label\":\"状态\"}],\"fields\":[{\"name\":\"Id\",\"label\":\"编号\"},{\"name\":\"OrderNo\",\"label\":\"订单号\"}],\"notes\":\"按状态过滤\"}",
        };

        var enabledEx = await Assert.ThrowsAsync<ApiException>(() => DataStudioAiService.SuggestSqlAsync(ai, _fx.Page, _fx.Query, "x", _fx.Admin, "127.0.0.1"));
        Assert.Equal(409, enabledEx.Code);

        var suggestion = await DataStudioAiService.SuggestSqlAsync(ai, _fx.Page, _fx.DraftQuery, "按状态查询", _fx.Admin, "127.0.0.1");
        Assert.Equal("sql", suggestion.Kind);
        Assert.Equal("Pending", suggestion.Status);

        var accepted = DataStudioAiService.Accept(suggestion.Id, null, _fx.Admin, "127.0.0.1");
        Assert.Equal("Accepted", accepted.Status);

        var query = StudioQuery.FindById(_fx.DraftQuery.Id)!;
        Assert.Contains("@status", query.Sql);
        Assert.False(query.Enable);
        Assert.Contains("status", query.Parameters);

        // 非法 SQL：记录失败并抛出
        var bad = new FakeAi { Reply = (_, _) => "{\"sql\":\"DELETE FROM Orders\",\"parameters\":[],\"fields\":[]}" };
        var badEx = await Assert.ThrowsAsync<ApiException>(() => DataStudioAiService.SuggestSqlAsync(bad, _fx.Page, _fx.DraftQuery, "bad-" + Guid.NewGuid().ToString("N")[..6], _fx.Admin, "127.0.0.1"));
        Assert.Equal(400, badEx.Code);
        Assert.Contains(StudioAiSuggestion.FindAllByKindAndTargetId("sql", _fx.DraftQuery.Id), e => e.Status == "Failed");
    }

    /// <summary>自定义 HTML：建议、草稿、审批、发布、回滚与下线</summary>
    [Fact(DisplayName = "自定义 HTML：AI 建议生成草稿，审批后发布与回滚")]
    public async Task Html_Lifecycle()
    {
        var page = NewCustomPage(out var queryName);
        var ai = new FakeAi
        {
            Reply = (_, _) => "{\"html\":\"<!DOCTYPE html><html><body><h1>Hello DataStudio</h1></body></html>\",\"notes\":\"ok\"}",
        };

        var suggestion = await DataStudioAiService.SuggestHtmlAsync(ai, page, "生成页面", _fx.Admin, "127.0.0.1");
        Assert.Equal("html", suggestion.Kind);
        Assert.Equal("Pending", suggestion.Status);

        // 只接受白名单内的查询
        var accepted = DataStudioAiService.Accept(suggestion.Id, Json("{\"allowList\":[\"" + queryName + "\"]}"), _fx.Admin, "127.0.0.1");
        Assert.Equal("Accepted", accepted.Status);

        var versions = DataStudioHtmlService.ListVersions(page);
        var v1 = Assert.Single(versions);
        Assert.Equal("Draft", v1.Status);
        Assert.Contains("Hello DataStudio", v1.Content);
        Assert.Contains(queryName, v1.ActionAllowList);

        var reloaded = StudioPage.FindById(page.Id)!;
        Assert.Equal(0, reloaded.PublishedVersionId);
        Assert.Throws<ApiException>(() => DataStudioHtmlService.GetRuntime(reloaded));

        // 未审批不能发布
        var notApproved = Assert.Throws<ApiException>(() => DataStudioHtmlService.Publish(reloaded, v1.Version, _fx.Admin, "127.0.0.1"));
        Assert.Equal(409, notApproved.Code);

        var approved = DataStudioHtmlService.Approve(reloaded, v1.Version, "同意", _fx.Admin, "127.0.0.1");
        Assert.Equal("Approved", approved.Status);
        Assert.Equal("sp_admin", approved.ApprovedBy);

        DataStudioHtmlService.Publish(reloaded, v1.Version, _fx.Admin, "127.0.0.1");
        reloaded = StudioPage.FindById(page.Id)!;
        Assert.Equal(v1.Id, reloaded.PublishedVersionId);
        Assert.Equal(1, reloaded.PublishedVersion);

        var runtime = DataStudioHtmlService.GetRuntime(reloaded);
        Assert.Equal(v1.Version, runtime["version"]);
        Assert.Contains("Hello DataStudio", Convert.ToString(runtime["content"]));
        var allowList = Assert.IsAssignableFrom<IList<String>>(runtime["actionAllowList"]);
        Assert.Contains(queryName, allowList);

        // 白名单外的查询直接报错
        var badDraft = Assert.Throws<ApiException>(() => DataStudioHtmlService.CreateDraft(reloaded, "<html></html>", ["notExists"], "x", _fx.Admin, "127.0.0.1"));
        Assert.Equal(400, badDraft.Code);

        // 新版本审批发布后回滚到旧版本
        var v2 = DataStudioHtmlService.CreateDraft(reloaded, "<html><body>v2</body></html>", [queryName], "第二版", _fx.Admin, "127.0.0.1");
        Assert.Equal(2, v2.Version);
        DataStudioHtmlService.Approve(reloaded, v2.Version, null, _fx.Admin, "127.0.0.1");
        DataStudioHtmlService.Publish(reloaded, v2.Version, _fx.Admin, "127.0.0.1");
        Assert.Equal(2, StudioPage.FindById(page.Id)!.PublishedVersion);

        DataStudioHtmlService.Rollback(reloaded, v1.Version, _fx.Admin, "127.0.0.1");
        reloaded = StudioPage.FindById(page.Id)!;
        Assert.Equal(1, reloaded.PublishedVersion);

        // 已发布版本不能再次发布
        var republish = Assert.Throws<ApiException>(() => DataStudioHtmlService.Publish(reloaded, v1.Version, _fx.Admin, "127.0.0.1"));
        Assert.Equal(409, republish.Code);

        DataStudioHtmlService.Offline(reloaded, _fx.Admin, "127.0.0.1");
        reloaded = StudioPage.FindById(page.Id)!;
        Assert.False(reloaded.Enable);
        var offline = Assert.Throws<ApiException>(() => DataStudioHtmlService.GetRuntime(reloaded));
        Assert.Equal(404, offline.Code);

        // 非自定义页面拒绝
        Assert.Throws<ApiException>(() => DataStudioHtmlService.CreateDraft(_fx.Page, "<html></html>", null, null, _fx.Admin, "127.0.0.1"));
    }

    /// <summary>AI 生成的 DDL：校验、审批、执行、备份与失败记录</summary>
    [Fact(DisplayName = "AI 建模：DDL 草稿审批后执行、执行前备份，非法语句拒绝")]
    public async Task Ddl_ApproveExecute()
    {
        var ai = new FakeAi
        {
            Reply = (_, _) => "{\"summary\":\"新建客户表\",\"tableName\":\"Customers\",\"statements\":[\"CREATE TABLE Customers (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL)\",\"CREATE INDEX IX_Customers_Name ON Customers (Name)\"],\"rollback\":[]}",
        };

        var suggestion = await DataStudioAiService.SuggestDdlAsync(ai, _fx.Database, "Customers", "新建客户表", _fx.Admin, "127.0.0.1");
        Assert.Equal("ddl", suggestion.Kind);
        Assert.Equal("Pending", suggestion.Status);
        Assert.Contains("CREATE TABLE Customers", suggestion.ResultJson);
        Assert.Contains("DROP TABLE Customers", suggestion.ResultJson);

        // 未审批不能执行
        var notApproved = Assert.Throws<ApiException>(() => DataStudioDdlService.Execute(suggestion, _fx.Admin, "127.0.0.1"));
        Assert.Equal(409, notApproved.Code);

        var accepted = DataStudioAiService.Accept(suggestion.Id, null, _fx.Admin, "127.0.0.1");
        Assert.Equal("Accepted", accepted.Status);

        var executed = DataStudioDdlService.Execute(accepted, _fx.Admin, "127.0.0.1");
        Assert.Equal("Executed", executed.Status);
        Assert.Equal("sp_admin", executed.ExecutedBy);
        Assert.False(executed.BackupPath.IsNullOrEmpty());
        Assert.True(File.Exists(executed.BackupPath));
        Assert.Contains("previousColumns", File.ReadAllText(executed.BackupPath));
        Assert.Contains("DROP TABLE Customers", File.ReadAllText(executed.BackupPath));

        var columns = DataStudioDdlService.TryReadColumns(_fx.Database, "Customers");
        Assert.NotNull(columns);
        Assert.Contains(columns!, c => Equals(c["name"], "Id"));
        Assert.Contains(columns!, c => Equals(c["name"], "Name"));

        // 执行后订单数据未被破坏
        var orders = DataStudioDataService.List(DataStudioDataService.Resolve("Orders"), null, _fx.Admin);
        Assert.Equal(3, orders.Page.TotalCount);

        var second = Assert.Throws<ApiException>(() => DataStudioDdlService.Execute(executed, _fx.Admin, "127.0.0.1"));
        Assert.Equal(409, second.Code);

        // 非法 DDL 在生成阶段被拒绝并记录 Failed
        var bad = new FakeAi { Reply = (_, _) => "{\"summary\":\"drop\",\"tableName\":\"Orders\",\"statements\":[\"DROP TABLE Orders\"]}" };
        var ex = await Assert.ThrowsAsync<ApiException>(() => DataStudioAiService.SuggestDdlAsync(bad, _fx.Database, "Orders", "drop-" + Guid.NewGuid().ToString("N")[..6], _fx.Admin, "127.0.0.1"));
        Assert.Equal(400, ex.Code);
        Assert.Contains(StudioAiSuggestion.FindAllByKindAndTargetId("ddl", _fx.Database.Id), e => e.Status == "Failed");
    }

    /// <summary>DDL 校验器与回滚语句</summary>
    [Fact(DisplayName = "AI 建模：DDL 校验只允许建表、建索引与加列")]
    public void Ddl_Validation()
    {
        Assert.Throws<ApiException>(() => DataStudioDdlService.ValidateStatements(["DROP TABLE Orders"]));
        Assert.Throws<ApiException>(() => DataStudioDdlService.ValidateStatements(["ALTER TABLE Orders DROP COLUMN OrderNo"]));
        Assert.Throws<ApiException>(() => DataStudioDdlService.ValidateStatements(["CREATE TABLE X (Id INTEGER); DROP TABLE Orders"]));
        Assert.Throws<ApiException>(() => DataStudioDdlService.ValidateStatements(["CREATE TABLE X (Id INTEGER) -- comment"]));
        Assert.Throws<ApiException>(() => DataStudioDdlService.ValidateStatements(["INSERT INTO Orders (OrderNo) VALUES ('x')"]));

        var rollback = DataStudioDdlService.BuildRollback(["CREATE TABLE IF NOT EXISTS X (Id INTEGER)", "ALTER TABLE X ADD COLUMN Name TEXT", "CREATE UNIQUE INDEX IX_X_Name ON X (Name)"]);
        Assert.Contains("DROP TABLE X", rollback);
        Assert.Contains("ALTER TABLE X DROP COLUMN Name", rollback);
        Assert.Contains("DROP INDEX IX_X_Name", rollback);
    }
}
