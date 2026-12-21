/**
 * 登录页背景图读取与安全校验
 *
 * Vue 皮肤管理员在「Vue 皮肤设置」里配置的登录背景，通过匿名接口
 * `GET /api/Cube/Vue/LoginBackground` 读取。背景地址最终会写入内联
 * `background-image: url("...")`，因此在客户端再次校验：只接受 HTTPS 地址或
 * 站内绝对路径，拒绝 javascript:、data:、协议相对地址与引号 / 控制字符。
 * 请求失败或地址非法时返回空字符串，由登录壳层回退到内置山水渐变背景。
 */
import { resolveRequestUrl } from '@newlifex/cube';

/** 背景地址最大长度，与后端 VueController 的限制保持一致 */
const MAX_URL_LENGTH = 2048;

/** 仅允许 https:// 或站内绝对路径（单个斜杠开头，不接受 //host） */
const ALLOWED_URL = /^(?:https:\/\/|\/(?!\/))[^\s"'\\<>]+$/i;

/** 控制字符（换行、制表等会破坏样式声明） */
function hasControlChars(value: string): boolean {
  for (let i = 0; i < value.length; i++) {
    const code = value.charCodeAt(i);
    if (code <= 0x1f || code === 0x7f) return true;
  }
  return false;
}

/** 读取登录背景请求的可选参数 */
export interface LoginBackgroundRequestOptions {
  /** 实体接口基础地址；留空表示同源 */
  baseUrl?: string;
  /** 当前界面语言，作为 Accept-Language 发送 */
  locale?: string;
  /** 可注入的 fetch 实现，便于单元测试 */
  fetchImpl?: typeof fetch;
}

/**
 * 校验登录背景地址
 *
 * @param value 后端返回或站点配置中的背景地址
 * @returns 合法地址（去除首尾空白）；非法或空值返回空字符串
 */
export function sanitizeLoginBackground(value: unknown): string {
  if (typeof value !== 'string') return '';
  const url = value.trim();
  if (!url || url.length > MAX_URL_LENGTH) return '';
  if (hasControlChars(url)) return '';
  if (!ALLOWED_URL.test(url)) return '';
  return url;
}

/**
 * 组装登录背景接口地址
 *
 * 与 `resolveRequestUrl` 的 `/api` 拼接规则保持一致；同源部署得到
 * `/api/Cube/Vue/LoginBackground`，跨域部署带上基础主机并保留 `/api`。
 *
 * @param baseUrl 实体接口基础地址
 * @returns 登录背景匿名接口地址
 */
export function getLoginBackgroundUrl(baseUrl?: string): string {
  return resolveRequestUrl(String(baseUrl || ''), '/api/Cube/Vue/LoginBackground');
}

/**
 * 读取并校验登录背景
 *
 * 任何异常（网络失败、非 2xx、响应结构不符）都视为无自定义背景，
 * @param options 请求参数与测试注入
 * @returns 安全的背景地址；失败或非法时返回空字符串
 */
export async function fetchLoginBackground(options: LoginBackgroundRequestOptions = {}): Promise<string> {
  const fetchImpl =
    options.fetchImpl ??
    (typeof fetch === 'function' ? (input: RequestInfo | URL, init?: RequestInit) => fetch(input, init) : undefined);
  if (!fetchImpl) return '';

  try {
    const response = await fetchImpl(getLoginBackgroundUrl(options.baseUrl), {
      credentials: 'same-origin',
      headers: { 'Accept-Language': options.locale || 'zh-CN' },
    });
    if (!response.ok) return '';

    const payload = (await response.json()) as {
      code?: unknown;
      data?: { loginBackground?: unknown } | null;
    } | null;
    if (payload?.code !== 0) return '';

    return sanitizeLoginBackground(payload.data?.loginBackground);
  } catch {
    // 离线、接口未安装或响应不是 JSON 时回退内置背景，不阻塞登录页
    return '';
  }
}
