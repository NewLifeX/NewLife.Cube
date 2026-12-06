// npm 稳定版发布守卫测试（node:test，零额外依赖）
//
// scripts/npm-release-guard.mjs 决定打标签时是否允许发布 latest：
// 本地 packages/cube 版本必须高于 npm 上的 latest，否则跳过，避免旧提交把 latest 降级。
const { test } = require('node:test');
const assert = require('node:assert/strict');
const { spawnSync } = require('node:child_process');
const path = require('node:path');

const repoRoot = path.resolve(__dirname, '..');
const script = path.join(repoRoot, 'scripts', 'npm-release-guard.mjs');
const { version } = require('../packages/cube/package.json');

/** 把补丁号加一，得到比本地版本更高的 npm latest */
function higherThanLocal(current) {
  const parts = String(current).split('.').map((item) => Number(item) || 0);
  parts[2] = (parts[2] || 0) + 1;
  return parts.join('.');
}

/** 运行守卫脚本，返回标准输出 */
function run(latest) {
  const result = spawnSync(process.execPath, [script, latest], { encoding: 'utf8' });
  assert.equal(result.status, 0, result.stderr);
  return result.stdout;
}

/** 取输出中的 skip 行 */
function skipOf(output) {
  const line = output.split(/\r?\n/).find((item) => item.startsWith('skip='));
  assert.ok(line, `缺少 skip 输出：${output}`);
  return line.slice('skip='.length);
}

test('本地版本高于 npm latest 时继续发布', () => {
  assert.equal(skipOf(run('0.1.0')), 'false');
});

test('本地版本等于 npm latest 时跳过发布', () => {
  assert.equal(skipOf(run(version)), 'true');
});

test('本地版本低于 npm latest 时跳过发布', () => {
  assert.equal(skipOf(run(higherThanLocal(version))), 'true');
});

test('npm latest 为预发布版本时继续发布稳定版', () => {
  assert.equal(skipOf(run('0.1.0-beta.20261028090442')), 'false');
});

test('npm 上还没有发布过时继续发布', () => {
  assert.equal(skipOf(run('')), 'false');
});
