import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const scriptDir = path.dirname(fileURLToPath(import.meta.url));
const cubeRoot = path.resolve(scriptDir, '..');
const webRoot = path.join(cubeRoot, 'NewLife.Cube.Vue', 'web');

const layoutArg = process.argv[2];
if (!layoutArg) {
  console.error('用法：pnpm check:layout -- <layout-id>');
  process.exit(1);
}

const layoutId = layoutArg.toLowerCase();
const pascalName = layoutId
  .split(/[-_]/)
  .filter(Boolean)
  .map((part) => part[0].toUpperCase() + part.slice(1))
  .join('');

const layoutDir = path.join(webRoot, 'core', 'layouts', `${pascalName}Layout`);
const entryFile = path.join(layoutDir, 'index.vue');
const useLayoutFile = path.join(webRoot, 'core', 'composables', 'useLayout.ts');
const enUsFile = path.join(cubeRoot, 'packages', 'cube', 'src', 'i18n', 'locales', 'en-US.ts');

const errors = [];
const warnings = [];

function collectFiles(dir, predicate, output = []) {
  if (!fs.existsSync(dir)) return output;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) collectFiles(full, predicate, output);
    else if (predicate(full)) output.push(full);
  }
  return output;
}

function rel(file) {
  return path.relative(cubeRoot, file).replaceAll('\\', '/');
}

if (!fs.existsSync(layoutDir)) errors.push(`布局目录不存在：${rel(layoutDir)}`);
if (!fs.existsSync(entryFile)) errors.push(`布局入口不存在：${rel(entryFile)}`);

if (fs.existsSync(useLayoutFile)) {
  const useLayout = fs.readFileSync(useLayoutFile, 'utf8');
  if (!useLayout.includes(`id: '${layoutId}'`) && !useLayout.includes(`id: "${layoutId}"`)) {
    errors.push(`useLayout.ts 未注册 id="${layoutId}"`);
  }
} else {
  errors.push('useLayout.ts 不存在');
}

if (fs.existsSync(entryFile)) {
  const entry = fs.readFileSync(entryFile, 'utf8');
  if (!entry.includes('<slot')) errors.push('布局入口未声明 default 插槽');
  if (/slot\s+name=["'](?:sidebar|header)["']/.test(entry)) {
    errors.push('布局入口非法声明 sidebar/header 插槽；侧栏和顶栏必须布局组件自持');
  }
  if (!/useMenuStore/.test(entry) && !collectFiles(layoutDir, (file) => /\.vue$|\.ts$/.test(file)).some((file) =>
    fs.readFileSync(file, 'utf8').includes('useMenuStore'),
  )) {
    errors.push('布局未对接 useMenuStore');
  }

  const files = collectFiles(layoutDir, (file) => /\.(vue|ts|css|scss)$/.test(file));
  const content = files.map((file) => fs.readFileSync(file, 'utf8')).join('\n');

  if (/#[0-9a-f]{3,8}\b|rgba?\s*\(|hsla?\s*\(/i.test(content)) {
    errors.push('布局存在硬编码颜色（hex/rgb/hsl）');
  }

  const cssVars = [...content.matchAll(/(--[a-z0-9_-]+)\s*:/gi)].map((match) => match[1].toLowerCase());
  const allowedPrefixes = [
    '--el-',
    '--cube-layout-',
    '--cube-button-',
    '--cube-table-',
    '--cube-select-',
    '--cube-switch-',
    '--cube-form-',
    '--cube-pagination-',
  ];
  const unknownVars = [...new Set(cssVars.filter((token) => !allowedPrefixes.some((prefix) => token.startsWith(prefix))))];
  if (unknownVars.length) errors.push(`布局新增了非官方 CSS 变量：${unknownVars.join(', ')}`);

  const requiredImports = [
    ['LogoBrand', 'Logo/站点标题'],
    ['UserProfile', '用户资料'],
    ['LayoutSwitcher', '布局切换'],
    ['ThemeSwitcher', '主题切换'],
    ['ModeSwitcher', '明暗模式'],
    ['NotificationBell', '通知'],
  ];
  for (const [name, label] of requiredImports) {
    if (!content.includes(name)) warnings.push(`未发现 ${name}（${label}），请确认需求是否确实不需要该能力`);
  }

  if (!/max-width\s*:\s*768px|≤768|window\.innerWidth\s*<=\s*768/.test(content)) {
    warnings.push('未发现 768px 移动端断点或移动端检测');
  }

  const i18nKeys = [...new Set([...content.matchAll(/(?:^|[^a-zA-Z])t\(['"]([^'"]+)['"]\)/g)].map((match) => match[1]))];
  if (fs.existsSync(enUsFile)) {
    const enUs = fs.readFileSync(enUsFile, 'utf8');
    for (const key of i18nKeys) {
      if (!enUs.includes(`'${key}'`) && !enUs.includes(`"${key}"`)) {
        errors.push(`英文源文词表缺少布局文案键：${key}`);
      }
    }
  }
}

const layoutFiles = collectFiles(layoutDir, (file) => /\.(spec|ct\.spec|story)\.ts$/.test(file));
if (!layoutFiles.some((file) => file.endsWith('.spec.ts') && !file.endsWith('.ct.spec.ts'))) {
  warnings.push('建议补充布局逻辑 Vitest 测试');
}
if (!layoutFiles.some((file) => file.endsWith('.ct.spec.ts'))) {
  warnings.push('建议补充 Playwright CT 视觉回归');
}
if (!layoutFiles.some((file) => file.endsWith('.story.ts'))) {
  warnings.push('建议补充 Gallery Story');
}

if (warnings.length) {
  console.log('\n警告：');
  for (const warning of warnings) console.log(`- ${warning}`);
}

if (errors.length) {
  console.error(`\n布局验收失败（${layoutId}）：`);
  for (const error of errors) console.error(`- ${error}`);
  process.exit(1);
}

console.log(`布局静态验收通过：${layoutId}`);
