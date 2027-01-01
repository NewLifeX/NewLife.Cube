import { describe, expect, it } from 'vitest';
import {
  buildContextMessage,
  buildQueryResultMessage,
  buildSandboxDocument,
  isAllowedQuery,
  isBridgeQueryMessage,
  SANDBOX_ALLOW,
  SANDBOX_CSP,
  sanitizeBridgeParams,
  stringifyBridgeParams,
} from './htmlSandbox.logic';

describe('htmlSandbox.logic', () => {
  it('iframe sandbox 只允许脚本，不允许同源、顶层跳转和弹窗', () => {
    expect(SANDBOX_ALLOW).toBe('allow-scripts');
    expect(SANDBOX_ALLOW).not.toContain('allow-same-origin');
    expect(SANDBOX_ALLOW).not.toContain('allow-top-navigation');
    expect(SANDBOX_ALLOW).not.toContain('allow-popups');
    expect(SANDBOX_ALLOW).not.toContain('allow-forms');
  });

  it('CSP 禁止外部连接、嵌套页面与对象执行', () => {
    expect(SANDBOX_CSP).toContain("default-src 'none'");
    expect(SANDBOX_CSP).toContain("connect-src 'none'");
    expect(SANDBOX_CSP).toContain("frame-src 'none'");
    expect(SANDBOX_CSP).toContain("object-src 'none'");
    expect(SANDBOX_CSP).not.toContain('unsafe-eval');
  });

  it('把 CSP meta 注入 head，或在缺少 head 时补齐', () => {
    const withHead = buildSandboxDocument('<html><head><title>x</title></head><body></body></html>');
    expect(withHead).toContain('Content-Security-Policy');
    expect(withHead.indexOf('Content-Security-Policy')).toBeLessThan(withHead.indexOf('<title>'));

    const noHead = buildSandboxDocument('<html><body><h1>Hi</h1></body></html>');
    expect(noHead).toContain('<head>');
    expect(noHead).toContain('Content-Security-Policy');

    const fragment = buildSandboxDocument('<div>Hi</div>');
    expect(fragment).toContain('<!DOCTYPE html>');
    expect(fragment).toContain('Content-Security-Policy');
    expect(fragment).toContain('<div>Hi</div>');
  });

  it('动作白名单严格匹配查询编码', () => {
    expect(isAllowedQuery('orders', ['orders', 'sales'])).toBe(true);
    expect(isAllowedQuery('orders2', ['orders', 'sales'])).toBe(false);
    expect(isAllowedQuery('constructor', [])).toBe(false);
    expect(isAllowedQuery(123, ['123'])).toBe(false);
    expect(isAllowedQuery('orders', null)).toBe(false);
  });

  it('只接受结构化查询消息', () => {
    expect(isBridgeQueryMessage({ source: 'datastudio', type: 'query', requestId: 'r1', name: 'orders' })).toBe(true);
    expect(isBridgeQueryMessage({ source: 'other', type: 'query', requestId: 'r1', name: 'orders' })).toBe(false);
    expect(isBridgeQueryMessage({ source: 'datastudio', type: 'navigate', requestId: 'r1', name: 'orders' })).toBe(false);
    expect(isBridgeQueryMessage({ source: 'datastudio', type: 'query', requestId: '', name: 'orders' })).toBe(false);
    expect(isBridgeQueryMessage({ source: 'datastudio', type: 'query', requestId: 'r1', name: '' })).toBe(false);
    expect(isBridgeQueryMessage(null)).toBe(false);
    expect(isBridgeQueryMessage('x')).toBe(false);
  });

  it('参数清洗只允许基础类型与安全键名，限制数量与长度', () => {
    expect(sanitizeBridgeParams(undefined)).toEqual({});
    expect(sanitizeBridgeParams({ status: 'Open', page: 2, paid: false })).toEqual({
      status: 'Open',
      page: 2,
      paid: false,
    });
    expect(sanitizeBridgeParams({ 'bad-key': 'x' })).toBeNull();
    expect(sanitizeBridgeParams({ a: { nested: true } })).toBeNull();
    expect(sanitizeBridgeParams({ a: Number.NaN })).toBeNull();
    expect(sanitizeBridgeParams({ a: 'x'.repeat(2001) })).toBeNull();
    expect(sanitizeBridgeParams([])).toBeNull();

    const many: Record<string, number> = {};
    for (let i = 0; i < 31; i++) many[`k${i}`] = i;
    expect(sanitizeBridgeParams(many)).toBeNull();
    expect(stringifyBridgeParams({ status: 'Open', page: 2, paid: false })).toEqual({
      status: 'Open',
      page: '2',
      paid: 'false',
    });
  });

  it('结果消息与上下文消息结构固定', () => {
    expect(buildQueryResultMessage('r1', true, { data: { rows: [] } })).toEqual({
      source: 'datastudio-host',
      type: 'query-result',
      requestId: 'r1',
      ok: true,
      data: { rows: [] },
    });
    expect(buildQueryResultMessage('r2', false, { error: 'denied' })).toEqual({
      source: 'datastudio-host',
      type: 'query-result',
      requestId: 'r2',
      ok: false,
      error: 'denied',
    });
    expect(buildContextMessage({ code: 'p1', displayName: '页面', version: 2 })).toEqual({
      source: 'datastudio-host',
      type: 'context',
      page: { code: 'p1', displayName: '页面', version: 2 },
    });
  });
});
