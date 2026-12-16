import { execFileSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import vue from '@vitejs/plugin-vue';
import vueJsx from '@vitejs/plugin-vue-jsx';
import { build } from 'vite';

const root = fileURLToPath(new URL('../', import.meta.url));
const packageDir = path.join(root, 'dist/npm');
const output = path.join(packageDir, 'dist');
const require = createRequire(import.meta.url);
const manifest = JSON.parse(readFileSync(path.join(root, 'package.json'), 'utf8'));
const cube = JSON.parse(readFileSync(path.join(root, '../../packages/cube/package.json'), 'utf8'));
const version = process.env.CUBE_VUE_VERSION || manifest.version;
const cubeVersion = process.env.CUBE_JS_VERSION || cube.version;
const sourceMode = process.argv.includes('--source');

/** 收集生产模块并保留目录结构，兼容宿主已有的深路径导入。 */
function collectFiles(directory) {
  return readdirSync(path.join(root, directory), { withFileTypes: true }).flatMap((item) => {
    const name = `${directory}/${item.name}`;
    if (item.isDirectory()) return item.name === '__tests__' ? [] : collectFiles(name);
    return /\.(?:vue|tsx?|css)$/.test(name) && !/\.(?:spec|test|story)\.ts$/.test(name) ? [name] : [];
  });
}

/** 按宿主已有的子路径暴露运行时代码与类型声明。 */
function createExports(files) {
  const exports = {
    '.': { types: './dist/core/initApp.d.ts', import: './dist/core/initApp.js' },
    './package.json': './package.json',
    './core/global.css': './dist/cube-vue.css',
  };
  for (const file of files) {
    if (file.endsWith('.css')) {
      if (file !== 'core/global.css') exports[`./${file}`] = `./dist/${file}`;
    } else if (file.endsWith('.d.ts')) {
      exports[`./${file.slice(0, -5)}`] = { types: `./dist/${file}` };
    } else {
      const entry = file.replace(/\.tsx?$/, '');
      const target = { types: `./dist/${entry}.d.ts`, import: `./dist/${entry}.js` };
      exports[`./${entry}`] = target;
      if (file !== entry) exports[`./${file}`] = target;
      if (entry.endsWith('/src/main')) exports[`./${entry.slice(0, -9)}`] = target;
    }
  }
  for (const [name, target] of Object.entries(exports)) {
    if (!name.endsWith('/index')) continue;
    const directory = name.slice(0, -6);
    exports[directory] ??= target;
  }
  return exports;
}

/** 写出可直接交给 npm pack 或 npm publish 的独立包。 */
function writeManifest(directory, files, exports) {
  const { name, description, type, repository, dependencies, peerDependencies, engines } = manifest;
  const artifact = {
    name, version, description, type, repository, files, exports,
    dependencies: { ...dependencies, '@newlifex/cube': cubeVersion },
    peerDependencies: { ...peerDependencies, vite: '^6.0.0' },
    engines,
  };
  mkdirSync(directory, { recursive: true });
  writeFileSync(path.join(directory, 'package.json'), JSON.stringify(artifact, null, 2) + '\n');
  copyFileSync(path.join(root, 'README.md'), path.join(directory, 'README.md'));
}

const apps = readdirSync(path.join(root, 'apps'), { withFileTypes: true })
  // cube-v1 是停用的演示应用，保留于源码兼容包。正式微应用由构建产物提供。
  .filter((item) => sourceMode || item.name !== 'cube-v1')
  .filter((item) => item.isDirectory() && existsSync(path.join(root, 'apps', item.name, 'src/main.ts')))
  .map((item) => `apps/${item.name}/src`);
const files = ['core', ...apps].flatMap(collectFiles);

if (sourceMode) {
  // 兼容包使用独立目录，避免覆盖默认的预编译产物。
  const directory = path.join(root, 'dist/npm-source');
  const appManifests = apps.map((app) => app.replace(/\/src$/, '/package.json')).filter((file) => existsSync(path.join(root, file)));
  const apiDefinitions = readdirSync(path.join(root, 'apps')).filter((file) => file.endsWith('_OpenAPI.json')).map((file) => `apps/${file}`);
  for (const file of [...files, ...appManifests, ...apiDefinitions]) {
    const target = path.join(directory, file);
    mkdirSync(path.dirname(target), { recursive: true });
    copyFileSync(path.join(root, file), target);
  }
  writeManifest(directory, ['core', 'apps', 'README.md']);
} else {
  const entries = Object.fromEntries(files.filter((file) => /\.(?:vue|tsx?)$/.test(file) && !file.endsWith('.d.ts'))
    .map((file) => [file.replace(/\.tsx?$/, ''), path.join(root, file)]));
  const dependencies = [...Object.keys(manifest.dependencies), ...Object.keys(manifest.peerDependencies), 'vite'];
  await build({
    root,
    configFile: false,
    plugins: [vue(), vueJsx()],
    resolve: { alias: { '@newlifex/cube-vue': root.replace(/[\\/]$/, '') } },
    build: {
      target: 'es2022',
      outDir: output,
      emptyOutDir: true,
      copyPublicDir: false,
      minify: false,
      cssCodeSplit: false,
      lib: { entry: entries, formats: ['es'], cssFileName: 'cube-vue' },
      rollupOptions: {
        // 宿主环境配置、微应用和动态页面的虚拟模块在宿主构建时解析。
        // Vue、Pinia 等运行时依赖保留导入，供宿主复用同一实例。
        external(id) {
          return id.startsWith('virtual:@newlifex/cube-vue-') || id.startsWith('node:')
            || ['fs', 'path'].includes(id)
            || (!id.endsWith('.css') && dependencies.some((name) => id === name || id.startsWith(name + '/')));
        },
        output: { preserveModules: true, preserveModulesRoot: root, entryFileNames: '[name].js' },
      },
    },
  });
  execFileSync(process.execPath, [require.resolve('vue-tsc/bin/vue-tsc.js'), '-p', 'tsconfig.npm.json'], {
    cwd: root,
    stdio: 'inherit',
  });
  for (const file of files.filter((file) => file.endsWith('.d.ts') || file.endsWith('.css'))) {
    const target = path.join(output, file);
    mkdirSync(path.dirname(target), { recursive: true });
    copyFileSync(path.join(root, file), target);
  }
  const exports = createExports(files);
  for (const [key, spec] of Object.entries(exports)) {
    if (key === './package.json') continue;
    for (const target of typeof spec === 'string' ? [spec] : Object.values(spec)) {
      if (!existsSync(path.join(packageDir, target))) throw new Error(`缺少包导出 ${key} 对应的文件 ${target}`);
    }
  }
  writeManifest(packageDir, ['dist', 'README.md'], exports);
}
