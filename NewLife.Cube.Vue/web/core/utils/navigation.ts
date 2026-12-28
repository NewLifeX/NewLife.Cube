/**
 * 通用链接导航
 *
 * 站内地址默认交给 vue-router，避免把整个 Vue 应用重新加载；
 * 站外地址、哈希和带协议的地址仍交给浏览器处理。
 */
import { getConfig } from '../configure';
import { gotoPage } from './router';
import { isExternalUrl, normalizeMenuUrl, type RouteNamingStyle } from './url';

/** 链接打开选项 */
export interface OpenLinkOptions {
  /** 在新浏览器标签打开，当前页面保持不变 */
  newTab?: boolean;
}

const URL_SCHEME = /^[a-z][a-z\d+.-]*:/i;

/**
 * 判断地址是否由 SPA 路由接管。
 *
 * @param url 链接地址
 * @returns 站内页面路径返回 true；外链、带协议地址、仅 hash 或 query 的地址返回 false
 */
export function isInAppUrl(url?: string | null): url is string {
  if (!url) return false;
  if (isExternalUrl(url) || URL_SCHEME.test(url)) return false;
  return !url.startsWith('#') && !url.startsWith('?');
}

/**
 * 按当前路由命名风格归一化站内地址；站外地址原样返回。
 *
 * @param url 链接地址
 * @returns 可在当前应用打开的地址
 */
export function resolveLinkUrl(url: string): string {
  if (!isInAppUrl(url)) return url;
  const style: RouteNamingStyle = getConfig().router?.routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';
  return normalizeMenuUrl(url, style);
}

/**
 * 打开链接。
 *
 * 默认站内地址走 vue-router，当前页面不重建，RootLayout 自动维护应用内页签；
 * 站外地址仍整页跳转。指定 `newTab` 时改用新浏览器标签打开，当前页面保持不变。
 *
 * @param url 链接地址
 * @param options 打开选项
 * @returns 是否执行了打开动作
 */
export function openLink(url?: string | null, options: OpenLinkOptions = {}): boolean {
  if (!url) return false;
  const inApp = isInAppUrl(url);
  const targetUrl = resolveLinkUrl(url);

  if (options.newTab) {
    window.open(targetUrl, '_blank', 'noopener,noreferrer');
    return true;
  }
  if (inApp) {
    gotoPage(targetUrl);
    return true;
  }

  window.location.assign(targetUrl);
  return true;
}
