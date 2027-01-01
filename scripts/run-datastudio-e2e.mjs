#!/usr/bin/env node
/**
 * 数据工坊 Playwright E2E 一键运行。
 *
 * 做法：
 * 1. 复制 Bin/UserCenter 到临时目录（排除数据、日志、配置等运行期目录）；
 * 2. 用本次运行专用的空 SQLite 库启动独立 UserCenter（随机端口）；
 * 3. 通过 Playwright 启动 Vite 并运行 e2e/datastudio*.spec.ts；
 * 4. 退出时停止临时 UserCenter，保留运行目录与日志便于排查。
 *
 * 依赖：已构建 UserCenter（dotnet build UserCenter/UserCenter.csproj），Node 24，pnpm。
 */
import fs from 'node:fs';
import net from 'node:net';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const buildDir = path.join(root, 'Bin', 'UserCenter');
const webDir = path.join(root, 'NewLife.Cube.Vue', 'web');
const stamp = new Date().toISOString().replace(/[-:T.Z]/g, '').slice(0, 14);
const runDir = path.join(root, '.tmp', 'datastudio-e2e', stamp);
const appDir = path.join(runDir, 'app');
const dataDir = path.join(runDir, 'Data');
const logFile = path.join(runDir, 'server.log');

const buildExeName = process.platform === 'win32' ? 'UserCenter.exe' : 'UserCenter.dll';
const buildExe = path.join(buildDir, buildExeName);
if (!fs.existsSync(buildExe)) {
  console.error(`未找到 ${buildExe}。请先停止占用输出的站点并执行 dotnet build UserCenter/UserCenter.csproj`);
  process.exit(1);
}

const skipDirs = new Set(['Data', 'Log', 'Config', 'Uploads', 'Avatars', 'Backup', 'E2E-SqlLog', 'Areas', 'contracts']);
fs.mkdirSync(appDir, { recursive: true });
fs.mkdirSync(dataDir, { recursive: true });
copyDir(buildDir, appDir, true);

// appsettings.json 使用 ../Data 相对路径；改成本次运行的绝对路径，数据库才真正隔离
const configFile = path.join(appDir, 'appsettings.json');
const configText = fs.readFileSync(configFile, 'utf8').replaceAll('Data Source=../Data/', `Data Source=${dataDir.replaceAll('\\', '/')}/`);
fs.writeFileSync(configFile, configText, 'utf8');

const port = process.env.SP_E2E_PORT ? Number(process.env.SP_E2E_PORT) : await freePort();
const baseUrl = `http://localhost:${port}`;
const logFd = fs.openSync(logFile, 'a');
// 必须运行复制目录里的可执行文件：ASP.NET 以可执行文件所在目录为 ContentRoot，用构建目录的 exe 会读到主站配置与主库
const exe = path.join(appDir, buildExeName);
const child = spawn(
  process.platform === 'win32' ? exe : 'dotnet',
  process.platform === 'win32' ? [] : [exe],
  {
    cwd: appDir,
    env: {
      ...process.env,
      ASPNETCORE_URLS: baseUrl,
      ASPNETCORE_ENVIRONMENT: 'Development',
    },
    stdio: ['ignore', logFd, logFd],
    windowsHide: true,
  },
);

let stopped = false;
function stopServer() {
  if (stopped) return;
  stopped = true;
  try {
    if (process.platform === 'win32' && child.pid) {
      spawn('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore', windowsHide: true });
    } else {
      child.kill('SIGTERM');
    }
  } catch {
    // 忽略已退出场景
  }
}
process.on('exit', stopServer);
process.on('SIGINT', () => {
  stopServer();
  process.exit(130);
});

try {
  await waitReady(baseUrl, child);
  console.log(`[datastudio-e2e] 独立后端已启动：${baseUrl}（数据目录 ${dataDir}）`);
  console.log('[datastudio-e2e] 正在运行 Playwright…');

  const pnpm = process.platform === 'win32' ? 'pnpm.cmd' : 'pnpm';
  const code = await new Promise((resolve) => {
    const runner = spawn(
      pnpm,
      [
        'exec',
        'playwright',
        'test',
        'e2e/datastudio.*\\.spec\\.ts',
        '--timeout=180000',
        '--global-timeout=180000',
        '--project=setup',
        '--project=chromium',
      ],
      {
        cwd: webDir,
        env: {
          ...process.env,
          PLAYWRIGHT_BASE_URL: 'http://localhost:5187',
          PLAYWRIGHT_API_URL: baseUrl,
        },
        stdio: 'inherit',
        shell: process.platform === 'win32',
      },
    );
    runner.on('exit', (exitCode) => resolve(exitCode ?? 1));
  });

  console.log(`[datastudio-e2e] Playwright 退出码 ${code}；后端日志：${logFile}`);
  stopServer();
  process.exit(code);
} catch (err) {
  console.error(`[datastudio-e2e] 启动失败：${err.message}`);
  console.error(`请查看后端日志：${logFile}`);
  stopServer();
  process.exit(1);
}

function copyDir(src, dest, topLevel = false) {
  fs.mkdirSync(dest, { recursive: true });
  for (const entry of fs.readdirSync(src, { withFileTypes: true })) {
    if (topLevel && entry.isDirectory() && skipDirs.has(entry.name)) continue;
    const from = path.join(src, entry.name);
    const to = path.join(dest, entry.name);
    if (entry.isDirectory()) copyDir(from, to);
    else if (entry.isFile()) fs.copyFileSync(from, to);
  }
}

function freePort() {
  return new Promise((resolve, reject) => {
    const server = net.createServer();
    server.once('error', reject);
    server.listen(0, '127.0.0.1', () => {
      const address = server.address();
      const value = typeof address === 'object' && address ? address.port : 0;
      server.close(() => resolve(value));
    });
  });
}

async function waitReady(url, proc) {
  const deadline = Date.now() + 60_000;
  let exited = false;
  proc.once('exit', () => {
    exited = true;
  });
  while (Date.now() < deadline) {
    if (exited) throw new Error('UserCenter 提前退出');
    try {
      const res = await fetch(`${url}/Admin/Login`, { redirect: 'manual' });
      if (res.status > 0 && res.status < 500) return;
    } catch {
      // 尚未监听
    }
    await new Promise((resolve) => setTimeout(resolve, 500));
  }
  throw new Error('等待 UserCenter 启动超时（60 秒）');
}
