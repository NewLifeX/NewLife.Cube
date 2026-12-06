/** 从异常里取 HTTP 状态。拦截器可能把状态放在 response 或自身上 */
export function readHttpStatus(err: unknown): number {
  const e = err as { response?: { status?: number }; status?: number };
  return e?.response?.status ?? e?.status ?? 0;
}
