import type { Component } from 'vue';
import type { WorkbenchWidget } from '../../types/workbench';

/** 业务工作台部件的渲染参数。 */
export interface WorkbenchWidgetRendererProps {
  widget: WorkbenchWidget;
  data: unknown;
}

const renderers = new Map<string, Component>();
const reservedNames = new Set([
  'Profile',
  'QuickLink',
  'LoginLog',
  'Monitor',
  'SysInfo',
  'UserCount',
  'TodayLogin',
  'OnlineCount',
  'MaxOnline',
  'Error24h',
  'OnlineTime',
].map((name) => name.toLowerCase()));

function normalizeName(name: string): string {
  return name.trim().toLowerCase();
}

/**
 * 注册业务工作台部件渲染组件。
 *
 * 注册键必须与后端 WidgetAttribute.Name 一致。系统内置部件不允许被业务应用静默覆盖，
 * 重复注册时保留首次注册结果并输出告警，避免多个业务应用互相覆盖页面。
 */
export function registerWorkbenchWidget(name: string, component: Component): boolean {
  const displayName = name.trim();
  const key = normalizeName(displayName);
  if (!key || !component) return false;
  if (reservedNames.has(key)) {
    console.warn(`[Workbench widget] System widget cannot be overridden by a business renderer: ${displayName}`);
    return false;
  }
  if (renderers.has(key)) {
    console.warn(`[Workbench widget] Duplicate renderer registration: ${displayName}`);
    return false;
  }

  renderers.set(key, component);
  return true;
}

/** 获取部件对应的业务渲染组件。未注册时返回 null，由工作台使用内置或通用渲染。 */
export function getWorkbenchWidgetRenderer(name: string): Component | null {
  return renderers.get(normalizeName(name)) ?? null;
}

/** 测试和热更新使用，业务代码不应直接清空全局注册表。 */
export function clearWorkbenchWidgetRenderers(): void {
  renderers.clear();
}
