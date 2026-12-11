import { describe, expect, it } from 'vitest';
import { readServerVisual } from './serverInfo.logic';

describe('readServerVisual', () => {
  it('解析统一业务体里的 cards/charts', () => {
    const visual = readServerVisual({
      code: 0,
      data: {
        cards: [{ key: 'threads', title: '线程数' }],
        charts: [{ key: 'memory', title: '内存', mode: 'card' }],
      },
    });

    expect(visual.cards).toHaveLength(1);
    expect(visual.cards[0].key).toBe('threads');
    expect(visual.charts[0].mode).toBe('card');
  });

  it('meta 缺失时返回空集合，不抛异常', () => {
    expect(readServerVisual(undefined)).toEqual({ cards: [], charts: [] });
    expect(readServerVisual(null)).toEqual({ cards: [], charts: [] });
  });

  it('忽略非对象条目，避免脏数据让渲染崩溃', () => {
    const visual = readServerVisual({ cards: [null, 'x', { key: 'a' }], charts: {} });
    expect(visual.cards).toHaveLength(1);
    expect(visual.charts).toEqual([]);
  });
});
