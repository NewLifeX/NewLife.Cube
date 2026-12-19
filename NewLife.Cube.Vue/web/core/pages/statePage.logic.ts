/**
 * 状态页的纯逻辑 / DOM 小工具：读取错误编号、复制到剪贴板、判断是否有可回退的历史。
 */

/**
 * 从路由 query 读取可展示的错误编号（traceId / errorCode 等），限制长度避免异常长文本。
 * 没有提供时返回空串，页面不展示「假编号」。
 * @param query 当前路由 query
 */
export function readTraceCode(query: Record<string, unknown> | null | undefined): string {
  if (!query) return '';
  const raw = query.traceId ?? query.traceID ?? query.errorCode ?? query.errorId;
  const value = Array.isArray(raw) ? raw[0] : raw;
  if (typeof value !== 'string' && typeof value !== 'number') return '';
  return String(value).trim().slice(0, 80);
}

/**
 * 把文本写入剪贴板：优先 Clipboard API，不可用时退回临时 textarea + execCommand。
 * @param text 要复制的文本
 * @returns 是否复制成功
 */
export async function copyTextToClipboard(text: string): Promise<boolean> {
  const value = String(text ?? '').trim();
  if (!value) return false;

  try {
    if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(value);
      return true;
    }
  } catch {
    // 权限被拒或非安全上下文，继续尝试旧式复制
  }

  if (typeof document === 'undefined') return false;
  try {
    const area = document.createElement('textarea');
    area.value = value;
    area.setAttribute('readonly', '');
    area.style.position = 'fixed';
    area.style.opacity = '0';
    document.body.appendChild(area);
    area.select();
    const ok = typeof document.execCommand === 'function' && document.execCommand('copy');
    area.remove();
    return ok;
  } catch {
    return false;
  }
}

/** 读取 history.state.back：有站内上一页才调用 router.back()，否则回工作台 */
export function readHistoryBack(state: unknown): string | null {
  if (!state || typeof state !== 'object') return null;
  const back = (state as { back?: unknown }).back;
  return typeof back === 'string' && back.length > 0 ? back : null;
}
