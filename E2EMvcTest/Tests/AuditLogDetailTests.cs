using System;
using System.Linq;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>审计日志：只读正文、快捷上下文和列表详情入口</summary>
[Collection("E2E")]
public sealed class AuditLogDetailTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    public AuditLogDetailTests(AppFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Log");
    }

    public async Task DisposeAsync()
    {
        if (_page != null)
        {
            try { await PageHelpers.LogoutAsync(_page); } catch { }
        }
        await _context.DisposeAsync();
    }

    [Fact(DisplayName = "TC-LOG-001 审计日志正文无输入控件且保留全部文本和上下文")]
    [Trait("Category", "AuditLog")]
    [Trait("Priority", "P1")]
    public async Task TC_LOG_001_DetailContentIsReadOnlyAndComplete()
    {
        const String testId = "TC-LOG-001";
        var unique = $"E2E-AUDIT-{DateTime.Now:HHmmssfff}";
        var remark = $"操作说明 / {unique}\r\n    缩进行  <b>原样文本</b> & <img src=x>\r\n{new String('长', 180)}";
        var id = DatabaseHelper.SeedAuditLog(remark);

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/Log/Detail/{id}");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);
            Assert.Equal(0, await _page.Locator(".cube-audit-detail input, .cube-audit-detail textarea, .cube-audit-detail select, .cube-audit-detail [contenteditable='true']").CountAsync());
            Assert.Equal(remark, await _page.Locator(".cube-audit-body").InnerTextAsync());
            var counter = await _page.Locator(".cube-audit-characters").InnerTextAsync();
            Assert.Equal(remark.Length.ToString(), new String(counter.Where(Char.IsDigit).ToArray()));
            Assert.Equal(0, await _page.Locator(".cube-audit-body b, .cube-audit-body img").CountAsync());
            Assert.Contains("42", await _page.Locator(".cube-audit-aside").InnerTextAsync());
            Assert.Contains("12", await _page.Locator(".cube-audit-aside").InnerTextAsync());
            Assert.Contains("34", await _page.Locator(".cube-audit-aside").InnerTextAsync());
            Assert.Contains("1.25", await _page.Locator(".cube-audit-aside").InnerTextAsync());
            Assert.Contains("首个标签", await _page.Locator(".cube-audit-aside").InnerTextAsync());
            Assert.Contains("<b>扩展值</b>", await _page.Locator(".cube-audit-aside").InnerTextAsync());
            Assert.Contains("结尾", await _page.Locator(".cube-audit-aside").InnerTextAsync());
            Assert.True(await _page.Locator(".cube-audit-trace").IsVisibleAsync(), $"[{testId}] 跟踪编号应可见且可用于定位链路");
            Assert.Contains("range=10", await _page.Locator(".cube-audit-links a:has-text('附近')").GetAttributeAsync("href"));

            var metrics = await _page.EvaluateAsync<Double[]>("""() => { const a = document.querySelector('.cube-audit-article').getBoundingClientRect(); const b = document.querySelector('.cube-audit-aside').getBoundingClientRect(); return [a.width, b.width, document.documentElement.scrollWidth - innerWidth]; }""");
            Assert.True(metrics[0] > metrics[1], $"[{testId}] 正文区域应比辅助信息宽：{metrics[0]}/{metrics[1]}");
            Assert.Equal(0, metrics[2]);
        }
        finally
        {
            DatabaseHelper.DeleteAuditLog(id);
        }
    }

    [Fact(DisplayName = "TC-LOG-002 日志标题链接进入详情，失败日志和旧记录没有控件或异常")]
    [Trait("Category", "AuditLog")]
    [Trait("Priority", "P2")]
    public async Task TC_LOG_002_ListEntryAndLegacyLog()
    {
        const String testId = "TC-LOG-002";
        var id = DatabaseHelper.SeedAuditLog("   ", null);

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, "/Admin/Log");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);
            var row = _page.Locator(".table tbody tr").First;
            Assert.Contains("E2E审计", await row.InnerTextAsync());
            var oldEntry = _page.Locator("a[href*='/Admin/Log/Detail/']");
            var entry = row.Locator("a[href*='/Admin/Log/Detail/']");
            Assert.Equal(1, await entry.CountAsync());
            Assert.True(await oldEntry.CountAsync() >= await _page.Locator(".table tbody tr").CountAsync(), $"[{testId}] 日志行仍可查看");
            await PageHelpers.GotoAndWaitAsync(_page, await entry.GetAttributeAsync("href") ?? throw new InvalidOperationException("日志标题入口缺少 href"));
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);
            Assert.True(await _page.Locator(".cube-audit-empty").IsVisibleAsync(), $"[{testId}] 空正文应有空的只读状态");
            Assert.Equal(0, await _page.Locator(".cube-audit-body").CountAsync());
            Assert.Contains("未知用户", await _page.Locator(".cube-audit-facts").InnerTextAsync());
        }
        finally
        {
            DatabaseHelper.DeleteAuditLog(id);
        }
    }
}
