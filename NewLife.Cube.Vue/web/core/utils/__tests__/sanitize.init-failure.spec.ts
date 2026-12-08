/**
 * 浏览器环境初始化失败回归
 *
 * 浏览器里净化器不可用时必须抛出明确错误，不能静默返回空串，
 * 否则内容会无声消失、难以发现安全边界失效。
 */
import { describe, expect, it, vi } from 'vitest';

describe('sanitizeHtml 浏览器环境初始化失败', () => {
  it('应该抛出明确错误 当 DOMPurify 默认导出不可调用时', async () => {
    vi.resetModules();
    vi.doMock('dompurify', () => ({ default: {} }));
    const { sanitizeHtml } = await import('../sanitize');

    expect(() => sanitizeHtml('<p>正文</p>')).toThrow(/DOMPurify init failed/);

    vi.doUnmock('dompurify');
    vi.resetModules();
  });

  it('应该抛出明确错误 当净化实例缺少必要方法时', async () => {
    vi.resetModules();
    vi.doMock('dompurify', () => ({ default: () => ({}) }));
    const { sanitizeHtml } = await import('../sanitize');

    expect(() => sanitizeHtml('<p>正文</p>')).toThrow(/missing required methods/);

    vi.doUnmock('dompurify');
    vi.resetModules();
  });
});
