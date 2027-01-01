// 可复用的 NuGet 打包脚本：本地与 GitHub Actions 共用前端构建、后端构建、打包和产物校验。
// 用法：
//   node scripts/pack-nuget.mjs
//   node scripts/pack-nuget.mjs --channel beta --out out
//   node scripts/pack-nuget.mjs --suffix 6.17.2026.1230-beta1430 --out out
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, unlinkSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../', import.meta.url));
const args = process.argv.slice(2);

function readOption(name) {
  const index = args.indexOf(name);
  return index >= 0 ? args[index + 1] : undefined;
}

function hasFlag(name) {
  return args.includes(name);
}

function run(command, commandArgs, options = {}) {
  console.log(`\n> ${command} ${commandArgs.join(' ')}`);
  execFileSync(command, commandArgs, {
    cwd: root,
    stdio: 'inherit',
    shell: process.platform === 'win32' && /\.(?:cmd|bat)$/i.test(command),
    ...options,
  });
}

function pad(value) {
  return String(value).padStart(2, '0');
}

function defaultSuffix(channel) {
  const now = new Date();
  const date = `${now.getFullYear()}.${pad(now.getMonth() + 1)}${pad(now.getDate())}`;
  return channel === 'beta'
    ? `${date}-beta${pad(now.getHours())}${pad(now.getMinutes())}`
    : date;
}

const channel = readOption('--channel') || 'stable';
if (!['stable', 'beta'].includes(channel)) {
  throw new Error('用法：--channel stable|beta');
}

const suffix = readOption('--suffix') || defaultSuffix(channel);
const outArg = readOption('--out') || 'out';
const out = path.resolve(root, outArg);

try {
  mkdirSync(out, { recursive: true });
  for (const file of readdirSync(out)) {
    if (/^NewLife\.Cube(?:\.Core|\.Swagger|\.Vue|\.DataStudio)?\..*\.(?:nupkg|snupkg)$/.test(file)) {
      unlinkSync(path.join(out, file));
    }
  }

  if (!hasFlag('--skip-install')) {
    run(process.platform === 'win32' ? 'pnpm.cmd' : 'pnpm', ['install', '--frozen-lockfile']);
  }

  const pnpm = process.platform === 'win32' ? 'pnpm.cmd' : 'pnpm';
  run(pnpm, ['build']);
  run(pnpm, ['build:vue']);

  const vueIndex = path.join(root, 'NewLife.Cube.Vue/wwwroot/index.html');
  const vueAssets = path.join(root, 'NewLife.Cube.Vue/wwwroot/assets');
  if (!existsSync(vueIndex)) throw new Error(`未找到 Vue 入口资产：${vueIndex}`);
  if (!existsSync(vueAssets) || !readdirSync(vueAssets).some((file) => file.endsWith('.js'))) {
    throw new Error(`未找到 Vue JS 资产：${vueAssets}`);
  }

  run('dotnet', ['build', '魔方.slnx', '-c', 'Release', '--nologo']);

  const projects = [
    'NewLife.Cube/NewLife.Cube.csproj',
    'NewLife.CubeNC/NewLife.CubeNC.csproj',
    'NewLife.Cube.Swagger/NewLife.Cube.Swagger.csproj',
    'NewLife.Cube.Vue/NewLife.Cube.Vue.csproj',
    'NewLife.Cube.DataStudio/NewLife.Cube.DataStudio.csproj',
  ];

  // 日期后缀含前导零（如 2027.0101）时，--version-suffix 会让无 VersionPrefix 的测试/示例工程
  // 生成非法的预发布版本 1.0.0-2027.0101（SemVer 数字标识符不允许前导零），
  // 因此仅对真正打包的工程传入版本后缀，解决方案本身按默认版本编译。
  for (const project of projects) {
    run('dotnet', [
      'build',
      project,
      '-c',
      'Release',
      '--version-suffix',
      suffix,
      '--nologo',
    ]);
  }

  for (const project of projects) {
    run('dotnet', [
      'pack',
      '--no-build',
      '--version-suffix',
      suffix,
      '-c',
      'Release',
      '-o',
      out,
      project,
    ]);
  }

  const files = readdirSync(out);
  for (const id of ['NewLife.Cube', 'NewLife.Cube.Core', 'NewLife.Cube.Swagger', 'NewLife.Cube.Vue', 'NewLife.Cube.DataStudio']) {
    if (!files.some((file) => file.startsWith(`${id}.`) && file.endsWith('.nupkg'))) {
      throw new Error(`未找到 NuGet 包：${id}`);
    }
    if (!files.some((file) => file.startsWith(`${id}.`) && file.endsWith('.snupkg'))) {
      throw new Error(`未找到符号包：${id}`);
    }
  }

  console.log('\n已生成 NuGet 包：');
  for (const file of files.filter((name) => name.endsWith('.nupkg') || name.endsWith('.snupkg'))) {
    console.log(`- ${file}`);
  }
  console.log(`输出目录：${out}`);
} catch (error) {
  console.error(`\nNuGet 打包失败：${error instanceof Error ? error.message : String(error)}`);
  process.exit(1);
}
