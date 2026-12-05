using System;
using System.Diagnostics;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>通知中心 — 分类页签、筛选与批量已读</summary>
[Collection("E2E")]
public sealed class NotificationCenterTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    public NotificationCenterTests(AppFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
        await PageHelpers.LoginAsAdminAsync(_page);

        // 访问通知记录列表：确保 NotificationRecord 完成初始化与建表，测试可直接写入种子数据
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/NotificationRecord");
    }

    public async Task DisposeAsync()
    {
        if (_page != null)
        {
            try { await PageHelpers.LogoutAsync(_page); } catch { }
        }
        await _context.DisposeAsync();
    }

    [Fact(DisplayName = "TC-NOTI-002 消息中心分类筛选与批量标记已读")]
    [Trait("Category", "Notification")]
    [Trait("Priority", "P1")]
    public async Task TC_NOTI_002_CategoryFilterAndBatchRead()
    {
        const String testId = "TC-NOTI-002";

        var stamp = DateTime.Now.ToString("HHmmss");
        var title = $"E2E消息中心{stamp}";
        var id = DatabaseHelper.SeedInAppNotification(title, "消息中心分类筛选与批量已读测试正文");
        Assert.True(id > 0, $"[{testId}] 站内信种子写入失败");

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, "/Admin/NotificationRecord?channel=InApp");
            await _page.WaitForSelectorAsync(".cube-msg-center", new PageWaitForSelectorOptions { Timeout = 15_000 });
            Assert.Equal("消息中心", await _page.Locator(".cm-hd h3").InnerTextAsync());

            // 无分类的种子消息归入“系统”页签
            await _page.ClickAsync("a.cm-tab:has-text('系统')");
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var row = _page.Locator($".cm-table tbody tr:has-text('{title}')").First;
            await row.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
            Assert.Contains("未读", await row.InnerTextAsync(), StringComparison.Ordinal);

            // 勾选后批量标记已读
            await row.Locator(".cm-row-check").CheckAsync();
            var readButton = _page.Locator("[data-cm-batch='read']");
            Assert.False(await readButton.IsDisabledAsync(), $"[{testId}] 勾选后批量已读按钮仍禁用");
            await readButton.ClickAsync();

            var read = await WaitUntilAsync(() => Task.FromResult(DatabaseHelper.IsNotificationRead(id)), TimeSpan.FromSeconds(10));
            Assert.True(read, $"[{testId}] 批量已读后数据库 Read 仍为 0");
        }
        finally
        {
            DatabaseHelper.DeleteNotification(id);
        }
    }

    /// <summary>轮询等待条件成立，超时返回 false</summary>
    /// <param name="condition">判定条件</param>
    /// <param name="timeout">超时时间</param>
    /// <returns>是否在超时前成立</returns>
    private static async Task<Boolean> WaitUntilAsync(Func<Task<Boolean>> condition, TimeSpan timeout)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            if (await condition()) return true;
            await Task.Delay(300);
        }
        return false;
    }
}
