/**
 * 自定义 HTML 沙箱纯逻辑：CSP 注入、消息协议校验与参数清洗。
 * 页面内容只允许在 sandbox="allow-scripts" 的 iframe 中运行，绝不同源。
 */

export const SANDBOX_ALLOW = 'allow-scripts';

export const SANDBOX_CSP = [
  "default-src 'none'",
  "script-src 'unsafe-inline'",
  "style-src 'unsafe-inline'",
  "img-src data: blob:",
  'font-src data:',
  "connect-src 'none'",
  "frame-src 'none'",
  "object-src 'none'",
  "media-src 'none'",
  "worker-src 'none'",
  "base-uri 'none'",
  "form-action 'none'",
].join('; ');

export interface DataStudioBridgeQueryMessage {
  source: 'datastudio';
  type: 'query';
  requestId: string;
  name: string;
  params?: unknown;
}

export interface DataStudioBridgeResultMessage {
  source: 'datastudio-host';
  type: 'query-result';
  requestId: string;
  ok: boolean;
  data?: unknown;
  error?: string;
}

const PARAM_NAME = /^[A-Za-z_][A-Za-z0-9_]*$/;
const MAX_PARAMS = 30;
const MAX_STRING = 2000;

/** 把 CSP meta 注入 HTML 头部；返回值可直接作为 iframe srcdoc */
export function buildSandboxDocument(content: string): string {
  const html = typeof content === 'string' ? content : '';
  const meta = `<meta http-equiv="Content-Security-Policy" content="${SANDBOX_CSP}">\n<meta charset="utf-8">`;
  if (/<head[^>]*>/i.test(html)) {
    return html.replace(/<head[^>]*>/i, (match) => `${match}\n${meta}`);
  }
  if (/<html[^>]*>/i.test(html)) {
    return html.replace(/<html[^>]*>/i, (match) => `${match}\n<head>${meta}</head>`);
  }
  return `<!DOCTYPE html><html><head>${meta}</head><body>${html}</body></html>`;
}

/** 查询编码是否在页面的动作白名单内 */
export function isAllowedQuery(name: unknown, allowList: readonly string[] | null | undefined): name is string {
  if (typeof name !== 'string' || !name) return false;
  if (!Array.isArray(allowList) || allowList.length === 0) return false;
  return allowList.includes(name);
}

/** 判断消息是否符合 iframe → 宿主的查询协议 */
export function isBridgeQueryMessage(raw: unknown): raw is DataStudioBridgeQueryMessage {
  if (!raw || typeof raw !== 'object') return false;
  const data = raw as Record<string, unknown>;
  return (
    data.source === 'datastudio' &&
    data.type === 'query' &&
    typeof data.requestId === 'string' &&
    data.requestId.length > 0 &&
    data.requestId.length <= 64 &&
    typeof data.name === 'string' &&
    data.name.length > 0 &&
    data.name.length <= 100
  );
}

/** 清洗 iframe 传入的查询参数；非法结构或值类型返回 null */
export function sanitizeBridgeParams(raw: unknown): Record<string, string | number | boolean> | null {
  if (raw === undefined || raw === null) return {};
  if (typeof raw !== 'object' || Array.isArray(raw)) return null;

  const entries = Object.entries(raw as Record<string, unknown>);
  if (entries.length > MAX_PARAMS) return null;

  const result: Record<string, string | number | boolean> = {};
  for (const [key, value] of entries) {
    if (!PARAM_NAME.test(key) || key.length > 80) return null;
    if (typeof value === 'boolean') {
      result[key] = value;
    } else if (typeof value === 'number') {
      if (!Number.isFinite(value)) return null;
      result[key] = value;
    } else if (typeof value === 'string') {
      if (value.length > MAX_STRING) return null;
      result[key] = value;
    } else if (value === null || value === undefined) {
      continue;
    } else {
      return null;
    }
  }
  return result;
}

/** 把清洗后的参数转为查询接口要求的字符串值字典 */
export function stringifyBridgeParams(
  params: Record<string, string | number | boolean>,
): Record<string, string> {
  const result: Record<string, string> = {};
  for (const [key, value] of Object.entries(params)) result[key] = String(value);
  return result;
}

/** 构造宿主 → iframe 的查询结果消息 */
export function buildQueryResultMessage(
  requestId: string,
  ok: boolean,
  payload: { data?: unknown; error?: string },
): DataStudioBridgeResultMessage {
  return {
    source: 'datastudio-host',
    type: 'query-result',
    requestId,
    ok,
    ...(ok ? { data: payload.data } : { error: payload.error || '查询失败' }),
  };
}

/** 构造宿主 → iframe 的上下文消息 */
export function buildContextMessage(page: { code: string; displayName?: string; version?: number }) {
  return {
    source: 'datastudio-host',
    type: 'context',
    page: {
      code: page?.code || '',
      displayName: page?.displayName || page?.code || '',
      version: page?.version ?? 0,
    },
  };
}
