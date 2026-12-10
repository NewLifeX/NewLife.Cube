using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Xunit;

namespace E2EMvcTest.Fixtures;

/// <summary>全局 E2E 测试夹具，负责启动 CubeSSO 进程并初始化 Playwright</summary>
public sealed class AppFixture : IAsyncLifetime
{
    #region 属性

    /// <summary>本次运行目录，由环境变量 E2E_RUN_DIR 注入，脚本负责创建</summary>
    public static String RunDir { get; } =
        Environment.GetEnvironmentVariable("E2E_RUN_DIR")
        ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(
            AppContext.BaseDirectory, "..", "..", "Bin", "E2ETest",
            "Run-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));

    /// <summary>CubeSSO 发布目录，由环境变量 E2E_APP_DIR 注入（= RunDir\app）</summary>
    public static String AppDir { get; } =
        Environment.GetEnvironmentVariable("E2E_APP_DIR")
        ?? System.IO.Path.Combine(RunDir, "app");

    /// <summary>数据目录（SQLite 文件位于此处）</summary>
    /// <remarks>CubeSSO appsettings.json 使用 ..\\Data\\ 相对路径，DB 实际在 RunDir\Data 而非 AppDir\Data</remarks>
    public static String DataDir => System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDir, "..", "Data"));

    /// <summary>截图输出目录</summary>
    public static String ScreenshotDir => System.IO.Path.Combine(RunDir, "screenshots");

    /// <summary>基础 URL，默认 http://localhost:8080</summary>
    public static String BaseUrl { get; } =
        Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:8080";

    /// <summary>管理员用户名</summary>
    public static String AdminUser { get; } =
        Environment.GetEnvironmentVariable("E2E_ADMIN_USER") ?? "admin";

    /// <summary>管理员密码（CubeSSO 默认初始密码为 admin，见登录页提示"默认用户admin/admin"）</summary>
    public static String AdminPass { get; } =
        Environment.GetEnvironmentVariable("E2E_ADMIN_PASS") ?? "admin";

    /// <summary>OAuth 测试账号用户名</summary>
    public static String OAuthUser { get; } =
        Environment.GetEnvironmentVariable("E2E_OAUTH_USER") ?? "test";

    /// <summary>OAuth 测试账号密码</summary>
    public static String OAuthPass { get; } =
        Environment.GetEnvironmentVariable("E2E_OAUTH_PASS") ?? "test";

    private Process? _process;
    private System.IO.StreamWriter? _outWriter;
    private System.IO.StreamWriter? _errWriter;
    private IPlaywright? _playwright;

    /// <summary>Playwright 浏览器实例（Chromium）</summary>
    public IBrowser Browser { get; private set; } = null!;

    #endregion

    #region 生命周期

    /// <summary>初始化：确保输出目录存在，若进程未运行则启动 CubeSSO，等待端口就绪，初始化 Playwright</summary>
    public async Task InitializeAsync()
    {
        EnsureDirectories();

        // 端口上已有站点（可能是别的运行目录的 E2E 站点或外部手工启动的站点）时，它用的数据库与配置都不属于
        // 本次运行：改库/重启类用例会改到别的库，断言也会读到别的配置。直接结束它，确保本次运行独占该端口。
        // 本夹具自己启动的进程不会走到这里（进程已退出才会重新初始化）。
        if (_process is not { HasExited: false }) KillProcessOnPort(new Uri(BaseUrl).Port);

        _process = StartCubeSSO();
        await WaitForServerReadyAsync(TimeSpan.FromSeconds(30));

        // 预热登录页：首次请求会触发模型建表/菜单权限扫描，慢速 CI 上可能超过测试等待时间
        await WarmUpLoginPageAsync(TimeSpan.FromSeconds(180));

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = !String.Equals(
                Environment.GetEnvironmentVariable("E2E_HEADLESS"), "false",
                StringComparison.OrdinalIgnoreCase),
            // 内网/离线环境无法下载浏览器时，可指向本机已安装的 Chromium 可执行文件
            ExecutablePath = Environment.GetEnvironmentVariable("E2E_CHROMIUM_PATH"),
        });
    }

    /// <summary>清理：关闭浏览器，停止测试启动的 CubeSSO 进程</summary>
    public async Task DisposeAsync()
    {
        if (Browser != null) await Browser.DisposeAsync();
        _playwright?.Dispose();

        if (_process != null && !_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            _process.Dispose();
        }
    }

    #endregion

    #region 辅助

    private static void EnsureDirectories()
    {
        System.IO.Directory.CreateDirectory(RunDir);
        System.IO.Directory.CreateDirectory(AppDir);
        System.IO.Directory.CreateDirectory(DataDir);
        System.IO.Directory.CreateDirectory(ScreenshotDir);
    }

    private Process StartCubeSSO()
    {
        // 优先使用构建输出（Bin/SSO），复制到本次运行目录后启动：
        // appsettings.json 使用 ..\Data 相对路径，只有把工作目录定在 AppDir，数据库才会落到 RunDir\Data
        var repoRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", ".."));
        var buildDir = System.IO.Path.Combine(repoRoot, "Bin", "SSO");
        var dllPath = System.IO.Path.Combine(AppDir, "CubeSSO.dll");

        if (System.IO.File.Exists(System.IO.Path.Combine(buildDir, "CubeSSO.dll")))
        {
            CopyDirectory(buildDir, AppDir);
            RewriteConnectionStrings(System.IO.Path.Combine(AppDir, "appsettings.json"));
        }

        String procFile;
        String procArgs;
        String workDir;

        if (System.IO.File.Exists(dllPath))
        {
            procFile = "dotnet";
            procArgs = $"\"{dllPath}\"";
            workDir  = AppDir;
        }
        else
        {
            // 回退：从源码目录 dotnet run（直接调试时使用）
            var cubeSsoDir = System.IO.Path.Combine(repoRoot, "CubeSSO");
            procFile = "dotnet";
            procArgs = $"run --project \"{cubeSsoDir}\"";
            workDir  = AppDir;
        }

        var psi = new ProcessStartInfo(procFile, procArgs)
        {
            UseShellExecute        = false,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            WorkingDirectory       = workDir,
        };

        // 覆盖数据库路径指向本次运行目录
        psi.Environment["ConnectionStrings__Membership"] =
            $"Data Source={System.IO.Path.Combine(DataDir, "Membership.db")};provider=sqlite";
        psi.Environment["ConnectionStrings__Cube"] =
            $"Data Source={System.IO.Path.Combine(DataDir, "Cube.db")};provider=sqlite";
        psi.Environment["ConnectionStrings__Log"] =
            $"Data Source={System.IO.Path.Combine(DataDir, "Log.db")};provider=sqlite";
        psi.Environment["URLS"] = BaseUrl;

        var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };

        // 重启场景下复用同一日志文件名，用追加模式 + 共享读写避免文件占用
        var outLog = System.IO.Path.Combine(RunDir, "server-out.log");
        var errLog = System.IO.Path.Combine(RunDir, "server-err.log");
        var share = System.IO.FileShare.ReadWrite;
        var outWriter = new System.IO.StreamWriter(new System.IO.FileStream(outLog, System.IO.FileMode.Append, System.IO.FileAccess.Write, share)) { AutoFlush = true };
        var errWriter = new System.IO.StreamWriter(new System.IO.FileStream(errLog, System.IO.FileMode.Append, System.IO.FileAccess.Write, share)) { AutoFlush = true };
        _outWriter = outWriter;
        _errWriter = errWriter;

        // 必须异步消费 stdout/stderr，否则管道缓冲区写满后应用日志线程会阻塞
        proc.OutputDataReceived += (_, e) => { if (e.Data != null) outWriter.WriteLine(e.Data); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data != null) errWriter.WriteLine(e.Data); };

        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        return proc;
    }

    /// <summary>递归复制构建输出，跳过运行时数据目录</summary>
    private static void CopyDirectory(String source, String target)
    {
        System.IO.Directory.CreateDirectory(target);

        foreach (var file in System.IO.Directory.GetFiles(source))
        {
            System.IO.File.Copy(file, System.IO.Path.Combine(target, System.IO.Path.GetFileName(file)), true);
        }

        foreach (var dir in System.IO.Directory.GetDirectories(source))
        {
            var name = System.IO.Path.GetFileName(dir);
            // Data/Log/Uploads 等属于运行期数据；Config 会固化 UI 语言等宿主设置，复制过来会让 E2E 继承本地语言
            if (name.Equals("Data", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Log", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Config", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Uploads", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Avatars", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Backup", StringComparison.OrdinalIgnoreCase))
                continue;

            CopyDirectory(dir, System.IO.Path.Combine(target, name));
        }
    }

    /// <summary>把 appsettings.json 的连接字符串改写为本次运行目录的绝对路径</summary>
    private static void RewriteConnectionStrings(String file)
    {
        if (!System.IO.File.Exists(file)) return;

        var text = System.IO.File.ReadAllText(file);
        foreach (var name in new[] { "Membership", "Cube", "Log" })
        {
            var db = System.IO.Path.Combine(DataDir, name + ".db").Replace("\\", "\\\\");
            text = System.Text.RegularExpressions.Regex.Replace(
                text,
                $"(\"{name}\"\\s*:\\s*\")[^\"]*(\")",
                "$1Data Source=" + db + ";provider=sqlite$2");
        }
        System.IO.File.WriteAllText(file, text);
    }

    private static async Task WaitForServerReadyAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (await IsServerReadyAsync(TimeSpan.FromSeconds(2)))
                return;

            await Task.Delay(1000);
        }

        throw new TimeoutException(
            $"CubeSSO 未在 {timeout.TotalSeconds} 秒内就绪，请检查应用是否正常启动。BaseUrl={BaseUrl}");
    }

    /// <summary>预热登录页，等待服务端渲染出用户名输入框后再开始测试</summary>
    private static async Task WarmUpLoginPageAsync(TimeSpan timeout)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        var url = BaseUrl + "/Admin/User/Login";
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var html = await client.GetStringAsync(url);
                if (html.Contains("id=\"username\"", StringComparison.OrdinalIgnoreCase)) return;
            }
            catch
            {
                // 应用尚未完成初始化或暂时不可用，继续重试
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException(
            $"登录页未在 {timeout.TotalSeconds} 秒内完成预热，请检查应用是否正常启动。Url={url}");
    }

    private static async Task<Boolean> IsServerReadyAsync(TimeSpan timeout)
    {
        try
        {
            using var client = new HttpClient { Timeout = timeout == TimeSpan.Zero ? TimeSpan.FromMilliseconds(500) : timeout };
            var response = await client.GetAsync(BaseUrl);
            return (Int32)response.StatusCode < 500;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>停止被测应用。改动站点配置文件前必须先停，避免运行中的进程按旧缓存写回文件</summary>
    public async Task StopServerAsync()
    {
        if (_process != null && !_process.HasExited)
        {
            try { _process.Kill(entireProcessTree: true); } catch { }
            try { _process.WaitForExit(5000); } catch { }
            _process.Dispose();
            _process = null;
        }

        try { _outWriter?.Dispose(); } catch { }
        try { _errWriter?.Dispose(); } catch { }
        _outWriter = null;
        _errWriter = null;

        KillProcessOnPort(new Uri(BaseUrl).Port);
        await WaitForPortFreeAsync(new Uri(BaseUrl).Port, TimeSpan.FromSeconds(20));
    }

    /// <summary>重启被测应用，使数据库中的皮肤/主题等配置生效</summary>
    public async Task RestartServerAsync()
    {
        if (_process != null && !_process.HasExited)
        {
            try { _process.Kill(entireProcessTree: true); } catch { }
            try { _process.WaitForExit(5000); } catch { }
            _process.Dispose();
            _process = null;
        }

        // 释放日志写入器，否则再次启动时无法以写方式打开同一文件
        try { _outWriter?.Dispose(); } catch { }
        try { _errWriter?.Dispose(); } catch { }
        _outWriter = null;
        _errWriter = null;

        // 进程可能由上一次运行或外部脚本启动，按端口兜底清理。
        // 仅当确实有进程被清理时才等端口空闲：旧进程退出后端口可能短暂仍可连接，直接启动会把「旧站点的响应」
        // 误判为就绪，随后改的库配置（皮肤/租户开关）不生效；而没有旧进程时（首次重启同一个进程已正常退出），
        // 端口早已释放，不必空等。
        var killed = KillProcessOnPort(new Uri(BaseUrl).Port);
        if (killed)
        {
            // 旧进程退出后端口可能短暂仍可连接，而新进程要等端口释放才真正开始监听；
            // 直接启动会把「旧站点的响应」误判为就绪，随后改的库配置（皮肤/租户开关）不生效
            await WaitForPortFreeAsync(new Uri(BaseUrl).Port, TimeSpan.FromSeconds(20));
        }

        _process = StartCubeSSO();

        // 必须等到「新进程自己」发布的监听日志，才能认为它真的起来了。
        // 仅按端口探测不够：重启期间端口可能仍由旧连接应答，用例会读到重启前的配置
        // （实测表现为租户开关改库后不生效）。
        _listeningOffset = System.IO.File.Exists(ListenLogPath) ? new System.IO.FileInfo(ListenLogPath).Length : 0;
        await WaitForServerListeningAsync(TimeSpan.FromSeconds(60));
        await WaitForServerReadyAsync(TimeSpan.FromSeconds(60));
        await WarmUpLoginPageAsync(TimeSpan.FromSeconds(180));
    }

    /// <summary>启动日志文件路径</summary>
    private static String ListenLogPath => System.IO.Path.Combine(RunDir, "server-out.log");

    /// <summary>本轮启动前日志文件的长度，用于只匹配新进程输出的监听日志</summary>
    private static Int64 _listeningOffset;

    /// <summary>等待本次启动的进程输出 "Now listening on" 日志</summary>
    /// <param name="timeout">最长等待时间</param>
    /// <returns>异步任务</returns>
    private static async Task WaitForServerListeningAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (System.IO.File.Exists(ListenLogPath))
                {
                    using var stream = new System.IO.FileStream(ListenLogPath, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
                    if (stream.Length > _listeningOffset)
                    {
                        stream.Seek(_listeningOffset, System.IO.SeekOrigin.Begin);
                        using var reader = new System.IO.StreamReader(stream);
                        if ((await reader.ReadToEndAsync()).Contains("Now listening on", StringComparison.OrdinalIgnoreCase)) return;
                    }
                }
            }
            catch
            {
                // 日志暂不可读时继续等待
            }

            await Task.Delay(500);
        }
    }

    /// <summary>等待端口不再有服务响应（最多等待指定时间，超时后继续，由就绪探测兜底）</summary>
    /// <param name="port">端口号</param>
    /// <param name="timeout">最长等待时间</param>
    /// <returns>异步任务</returns>
    private static async Task WaitForPortFreeAsync(Int32 port, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (!await IsServerReadyAsync(TimeSpan.FromMilliseconds(500))) return;

            await Task.Delay(500);
        }
    }

    /// <summary>强制结束监听指定端口的进程（用于重启前清理残留）</summary>
    /// <param name="port">端口号</param>
    /// <returns>至少结束了一个进程时返回 true</returns>
    private static Boolean KillProcessOnPort(Int32 port)
    {
        var killed = false;
        try
        {
            var psi = new ProcessStartInfo("netstat", "-ano")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var proc = Process.Start(psi);
            if (proc == null) return false;

            var output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit(5000);

            var pids = new HashSet<Int32>();
            foreach (var line in output.Split('\n'))
            {
                if (!line.Contains("LISTENING", StringComparison.OrdinalIgnoreCase)) continue;
                var parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 5) continue;
                if (parts[1] != "0.0.0.0:" + port && parts[1] != "[::]:" + port && !parts[1].EndsWith(":" + port)) continue;

                if (Int32.TryParse(parts[^1], out var pid) && pid > 0) pids.Add(pid);
            }

            foreach (var pid in pids)
            {
                if (pid == Environment.ProcessId) continue;
                try
                {
                    using var target = Process.GetProcessById(pid);
                    target.Kill(entireProcessTree: true);
                    target.WaitForExit(5000);
                    killed = true;
                }
                catch { }
            }
        }
        catch { }

        // 等待端口释放
        System.Threading.Thread.Sleep(1500);

        return killed;
    }

    #endregion

    #region 浏览器上下文

    /// <summary>创建浏览器上下文。默认使用简体中文，用例中的界面文案断言不随 CI 机器语言漂移</summary>
    /// <param name="options">上下文选项；调用方显式指定的语言优先</param>
    /// <returns>浏览器上下文</returns>
    public Task<IBrowserContext> NewContextAsync(BrowserNewContextOptions? options = null)
    {
        options ??= new BrowserNewContextOptions();
        options.Locale ??= "zh-CN";

        return Browser.NewContextAsync(options);
    }

    #endregion
}
