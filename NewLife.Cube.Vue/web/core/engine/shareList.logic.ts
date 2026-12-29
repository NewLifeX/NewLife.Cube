import type { ListShareResult } from './types';

const CREDENTIAL = /^(share|token|access_token|refresh_token|authorization|act)$/i;

/** 从路由查询里读取分享凭据。数组取第一项，空值或非字符串视为没有 */
export function readShareToken(value: unknown): string {
  const raw = Array.isArray(value) ? value[0] : value;
  return typeof raw === 'string' ? raw : '';
}

/** 列表请求里不能带上的凭据参数 */
export function stripCredentialParams(params: Record<string, unknown>): Record<string, unknown> {
  const next: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(params)) {
    if (CREDENTIAL.test(key) || key.startsWith('_')) continue;
    if (value === undefined || value === null || value === '') continue;
    next[key] = value;
  }
  return next;
}

/** 把后端返回的页面路径补成可复制的绝对地址。已经是绝对地址时原样返回 */
export function toAbsoluteShareUrl(path: string, origin: string): string {
  if (!path) return '';
  if (/^https?:\/\//i.test(path)) return path;
  const base = origin.replace(/\/$/, '');
  return base + (path.startsWith('/') ? path : `/${path}`);
}

/** 从分享接口的业务体里取出链接。缺 url 或 token 时返回 null */
export function readSharePayload(res: unknown, origin = ''): ListShareResult | null {
  if (!res || typeof res !== 'object') return null;
  const body = res as { data?: unknown; url?: unknown; expire?: unknown; token?: unknown };
  const data = (body.data && typeof body.data === 'object' ? body.data : body) as {
    url?: unknown;
    expire?: unknown;
    token?: unknown;
  };
  const url = typeof data.url === 'string' ? data.url : '';
  const token = typeof data.token === 'string' ? data.token : '';
  if (!url || !token) return null;
  const expire = data.expire == null ? '' : String(data.expire);
  return { url: toAbsoluteShareUrl(url, origin), expire, token };
}
