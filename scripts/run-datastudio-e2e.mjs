#!/usr/bin/env node
/**
 * 数据工坊 Playwright E2E 一键运行。
 *
 * 做法：
 * 1. 复制 Bin/UserCenter 到临时目录（排除数据、日志、配置等运行期目录）；
 * 2. 用本次运行专用的空 SQLite 库启动独立 UserCenter（随机端口）；
 * 3. 要求 5187 空闲，由 Playwright 的 webServer 启动 Vite（注入本次临时后端地址）并运行 e2e/datastudio.*\.spec\.ts；
 * 4. 退出时停止并确认临时 UserCenter 已结束，保留运行目录与日志便于排查。
 *
 * 依赖：已构建 UserCenter（dotnet build UserCenter/UserCenter.csproj），Node 24，pnpm。
 */
import fs from 'node:fs';
import net from 'node:net';
import path from 'node:path';
import { spawn, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const buildDir = path.join(root, 'Bin', 'UserCenter');
const webDir = path.join(root, 'NewLife.Cube.Vue', 'web');
const stamp = new Date().toISOString().replace(/[-:T.Z]/g, '').slice(0, 14);
const runDir = path.join(root, '.tmp', 'datastudio-e2e', stamp);
const appDir = path.join(runDir, 'app');
const dataDir = path.join(runDir, 'Data');
const logFile = path.join(runDir, 'server.log');
const webPort = 5187;
const webUrl = `http://localhost:${webPort}`;

const buildExeName = process.platform === 'win32' ? 'UserCenter.exe' : 'UserCenter.dll';
const buildExe = path.join(buildDir, buildExeName);
if (!fs.existsSync(buildExe)) {
  console.error(`未找到 ${buildExe}。请先停止占用输出的站点并执行 dotnet build UserCenter/UserCenter.csproj`);
  process.exit(1);
}

// Playwright webServer 在 5187 已被占用时会复用旧 Vite，其 VITE_API_URL 指向的是旧后端（例如 7199），
// 导致 UI 请求与本次隔离后端不一致。因此必须先确认 5187 空闲，不能静默复用。
if (await isWebPortOccupied(webPort)) {
  console.error(
    `[datastudio-e2e] 端口 ${webPort} 已被占用（可能是正在运行的 Vite）。本脚本需要自行启动 Vite 并把 VITE_API_URL 指向本次临时后端，请先停止占用 ${webPort} 的服务后重试。`,
  );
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

let serverExited = false;
let killRequested = false;
child.once('exit', () => {
  serverExited = true;
});
function killServerTreeSync() {
  if (killRequested || serverExited) return;
  killRequested = true;
  try {
    if (process.platform === 'win32' && child.pid) {
      spawnSync('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore', windowsHide: true });
    } else {
      child.kill('SIGTERM');
    }
  } catch {
    // 忽略已退出场景
  }
}
process.on('exit', killServerTreeSync);
process.on('SIGINT', () => {
  void (async () => {
    await stopServerAndVerify();
    process.exit(130);
  })();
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
          PLAYWRIGHT_BASE_URL: webUrl,
          PLAYWRIGHT_API_URL: baseUrl,
        },
        stdio: 'inherit',
        shell: process.platform === 'win32',
      },
    );
    runner.on('exit', (exitCode) => resolve(exitCode ?? 1));
  });

  console.log(`[datastudio-e2e] Playwright 退出码 ${code}；后端日志：${logFile}`);
  const stopped = await stopServerAndVerify();
  console.log(`[datastudio-e2e] 临时后端 ${baseUrl} ${stopped ? '已确认停止' : `未能确认停止（pid ${child.pid}），请手动检查`}`);
  // Playwright webServer 应在运行结束后回收 Vite；运行前已确认 5187 空闲，这里再确认一次
  let webFreed = false;
  for (let i = 0; i < 25; i++) {
    if (!(await isWebPortOccupied(webPort))) {
      webFreed = true;
      break;
    }
    await sleep(200);
  }
  if (!webFreed) {
    console.warn(`[datastudio-e2e] 警告：端口 ${webPort} 仍被占用，可能存在未回收的 Vite 进程，请检查。`);
  } else {
    console.log(`[datastudio-e2e] 端口 ${webPort} 已释放`);
  }
  process.exit(stopped ? code : 1);
} catch (err) {
  console.error(`[datastudio-e2e] 启动失败：${err.message}`);
  console.error(`请查看后端日志：${logFile}`);
  const stopped = await stopServerAndVerify();
  if (!stopped) console.error(`[datastudio-e2e] 未能确认临时后端停止（pid ${child.pid}），请手动检查`);
  process.exit(1);
}

async function stopServerAndVerify() {
  if (serverExited) return true;
  killServerTreeSync();
  // 等待子进程退出或端口关闭，确认临时后端确实结束
  const deadline = Date.now() + 15_000;
  while (Date.now() < deadline) {
    if (serverExited || !(await isPortOpen(port))) return true;
    await sleep(200);
  }
  return false;
}

function sleep(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

/** 端口上是否可以建立 TCP 连接（用于确认临时后端已停止） */
function isPortOpen(targetPort) {
  return new Promise((resolve) => {
    const socket = net.connect({ port: targetPort, host: '127.0.0.1' });
    socket.setTimeout(800);
    socket.once('connect', () => {
      socket.destroy();
      resolve(true);
    });
    socket.once('timeout', () => {
      socket.destroy();
      resolve(false);
    });
    socket.once('error', () => resolve(false));
  });
}

/** 5187 是否已被占用：先尝试 HTTP 探测，再尝试绑定端口 */
async function isWebPortOccupied(targetPort) {
  try {
    const res = await fetch(`http://localhost:${targetPort}/`, { signal: AbortSignal.timeout(2000) });
    await res.body?.cancel?.().catch(() => undefined);
    return true;
  } catch {
    // 没有 HTTP 响应时继续用端口绑定探测
  }
  return new Promise((resolve) => {
    const server = net.createServer();
    server.once('error', () => resolve(true));
    server.once('listening', () => server.close(() => resolve(false)));
    server.listen(targetPort);
  });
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
