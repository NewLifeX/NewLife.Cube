// 可复用的 @newlifex/cube npm 打包脚本：本地与 publish-npm.yml 共用构建、测试和可选 npm pack。
// 用法：
//   node scripts/pack-npm-cube.mjs
//   node scripts/pack-npm-cube.mjs --beta
//   node scripts/pack-npm-cube.mjs --out out/npm-cube --skip-install --skip-pack
import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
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

const pnpm = process.platform === 'win32' ? 'pnpm.cmd' : 'pnpm';
const npm = process.platform === 'win32' ? 'npm.cmd' : 'npm';
const outArg = readOption('--out') || 'out/npm-cube';
const out = path.resolve(root, outArg);
const betaSnapshot = new Map();

try {
  if (hasFlag('--beta')) {
    const packagesDir = path.join(root, 'packages');
    for (const name of readdirSync(packagesDir)) {
      const manifest = path.join(packagesDir, name, 'package.json');
      try {
        betaSnapshot.set(manifest, readFileSync(manifest, 'utf8'));
      } catch {
        // packages 下的普通目录可能没有 package.json，忽略即可。
      }
    }
    run(process.execPath, ['scripts/set-beta-version.mjs']);
  }
  if (!hasFlag('--skip-install')) {
    run(pnpm, ['install', '--frozen-lockfile']);
  }

  run(pnpm, ['-r', '--filter', '@newlifex/cube', 'build']);
  run(pnpm, ['-r', '--filter', '@newlifex/cube', 'test']);

  if (!hasFlag('--skip-pack')) {
    mkdirSync(out, { recursive: true });
    run(npm, ['pack', './packages/cube', '--pack-destination', out]);
  }

  console.log(`\n@newlifex/cube 构建与测试已完成${hasFlag('--skip-pack') ? '' : `，产物目录：${out}`}`);
} catch (error) {
  console.error(`\n@newlifex/cube 打包失败：${error instanceof Error ? error.message : String(error)}`);
  process.exitCode = 1;
} finally {
  for (const [manifest, content] of betaSnapshot) {
    writeFileSync(manifest, content, 'utf8');
  }
  if (betaSnapshot.size > 0) {
    console.log('\n已还原本地 beta 打包前的 package.json 版本。');
  }
}
