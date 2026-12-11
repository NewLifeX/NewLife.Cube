import { describe, expect, it } from 'vitest';
import {
  cardUrl,
  chartUrl,
  layoutStyle,
  mergeQuery,
  resolveCardLink,
  pickZone,
  splitCharts,
  stripQuery,
  unwrapData,
} from '../visual';
import type { CubeChartItem } from '../../engine/types';

describe('visual: 取数地址推导', () => {
  it('缺省按实体前缀推导 chart / stats 地址', () => {
    expect(chartUrl('/api/Admin/UserStat', { key: 'trend' })).toBe('/api/Admin/UserStat/chart/trend');
    expect(cardUrl('/api/Admin/User', { key: 'overview' })).toBe('/api/Admin/User/stats/overview');
  });

  it('显式 url 优先，相对路径拼到实体前缀下，绝对路径原样保留', () => {
    expect(chartUrl('/api/Admin/UserStat', { key: 'a', url: '/api/Sys/Monitor/chart/perf' })).toBe('/api/Sys/Monitor/chart/perf');
    expect(cardUrl('/api/Admin/User', { key: 'a', url: 'stats/overview' })).toBe('/api/Admin/User/stats/overview');
    expect(chartUrl('/api/Admin/UserStat', { key: 'a', url: 'perf' })).toBe('/api/Admin/UserStat/chart/perf');
    expect(chartUrl('/api/Admin/UserStat', { key: 'a', url: 'https://cdn.example.com/c' })).toBe('https://cdn.example.com/c');
  });
});

describe('visual: 查询参数', () => {
  it('以列表查询条件为底，叠加 url 自带查询串', () => {
    const params = mergeQuery({ Q: 'abc', pageIndex: 2 }, '/x/chart/trend?dtStart=2026-01-01');
    expect(params).toEqual({ Q: 'abc', pageIndex: 2, dtStart: '2026-01-01' });
  });

  it('stripQuery 去掉查询串但保留路径', () => {
    expect(stripQuery('/x/chart/trend?dtStart=1')).toBe('/x/chart/trend');
    expect(stripQuery('/x/chart/trend')).toBe('/x/chart/trend');
  });
});

describe('visual: 布局', () => {
  it('按 24 栅格输出 grid 样式', () => {
    expect(layoutStyle({ span: 6 })).toEqual({ gridColumn: 'span 6' });
    expect(layoutStyle({ row: 0, col: 12, span: 12, height: 320 })).toEqual({
      gridColumn: '13 / span 12',
      gridRow: '1',
      height: '320px',
    });
  });

  it('span 缺省 8 并收敛到 1~24', () => {
    expect(layoutStyle(undefined)).toEqual({ gridColumn: 'span 8' });
    expect(layoutStyle({ span: 99 })).toEqual({ gridColumn: 'span 24' });
    expect(layoutStyle({ span: 0 })).toEqual({ gridColumn: 'span 1' });
  });
});

describe('visual: 图表分类', () => {
  it('按 mode 拆分弹窗与常驻卡片，缺省为弹窗', () => {
    const items: CubeChartItem[] = [
      { key: 'a' },
      { key: 'b', mode: 'dialog' },
      { key: 'c', mode: 'card' },
    ];
    const { dialogs, cards } = splitCharts(items);
    expect(dialogs.map((e) => e.key)).toEqual(['a', 'b']);
    expect(cards.map((e) => e.key)).toEqual(['c']);
  });
});

describe('visual: 响应解包与链接', () => {
  it('兼容统一信封与已解包形态', () => {
    expect(unwrapData<{ a: number }>({ code: 0, data: { a: 1 } })).toEqual({ a: 1 });
    expect(unwrapData<{ a: number }>({ a: 1 })).toEqual({ a: 1 });
    expect(unwrapData(null)).toBeNull();
  });

  it('解析卡片链接占位符', () => {
    const values = { total: { value: '1,280' }, fail: { value: 12, change: '+3' } };
    expect(resolveCardLink('/Admin/User?status=1', values)).toBe('/Admin/User?status=1');
    expect(resolveCardLink('/Admin/Order?from={cards.total.value}', values)).toBe('/Admin/Order?from=1,280');
    expect(resolveCardLink('/Admin/Log?id={id}', values, { id: 7 })).toBe('/Admin/Log?id=7');
    expect(resolveCardLink(undefined, values)).toBeUndefined();
  });

  it('按 zone 分区：未声明视为 top，bottom 单独成组', () => {
    const items = [
      { key: 'a' },
      { key: 'b', zone: 'top' },
      { key: 'c', zone: 'bottom' },
    ];

    expect(pickZone(items, 'top').map((e) => e.key)).toEqual(['a', 'b']);
    expect(pickZone(items, 'bottom').map((e) => e.key)).toEqual(['c']);
  });

  it('按 zone 分区：空声明返回空数组，不抛异常', () => {
    expect(pickZone(undefined, 'top')).toEqual([]);
    expect(pickZone([], 'bottom')).toEqual([]);
  });
});
