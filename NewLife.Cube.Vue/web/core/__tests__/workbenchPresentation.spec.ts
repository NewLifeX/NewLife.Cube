/**
 * 工作台展示辅助函数单元测试
 *
 * 覆盖问候时段、日期格式、KPI 文本判定、监控卡分类与个人信息角色兜底。
 * 运行：pnpm test:unit core/__tests__/workbenchPresentation.spec.ts
 */
import { describe, it, expect } from 'vitest';
import {
  formatLongDate,
  greetingKeyForHour,
  isLinkedKpi,
  isLiveKpi,
  isMonitorWidget,
  isNumericKpiValue,
  isWideWidget,
  presentProfileWidget,
} from '../pages/workbench/presentation';
import type { WorkbenchData, WorkbenchWidget } from '../types/workbench';

describe('greetingKeyForHour — 问候时段', () => {
  it('按 0/6/12/14/18 边界切换问候语', () => {
    expect(greetingKeyForHour(0)).toBe('home.greetingDawn');
    expect(greetingKeyForHour(5)).toBe('home.greetingDawn');
    expect(greetingKeyForHour(6)).toBe('home.greetingMorning');
    expect(greetingKeyForHour(11)).toBe('home.greetingMorning');
    expect(greetingKeyForHour(12)).toBe('home.greetingNoon');
    expect(greetingKeyForHour(13)).toBe('home.greetingNoon');
    expect(greetingKeyForHour(14)).toBe('home.greetingAfternoon');
    expect(greetingKeyForHour(17)).toBe('home.greetingAfternoon');
    expect(greetingKeyForHour(18)).toBe('home.greetingEvening');
    expect(greetingKeyForHour(23)).toBe('home.greetingEvening');
  });

  it('异常小时值回退凌晨，24 点归一化到 0 点', () => {
    expect(greetingKeyForHour(Number.NaN)).toBe('home.greetingDawn');
    expect(greetingKeyForHour(24)).toBe('home.greetingDawn');
  });
});

describe('formatLongDate — 长日期', () => {
  it('包含年月日文本与星期分隔符', () => {
    const text = formatLongDate(new Date(2026, 11, 19));
    expect(text).toContain('2026');
    expect(text).toContain('19');
    expect(text).toContain(' · ');
  });
});

describe('isNumericKpiValue — KPI 字号判定', () => {
  it('数字、千分位、百分数按数字字号展示', () => {
    expect(isNumericKpiValue(12)).toBe(true);
    expect(isNumericKpiValue('9,940')).toBe(true);
    expect(isNumericKpiValue('98.6%')).toBe(true);
  });

  it('带单位文本与空值按文本字号展示', () => {
    expect(isNumericKpiValue('2 小时 39 分')).toBe(false);
    expect(isNumericKpiValue('Less than a minute')).toBe(false);
    expect(isNumericKpiValue('')).toBe(false);
    expect(isNumericKpiValue(Number.NaN)).toBe(false);
  });
});

describe('KPI / 部件分类', () => {
  it('仅在线用户 KPI 展示在线状态点', () => {
    expect(isLiveKpi({ name: 'OnlineCount', label: '在线用户', value: 1 })).toBe(true);
    expect(isLiveKpi({ name: 'UserCount', label: '用户总数', value: 1 })).toBe(false);
  });

  it('带非空 url 的 KPI 才是可跳转入口，纯信息 KPI 专注态收起', () => {
    expect(isLinkedKpi({ name: 'UserCount', label: '用户总数', value: 1, url: '/Admin/User' })).toBe(true);
    expect(isLinkedKpi({ name: 'OnlineCount', label: '在线用户', value: 1, url: '' })).toBe(false);
    expect(isLinkedKpi({ name: 'OnlineCount', label: '在线用户', value: 1, url: '   ' })).toBe(false);
    expect(isLinkedKpi({ name: 'OnlineCount', label: '在线用户', value: 1 })).toBe(false);
  });

  it('只有 Chart + Monitor 才渲染监控图表', () => {
    expect(isMonitorWidget({ name: 'Monitor', title: '性能监控', widgetType: 'Chart', data: null })).toBe(true);
    expect(isMonitorWidget({ name: 'Monitor', title: '性能监控', widgetType: 'Content', data: null })).toBe(false);
    expect(isMonitorWidget({ name: 'BusinessChart', title: '业务图表', widgetType: 'Chart', data: null })).toBe(false);
  });

  it('Chart 类型卡片占宽，其他类型不占宽', () => {
    expect(isWideWidget({ name: 'Monitor', title: '性能监控', widgetType: 'Chart', data: null })).toBe(true);
    expect(isWideWidget({ name: 'Profile', title: '个人信息', widgetType: 'Content', data: null })).toBe(false);
  });
});

describe('presentProfileWidget — 个人信息角色兜底', () => {
  const profileWidget = (data: unknown): WorkbenchWidget => ({
    name: 'Profile',
    title: '个人信息',
    widgetType: 'Content',
    data,
  });

  const dashboard = (roles: string[]): WorkbenchData => ({
    user: { name: 'admin', displayName: '管理员', roles },
    kpis: [],
    widgets: [],
  });

  it('部件缺角色时补上 Dashboard 用户角色', () => {
    const widget = profileWidget({ displayName: '管理员', roleNames: '' });
    const result = presentProfileWidget(widget, dashboard(['Administrators', '运营']));
    expect((result.data as { roleNames: string }).roleNames).toBe('Administrators,运营');
  });

  it('部件已有角色时保持原样', () => {
    const widget = profileWidget({ displayName: '管理员', roleNames: '自定义角色' });
    expect(presentProfileWidget(widget, dashboard(['Administrators']))).toBe(widget);
  });

  it('非 Profile 部件或没有用户角色时不改动原对象', () => {
    const other: WorkbenchWidget = { name: 'SysInfo', title: '系统信息', widgetType: 'Kv', data: {} };
    expect(presentProfileWidget(other, dashboard(['Administrators']))).toBe(other);

    const widget = profileWidget({ displayName: '管理员' });
    expect(presentProfileWidget(widget, dashboard([]))).toBe(widget);
    expect(presentProfileWidget(widget, null)).toBe(widget);
  });
});
