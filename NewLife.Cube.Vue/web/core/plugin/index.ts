import path from 'path';
import type { PluginOption, ResolvedConfig, ViteDevServer } from 'vite';
import type { ConfigRoute } from '../typings.d';
import fs from 'fs';
import type { MicroAppConfig } from '../microAppRouter';

/**
 * 将 BUILD_ 配置项生成为内联脚本代码
 * 格式: let cubeConfig = window._CUBE_CONFIG_ || (window._CUBE_CONFIG_={});
 */
function generateBuildConfigScript(buildConfigs: Array<{ path: string; value: string; }>): string {
  if (buildConfigs.length === 0) return '';

  const lines = ['let cubeConfig = window._CUBE_CONFIG_ || (window._CUBE_CONFIG_={});'];

  // 按顶层分组
  const grouped = new Map<string, Array<{ path: string; value: string; }>>();
  for (const config of buildConfigs) {
    const topLevel = config.path.split('.')[0];
    if (!grouped.has(topLevel)) grouped.set(topLevel, []);
    grouped.get(topLevel)!.push(config);
  }

  for (const [topKey, configs] of grouped) {
    // 生成: cubeConfig["request"] || (cubeConfig["request"]={})
    lines.push(`let ${topKey} = cubeConfig["${topKey}"] || (cubeConfig["${topKey}"]={});`);

    for (const config of configs) {
      // 获取剩余路径部分
      const remainingPath = config.path.split('.').slice(1).join('"]["');
      // 生成: request["baseUrl"] = "BUILD_REQUEST_BASE_URL";
      lines.push(`${topKey}["${remainingPath}"] = "${config.value}";`);
    }
  }

  return lines.join('\n');
}

