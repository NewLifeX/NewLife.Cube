import type { Router, RouteRecordNormalized } from 'vue-router';
import type { FlatMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import { isExternalUrl, normalizeMenuUrl, toKebabCase, type RouteNamingStyle } from './url';
import { getConfig } from '../configure';
import { addFrameworkRoute } from '../router/routeOverride';
// 后备视图（列表/表单）直接静态引入，避免动态 import(`@newlifex/cube-vue/core/views/${type}.vue`)
// 在 Vite 开发服务器下因别名+变量模板无法解析而静默失败（主内容区空白）。
import AutoPage from '../views/AutoPage.vue';
import FormView from '../views/form.vue';
import hostViewModules from 'virtual:@newlifex/cube-vue-views';

/** 视图组件异步加载器 */
type ComponentLoader = () => Promise<{ default: unknown; }>;

/**
 * 视图组件缓存
 * key: 视图目录路径（如 '/apps/iot/src/views/device/product'）
 * value: 懒加载的 index.vue 组件
 */
const viewComponentCache = new Map<string, ComponentLoader>();

/**
 * Cube 内置视图在发包构建时生成懒加载映射。源码兼容模式下由宿主 Vite 展开，
 * 此时当前模块可能位于 node_modules，需为这个限定目录启用 exhaustive。
 */
const builtinViewModules = import.meta.glob<{ default: unknown }>(
  '../../apps/*/src/views/**/index.vue', { exhaustive: true },
);

/** 宿主与内置页面按来源分别排序，保证同路径的宿主定制优先。 */
const allViewModules = { ...hostViewModules, ...builtinViewModules };

/**
 * 归一化路径数组（统一小写、反斜杠转正斜杠）
 */
const normalizedModulePaths = Object.keys(allViewModules).map((p) =>
  p.replace(/\\/g, '/').toLowerCase(),
);

/** 归一化路径 → 原始路径 映射（用于从 allViewModules 取组件） */
const normalizedToOriginal = new Map<string, string>();
for (const originalKey of Object.keys(allViewModules)) {
  normalizedToOriginal.set(originalKey.replace(/\\/g, '/').toLowerCase(), originalKey);
}

/** 从模块路径中提取所有已知应用名（小写） */
function extractKnownAppNames(): string[] {
  const names = new Set<string>();
  for (const p of normalizedModulePaths) {
    // 匹配 /apps/{name}/ 或 /@newlifex\/cube-vue\/core\/apps/{name}/
    const m = p.match(/\/(?:apps|@newlifex\/cube-vue\/core\/apps)\/([^/]+)\//);
    if (m) names.add(m[1]);
  }
  return Array.from(names);
}
const knownAppNames = extractKnownAppNames();

/** 生成缓存 key */
function buildCacheKey(appName: string, viewSegments: string[]): string {
  return `/apps/${appName.toLowerCase()}/src/views/${viewSegments.map((s) => toKebabCase(s)).join('/')}`;
}

/** 从缓存取或解析并缓存 */
function fromCacheOrResolve(
  cacheKey: string,
  resolver: () => ComponentLoader,
): ComponentLoader {
  if (viewComponentCache.has(cacheKey)) return viewComponentCache.get(cacheKey)!;
  const loader = resolver();
  viewComponentCache.set(cacheKey, loader);
  return loader;
}

/**
 * 根据路由路径解析对应的视图组件。
 *
 * 约定规则：
 *   - 3段及以上：第一段作为应用名，其余映射到 views 文件夹
 *   - 1~2段：第一段未必是应用名，遍历所有已知应用匹配
 *   - 匹配优先级（同级内）：
 *     1. 短横线风格: /apps/iot/src/views/my-device/my-logs/index.vue
 *     2. 原始风格:   /apps/IoT/src/views/MyDevice/MyLogs/index.vue
 *   - 路径优先级：
 *     1. /apps/&#42;/src/views/** （框架项目）
 *     2. /@newlifex/cube-vue/core/apps/&#42;/src/views/** （核心应用）
 *
 * @param path 路由路径，如 /IoT/Device/Product 或 /ProcessCard/ProcessCard
 */
export function resolvePageComponent(path: string): ComponentLoader {
  // 解析路径：去掉开头的 /，分割各层级
  const segments = path.replace(/^\/+/, '').split('/').filter(Boolean);
  if (segments.length === 0) return getFallbackComponent('form');

  if (segments.length >= 3) {
    // 3段以上：第一段是应用名，其余是视图路径
    const [appName, ...viewPathSegments] = segments;
    const cacheKey = buildCacheKey(appName, viewPathSegments);
    return fromCacheOrResolve(cacheKey, () => findMatchingView(appName, viewPathSegments));
  }

  // 1~2段：无应用名，遍历所有已知应用匹配
  const cacheKey = buildCacheKey('_', segments);
  return fromCacheOrResolve(cacheKey, () => resolveViewComponent(segments));
}

/**
 * 匹配结果
 */
interface MatchResult {
  loader: ComponentLoader;
  priority: number; // 1=框架项目短横线, 2=框架项目原始, 3=核心应用短横线, 4=核心应用原始
}

/**
 * 生成所有候选视图目录（多种段组合 × 多种命名风格）
 */
function buildViewDirCandidates(
  combinations: string[][],
): Set<string> {
  const candidates = new Set<string>();
  for (const segments of combinations) {
    if (segments.length === 0) continue;
    candidates.add(segments.join('/'));                            // 原始风格
    candidates.add(segments.map((s) => toKebabCase(s)).join('/')); // 短横线风格
    candidates.add(segments.map((s) => s.toLowerCase()).join('/'));// 全小写风格
    // OAuthConfig 的 kebab 是 o-auth-config，视图目录是 oauthconfig
    candidates.add(segments.map((s) => s.replace(/-/g, '').toLowerCase()).join('/'));
  }
  return candidates;
}

/**
 * 扫描模块路径，返回匹配结果列表
 */
function scanViewModules(
  viewDirCandidates: Set<string>,
): MatchResult[] {
  const matches: MatchResult[] = [];

  for (const normalizedPath of normalizedModulePaths) {
    const viewsIndex = normalizedPath.indexOf('/views/');
    if (viewsIndex === -1) continue;

    const viewRelativeDir = normalizedPath
      .substring(viewsIndex + '/views/'.length)
      .replace('/index.vue', '');

    if (viewDirCandidates.has(viewRelativeDir)) {
      // 仅仅检查是否含有短横线来区分命名风格
      const isKebab = viewRelativeDir.includes('-');
      const originalKey = normalizedToOriginal.get(normalizedPath);
      if (originalKey) {
        const fromHost = Object.hasOwn(hostViewModules, originalKey);
        const priority = fromHost ? (isKebab ? 1 : 2) : (isKebab ? 3 : 4);
        matches.push({
          loader: allViewModules[originalKey] as ComponentLoader,
          priority,
        });
      }
    }
  }

  return matches;
}

/**
 * 从匹配结果中选最优（有应用名）
 */
function pickBestMatch(
  matches: MatchResult[],
  _appName: string,
  _viewPathSegments: string[],
): ComponentLoader {
  if (matches.length > 0) {
    matches.sort((a, b) => a.priority - b.priority);
    return matches[0].loader;
  }

  return getFallbackComponent('index');
}

/**
 * 从匹配结果中选最优（无应用名）
 */
function pickDirectMatch(
  matches: MatchResult[],
  _segments: string[],
): ComponentLoader {
  if (matches.length > 0) {
    matches.sort((a, b) => a.priority - b.priority);
    return matches[0].loader;
  }

  return getFallbackComponent('index');
}

/**
 * 在指定应用下匹配视图
 *
 * @param appName           应用名，如 ProcessCard
 * @param viewPathSegments  视图路径分段，如 ['ProcessCard']
 */
function findMatchingView(
  appName: string,
  viewPathSegments: string[],
): ComponentLoader {
  const candidates = buildViewDirCandidates([
    viewPathSegments,
    [appName, ...viewPathSegments],
  ]);
  const matches = scanViewModules(candidates);
  return pickBestMatch(matches, appName, viewPathSegments);
}

/**
 * 1~2段路径：无应用名，遍历所有已知应用，找最佳匹配
 */
function resolveViewComponent(
  segments: string[],
): ComponentLoader {
  // 先试 segments 本身作为视图目录
  const directCandidates = buildViewDirCandidates([segments]);
  let matches = scanViewModules(directCandidates);
  if (matches.length > 0) return pickDirectMatch(matches, segments);

  // 再试 {knownApp} + segments 组合
  const allCombinations: string[][] = knownAppNames.map(
    (app) => [app, ...segments],
  );
  const comboCandidates = buildViewDirCandidates(allCombinations);
  matches = scanViewModules(comboCandidates);
  return pickDirectMatch(matches, segments);
}

/**
 * 判断指定路径是否存在自定义视图（非 AutoPage 后备）。
 * 用于「无菜单匹配」但 MVC 中仍可被链接访问到的隐藏页（如 Configs/ConfigData）。
 */
export function hasMatchingCustomView(path: string): boolean {
  const segments = path.replace(/^\/+/, '').split('/').filter(Boolean);
  if (segments.length === 0) return false;

  if (segments.length >= 3) {
    const [appName, ...viewPathSegments] = segments;
    const candidates = buildViewDirCandidates([
      viewPathSegments,
      [appName, ...viewPathSegments],
    ]);
    return scanViewModules(candidates).length > 0;
  }

  // 1~2段：先直接匹配
  const directCandidates = buildViewDirCandidates([segments]);
  if (scanViewModules(directCandidates).length > 0) return true;

  // 再拼接已知应用名
  const allCombinations: string[][] = knownAppNames.map(
    (app) => [app, ...segments],
  );
  const comboCandidates = buildViewDirCandidates(allCombinations);
  return scanViewModules(comboCandidates).length > 0;
}

/**
 * 获取后备组件（无匹配视图时使用）
 */
function getFallbackComponent(type: 'index' | 'form'): ComponentLoader {
  return () => Promise.resolve({ default: type === 'index' ? AutoPage : FormView });
}

/**
 * 注册菜单路由的返回结果
 */
export interface RegisterMenuRoutesResult {
  /** 当前路径是否需要重新导航（路由刚注册且正在访问） */
  currentPathNeedsRefresh: boolean;
}

/**
 * 将菜单标题与图标写入已由业务静态接管的同名路由。
 *
 * 静态接管页（如 cube-admin 的角色/数据库页）只登记了组件，没有页面标题；
 * 若菜单注册遇到同路径就直接跳过，页签只能回退到 `admin-role` 这类内部路由名。
 * 这里用菜单的显示名补齐路由 meta，让页签、面包屑与侧栏使用同一个名称。
 *
 * @param record 已注册的路由记录
 * @param menu 同路径的菜单项
 */
function applyMenuMeta(record: RouteRecordNormalized, menu: FlatMenuItem): void {
  const meta = { ...record.meta } as Record<string, unknown>;
  const title = (menu.title || menu.name || '').trim();
  if (title) meta.title = title;
  if (menu.icon) meta.icon = menu.icon;
  record.meta = meta;
}

/**
 * 将菜单叶子节点批量注册为动态路由。
 *
 * 优先级说明：
 *   - 已存在路径（应用级预注册）不重复注册，只把菜单标题/图标补进路由 meta
 *   - 每个菜单叶子节点默认使用框架 index.vue / form.vue
 *
 * @param router        Vue Router 实例
 * @param menus         已拍平的菜单列表（来自 menuStore.flatMenus）
 * @param currentPath   可选：当前访问的路径，用于判断是否需要重新导航
 * @returns 注册结果，包含是否需要重新导航
 */
export function registerMenuRoutes(
  router: Router,
  menus: FlatMenuItem[],
  currentPath?: string,
): RegisterMenuRoutesResult {
  // 读取路由命名风格配置
  const { router: { routeNamingStyle } } = getConfig();
  const toStyle: RouteNamingStyle = routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';

  // 已注册路由：用于「同 path 已被任何先注册者占用则不重复注册」（静态表、外部路由、早先的菜单）
  // 说明：本表与路由优先级中心（routeOverride）职责不同，不要合并——
  //   - existingRoutes：按**精确 path** 去重，避免重复注册产生永不命中的死路由；
  //   - addFrameworkRoute：按**归一化 path / name** 判定外部声明，让业务能接管框架路由。
  const existingRoutes = new Map(router.getRoutes().map((route) => [route.path, route]));

  // 筛选叶子节点：没有其他 menu 以其 id 为 parentId 的即为叶子
  const parentIds = new Set(menus.map((m) => m.parentId).filter(Boolean));
  const leafMenus = menus.filter((m) => !parentIds.has(m.id) && m.path);

  // 需要重新导航的路径（刚添加的动态路由）
  const pendingNavigations: string[] = [];

  for (const menu of leafMenus) {
    // 站外菜单由浏览器整页打开，不注册前端路由
    if (isExternalUrl(menu.path)) continue;

    // 根据配置风格转换路径
    const normalizedPath = normalizeMenuUrl(menu.path, toStyle);
    const existingRoute = existingRoutes.get(normalizedPath);
    if (existingRoute) {
      // 已被先注册者占用：不重复注册，但菜单显示名是页面标题的可信来源，补进路由 meta。
      // 路由对象可能来自外部静态表（title 为 getter），因此替换整个 meta 而不是直接改 title。
      applyMenuMeta(existingRoute, menu);
      continue;
    }

    // 带 menuDynamic 标记的静态参数路由（如 /DataStudio/Data/:name）承接同形态菜单 URL：
    // 不注册精确菜单路由（否则会压过参数路由并回落 AutoPage），只把菜单元信息写回命中的静态路由
    let dynamicRecord: RouteRecordNormalized | undefined;
    try {
      const resolved = router.resolve(normalizedPath);
      const last = resolved.matched[resolved.matched.length - 1];
      if (last && (last.meta as Record<string, unknown> | undefined)?.menuDynamic === true) dynamicRecord = last;
    } catch {
      // 非法菜单地址按原有流程处理
    }
    if (dynamicRecord) {
      dynamicRecord.meta = {
        ...dynamicRecord.meta,
        menuId: menu.id,
        originalPath: menu.path,
      } as typeof dynamicRecord.meta;
      applyMenuMeta(dynamicRecord, menu);
      continue;
    }

    // 走框架侧收口：命中外部声明（业务应用 externalRoutes）的同形态路由时让位
    addFrameworkRoute(
      {
        path: normalizedPath,
        name: `menu-${menu.name || menu.id}`,
        component: resolvePageComponent(menu.path),
        meta: {
          auth: true,
          menuId: menu.id,
          title: menu.title ?? menu.name,
          originalPath: menu.path, // 保留原始路径用于调试
        },
      },
      router,
    );

    // 记录刚添加的动态路由
    pendingNavigations.push(normalizedPath);
  }

  // 判断当前路径是否需要重新导航（使用相同的命名风格转换）
  const currentPathNeedsRefresh = !!(
    currentPath && pendingNavigations.includes(normalizeMenuUrl(currentPath, toStyle))
  );

  return { currentPathNeedsRefresh };
}
