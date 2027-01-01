/**
 * 复制文本到剪贴板：优先使用 Clipboard API，失败时退回 execCommand。
 * 返回是否复制成功，由调用方给出成功或失败反馈。
 */
export async function copyTextToClipboard(text: string): Promise<boolean> {
  const value = text ?? '';
  if (!value) return false;
  try {
    if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(value);
      return true;
    }
  } catch {
    // Clipboard API 不可用或被拒绝时继续尝试降级方案
  }
  if (typeof document === 'undefined') return false;
  try {
    const area = document.createElement('textarea');
    area.value = value;
    area.setAttribute('readonly', 'readonly');
    area.style.position = 'fixed';
    area.style.left = '-9999px';
    document.body.appendChild(area);
    area.select();
    const ok = document.execCommand('copy');
    document.body.removeChild(area);
    return ok;
  } catch {
    return false;
  }
}
