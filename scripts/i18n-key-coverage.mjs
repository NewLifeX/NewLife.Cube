#!/usr/bin/env node
/**
 * Vue 皮肤 i18n 键覆盖体检
 *
 * 目的：`t('xxx')` 用到的键必须在 11 套语言表里都存在，否则非英文界面会直接显示键名
 * （例如壳层租户切换器把 `tenant.switch` 原样显示出来）。
 *
 * 口径：
 * - 扫描 `NewLife.Cube.Vue/web` 的 .vue/.ts（排除测试、locale、node_modules）；
 * - 静态键 `t('a.b')` 全量收集；动态前缀 `t(`a.${x}`)` 只收集可对齐的字面前缀，跳过；
 * - 键集合以 `@newlifex/cube` 的 `messages` 为准（Vue 语言表就是它的再导出）。
 *
 * 用法：
 *   node scripts/i18n-key-coverage.mjs            # 汇总
 *   node scripts/i18n-key-coverage.mjs --detail   # 逐个列出缺失键
 *   node scripts/i18n-key-coverage.mjs --strict   # 有缺失即非零退出（门禁）
 */
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';

const root = path.resolve(import.meta.dirname, '..');
const require = createRequire(path.join(root, 'packages/cube/package.json'));

/** 加载共享包的词表。优先用构建产物；源码 TS 无法被 node 直接解析时回退正则抽取 */
async function loadMessages() {
  const dist = path.join(root, 'packages/cube/dist/i18n/index.js');
  if (fs.existsSync(dist)) {
    const mod = await import(pathToFileUrl(dist));
    return mod.messages;
  }

  // 源码兜底：按 `xxx: {...}` 分块，逐套抽取 'key': 'value' 条目
  const src = path.join(root, 'packages/cube/src/i18n/locales');
  const result = {};
  for (const entry of fs.readdirSync(src)) {
    if (!entry.endsWith('.ts')) continue;
    const locale = entry.replace(/\.ts$/, '');
    const text = fs.readFileSync(path.join(src, entry), 'utf8');
    const keys = {};
    for (const match of text.matchAll(/^\s*['"]([A-Za-z0-9_.-]+)['"]\s*:/gm)) keys[match[1]] = true;
    result[locale] = keys;
  }
  return result;
}

function pathToFileUrl(file) {
  return new URL('file://' + file.replaceAll('\\', '/')).href;
}

const skipDir = /node_modules|__tests__|__mocks__|\.spec\.|\.test\.|locales|\/i18n\/|dist[\\/]|\/\.tmp[\\/]|[\\/]\.tmp[\\/]/;
const sourceRoot = process.argv.includes('--root')
  ? path.resolve(root, process.argv[process.argv.indexOf('--root') + 1])
  : null;
const sourceRoots = sourceRoot
  ? [sourceRoot]
  : ['NewLife.Cube.Vue/web/core', 'NewLife.Cube.Vue/web/apps'].map((p) => path.join(root, p));

function walk(dir, out = []) {
  if (!fs.existsSync(dir)) return out;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      if (!skipDir.test(full)) walk(full, out);
    } else if (/\.(vue|ts)$/.test(entry.name) && !skipDir.test(full)) {
      out.push(full);
    }
  }
  return out;
}

/** 静态 t('key') / t("key")；跳过带 ${} 的动态键 */
const staticKey = /(?:^|[^A-Za-z0-9_$])t\(\s*['"]([A-Za-z0-9_.-]+)['"]/g;

const used = new Map();

for (const root of sourceRoots) {
  for (const file of walk(root)) {
    const text = fs.readFileSync(file, 'utf8');
    for (const match of text.matchAll(staticKey)) {
      const key = match[1];
      if (!used.has(key)) used.set(key, new Set());
      used.get(key).add(path.relative(root, file));
    }
  }
}

const messages = await loadMessages();
const locales = Object.keys(messages);
const missing = new Map();

for (const [key, files] of used) {
  const absent = locales.filter((locale) => !(key in messages[locale]));
  if (absent.length) missing.set(key, { files: [...files], locales: absent });
}

console.log(`扫描键：${used.size} 个；语言：${locales.length} 套；缺失：${missing.size} 个`);
if (missing.size) {
  const detail = process.argv.includes('--detail');
  for (const [key, info] of [...missing].sort((a, b) => a[0].localeCompare(b[0]))) {
    if (detail) {
      console.log(`- ${key}  [${info.locales.join(', ')}]  ${info.files.join(', ')}`);
    } else {
      console.log(`- ${key}  (缺 ${info.locales.length} 套)`);
    }
  }
  if (process.argv.includes('--strict')) process.exitCode = 1;
}
