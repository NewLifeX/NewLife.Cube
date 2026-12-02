import { gotoPage } from './router';
import { isExternalUrl, normalizeMenuUrl, type RouteNamingStyle } from './url';
import { getConfig } from '../configure';
import { useTabsStore } from '../stores/tabs';

/** 菜单打开方式 */
export type MenuTargetKind = 'none' | 'newWindow' | 'external' | 'route';

/** 菜单目标解析结果 */
export interface MenuTarget {
  /** none=无地址；newWindow=新窗口打开；external=整页跳转；route=SPA 路由 */
  kind: MenuTargetKind;
  /** 最终地址 */
  url: string;
}

/**
 * 解析菜单点击后的打开方式。
 *
 * 优先级：`NewWindow` > 站外地址 > 前端路由。
 * - `NewWindow=true`：菜单可在新窗口打开服务端页面（如非实体控制器的自定义页）；
 * - `http(s)://` 或 `//`：站外地址整页跳转，不进入 vue-router；
 * - 其余相对路径：SPA 前端路由。
 *
 * @param url 菜单地址
 * @param newWindow 菜单是否配置为新窗口打开
 * @returns 打开方式与地址
 */
export function resolveMenuTarget(url: string, newWindow?: boolean): MenuTarget {
  if (!url) return { kind: 'none', url: '' };
  if (newWindow) return { kind: 'newWindow', url };
  if (isExternalUrl(url)) return { kind: 'external', url };
  return { kind: 'route', url };
}

/**
 * 打开菜单对应的标签页
 *
 * 普通菜单通过路由跳转并自动将标签页加入 tabs store；
 * `NewWindow` 菜单新窗口打开，站外地址整页跳转（与 MVC 外壳行为对齐）。
 * 标签页的实际管理（去重、关闭等）由 tabs store 和 TabsView 组件完成，
 * RootLayout 的路由 watch 会自动将新路由添加为标签。
 *
 * @param options 打开标签页的配置项
 * @param options.url 标签页对应的URL路径
 * @param options.title 标签页的标题（可选）
 * @param options.newWindow 菜单是否配置为新窗口打开（Menu.NewWindow）
 */
export function openMenuTab(options: { url: string; title?: string; newWindow?: boolean }): void {
  const { url, title, newWindow } = options;
  const target = resolveMenuTarget(url, newWindow);

  if (target.kind === 'none') return;
  if (target.kind === 'newWindow') {
    window.open(target.url, '_blank', 'noopener,noreferrer');
    return;
  }
  if (target.kind === 'external') {
    window.location.href = target.url;
    return;
  }

  // 读取路由命名风格配置，确保与注册的路由匹配
  const { router: { routeNamingStyle } } = getConfig();
  const toStyle: RouteNamingStyle = routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';
  const normalizedUrl = normalizeMenuUrl(target.url, toStyle);

  // 使用路由跳转，RootLayout 的 watch 会自动把路由加入标签
  gotoPage(normalizedUrl);

  // 如果有明确标题，先预注入标签（路由 watch 也会更新）
  if (title) {
    const tabsStore = useTabsStore();
    tabsStore.addTab({
      path: normalizedUrl,
      fullPath: normalizedUrl,
      name: title,
      meta: { title },
      params: {},
      query: {},
      hash: '',
      matched: [],
      redirectedFrom: undefined,
    } as any);
  }

  console.log(`Opening tab: ${title || url}`);
}