export default function vitePluginCubeFront() {
  const virtualModuleNamePrefix = 'cube';
  const virtualModuleIdPrefix = 'virtual:@newlifex/cube-vue-';
  const resolvedVirtualModuleIdPrefix = '\0' + virtualModuleIdPrefix;

  // 虚拟模块名称常量
  const appName = 'app';
  const microAppsName = 'micro-apps';
  const configName = 'config';
  const sectionsName = 'sections';
  const hostViewsId = virtualModuleIdPrefix + 'views';

  /** 配置信息 */
  let config: ResolvedConfig & { routes: ConfigRoute[]; };
  /** 生产配置内容（用于 transformIndexHtml 提取 BUILD_ 配置） */
  let productionConfigContent: string | undefined;

  const viteCubeApp: PluginOption = {
    name: `vite:${virtualModuleNamePrefix}-${appName}`,
    enforce: 'post',
    config: (_config, _m) => {
      return {
        // Cube 自身引用宿主虚拟模块，需经 Vite 插件链处理。
        // 提前优化其内部依赖，避免开发环境直接按浏览器 ESM 加载 CommonJS。
        // 注意：exclude 掉自身后，Vite 扫描器不会跟进 cube-vue 内部的 import，
        // 其嵌套依赖完全靠 include 白名单兜底（宿主清空 node_modules/.vite 后必现白屏）。
        // 维护规则：cube-vue 顶层同步 import 的依赖（含其 CJS 依赖）必须逐条列在这里。
        optimizeDeps: {
          exclude: ['@newlifex/cube-vue'],
          include: [
            '@newlifex/cube-vue > @newlifex/cube',
            '@newlifex/cube-vue > lodash',
            // element-plus（peer 依赖，由宿主提供）内部含 CJS 依赖 dayjs，
            // 未预打包时浏览器按 ESM 解析 dayjs 直接报
            // "does not provide an export named 'default'" 并炸掉整个入口。
            '@newlifex/cube-vue > element-plus',
            '@newlifex/cube-vue > dayjs',
            '@newlifex/cube-vue > @element-plus/icons-vue',
          ],
        },
        // resolve: {
        //   alias: {
        //     '@newlifex/cube-vue': path.resolve(__dirname, './'),
        //   },
        // },
      };
    },
    configResolved: (_config) => {
      // console.log('configResolved--------------------', config)
    },
    resolveId(id: string) {
      if (id === virtualModuleIdPrefix + appName) {
        return resolvedVirtualModuleIdPrefix + appName;
      }
    },
    load(id: string) {
      if (id === resolvedVirtualModuleIdPrefix + appName) {
        return `
        export const msg = "from virtual module"
        export { default as App } from '@newlifex/cube-vue/core/App.vue'
        `;
      }
    },
    transform(_code: string, _id: string) {
      return null;
    },
    transformIndexHtml(html: string) {
      // 生产模式下，提取 BUILD_ 开头的配置项并注入到 html
      if (config.mode === 'production' && productionConfigContent) {
        // 解析嵌套配置：提取 parent: { key: '${BUILD_XXX}' } 格式
        const buildConfigs: Array<{ path: string; value: string; }> = [];

        // 按行解析，追踪缩进层级
        const lines = productionConfigContent.split('\n');
        let currentParent: string | null = null;
        let parentIndent = 0;

        for (const line of lines) {
          const trimmed = line.trim();
          if (!trimmed) continue;
          if (trimmed.startsWith('//')) continue; // 跳过注释

          const indent = line.search(/\S/);
          // 对象开始：key: { 格式
          const objStartMatch = trimmed.match(/^(\w+)["']?\s*:\s*\{/);
          // BUILD_ 属性：key: '${BUILD_XXX}' 格式
          const buildPropMatch = trimmed.match(/^\w+["']?\s*:\s*["']?\$\{([^}]+)\}["']?[,\s]*/);

          if (objStartMatch) {
            currentParent = objStartMatch[1];
            parentIndent = indent;
          } else if (currentParent && buildPropMatch && indent > parentIndent) {
            // 嵌套属性
            const keyMatch = trimmed.match(/^(\w+)["']?\s*:/);
            if (keyMatch && buildPropMatch[1].startsWith('BUILD_')) {
              buildConfigs.push({
                path: `${currentParent}.${keyMatch[1]}`,
                value: buildPropMatch[1],
              });
            }
          }
        }

        if (buildConfigs.length > 0) {
          const scriptContent = generateBuildConfigScript(buildConfigs);
          return html.replace('<head>', `<head>\n    <script>${scriptContent}</script>`);
        }
      }
      return html;
    },
  };

  // 新增应用配置插件
  const viteCubeAppNames: PluginOption = {
    name: `vite:${virtualModuleNamePrefix}-${microAppsName}`,
    enforce: 'post',
    configResolved: (cfg) => {
      config = cfg as ResolvedConfig & { routes: ConfigRoute[]; };
    },
    resolveId(id: string) {
      if (id === virtualModuleIdPrefix + microAppsName) {
        return resolvedVirtualModuleIdPrefix + microAppsName;
      }
    },
    load(id: string) {
      if (id === resolvedVirtualModuleIdPrefix + microAppsName) {
        try {
          // 读取microAppConfig.json文件
          const configPath = path.resolve(config.root, 'configs/microAppConfig.json');
          const microAppConfigs = JSON.parse(
            fs.readFileSync(configPath, 'utf-8'),
          ) as Array<MicroAppConfig>;

          // 构建应用配置代码
          const microAppConfigsStrList = microAppConfigs.map((app) => {
            let importPath: string;

            if (app.packageName) {
              // 路径解析规则：
              // 1. 以 apps 或 /apps 或 ./apps 开头 → 本项目路径，自动拼接 /src/main.ts
              // 2. 以 ./src/ 开头 → 本项目 src 目录下的模块，直接使用该路径（不追加 /src/main.ts）
              // 3. 以 ./ 开头（其他）→ 本项目相对路径，直接使用
              // 4. 否则第一段视为包名，去 node_modules/{包名} 查找
              const pkgName = app.packageName;
              if (
                pkgName.startsWith('apps') ||
                pkgName.startsWith('/apps') ||
                pkgName.startsWith('./apps')
              ) {
                // 本项目路径，使用绝对路径
                const cleanPath = pkgName.replace(/^\.\//, '').replace(/^\//, '');
                importPath = `${config.root}/${cleanPath}/src/main.ts`;
              } else if (pkgName.startsWith('./src/') || pkgName.startsWith('./')) {
                // 本项目相对路径（如 ./src/routes），直接使用
                importPath = pkgName;
              } else {
                // 外部包路径，正确处理 @scope/name 格式
                let packageName: string;
                let packagePath: string;

                if (pkgName.startsWith('@')) {
                  // @scope/name/path 格式：用正则匹配 @scope/name 作为包名
                  const match = pkgName.match(/^@[^/]+\/[^/]+/);
                  if (!match) {
                    // 只有 @scope，没有 name，如 @newlifex（无效的包名）
                    throw new Error(
                      `[CubeFront] The package name "${pkgName}" of micro-app ${app.name} is invalid.\n` +
                      `Please use a full package name, e.g. "@newlifex/cube-vue".`,
                    );
                  }
                  packageName = match[0];
                  packagePath = pkgName.substring(match[0].length);
                } else {
                  // 普通包名：取第一段
                  const firstSlash = pkgName.indexOf('/');
                  if (firstSlash === -1) {
                    packageName = pkgName;
                    packagePath = '';
                  } else {
                    packageName = pkgName.substring(0, firstSlash);
                    packagePath = pkgName.substring(firstSlash);
                  }
                }

                // 验证包是否存在
                const packageMainPath = path.resolve(
                  config.root,
                  'node_modules',
                  packageName,
                  'package.json',
                );
                if (!fs.existsSync(packageMainPath)) {
                  throw new Error(
                    `[CubeFront] The package "${packageName}" of micro-app ${app.name} was not found.\n` +
                    `Please make sure it is installed: pnpm add ${packageName}\n` +
                    `or check whether the package exists in node_modules.`,
                  );
                }

                importPath = `${packageName}${packagePath}/src/main.ts`;
              }
            } else {
              // 本地微应用优先。安装包通过 package exports 解析同一入口。
              const localApp = path.resolve(config.root, 'apps', app.name, 'src/main.ts');
              importPath = fs.existsSync(localApp)
                ? localApp.replace(/\\/g, '/')
                : `@newlifex/cube-vue/apps/${app.name}/src/main.ts`;
            }

            return `{ name: ${JSON.stringify(app.name)}, prefix: ${JSON.stringify(app.prefix)}, module: () => import(${JSON.stringify(importPath)}) }`;
          });

          return `export default [\n  ${microAppConfigsStrList.join(',\n  ')}\n];`;
        } catch (error) {
          console.error('Failed to load microAppConfig.json', error);
          return `
const microAppConfigs = []
export default microAppConfigs
`;
        }
      }
    },
  };

  // 配置虚拟模块插件
  const viteCubeConfig: PluginOption = {
    name: `vite:${virtualModuleNamePrefix}-${configName}`,
    enforce: 'post',
    configResolved: (cfg) => {
      config = cfg as ResolvedConfig & { routes: ConfigRoute[]; };
    },
    resolveId(id: string) {
      if (id === virtualModuleIdPrefix + configName) {
        return resolvedVirtualModuleIdPrefix + configName;
      }
    },
    load(id: string) {
      if (id === resolvedVirtualModuleIdPrefix + configName) {
        try {
          const env = config.mode || 'development';

          // 在生产模式下，读取并存储环境配置文件内容（供 transformIndexHtml 提取 BUILD_ 配置）
          if (env === 'production') {
            const envConfigPath = path.resolve(config.root, `configs/config.${env}.ts`);
            if (fs.existsSync(envConfigPath)) {
              productionConfigContent = fs.readFileSync(envConfigPath, 'utf-8');
            }
          }

          // 构建配置代码，直接导入配置文件
          return `
// 导入基础配置和环境特定配置
import { config as baseConfig } from '${config.root}/configs/config'
import { config as envConfig } from '${config.root}/configs/config.${env}'

// 保持原始的configData结构
export const configData = {
  general: baseConfig,
  ${env}: envConfig
}
export const currentEnv = '${env}'
export default { configData, currentEnv }
`;
        } catch (error) {
          console.error('Failed to load config', error);
          return `
// 当配置加载失败时提供默认配置
export const configData = {};
export const currentEnv = '${config.mode || 'development'}';
export default { configData, currentEnv };
`;
        }
      }
    },
  };

  // Section 组件自动发现虚拟模块插件
  // 虚拟模块 ID: virtual:@newlifex/cube-vue-sections
  // 运行时在 initApp.ts 中自动导入并调用 registerPageSections
  let sectionsConfig: (ResolvedConfig & { routes: ConfigRoute[]; }) | null = null;

  const viteCubeSections: PluginOption = {
    name: `vite:${virtualModuleNamePrefix}-${sectionsName}`,
    enforce: 'pre',
    configResolved: (cfg) => {
      sectionsConfig = cfg as ResolvedConfig & { routes: ConfigRoute[]; };
    },
    resolveId(id: string) {
      if (id === virtualModuleIdPrefix + sectionsName) {
        return resolvedVirtualModuleIdPrefix + sectionsName;
      }
    },
    load(id: string) {
      if (id === resolvedVirtualModuleIdPrefix + sectionsName) {
        if (!sectionsConfig) return generateSectionsCode([]);
        const viewsDirs = resolveAppViewsDirs(sectionsConfig.configFile, sectionsConfig.root);
        if (viewsDirs.length === 0) return generateSectionsCode([]);
        const sections: Array<{ key: string; absPath: string }> = [];
        for (const dir of viewsDirs) {
          sections.push(...scanSectionFiles(dir));
        }
        return generateSectionsCode(sections);
      }
    },
    // 开发服务器：监听 views 目录变化，新增/删除 Section 文件时失效虚拟模块
    configureServer(server: ViteDevServer) {
      const onFileChange = (filePath: string) => {
        // 只响应 views/ 目录下的 PascalCase Vue 文件变化
        if (/views[/\\][^/\\]+[/\\][A-Z][A-Za-z]+\.vue$/.test(filePath)) {
          const mod = server.moduleGraph.getModuleById(
            resolvedVirtualModuleIdPrefix + sectionsName,
          );
          if (mod) {
            server.moduleGraph.invalidateModule(mod);
            server.ws.send({ type: 'full-reload', path: '*' });
          }
        }
      };
      server.watcher.on('add', onFileChange);
      server.watcher.on('unlink', onFileChange);
    },
  };

  // 宿主页面依赖宿主的 Vite 根目录。预编译 Cube 只保留对这个虚拟模块的引用。
  const viteCubeHostViews: PluginOption = {
    name: 'vite:cube-views',
    resolveId(id) {
      if (id === hostViewsId) return '\0' + id;
    },
    load(id) {
      if (id === '\0' + hostViewsId) {
        return "export default import.meta.glob('/apps/*/src/views/**/index.vue')";
      }
    },
  };

  return [viteCubeApp, viteCubeAppNames, viteCubeConfig, viteCubeSections, viteCubeHostViews];
}

// ─── 工具函数（模块顶层，供插件复用）──────────────────────────────────────

/**
 * 解析所有子应用 views 目录。
 * 当前支持单应用场景，返回所有应用的 views 目录。
 */
function resolveAppViewsDirs(configFile: string | undefined, root: string): string[] {
  const dirs: string[] = [];

  if (!configFile) return dirs;
  const configDir = path.dirname(configFile);
  const rel = path.relative(root, configDir);
  const parts = rel.split(path.sep);

  if (parts.length >= 2 && parts[0] === 'apps') {
    // 子项目模式：当前目录就是 apps/<name>/src/views/
    const dir = path.join(configDir, 'src', 'views');
    if (fs.existsSync(dir)) dirs.push(dir);
  } else {
    // 单体模式：扫描 root/apps/<appName>/src/views/ 下所有子目录
    const appsDir = path.join(root, 'apps');
    if (fs.existsSync(appsDir)) {
      const appNames = fs.readdirSync(appsDir, { withFileTypes: true })
        .filter((d) => d.isDirectory())
        .map((d) => d.name);
      for (const appName of appNames) {
        const viewsDir = path.join(appsDir, appName, 'src', 'views');
        if (fs.existsSync(viewsDir)) {
          dirs.push(viewsDir);
        }
      }
    }
  }

  return dirs;
}


/**
 * 递归扫描 views 目录，收集符合 Section 命名约定的 Vue 文件。
 *
 * 约定：文件名须为 PascalCase（首字母大写，仅含字母），例如 `ListSearchBar.vue`。
 * 排除 `index.vue`、`form.vue` 等小写开头的框架保留文件。
 *
 * @param viewsDir  views 目录绝对路径
 * @returns 所有符合条件文件的 { key, absPath } 列表
 *          key:     模块映射键（如 `./views/user/ListSearchBar.vue`）
 *          absPath: 绝对路径（POSIX 风格，用于生成 import() 语句）
 */
function scanSectionFiles(viewsDir: string): Array<{ key: string; absPath: string; }> {
  if (!fs.existsSync(viewsDir)) return [];

  const result: Array<{ key: string; absPath: string; }> = [];

  function walk(dir: string, relPath: string) {
    const entries = fs.readdirSync(dir, { withFileTypes: true });
    for (const entry of entries) {
      const fullPath = path.join(dir, entry.name);
      if (entry.isDirectory()) {
        walk(fullPath, `${relPath}/${entry.name}`);
      } else if (entry.isFile() && entry.name.endsWith('.vue')) {
        const nameWithoutExt = entry.name.slice(0, -4);
        // 只收集 PascalCase 文件名（首字母大写，仅含字母）
        if (/^[A-Z][A-Za-z]+$/.test(nameWithoutExt)) {
          result.push({
            key: `./views${relPath}/${entry.name}`,
            // 统一为 POSIX 正斜杠，Windows 环境下 import() 也可识别
            absPath: fullPath.replace(/\\/g, '/'),
          });
        }
      }
    }
  }

  walk(viewsDir, '');
  return result;
}

/**
 * 生成 virtual:@newlifex/cube-vue-sections 的模块代码。
 * 导出一个 Record<string, () => Promise<{default:unknown}>> 对象，
 * 可直接传入 registerPageSections(app, modules)。
 */
function generateSectionsCode(sections: Array<{ key: string; absPath: string; }>): string {
  if (sections.length === 0) {
    return `// virtual:@newlifex/cube-vue-sections — no section overrides found\nconst modules = {};\nexport default modules;\n`;
  }
  const lines = sections
    .map(
      ({ key, absPath }) => `  ${JSON.stringify(key)}: () => import(${JSON.stringify(absPath)}),`,
    )
    .join('\n');
  return `// virtual:@newlifex/cube-vue-sections — auto-generated\nconst modules = {\n${lines}\n};\nexport default modules;\n`;
}
