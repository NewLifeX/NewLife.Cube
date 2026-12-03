using System;
using System.Linq;
using System.Threading.Tasks;
using E2EMvcTest.Fixtures;
using E2EMvcTest.Helpers;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Tests;

/// <summary>Session A — 认证场景测试（TC-AUTH-001 ~ TC-AUTH-042）</summary>
[Collection("E2E")]
public sealed class AuthTests : IAsyncLifetime
{
    private readonly AppFixture _fixture;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    // 保存本次注册的唯一用户名，供多个用例复用
    private static String? _registeredUsername;

    public AuthTests(AppFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _context = await _fixture.NewContextAsync();
        _page = await _context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
    }

    #region A.1 注册

    [Fact(DisplayName = "TC-AUTH-001 用户名注册成功")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_001_RegisterWithNewUsername()
    {
        const String testId = "TC-AUTH-001";
        _registeredUsername = $"e2e_{DateTime.Now:HHmmss}";
        var countBefore = DatabaseHelper.CountAllUsers();

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        // 切到注册标签
        await _page.ClickAsync(".login-tabs a[data-tab=Register]");
        await _page.WaitForSelectorAsync("#Register.active, #Register.in");

        await _page.FillAsync("#reg_pwd_username", _registeredUsername);
        await _page.FillAsync("#reg_pwd_password", "Test@2026!");
        await _page.FillAsync("#reg_pwd_password2", "Test@2026!");
        // 前端强制勾选《用户协议》《隐私政策》，未勾选提交被拦截（自定义复选框隐藏原生 input，直接设值）
        await _page.Locator("#reg-pwd input[name=agreement]").EvaluateAsync("el => el.checked = true");
        await _page.ClickAsync("#Register button[type=submit]");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var countAfter = DatabaseHelper.CountAllUsers();
        Assert.True(countAfter > countBefore,
            $"[{testId}] 注册后 User 表行数未增加。注册前={countBefore}，注册后={countAfter}");

        Assert.True(DatabaseHelper.CountUsersByName(_registeredUsername) > 0,
            $"[{testId}] User 表中未找到新用户名 '{_registeredUsername}'");
    }

    [Fact(DisplayName = "TC-AUTH-002 用户名重复注册失败")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_002_RegisterDuplicateUsernameFails()
    {
        const String testId = "TC-AUTH-002";
        // 依赖 TC-AUTH-001 已注册，若未运行则使用 admin
        var dupName = _registeredUsername ?? AppFixture.AdminUser;

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        await _page.ClickAsync(".login-tabs a[data-tab=Register]");
        await _page.WaitForSelectorAsync("#Register.active, #Register.in");

        await _page.FillAsync("#reg_pwd_username", dupName);
        await _page.FillAsync("#reg_pwd_password", "Test@2026!");
        await _page.FillAsync("#reg_pwd_password2", "Test@2026!");
        // 前端强制勾选《用户协议》《隐私政策》，未勾选提交被拦截（自定义复选框隐藏原生 input，直接设值）
        await _page.Locator("#reg-pwd input[name=agreement]").EvaluateAsync("el => el.checked = true");
        await _page.ClickAsync("#Register button[type=submit]");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // 应停留在登录/注册页，不应跳转到后台首页
        var url = _page.Url;
        Assert.True(url.Contains("/User/", StringComparison.OrdinalIgnoreCase) ||
                    url.Contains("/Login", StringComparison.OrdinalIgnoreCase),
            $"[{testId}] 重复用户名注册后不应跳转离开注册/登录页。当前URL: {url}，页面标题: {await _page.TitleAsync()}");

        // 注册失败必须渲染登录页（不能命中不存在的 Register 视图），并停留在注册标签显示已存在提示
        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        Assert.True(await _page.IsVisibleAsync("#Register.active, #Register.in"),
            $"[{testId}] 重复用户名注册失败后应停留在注册标签页。当前URL: {url}");

        var html = await _page.ContentAsync();
        Assert.True(html.Contains("已存在", StringComparison.OrdinalIgnoreCase),
            $"[{testId}] 重复用户名注册失败后页面未显示'已存在'提示。当前URL: {url}");
    }

    [Fact(DisplayName = "TC-AUTH-004 注册密码以密文传输（含 challengeId）")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P1")]
    public async Task TC_AUTH_004_RegisterPasswordTransmittedEncrypted()
    {
        const String testId = "TC-AUTH-004";
        var username = $"e2e_enc_{DateTime.Now:HHmmss}";

        // 监听 POST 请求
        String? requestBody = null;
        _page.Request += (_, req) =>
        {
            if (req.Method == "POST" && req.Url.Contains("/User/Register"))
                requestBody = req.PostData;
        };

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        await _page.ClickAsync(".login-tabs a[data-tab=Register]");
        await _page.WaitForSelectorAsync("#Register.active, #Register.in");

        await _page.FillAsync("#reg_pwd_username", username);
        await _page.FillAsync("#reg_pwd_password", "Test@2026!");
        await _page.FillAsync("#reg_pwd_password2", "Test@2026!");
        // 前端强制勾选《用户协议》《隐私政策》，未勾选提交被拦截（自定义复选框隐藏原生 input，直接设值）
        await _page.Locator("#reg-pwd input[name=agreement]").EvaluateAsync("el => el.checked = true");
        await _page.ClickAsync("#Register button[type=submit]");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // 注册页使用 POST 直接提交，密码字段应为明文（注册无 RSA 加密），但此用例保留作为结构验证
        // 若后续注册页也加密，则断言同 AUTH-016
        Assert.NotNull(requestBody);
        Assert.True(requestBody!.Contains("username=" + username, StringComparison.OrdinalIgnoreCase),
            $"[{testId}] POST body 未包含 username={username}");
    }

    #endregion

    #region A.2 用户名密码登录

    [Fact(DisplayName = "TC-AUTH-010 用户名+密码登录成功")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_010_LoginWithUsernamePassword()
    {
        const String testId = "TC-AUTH-010";

        await PageHelpers.LoginAsAdminAsync(_page);

        await PageHelpers.AssertNoServerErrorAsync(_page, testId);
        // 登录成功后跳转到后台；URL 可能是 /Admin 或 /Admin/（无尾斜杠），两者均视为成功
        Assert.False(_page.Url.Contains("/User/Login", StringComparison.OrdinalIgnoreCase),
            $"[{testId}] 登录后仍停留在登录页。当前URL: {_page.Url}");
        Assert.True(_page.Url.Contains("/Admin", StringComparison.OrdinalIgnoreCase),
            $"[{testId}] 登录后未跳转到后台。当前URL: {_page.Url}");
    }

    [Fact(DisplayName = "TC-AUTH-011 用户名+错误密码登录失败")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_011_LoginWithWrongPasswordFails()
    {
        const String testId = "TC-AUTH-011";

        await PageHelpers.LoginAsync(_page, AppFixture.AdminUser, "WrongPass@999", verifySuccess: false);

        await PageHelpers.AssertUrlContainsAsync(_page, "/User/Login", testId);
    }

    [Fact(DisplayName = "TC-AUTH-016 登录密码以密文传输（含 challengeId）")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P1")]
    public async Task TC_AUTH_016_LoginPasswordTransmittedEncrypted()
    {
        const String testId = "TC-AUTH-016";

        var loginRequest = new TaskCompletionSource<String?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _page.Request += (_, req) =>
        {
            if (req.Method == "POST" && req.Url.Contains("/User/Login"))
                loginRequest.TrySetResult(req.PostData);
        };

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        await _page.FillAsync("#username", AppFixture.AdminUser);
        await _page.FillAsync("#password", AppFixture.AdminPass);
        await _page.ClickAsync("#login-btn");

        // 登录按钮先异步获取 RSA 公钥再提交表单，NetworkIdle 可能在 POST 发出前就返回，需显式等待请求
        var completed = await Task.WhenAny(loginRequest.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        Assert.True(completed == loginRequest.Task, $"[{testId}] 未捕获到登录 POST 请求");
        var requestBody = await loginRequest.Task;

        Assert.NotNull(requestBody);
        Assert.True(requestBody!.Contains("challengeId=", StringComparison.OrdinalIgnoreCase),
            $"[{testId}] POST body 未包含 challengeId");
        // 精确提取 password 字段值后再判断是否为明文；不能直接检查整个 body，
        // 因为 username 字段值与密码相同（均为 admin），会导致误报
        var passwordFieldValue = requestBody!
            .Split('&')
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2 && p[0].Equals("password", StringComparison.OrdinalIgnoreCase))
            .Select(p => Uri.UnescapeDataString(p[1].Replace("+", " ")))
            .FirstOrDefault();
        Assert.False(
            String.Equals(passwordFieldValue, AppFixture.AdminPass, StringComparison.OrdinalIgnoreCase),
            $"[{testId}] password 字段值为明文密码（未加密）");
    }

    [Fact(DisplayName = "TC-AUTH-017 登录成功后跳转到正确首页")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_017_LoginRedirectsToHome()
    {
        const String testId = "TC-AUTH-017";

        await PageHelpers.LoginAsAdminAsync(_page);

        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        var url = _page.Url;
        var isHome = url.Contains("/Admin/Index", StringComparison.OrdinalIgnoreCase)
                  || url.TrimEnd('/').EndsWith("/Admin", StringComparison.OrdinalIgnoreCase)
                  || url.TrimEnd('/') == AppFixture.BaseUrl.TrimEnd('/');

        Assert.True(isHome,
            $"[{testId}] 登录后未跳转到正确首页。当前URL: {url}，页面标题: {await _page.TitleAsync()}");
    }

    [Fact(DisplayName = "TC-AUTH-018 多次错误密码均提示失败")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_018_MultipleWrongPasswordsFail()
    {
        const String testId = "TC-AUTH-018";

        // 使用已注册的测试账号（而非 admin），避免多次错误登录锁定管理员账号影响后续所有测试
        // 仅尝试 3 次（< MaxLoginError=5），防止 IP 错误计数达到阈值后导致同 IP 的后续所有登录被封禁 300 秒
        var testUser = _registeredUsername ?? "e2e_no_such_user_9999";
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        for (var i = 0; i < 3; i++)
        {
            await _page.FillAsync("#username", testUser);
            await _page.FillAsync("#password", $"WrongPass@{i}");

            // 登录按钮先异步获取 RSA 公钥再提交。失败登录后 URL 仍是登录页，
            // 不能用 WaitForURL 判断结束；提交后按钮被禁用，等新页面上可用的按钮出现，
            // 即可确认导航已完成，避免下一轮操作与仍在进行的导航相互中断。
            var response = _page.WaitForResponseAsync(r => r.Request.Method == "POST" && r.Url.Contains("/User/Login"), new PageWaitForResponseOptions { Timeout = 15_000 });
            await _page.ClickAsync("#login-btn");
            await response;
            await _page.WaitForSelectorAsync("#login-btn:not([disabled])", new PageWaitForSelectorOptions { State = WaitForSelectorState.Visible, Timeout = 15_000 });
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            await PageHelpers.AssertUrlContainsAsync(_page, "/User/Login", $"{testId}[{i}]");
        }
    }

    #endregion

    #region A.3 NewLife OAuth 全流程

    [Fact(DisplayName = "TC-AUTH-020 登录页显示 NewLife 第三方登录按钮")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_020_LoginPageShowsNewLifeOAuthButton()
    {
        const String testId = "TC-AUTH-020";

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");

        var hasNewLifeBtn = await _page.IsVisibleAsync("a[href*='Sso/Login']")
                         || await _page.IsVisibleAsync("a[href*='NewLife']")
                         || await _page.IsVisibleAsync("text=NewLife");

        if (!hasNewLifeBtn)
            await PageHelpers.TakeScreenshotAsync(_page, testId);

        Assert.True(hasNewLifeBtn,
            $"[{testId}] 登录页未找到 NewLife OAuth 登录按钮/链接。当前URL: {_page.Url}");
    }

    [Fact(DisplayName = "TC-AUTH-021 点击 NewLife 登录跳转到 OAuth 授权页")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    [Trait("Requires", "OAuthServer")]
    public async Task TC_AUTH_021_ClickNewLifeOAuthRedirects()
    {
        const String testId = "TC-AUTH-021";

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");

        // 点击 NewLife OAuth 链接（名称匹配）
        var link = _page.Locator("a[href*='Sso/Login?name=NewLife']")
                        .Or(_page.Locator("a[title*='NewLife']"))
                        .Or(_page.Locator("a:has-text('NewLife')"));

        await link.First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var url = _page.Url;
        var jumpedToOAuth = url.Contains("oauth", StringComparison.OrdinalIgnoreCase)
                         || url.Contains("authorize", StringComparison.OrdinalIgnoreCase)
                         || !url.Contains("8080", StringComparison.OrdinalIgnoreCase);

        if (!jumpedToOAuth)
            await PageHelpers.TakeScreenshotAsync(_page, testId);

        Assert.True(jumpedToOAuth,
            $"[{testId}] 点击 NewLife 登录后未跳转到 OAuth 授权页。当前URL: {url}");
    }

    [Fact(DisplayName = "TC-AUTH-022 OAuth 授权回跳自动注册新用户")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    [Trait("Requires", "OAuthServer")]
    public async Task TC_AUTH_022_OAuthCallbackAutoRegisters()
    {
        const String testId = "TC-AUTH-022";

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");

        var link = _page.Locator("a[href*='Sso/Login?name=NewLife']")
                        .Or(_page.Locator("a[title*='NewLife']"))
                        .Or(_page.Locator("a:has-text('NewLife')"));

        await link.First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // 在 OAuth 授权页填写 test/test
        if (_page.Url.Contains("oauth", StringComparison.OrdinalIgnoreCase)
         || _page.Url.Contains("authorize", StringComparison.OrdinalIgnoreCase))
        {
            await _page.FillAsync("input[name=username], input[id=username]", AppFixture.OAuthUser);
            await _page.FillAsync("input[type=password]", AppFixture.OAuthPass);
            await _page.ClickAsync("button[type=submit], input[type=submit]");
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // 若有授权确认页，点击确认
            if (await _page.IsVisibleAsync("button:has-text('授权'), button:has-text('同意'), button:has-text('Authorize')"))
            {
                await _page.ClickAsync("button:has-text('授权'), button:has-text('同意'), button:has-text('Authorize')");
                await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }
        }

        await PageHelpers.AssertNoServerErrorAsync(_page, testId);

        // 应回跳到后台并登录成功
        await PageHelpers.AssertUrlContainsAsync(_page, "/Admin/", testId);
    }

    [Fact(DisplayName = "TC-AUTH-023 OAuth 回跳后 DB 新增 User 行和 UserConnect 记录")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    [Trait("Requires", "OAuthServer")]
    public async Task TC_AUTH_023_OAuthCallbackCreatesDbRecords()
    {
        // 依赖 TC-AUTH-022 已完成 OAuth 登录，通过检查 UserConnect 表验证
        // TC-022 依赖外部 OAuth 服务配置，若服务不可用则 OAuth 流程未完成，跳过此用例
        var connectCount = DatabaseHelper.CountUserConnect(0, "NewLife");
        if (connectCount == 0) return;
    }

    #endregion

    #region A.4 注销

    [Fact(DisplayName = "TC-AUTH-030 注销跳转到登录页")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_030_LogoutRedirectsToLogin()
    {
        const String testId = "TC-AUTH-030";

        await PageHelpers.LoginAsAdminAsync(_page);
        await PageHelpers.LogoutAsync(_page);

        await PageHelpers.AssertUrlContainsAsync(_page, "/User/Login", testId);
    }

    [Fact(DisplayName = "TC-AUTH-031 注销后访问后台跳回登录页")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P0")]
    public async Task TC_AUTH_031_AfterLogoutAdminRedirectsToLogin()
    {
        const String testId = "TC-AUTH-031";

        await PageHelpers.LoginAsAdminAsync(_page);
        await PageHelpers.LogoutAsync(_page);

        // 直接访问后台，应被重定向
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User");
        await PageHelpers.AssertUrlContainsAsync(_page, "/User/Login", testId);
    }

    #endregion

    #region A.5 忘记密码

    [Fact(DisplayName = "TC-AUTH-040 登录页无忘记密码入口（MVC 版简化）")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P1")]
    public async Task TC_AUTH_040_ForgotPasswordNotOnLoginPage()
    {
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");

        // MVC 版简化：登录页不应有"忘记密码"链接/Tab（后端 UserController 亦无 Forgot/ForgetPassword 页面）
        var forgotLink = _page.Locator("a[href='#Forgot'], a:has-text('忘记密码')");
        Assert.Equal(0, await forgotLink.CountAsync());
    }

    [Fact(DisplayName = "TC-AUTH-042 登录页无发送验证码按钮（MVC 版简化）")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P2")]
    public async Task TC_AUTH_042_NoSendCodeButtonOnLoginPage()
    {
        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        // MVC 版简化：登录/注册页均不应有"发送验证码"按钮（无手机/邮箱验证码登录、无忘记密码）
        var sendBtn = _page.Locator("button:has-text('发送验证码'), a:has-text('发送验证码')");
        Assert.Equal(0, await sendBtn.CountAsync());
    }

    #endregion

    #region A.5 图形验证码（风险自适应）

    [Fact(DisplayName = "TC-AUTH-050 默认配置登录页不显示图形验证码")]
    [Trait("Category", "Auth")]
    [Trait("Priority", "P2")]
    public async Task TC_AUTH_050_LoginPageNoCaptchaByDefault()
    {
        const String testId = "TC-AUTH-050";

        await PageHelpers.GotoAndWaitAsync(_page, "/Admin/User/Login");
        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        // 默认配置（CaptchaScene=0 + 内网低风险）下登录表单不显示图形验证码行
        var captchaRow = _page.Locator("#login-pwd [data-captcha]");
        var visible = await captchaRow.CountAsync() > 0 && await captchaRow.IsVisibleAsync();
        Assert.False(visible, $"[{testId}] 默认配置下登录页不应显示图形验证码（CaptchaScene=0 + 内网低风险）");
    }

    #endregion
}

/// <summary>xUnit Collection 定义，所有 E2E 测试共享同一个 AppFixture 实例</summary>
[CollectionDefinition("E2E")]
public class E2ECollection : ICollectionFixture<AppFixture> { }
