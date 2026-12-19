/**
 * 工作台 SVG 图表辅助函数单元测试
 *
 * 覆盖坐标生成、单点兜底、百分比与内存格式化。
 * 运行：pnpm test:unit core/__tests__/workbenchChart.spec.ts
 */
import { describe, it, expect } from 'vitest';
import {
  buildSparkArea,
  buildSparkPath,
  buildSparkPoints,
  buildTimeTicks,
  clamp,
  formatMemory,
  formatPercent,
  nearestPointIndex,
} from '../pages/workbench/chart';

describe('buildSparkPoints — SVG polyline 坐标', () => {
  it('没有数据时返回空串', () => {
    expect(buildSparkPoints([], 100, 100)).toBe('');
    expect(buildSparkPoints([1], 0, 100)).toBe('');
  });

  it('把 0-100 映射到画布高度，0 在底部、100 在顶部', () => {
    expect(buildSparkPoints([0, 100], 100, 100)).toBe('0.0,100.0 100.0,0.0');
  });

  it('单点复制为水平线，保证首帧可见', () => {
    expect(buildSparkPoints([50], 100, 100)).toBe('0.0,50.0 100.0,50.0');
  });

  it('越界值收敛到 0-100 区间', () => {
    expect(buildSparkPoints([-10, 150], 100, 100)).toBe('0.0,100.0 100.0,0.0');
  });
});

describe('格式化函数', () => {
  it('clamp 处理非数字并收敛区间', () => {
    expect(clamp(Number.NaN, 0, 100)).toBe(0);
    expect(clamp(-1, 0, 100)).toBe(0);
    expect(clamp(101, 0, 100)).toBe(100);
  });

  it('百分比保留一位小数并去掉 .0', () => {
    expect(formatPercent(33.33)).toBe('33.3%');
    expect(formatPercent(50)).toBe('50%');
    expect(formatPercent(Number.NaN)).toBe('-');
  });

  it('内存由 MB 换算为 GB', () => {
    expect(formatMemory(512, 1024)).toBe('0.5 / 1.0 GB');
    expect(formatMemory(undefined, 1024)).toBe('-');
    expect(formatMemory(1, 0)).toBe('-');
  });
});

describe('buildSparkPath / buildSparkArea — 平滑曲线与面积填充', () => {
  it('无数据或非法尺寸返回空串', () => {
    expect(buildSparkPath([], 100, 100)).toBe('');
    expect(buildSparkArea([50], 0, 100)).toBe('');
  });

  it('单点生成水平线，面积闭合到画布底部', () => {
    expect(buildSparkPath([50], 100, 100)).toBe('M0.0,50.0 L100.0,50.0');
    expect(buildSparkArea([50], 100, 100)).toBe('M0.0,50.0 L100.0,50.0 L100.0,100.0 L0.0,100.0 Z');
  });

  it('多点生成从首点到末点的平滑贝塞尔路径，并保持 0 在底部 100 在顶部', () => {
    const path = buildSparkPath([0, 50, 100], 100, 100);
    expect(path.startsWith('M0.0,100.0 C')).toBe(true);
    expect(path.endsWith('100.0,0.0')).toBe(true);
    expect(path).toContain(' C');
  });

  it('面积路径以折线开头，并回到画布底部闭合', () => {
    const line = buildSparkPath([0, 100], 100, 100);
    const area = buildSparkArea([0, 100], 100, 100);
    expect(area.startsWith(line)).toBe(true);
    expect(area.endsWith('L100.0,100.0 L0.0,100.0 Z')).toBe(true);
  });
});

describe('buildTimeTicks — 时间轴刻度', () => {
  it('没有数据返回空数组，单点居中', () => {
    expect(buildTimeTicks([])).toEqual([]);
    expect(buildTimeTicks(['10:00'])).toEqual([{ index: 0, percent: 50, label: '10:00' }]);
  });

  it('均匀取最多 5 个刻度并包含首尾', () => {
    const labels = ['t0', 't1', 't2', 't3', 't4', 't5', 't6', 't7', 't8'];
    const ticks = buildTimeTicks(labels, 5);
    expect(ticks.map((tick) => tick.index)).toEqual([0, 2, 4, 6, 8]);
    expect(ticks.map((tick) => tick.label)).toEqual(['t0', 't2', 't4', 't6', 't8']);
    expect(ticks[0].percent).toBe(0);
    expect(ticks[4].percent).toBe(100);
  });

  it('点数少于刻度上限时不重复取点', () => {
    const ticks = buildTimeTicks(['a', 'b', 'c'], 5);
    expect(ticks.map((tick) => tick.index)).toEqual([0, 1, 2]);
  });
});

describe('nearestPointIndex — 悬停最近点', () => {
  it('按指针水平位置取最近点下标，并收敛到首尾', () => {
    expect(nearestPointIndex(0, 100, 5)).toBe(0);
    expect(nearestPointIndex(50, 100, 5)).toBe(2);
    expect(nearestPointIndex(100, 100, 5)).toBe(4);
    expect(nearestPointIndex(-20, 100, 5)).toBe(0);
    expect(nearestPointIndex(200, 100, 5)).toBe(4);
  });

  it('单点返回 0，无数据或宽度非法返回 -1', () => {
    expect(nearestPointIndex(30, 100, 1)).toBe(0);
    expect(nearestPointIndex(30, 100, 0)).toBe(-1);
    expect(nearestPointIndex(30, 0, 5)).toBe(-1);
  });
});
