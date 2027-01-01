/**
 * 数据工坊 E2E 共享工具：管理员登录、接口建数与清理、唯一命名。
 *
 * 测试数据统一使用 E2E_ 前缀 + 时间戳 + 随机串，自建自清；
 * 接口调用走独立 APIRequestContext（不依赖页面 Cookie），Bearer token 直连后端。
 */
import { expect, request as playwrightRequest, type APIRequestContext } from '@playwright/test';

export const apiBase = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';

export interface JsonResult<T = unknown> {
  status: number;
  ok: boolean;
  body: { code?: number; message?: string; data?: T; page?: { totalCount?: number } } & Record<string, unknown>;
}

export function uniqueName(prefix: string): string {
  return `E2E_${prefix}_${Date.now()}_${Math.random().toString(36).slice(2, 7)}`;
}

/**
 * 创建一个直连后端的 APIRequestContext。
 * 显式清空 storageState：测试工程默认带管理员登录态，若继承其 Cookie，
 * 接口会优先按管理员 Cookie 认证，Bearer 令牌（尤其普通用户令牌）会被覆盖。
 */
export async function createApiContext(): Promise<APIRequestContext> {
  return playwrightRequest.newContext({
    baseURL: apiBase,
    ignoreHTTPSErrors: true,
    timeout: 30000,
    storageState: { cookies: [], origins: [] },
  });
}

/** 管理员登录并取回访问令牌（兼容 accessToken/access_token/Token 三种字段） */
export async function adminToken(api: APIRequestContext): Promise<string> {
  const res = await api.post('/Auth/Login', { data: { username: 'admin', password: 'admin' } });
  expect(res.ok(), `管理员登录失败: ${res.status()}`).toBeTruthy();
  const body = await res.json();
  expect(body.code, JSON.stringify(body).slice(0, 300)).toBe(0);
  const token = body.data?.accessToken || body.data?.access_token || body.data?.Token;
  expect(token, '登录响应缺少访问令牌').toBeTruthy();
  return token as string;
}

/** 管理员（或指定账号）登录，测试权限场景用 */
export async function loginAs(
  api: APIRequestContext,
  username: string,
  password: string,
): Promise<{ token?: string; status: number; body: Record<string, unknown> }> {
  const res = await api.post('/Auth/Login', { data: { username, password } });
  let body: Record<string, unknown> = {};
  try {
    body = await res.json();
  } catch {
    body = {};
  }
  const data = (body.data ?? {}) as Record<string, unknown>;
  const token = (data.accessToken || data.access_token || data.Token) as string | undefined;
  return { token, status: res.status(), body };
}

export function authHeader(token: string): Record<string, string> {
  return { Authorization: `Bearer ${token}` };
}

/** 发起请求并返回状态与解析后的响应体，不抛断言 */
export async function rawApi(
  api: APIRequestContext,
  token: string,
  method: 'get' | 'post' | 'put' | 'delete',
  path: string,
  data?: unknown,
): Promise<JsonResult> {
  const res = await api.fetch(path, {
    method: method.toUpperCase(),
    headers: { ...authHeader(token), ...(data !== undefined ? { 'Content-Type': 'application/json' } : {}) },
    data,
  });
  let body: JsonResult['body'] = {};
  const text = await res.text();
  try {
    body = text ? JSON.parse(text) : {};
  } catch {
    body = { raw: text };
  }
  return { status: res.status(), ok: res.ok(), body };
}

/** 调用接口并断言 HTTP 成功且业务 code=0，返回 data */
export async function apiData<T = unknown>(
  api: APIRequestContext,
  token: string,
  method: 'get' | 'post' | 'put' | 'delete',
  path: string,
  data?: unknown,
): Promise<T> {
  const result = await rawApi(api, token, method, path, data);
  expect(
    result.ok,
    `${method.toUpperCase()} ${path} 失败: HTTP ${result.status} ${JSON.stringify(result.body).slice(0, 400)}`,
  ).toBeTruthy();
  expect(result.body.code, `${method.toUpperCase()} ${path} 业务码 ${result.body.code}: ${JSON.stringify(result.body).slice(0, 400)}`).toBe(0);
  return result.body.data as T;
}

/** 清理专用：容忍失败，避免清理异常掩盖真正的断言失败 */
export async function tryApi(
  api: APIRequestContext,
  token: string,
  method: 'get' | 'post' | 'put' | 'delete',
  path: string,
  data?: unknown,
): Promise<void> {
  try {
    await rawApi(api, token, method, path, data);
  } catch {
    // 已删除或服务不可用时忽略
  }
}

/** 轮询直到 fn 返回真值 */
export async function pollUntil<T>(
  fn: () => Promise<T | undefined | null | false>,
  description: string,
  timeoutMs = 20000,
  intervalMs = 300,
): Promise<T> {
  const deadline = Date.now() + timeoutMs;
  let last: unknown;
  while (Date.now() < deadline) {
    try {
      const value = await fn();
      if (value) return value;
      last = value;
    } catch (err) {
      last = err;
    }
    await new Promise((resolve) => setTimeout(resolve, intervalMs));
  }
  throw new Error(`等待超时: ${description}; 最后结果: ${String(last)}`);
}

/** 轮询直到 fn 返回 falsy（用于确认接口已删除） */
export async function pollUntilGone(
  fn: () => Promise<unknown>,
  description: string,
  timeoutMs = 20000,
  intervalMs = 300,
): Promise<void> {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    try {
      const value = await fn();
      if (!value) return;
    } catch {
      // 查询异常视作已删除
    }
    await new Promise((resolve) => setTimeout(resolve, intervalMs));
  }
  throw new Error(`等待超时: ${description}`);
}

export interface ColumnSeed {
  TableId: number;
  Name: string;
  DisplayName: string;
  DataType: string;
  Length?: number;
  PrimaryKey?: boolean;
  IsRequired?: boolean;
  Sensitive?: boolean;
  ShowInList?: boolean;
  ShowInSearch?: boolean;
  ShowInAddForm?: boolean;
  ShowInEditForm?: boolean;
  ShowInDetailForm?: boolean;
  Sort?: number;
  Enable?: boolean;
}

/** 建列，返回新列 Id */
export async function createColumn(api: APIRequestContext, token: string, column: ColumnSeed): Promise<number> {
  const created = await apiData<{ id: number }>(api, token, 'post', '/api/DataStudio/StudioColumn', column);
  expect(created?.id, `字段 ${column.Name} 创建失败`).toBeTruthy();
  return created.id;
}

/** 按列、表顺序清理（先删字段再删表） */
export async function cleanupTable(
  api: APIRequestContext,
  token: string,
  tableId?: number,
  columnIds?: number[],
): Promise<void> {
  for (const id of columnIds ?? []) {
    await tryApi(api, token, 'delete', `/api/DataStudio/StudioColumn/${id}`);
  }
  if (tableId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioTable/${tableId}`);
}

/** 提取错误提示文本（兼容响应信封与直接消息） */
export function messageOf(result: JsonResult): string {
  return String(result.body.message ?? result.body.raw ?? JSON.stringify(result.body));
}
