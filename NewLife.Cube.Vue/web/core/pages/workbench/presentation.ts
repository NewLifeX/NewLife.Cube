/**
 * 工作台展示辅助函数
 *
 * 问候时段、日期格式、KPI 文本判定、部件补齐等纯函数。
 * 页面只消费结果，方便单测且不依赖 DOM。
 */
import type { WorkbenchData, WorkbenchKpi, WorkbenchWidget } from '../../types/workbench';
import { normalizeRoles } from './widget';

/** 按小时取问候语词条：凌晨 / 早上 / 中午 / 下午 / 晚上 */
export function greetingKeyForHour(hour: number): string {
  const value = Number.isFinite(hour) ? ((Math.trunc(hour) % 24) + 24) % 24 : 0;
  if (value < 6) return 'home.greetingDawn';
  if (value < 12) return 'home.greetingMorning';
  if (value < 14) return 'home.greetingNoon';
  if (value < 18) return 'home.greetingAfternoon';
  return 'home.greetingEvening';
}

/** 长日期：2026年12月19日 · 星期六（跟随当前界面语言） */
export function formatLongDate(reference: Date): string {
  const date = reference.toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'long',
    day: 'numeric',
  });
  const weekday = reference.toLocaleDateString(undefined, { weekday: 'long' });
  return `${date} · ${weekday}`;
}

/** KPI 值是否可按数字字号展示；带单位的文本（如「2 小时 39 分」）走小一号字体 */
export function isNumericKpiValue(value: string | number): boolean {
  if (typeof value === 'number') return Number.isFinite(value);
  const text = value.trim();
  return Boolean(text) && /\d/.test(text) && /^[+\-\d,.\s%]+$/.test(text);
}

/** 在线用户 KPI 额外展示一个在线状态点 */
export function isLiveKpi(kpi: WorkbenchKpi): boolean {
  return kpi.name === 'OnlineCount';
}

/** KPI 是否带可跳转地址；专注态只把可跳转 KPI 压成紧凑入口，纯信息 KPI 收起 */
export function isLinkedKpi(kpi: WorkbenchKpi): boolean {
  return Boolean(kpi.url?.trim());
}

/** 是否为性能监控卡（只有它消费 MonitorData 轮询） */
export function isMonitorWidget(widget: WorkbenchWidget): boolean {
  return widget.widgetType === 'Chart' && widget.name === 'Monitor';
}

/** 图表卡在桌面端占两列宽度，窄屏改单列 */
export function isWideWidget(widget: WorkbenchWidget): boolean {
  return widget.widgetType === 'Chart';
}

/**
 * 个人信息卡的角色名兜底
 *
 * 部件未带 roleNames 时，用 Dashboard 用户摘要里的角色补上；已有角色则原样返回。
 */
export function presentProfileWidget(widget: WorkbenchWidget, data: WorkbenchData | null): WorkbenchWidget {
  if (widget.name !== 'Profile' || !widget.data || typeof widget.data !== 'object' || Array.isArray(widget.data)) {
    return widget;
  }

  const record = widget.data as Record<string, unknown>;
  const roleNames = record.roleNames;
  if (normalizeRoles(typeof roleNames === 'string' || Array.isArray(roleNames) ? roleNames : undefined).length) {
    return widget;
  }

  const names = normalizeRoles(data?.user?.roles);
  if (!names.length) return widget;

  return { ...widget, data: { ...record, roleNames: names.join(',') } };
}
