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

    [Fact(DisplayName = "TC-NOTI-003 个人通知记录保留资料导航并可返回资料")]
    [Trait("Category", "Notification")]
    [Trait("Priority", "P1")]
    public async Task TC_NOTI_003_PersonalNotificationKeepsAccountNavigation()
    {
        const String testId = "TC-NOTI-003";
        await _page.GotoAsync(AppFixture.BaseUrl + "/Admin/User/Info", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        System.IO.Directory.CreateDirectory(AppFixture.ScreenshotDir);
        var accountNav = _page.Locator(".profile-wrap.acct-layout > .acct-side");
        var accountLink = accountNav.Locator("a[href='/Admin/User/Info']");
        await accountNav.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await accountNav.ScreenshotAsync(new LocatorScreenshotOptions { Path = AppFixture.ScreenshotDir + "/account-nav-before.png" });
        var navBox = await accountNav.BoundingBoxAsync();
        var contentBox = await _page.Locator(".acct-main").BoundingBoxAsync();
        Assert.NotNull(navBox);
        Assert.NotNull(contentBox);

        await accountNav.Locator("a[href*='/Admin/NotificationRecord']").ClickAsync();
        await _page.WaitForURLAsync(url => url.Contains("/Admin/NotificationRecord", StringComparison.OrdinalIgnoreCase));
        await _page.ScreenshotAsync(new PageScreenshotOptions { Path = AppFixture.ScreenshotDir + "/inbox-full.png" });
        await _page.Locator(".acct-main.cube-msg-center").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await accountNav.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        await accountNav.ScreenshotAsync(new LocatorScreenshotOptions { Path = AppFixture.ScreenshotDir + "/account-nav-inbox.png" });
        Assert.True(await _page.Locator(".acct-main.cube-msg-center").IsVisibleAsync(), $"[{testId}] 消息中心不在资料页签的右侧内容区。");
        var active = accountNav.Locator(".profile-links a.active");
        Assert.Equal(1, await active.CountAsync());
        Assert.Equal("通知记录", (await active.InnerTextAsync()).Trim());
        Assert.Contains("channel=InApp", _page.Url, StringComparison.OrdinalIgnoreCase);

        var inboxNavBox = await accountNav.BoundingBoxAsync();
        var inboxBox = await _page.Locator(".acct-main").BoundingBoxAsync();
        Assert.NotNull(inboxNavBox);
        Assert.NotNull(inboxBox);
        Assert.True(navBox!.X + navBox.Width <= contentBox!.X + 1, $"[{testId}] 用户信息页两栏重叠。");
        Assert.True(inboxNavBox!.X + inboxNavBox.Width <= inboxBox!.X + 1, $"[{testId}] 通知页资料导航和消息内容重叠。");

        await accountLink.ClickAsync();
        await _page.WaitForURLAsync(url => url.Contains("/Admin/User/Info", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, await _page.Locator(".cube-msg-center").CountAsync());
    }

    [Fact(DisplayName = "TC-NOTI-004 管理员查看指定用户消息使用用户导航条")]
    [Trait("Category", "Notification")]
    [Trait("Priority", "P1")]
    public async Task TC_NOTI_004_AdminViewTargetUserUsesUserNavTabs()
    {
        const String testId = "TC-NOTI-004";

        // 通过公开注册接口创建一个独立用户，作为被查看的目标用户
        var userName = $"e2enoti{DateTime.Now:HHmmss}{Random.Shared.Next(100, 999)}";
        await using (var ctx = await _fixture.NewContextAsync())
        {
            var page = await ctx.NewPageAsync();
            await PageHelpers.GotoAndWaitAsync(page, "/Admin/User/Login");
            await page.ClickAsync(".login-tabs a[data-tab=Register]");
            await page.WaitForSelectorAsync("#Register.active, #Register.in");
            await page.FillAsync("#reg_pwd_username", userName);
            await page.FillAsync("#reg_pwd_password", "Test@2026!");
            await page.FillAsync("#reg_pwd_password2", "Test@2026!");
            await page.Locator("#reg-pwd input[name=agreement]").EvaluateAsync("el => el.checked = true");
            await page.ClickAsync("#Register button[type=submit]");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }
        var targetId = DatabaseHelper.GetUserIdByName(userName);
        Assert.True(targetId > 0, $"[{testId}] 注册目标用户失败：{userName}");

        var title = $"E2E指定用户消息{DateTime.Now:HHmmss}";
        var id = DatabaseHelper.SeedInAppNotification(title, "管理员查看指定用户消息", targetId);
        Assert.True(id > 0, $"[{testId}] 站内信种子写入失败");

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/NotificationRecord?userId={targetId}&channel=InApp");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);

            // 与 UserToken 一致：使用目标用户的横向导航条，而不是当前管理员的个人中心侧栏
            var tabs = _page.Locator(".profile-tabs");
            Assert.True(await tabs.CountAsync() > 0, $"[{testId}] 未渲染用户导航条");
            Assert.True(await tabs.First.IsVisibleAsync(), $"[{testId}] 用户导航条不可见");
            Assert.True(await tabs.First.Locator($"a[href*='/Admin/UserToken?userId={targetId}']").CountAsync() > 0,
                $"[{testId}] 导航条未指向目标用户 {targetId} 的令牌页");
            Assert.Equal(0, await _page.Locator(".acct-side").CountAsync());
            Assert.Equal(0, await _page.Locator(".cube-msg-center").CountAsync());

            // 列表同样按目标用户过滤
            var row = _page.Locator($"tbody tr:has-text('{title}')").First;
            await row.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        }
        finally
        {
            DatabaseHelper.DeleteNotification(id);
        }
    }

    [Fact(DisplayName = "TC-NOTI-005 本人通知带 userId 进入时显示系统广播")]
    [Trait("Category", "Notification")]
    [Trait("Priority", "P1")]
    public async Task TC_NOTI_005_SelfNotificationWithUserIdShowsBroadcast()
    {
        const String testId = "TC-NOTI-005";
        var adminId = DatabaseHelper.GetUserIdByName(AppFixture.AdminUser);
        Assert.True(adminId > 0, $"[{testId}] 未找到管理员用户 {AppFixture.AdminUser}");

        var stamp = DateTime.Now.ToString("HHmmssfff");
        var broadcastTitle = $"E2E本人消息广播{stamp}";
        var personalTitle = $"E2E本人消息{stamp}";
        var broadcastId = DatabaseHelper.SeedInAppNotification(broadcastTitle, "系统广播正文");
        var personalId = DatabaseHelper.SeedInAppNotification(personalTitle, "本人消息正文", adminId);
        Assert.True(broadcastId > 0 && personalId > 0, $"[{testId}] 站内信种子写入失败");

        try
        {
            await PageHelpers.GotoAndWaitAsync(_page, $"/Admin/NotificationRecord?userId={adminId}&channel=InApp");
            await PageHelpers.AssertNoServerErrorAsync(_page, testId);
            await _page.WaitForSelectorAsync(".cube-msg-center", new PageWaitForSelectorOptions { Timeout = 15_000 });

            // 从用户中心进入本人消息中心使用消息中心布局，同时应包含管理员可见的系统广播
            var broadcastRow = _page.Locator($".cm-table tbody tr:has-text('{broadcastTitle}')").First;
            await broadcastRow.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
            var personalRow = _page.Locator($".cm-table tbody tr:has-text('{personalTitle}')").First;
            await personalRow.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 10_000 });
        }
        finally
        {
            DatabaseHelper.DeleteNotification(broadcastId);
            DatabaseHelper.DeleteNotification(personalId);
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
