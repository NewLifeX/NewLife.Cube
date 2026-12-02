// 皮肤接入契约测试（node:test，零额外依赖）
//
// 第三代 SPA 皮肤（TDesign / NaiveUI / Vuetify / MUI / Shadcn / Svelte / Angular）已独立为各自仓库，
// 契约测试随源码迁到各自仓库；本仓库只保留 Vue 官方皮肤的契约校验。
const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const repoRoot = path.resolve(__dirname, '..');

const sourceExtensions = ['.ts', '.tsx', '.vue', '.svelte'];
const skipDirectories = new Set(['node_modules', 'dist', 'wwwroot', '__tests__', '.svelte-kit', '.angular']);

/** 读取皮肤源码文本（跳过测试、构建产物与声明文件） */
function readSkinSources(dir) {
  const files = [];
  const walk = (current) => {
    for (const entry of fs.readdirSync(current, { withFileTypes: true })) {
      if (entry.isDirectory()) {
        if (!skipDirectories.has(entry.name)) walk(path.join(current, entry.name));
        continue;
      }
      if (!sourceExtensions.some((ext) => entry.name.endsWith(ext))) continue;
      if (entry.name.endsWith('.d.ts') || entry.name.endsWith('.vue.js')) continue;
      const full = path.join(current, entry.name);
      files.push({ path: full, text: fs.readFileSync(full, 'utf8') });
    }
  };
  walk(path.join(repoRoot, dir));
  return files;
}

test('Vue: 找回密码入口与路由已接入（SKIN-3）', () => {
  const files = readSkinSources('NewLife.Cube.Vue/web/core');
  const hit = files.some((f) => f.text.includes('/forgot-password'));

  assert.ok(hit, '未找到找回密码页面或路由');
});