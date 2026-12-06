// @vitest-environment node
/**
 * 无 DOM 环境导入回归（发布包 SSR / Node 消费方）
 *
 * DOMPurify 的 hook 只能在浏览器环境注册；模块顶层不得触碰实例，
 * 否则 Node 直接 import 就会抛错。无 window 时保持返回空串。
 */
import { describe, expect, it } from 'vitest';

describe('sanitizeHtml 无 DOM 环境', () => {
  it('应该可导入且清洗返回空串 当 Node 中没有 window 时', async () => {
    expect(typeof window).toBe('undefined');
    const { sanitizeHtml } = await import('../sanitize');
    expect(sanitizeHtml('<p>正文</p><script>alert(1)</script>')).toBe('');
  });

  it('应该重复调用仍返回空串且不抛错', async () => {
    const { sanitizeHtml } = await import('../sanitize');
    expect(sanitizeHtml('<p>x</p>')).toBe('');
    expect(sanitizeHtml(null)).toBe('');
  });
});
