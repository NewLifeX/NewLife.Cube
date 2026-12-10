#!/usr/bin/env node
/**
 * i18n 键覆盖抽查（自测用）
 *
 * 往扫描根注入一个真实不存在的键 `zzz.missingProbe`，确认脚本能把它判为缺失，
 * 避免「0 缺失」是脚本没扫到造成的假阴性。
 */
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve(import.meta.dirname, '..');
const probe = path.join(root, 'probe-tmp');
fs.rmSync(probe, { recursive: true, force: true });
fs.mkdirSync(probe, { recursive: true });
fs.writeFileSync(path.join(probe, 'Probe.vue'), "<template><span>{{ t('zzz.missingProbe') }}</span></template>\n");

const script = path.join(root, 'scripts', 'i18n-key-coverage.mjs');

try {
  const run = spawnSync(process.execPath, [script, '--detail', '--root', probe], { encoding: 'utf8' });
  console.log(run.stdout.trim());

  const ok = /zzz\.missingProbe\b/.test(run.stdout);
  console.log(ok ? '✔ 注入的缺失键被识别' : '✘ 未识别注入的缺失键');
  process.exitCode = ok ? 0 : 1;
} finally {
  fs.rmSync(probe, { recursive: true, force: true });
}
