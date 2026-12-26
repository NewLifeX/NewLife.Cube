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

    [Fact(DisplayName = "TC-LOG-003 ACE iframe 内审计日志的追踪链接可以打开新标签")]
    [Trait("Category", "AuditLog")]
    [Trait("Priority", "P1")]
    public async Task TC_LOG_003_TraceLinksOpenNewTabInsideAceIframe()
    {
        const String testId = "TC-LOG-003";
        var remark = $"ACE iframe 追踪链接 {DateTime.Now:HHmmssfff}";
        var id = DatabaseHelper.SeedAuditLog(remark);

        // 用本地拦截地址模拟跨域星尘追踪页，避免依赖外网和 StarWeb 配置
        const String traceUrl = "http://trace.e2e.invalid/trace-probe?id=e2e-trace";
        await _context.RouteAsync("http://trace.e2e.invalid/**", async route =>
        {
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "text/html; charset=utf-8",
                Body = "<!doctype html><title>trace-probe</title>trace-probe",
            });
        });

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);
            Assert.True(await _page.IsVisibleAsync("#cubeTabs"), $"[{testId}] 未处于 ACE 多标签外壳");

            // 从左侧菜单在 iframe 内打开审计日志，和用户实际路径一致
            var menu = _page.Locator(".nav-list a[data-url='/Admin/Log']").First;
            Assert.True(await menu.CountAsync() > 0, $"[{testId}] 左侧菜单缺少审计日志入口");
            await menu.EvaluateAsync("el => el.click()");

            var frame = _page.FrameLocator(".cube-tab-pane.active iframe");
            var row = frame.Locator($"tbody tr:has-text('{remark}')").First;
            await row.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });

            // 列表的追踪链接：覆盖为跨域地址，验证点击后由浏览器打开新标签
            var trace = row.Locator("a[target='_blank']").First;
            Assert.Equal(1, await trace.CountAsync());
            await trace.EvaluateAsync("(el, url) => el.setAttribute('href', url)", traceUrl);
            var popup = await OpenTracePopupAsync(trace, testId);
            Assert.Contains("trace-probe", popup.Url);
            await popup.CloseAsync();

            // 详情里的追踪按钮同样应能打开新标签
            await row.Locator("a[href*='/Admin/Log/Detail/']").First.ClickAsync();
            var detail = frame.Locator(".cube-audit-detail");
            await detail.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            var detailTrace = detail.Locator(".cube-audit-links a[target='_blank']").First;
            Assert.Equal(1, await detailTrace.CountAsync());
            await detailTrace.EvaluateAsync("(el, url) => el.setAttribute('href', url)", traceUrl + "&from=detail");
            var popupDetail = await OpenTracePopupAsync(detailTrace, testId);
            Assert.Contains("from=detail", popupDetail.Url);
            await popupDetail.CloseAsync();
        }
        finally
        {
            await _context.UnrouteAsync("http://trace.e2e.invalid/**");
            DatabaseHelper.DeleteAuditLog(id);
        }
    }

    /// <summary>点击追踪链接并等待新标签加载完成</summary>
    /// <param name="link">追踪链接</param>
    /// <param name="testId">用例编号</param>
    /// <returns>新打开的页面</returns>
    private async Task<IPage> OpenTracePopupAsync(ILocator link, String testId)
    {
        var popupTask = _page.WaitForPopupAsync(new PageWaitForPopupOptions { Timeout = 5_000 });
        await link.ClickAsync();
        IPage popup;
        try
        {
            popup = await popupTask;
        }
        catch (PlaywrightException ex)
        {
            throw new InvalidOperationException($"[{testId}] 点击追踪链接没有打开新标签", ex);
        }
        await popup.WaitForLoadStateAsync(LoadState.Load);
        return popup;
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
            Assert.Contains("未知用户", await _page.Locator(".cube-audit-facts").First.InnerTextAsync());
        }
        finally
        {
            DatabaseHelper.DeleteAuditLog(id);
        }
    }

    [Fact(DisplayName = "TC-LOG-004 ACE 审计日志中文表头且详情列不挤出右侧列")]
    [Trait("Category", "AuditLog")]
    [Trait("Priority", "P1")]
    public async Task TC_LOG_004_AceListHeaderAndRemarkWidth()
    {
        const String testId = "TC-LOG-004";
        var unique = $"E2E-LONG-{DateTime.Now:HHmmssfff}";
        var remark = $"{unique} https://example.invalid/audit/{new String('a', 360)} {new String('长', 120)}";
        var id = DatabaseHelper.SeedAuditLog(remark);

        // 固定中文界面与 1366 宽笔记本视口，避免系统语言或宽屏掩盖表头回退英文和详情列溢出
        await _context.AddCookiesAsync(new[]
        {
            new Cookie { Name = ".AspNet.Culture", Value = "zh-CN", Url = AppFixture.BaseUrl },
        });
        await _page.SetViewportSizeAsync(1366, 768);

        try
        {
            // 按用户实际路径进入 ACE 外壳，再从左侧菜单在 iframe 中打开审计日志
            await PageHelpers.GotoAndWaitAsync(_page, "/Admin");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);
            var menu = _page.Locator(".nav-list a[data-url='/Admin/Log']").First;
            Assert.True(await menu.CountAsync() > 0, $"[{testId}] 左侧菜单缺少审计日志入口");
            await menu.EvaluateAsync("el => el.click()");

            var frame = _page.FrameLocator(".cube-tab-pane.active iframe");
            var table = frame.Locator("table.cube-log-table").First;
            await table.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
            var row = table.Locator($"tbody tr:has-text('{unique}')").First;
            await row.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            var headers = await table.Locator("thead th").AllInnerTextsAsync();
            Assert.Contains("详细内容", headers);
            Assert.DoesNotContain("Detail content", headers);

            // 详情列吸收剩余宽度：表格与容器等宽，最右侧表头仍在容器可视范围内
            var metrics = await table.EvaluateAsync<Double[]>("""
                t => {
                    const wrap = t.closest('.table-responsive');
                    const wr = wrap.getBoundingClientRect();
                    const tr = t.getBoundingClientRect();
                    const ths = [...t.querySelectorAll('thead th')];
                    return [wrap.clientWidth, wrap.scrollWidth, wr.right, tr.right, ...ths.map(th => th.getBoundingClientRect().right)];
                }
                """);
            Assert.True(metrics[1] <= metrics[0] + 1, $"[{testId}] 审计日志表格仍横向溢出：{metrics[0]}/{metrics[1]}");
            Assert.True(metrics[3] <= metrics[2] + 1, $"[{testId}] 审计日志表格宽于容器：{metrics[2]:0.0}/{metrics[3]:0.0}");
            for (var i = 4; i < metrics.Length; i++)
                Assert.True(metrics[i] <= metrics[2] + 1, $"[{testId}] 第 {i - 3} 列表头被挤出容器：right={metrics[i]:0.0} > {metrics[2]:0.0}");

            // 长正文仍在列内单行省略，完整内容保留在悬停提示并可进入详情
            var remarkCell = row.Locator("td.cube-log-remark").First;
            Assert.Equal(remark, await remarkCell.GetAttributeAsync("title"));
            var clip = await remarkCell.Locator(".cube-cell-clip").EvaluateAsync<Boolean>(
                "s => s.scrollWidth > s.clientWidth && getComputedStyle(s).textOverflow === 'ellipsis'");
            Assert.True(clip, $"[{testId}] 长详情没有在列内单行省略");
            Assert.Equal(1, await row.Locator("a[href*='/Admin/Log/Detail/']").CountAsync());
        }
        finally
        {
            DatabaseHelper.DeleteAuditLog(id);
        }
    }
}
