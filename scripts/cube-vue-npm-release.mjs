import { execFileSync, spawnSync } from 'node:child_process';
import { appendFileSync, readFileSync } from 'node:fs';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const vueManifest = 'NewLife.Cube.Vue/web/package.json';
const cubeManifest = 'packages/cube/package.json';
const root = new URL('../', import.meta.url);
const vue = JSON.parse(readFileSync(new URL(vueManifest, root), 'utf8'));
const cube = JSON.parse(readFileSync(new URL(cubeManifest, root), 'utf8'));
const tag = process.argv[2];
if (tag !== 'beta' && tag !== 'latest') throw new Error('用法：node scripts/cube-vue-npm-release.mjs <beta|latest>');

async function readRegistry(name) {
  const url = `https://registry.npmjs.org/${encodeURIComponent(name)}`;
  const response = await fetch(url, { cache: 'no-store', signal: AbortSignal.timeout(15_000) });
  if (response.status === 404) return {};
  if (!response.ok) throw new Error(`查询 ${name} 失败，npm Registry 返回 HTTP ${response.status}`);
  return response.json();
}

function matchesCubeSource({ gitHead = '' }) {
  if (!/^[0-9a-f]{40}$/.test(gitHead)) return false;
  const result = spawnSync('git', ['diff', '--quiet', gitHead, 'HEAD', '--', 'packages/cube'], { cwd: root });
  if (result.error) throw result.error;
  return result.status === 0;
}

function findCubeVersion(versions) {
  if (tag === 'latest') return versions[cube.version]?.dist?.tarball ? cube.version : undefined;

  // 仅接受同一基础版本且源码一致的产物，避免两个工作流并行时使用上一次提交的 beta。
  const base = cube.version.split('-')[0];
  const prefix = `${base}-beta.`;
  const betas = Object.keys(versions).filter((version) =>
    version.startsWith(prefix) && /^\d{14}$/.test(version.slice(prefix.length)));
  return [base, ...betas.sort().reverse()].find((version) =>
    versions[version]?.dist?.tarball && matchesCubeSource(versions[version]));
}

function output(values) {
  if (!process.env.GITHUB_OUTPUT) {
    for (const [key, value] of Object.entries(values)) {
      console.log(`${key}=${value}`);
    }
    return;
  }
  const lines = Object.entries(values).map(([key, value]) => `${key}=${value}\n`).join('');
  appendFileSync(process.env.GITHUB_OUTPUT, lines);
}

const published = await readRegistry(vue.name);
const version = tag === 'beta'
  ? `${vue.version.split('-')[0]}-beta.${new Date().toISOString().slice(0, 19).replace(/\D/g, '')}`
  : vue.version;
if (tag === 'latest') {
  const latest = published['dist-tags']?.latest ?? '';
  const guard = fileURLToPath(new URL('scripts/npm-release-guard.mjs', root));
  const result = execFileSync(process.execPath, [guard, latest, vueManifest], { encoding: 'utf8' });
  process.stdout.write(result);
  if (result.startsWith('skip=true\n')) {
    output({ skip: true });
    process.exit(0);
  }
}
if (published.versions?.[version]) {
  console.log(`::notice::${vue.name}@${version} 已发布，跳过`);
  output({ skip: true });
  process.exit(0);
}

for (let attempt = 1; attempt <= 32; attempt++) {
  const { versions = {} } = await readRegistry(cube.name);
  const cubeVersion = findCubeVersion(versions);
  if (cubeVersion) {
    console.log(`::notice::准备发布 ${vue.name}@${version}，依赖 ${cube.name}@${cubeVersion}`);
    output({ skip: false, version, 'cube-version': cubeVersion });
    process.exit(0);
  }
  if (attempt === 1) console.log(`等待 ${cube.name} 发布与当前版本 ${cube.version} 对应的产物…`);
  if (attempt < 32) await delay(15_000);
}
throw new Error(`未找到 ${cube.name} 对应发布，检查 publish-npm 工作流后重试。`);
