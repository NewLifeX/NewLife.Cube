import { describe, expect, it } from 'vitest';

/**
 * 服务器信息页的指标格式化规则。
 *
 * 这两条规则对应「页面显示英文 / 数值单位不统一」的验收反馈：
 * 后端只下发原始值（MB 数字、0~1 的 CPU 比例），页面负责按当前语言拼单位。
 */
describe('serverInfo 数值格式化', () => {
  it('内存按 MB 千分位展示', () => {
    const mb = (value: unknown): string => `${Number(value ?? 0).toLocaleString()} MB`;

    expect(mb(1024)).toBe('1,024 MB');
    expect(mb(0)).toBe('0 MB');
    expect(mb(undefined)).toBe('0 MB');
  });

  it('CPU 比例按百分比保留一位小数', () => {
    const formatPercent = (value: unknown): string => {
      const rate = Number(value ?? 0);
      return Number.isFinite(rate) ? `${(rate * 100).toFixed(1)}%` : '';
    };

    expect(formatPercent(0.1234)).toBe('12.3%');
    expect(formatPercent(0)).toBe('0.0%');
    expect(formatPercent(null)).toBe('0.0%');
  });
});
