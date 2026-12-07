import { describe, expect, it } from 'vitest';
import { readHttpStatus } from './serverInfo.format';

describe('readHttpStatus', () => {
  it('读取 response.status', () => {
    expect(readHttpStatus({ response: { status: 403 } })).toBe(403);
  });

  it('没有状态时返回 0', () => {
    expect(readHttpStatus(new Error('x'))).toBe(0);
    expect(readHttpStatus(null)).toBe(0);
  });
});
