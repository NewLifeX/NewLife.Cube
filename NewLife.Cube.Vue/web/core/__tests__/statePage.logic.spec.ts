import { describe, expect, it, vi } from 'vitest';
import { copyTextToClipboard, readHistoryBack, readTraceCode } from '../pages/statePage.logic';

describe('statePage.logic 状态页工具', () => {
  it('应读取 traceId / errorCode / errorId，并支持数组取值', () => {
    expect(readTraceCode({ traceId: 'TRACE-1' })).toBe('TRACE-1');
    expect(readTraceCode({ traceID: 'TRACE-2' })).toBe('TRACE-2');
    expect(readTraceCode({ errorCode: 'E-3' })).toBe('E-3');
    expect(readTraceCode({ errorId: ['E-4', 'E-5'] })).toBe('E-4');
    expect(readTraceCode({ traceId: 123 })).toBe('123');
    expect(readTraceCode({ traceId: '  ' })).toBe('');
    expect(readTraceCode({})).toBe('');
    expect(readTraceCode(null)).toBe('');
  });

  it('错误编号过长时截断到 80 字符', () => {
    expect(readTraceCode({ traceId: 'x'.repeat(200) })).toHaveLength(80);
  });

  it('仅有站内历史 back 才被认为是可回退', () => {
    expect(readHistoryBack({ back: '/previous' })).toBe('/previous');
    expect(readHistoryBack({ back: null })).toBeNull();
    expect(readHistoryBack({})).toBeNull();
    expect(readHistoryBack(null)).toBeNull();
    expect(readHistoryBack('back')).toBeNull();
  });

  it('复制应优先调用 Clipboard API，空文本直接失败', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } });

    await expect(copyTextToClipboard('  TRACE-9  ')).resolves.toBe(true);
    expect(writeText).toHaveBeenCalledWith('TRACE-9');
    await expect(copyTextToClipboard('')).resolves.toBe(false);
    await expect(copyTextToClipboard('   ')).resolves.toBe(false);
  });
});
