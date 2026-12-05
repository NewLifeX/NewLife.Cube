using System;
using System.IO;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using Microsoft.Playwright;

namespace E2EMvcTest.Helpers;

/// <summary>Playwright 页面操作公共辅助，统一选择器和等待策略</summary>
public static class PageHelpers
{
    #region 登录辅助

    /// <summary>以用户名+密码登录，完成 RSA 加密提交，等待页面跳转</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="username">用户名</param>
    /// <param name="password">密码（明文，由前端 JS 加密后提交）</param>
    /// <param name="verifySuccess">是否验证登录成功；测试故意用错误密码时传 false</param>
    public static async Task LoginAsync(IPage page, String username, String password, Boolean verifySuccess = true)
    {
        // 首个注册用户会抢占管理员并禁用内置 admin；主链路每次登录前复位，避免用例顺序造成批量假红
        if (String.Equals(username, AppFixture.AdminUser, StringComparison.OrdinalIgnoreCase) &&
            String.Equals(password, AppFixture.AdminPass, StringComparison.Ordinal))
            DatabaseHelper.EnsureAdminEnabled();

        // GotoAsync 到登录页时，若服务器检测到已有会话则会直接 302 到 /Admin；
        // Playwright 将此场景报告为 "Navigation ... is interrupted by another navigation to /Admin"。
        // 捕获该异常并视为登录成功（当前上下文已认证）。
        try
        {
            await page.GotoAsync(AppFixture.BaseUrl + "/Admin/User/Login", new PageGotoOptions { Timeout = 300_000 });
        }
        catch (PlaywrightException)
        {
            // 等待任何进行中的导航稳定后检查最终 URL
            try { await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 5_000 }); } catch { }
            if (!page.Url.Contains("/User/Login", StringComparison.OrdinalIgnoreCase))
                return; // 已导航至后台，视为登录成功
            // 若仍在登录页则说明是其他错误，继续正常流程
        }
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 60_000 });

        // 若导航到登录页后被 302 重定向到后台（服务端会话仍有效），则直接返回
        if (!page.Url.Contains("/User/Login", StringComparison.OrdinalIgnoreCase))
            return;

        // RSA 挑战偶发不匹配（页面异步取密钥与点击的竞态）时，重新加载登录页获取新挑战后重试
        const Int32 maxAttempts = 3;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (attempt > 0)
            {
                await page.GotoAsync(AppFixture.BaseUrl + "/Admin/User/Login", new PageGotoOptions { Timeout = 300_000 });
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 60_000 });

                // 上一次提交可能已登录成功，仅因重定向较慢而仍停留在登录页；
                // 重试导航会 302 到后台，此时不应再等待用户名输入框
                if (!page.Url.Contains("/User/Login", StringComparison.OrdinalIgnoreCase))
                    return;
            }

            // 首次请求可能触发应用初始化（文件存储事件总线/菜单权限扫描），慢速 CI 上可能阻塞数分钟，留足等待时间
            await page.WaitForSelectorAsync("#username", new PageWaitForSelectorOptions { Timeout = 300_000 });
            await page.FillAsync("#username", username);
            await page.FillAsync("#password", password);

            // 点击 #login-btn，由页面 JS 完成 RSA 加密并提交表单
            // 使用 RunAndWaitForResponseAsync 等待 POST 响应，避免 <a href="#"> 的 hash 导航被误识别为表单提交完成的竞态条件
            // RunAndWaitForNavigationAsync 会捕获 href="#" 触发的 hash 变化（而非真正的 POST 跳转），导致 session cookie 未设置即提前返回
            try
            {
                await page.RunAndWaitForResponseAsync(
                    async () => await page.ClickAsync("#login-btn"),
                    resp => resp.Url.Contains("/User/Login", StringComparison.OrdinalIgnoreCase)
                             && resp.Request.Method == "POST",
                    new PageRunAndWaitForResponseOptions { Timeout = 15_000 });
            }
            catch (PlaywrightException) when (!verifySuccess)
            {
                // 故意使用错误密码时，响应可能被重定向导航中断；统一由下方 URL 断言处理
            }
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // 检查是否已离开登录页
            if (!page.Url.Contains("/User/Login", StringComparison.OrdinalIgnoreCase))
                return;

            if (!verifySuccess)
                return;

            // 仍在登录页：可能是 POST 302 重定向与 WaitForLoadState 存在竞态（重定向尚未完成），
            // 再等 2s；若重定向完成则登录实际成功
            try
            {
                await page.WaitForURLAsync(
                    u => !u.Contains("/User/Login", StringComparison.OrdinalIgnoreCase),
                    new PageWaitForURLOptions { Timeout = 2_000 });
                return; // 重定向完成，登录实际成功
            }
            catch { }

            await page.WaitForTimeoutAsync(500);
        }

        // 验证登录成功；若仍在登录页则抛出异常，使调用方测试明确失败而非静默跳过
        try
        {
            var shot = Path.Combine(AppFixture.ScreenshotDir, $"login-fail-{DateTime.Now:yyyyMMdd-HHmmss}.png");
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = shot, FullPage = true });
        }
        catch { }

        throw new InvalidOperationException($"登录失败，仍停留在登录页。URL={page.Url}，用户名={username}");
    }

    /// <summary>使用 admin 账号登录</summary>
    /// <param name="page">Playwright 页面对象</param>
    public static async Task LoginAsAdminAsync(IPage page)
    {
        DatabaseHelper.EnsureAdminEnabled();
        try
        {
            await LoginAsync(page, AppFixture.AdminUser, AppFixture.AdminPass);
        }
        catch
        {
            // 前序用例可能改过 admin 密码；回到默认密码后重试一次
            DatabaseHelper.RestoreAdminPassword();
            await LoginAsync(page, AppFixture.AdminUser, AppFixture.AdminPass);
        }
    }

    /// <summary>访问注销地址并等待跳转</summary>
    /// <param name="page">Playwright 页面对象</param>
    public static async Task LogoutAsync(IPage page)
    {
        await page.GotoAsync(AppFixture.BaseUrl + "/Admin/User/Logout");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>清除当前页面所有 Cookie 并重新导航（模拟未登录状态）</summary>
    /// <param name="context">浏览器上下文</param>
    public static async Task ClearSessionAsync(IBrowserContext context)
    {
        await context.ClearCookiesAsync();
    }

    #endregion

    #region 页面断言辅助

    /// <summary>断言当前页面无 5xx 服务器错误（检查 URL 和页面 title）</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="testId">测试用例 Id，用于截图命名</param>
    public static async Task AssertNoServerErrorAsync(IPage page, String testId)
    {
        String title;
        try { title = await page.TitleAsync(); }
        catch { title = String.Empty; }
        var url = page.Url;

        var has5xx = title.Contains("500") || title.Contains("Error") ||
                     await page.IsVisibleAsync("text=An unhandled exception") ||
                     await page.IsVisibleAsync("text=Internal Server Error");

        if (has5xx)
        {
            await TakeScreenshotAsync(page, testId);
            throw new Exception(
                $"[{testId}] 页面出现服务器错误。当前URL: {url}, 页面标题: {title}");
        }
    }

    /// <summary>等待内容区可见（页面主体加载完成）</summary>
    /// <param name="page">Playwright 页面对象</param>
    public static async Task WaitForContentAreaAsync(IPage page)
    {
        // 魔方后台页面通用内容容器
        try
        {
            await page.WaitForSelectorAsync(".content, #content, main, .container-fluid",
                new PageWaitForSelectorOptions { Timeout = 10_000 });
        }
        catch
        {
            // 如果没有标准容器，等待 DOMContentLoaded 即可
            await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }
    }

    /// <summary>断言 URL 包含指定路径片段</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="expectedPath">期望包含的路径片段</param>
    /// <param name="testId">测试用例 Id</param>
    public static async Task AssertUrlContainsAsync(IPage page, String expectedPath, String testId)
    {
        var url = page.Url;
        if (!url.Contains(expectedPath, StringComparison.OrdinalIgnoreCase))
        {
            await TakeScreenshotAsync(page, testId);
            throw new Exception(
                $"[{testId}] URL 不含预期路径 '{expectedPath}'。当前URL: {url}, 页面标题: {await page.TitleAsync()}");
        }
    }

    /// <summary>断言页面可见指定文本，失败时截图</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="text">期望出现的文本</param>
    /// <param name="testId">测试用例 Id</param>
    public static async Task AssertTextVisibleAsync(IPage page, String text, String testId)
    {
        var isVisible = await page.IsVisibleAsync($"text={text}");
        if (!isVisible)
        {
            await TakeScreenshotAsync(page, testId);
            throw new Exception(
                $"[{testId}] 页面中未找到文本 '{text}'。当前URL: {page.Url}, 页面标题: {await page.TitleAsync()}");
        }
    }

    /// <summary>断言页面不可见指定文本（反向断言）</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="text">期望不出现的文本</param>
    /// <param name="testId">测试用例 Id</param>
    public static async Task AssertTextNotVisibleAsync(IPage page, String text, String testId)
    {
        var isVisible = await page.IsVisibleAsync($"text={text}");
        if (isVisible)
        {
            await TakeScreenshotAsync(page, testId);
            throw new Exception(
                $"[{testId}] 页面中出现了不应存在的文本 '{text}'。当前URL: {page.Url}");
        }
    }

    #endregion

    #region 截图辅助

    /// <summary>在失败时截图并保存到截图目录</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="testId">测试用例 Id，用于文件命名</param>
    public static async Task TakeScreenshotAsync(IPage page, String testId)
    {
        try
        {
            var fileName = $"{testId}-{DateTime.Now:yyyyMMddHHmmss}.png";
            var path = Path.Combine(AppFixture.ScreenshotDir, fileName);
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
        }
        catch
        {
            // 截图失败不影响测试异常抛出
        }
    }

    #endregion

    #region 导航辅助

    /// <summary>导航到指定路径并等待内容区</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="path">相对路径，如 /Admin/User</param>
    public static async Task GotoAndWaitAsync(IPage page, String path)
    {
        await page.GotoAsync(AppFixture.BaseUrl + path);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>点击导航标签并等待内容区刷新</summary>
    /// <param name="page">Playwright 页面对象</param>
    /// <param name="tabText">标签文字</param>
    public static async Task ClickNavTabAsync(IPage page, String tabText)
    {
        // 用户中心导航条：UI 重构后为 .profile-tabs，保留 .nav-pills 兼容旧皮肤
        await page.ClickAsync($".profile-links a:text-is('{tabText}'), .profile-tabs a:text-is('{tabText}'), .nav-pills a:text-is('{tabText}')");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    #endregion
}

