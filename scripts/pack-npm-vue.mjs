// 可复用的 @newlifex/cube-vue npm 打包脚本：本地与 publish-npm-vue.yml 共用构建、单测和产物生成。
// 用法：
//   node scripts/pack-npm-vue.mjs
//   node scripts/pack-npm-vue.mjs --version 0.1.0-beta.20261230113000 --cube-version 0.3.0-beta.20261230113000
import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync } from 'node:fs';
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
const vueManifest = JSON.parse(readFileSync(path.join(root, 'NewLife.Cube.Vue/web/package.json'), 'utf8'));
const cubeManifest = JSON.parse(readFileSync(path.join(root, 'packages/cube/package.json'), 'utf8'));
const vueVersion = readOption('--version');
const cubeVersion = readOption('--cube-version');
const channel = readOption('--channel');
const outArg = readOption('--out') || 'out/npm-vue';
const out = path.resolve(root, outArg);

function betaVersion(manifestVersion) {
  const base = manifestVersion.split('-')[0];
  const now = new Date();
  const stamp = [
    now.getFullYear(),
    String(now.getMonth() + 1).padStart(2, '0'),
    String(now.getDate()).padStart(2, '0'),
    String(now.getHours()).padStart(2, '0'),
    String(now.getMinutes()).padStart(2, '0'),
    String(now.getSeconds()).padStart(2, '0'),
  ].join('');
  return `${base}-beta.${stamp}`;
}

const resolvedVueVersion = vueVersion || (channel === 'beta' ? betaVersion(vueManifest.version) : vueManifest.version);
const resolvedCubeVersion = cubeVersion || (channel === 'beta' ? betaVersion(cubeManifest.version) : cubeManifest.version);

if (channel && channel !== 'beta' && channel !== 'latest' && channel !== 'stable') {
  throw new Error('用法：--channel beta|latest|stable');
}

try {
  if (!hasFlag('--skip-install')) {
    run(pnpm, ['install', '--frozen-lockfile']);
  }
  run(pnpm, ['--filter', '@newlifex/cube-vue', 'run', 'test:unit']);
  run(pnpm, ['--filter', '@newlifex/cube-vue', 'run', 'build:npm'], {
    env: {
      ...process.env,
      CUBE_VUE_VERSION: resolvedVueVersion,
      CUBE_JS_VERSION: resolvedCubeVersion,
    },
  });

  if (!hasFlag('--skip-pack')) {
    mkdirSync(out, { recursive: true });
    run(npm, ['pack', './dist/npm', '--pack-destination', out], {
      cwd: path.join(root, 'NewLife.Cube.Vue/web'),
    });
  }

  console.log(`\n@newlifex/cube-vue npm 产物已生成：${path.join(root, 'NewLife.Cube.Vue/web/dist/npm')}`);
  if (!hasFlag('--skip-pack')) console.log(`tgz 输出目录：${out}`);
} catch (error) {
  console.error(`\n@newlifex/cube-vue 打包失败：${error instanceof Error ? error.message : String(error)}`);
  process.exit(1);
}
