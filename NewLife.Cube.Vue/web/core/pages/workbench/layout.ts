/**
 * 工作台卡片布局（拖动排序 / 隐藏 / 持久化）
 *
 * 纯逻辑已收敛到 `@newlifex/cube` 的 `widget-layout`，与各 SPA 皮肤共用同一套口径；
 * 这里只做转出，保持 Vue 皮肤内既有引用路径不变。
 */

export { mergeWidgetsWithLayout, buildWidgetLayout, moveWidget, createWidgetLayoutLoader } from '@newlifex/cube';
export type { WidgetLayout, WidgetLayoutMap, LayoutWidget, RankedWidgets } from '@newlifex/cube';

import type { WorkbenchWidget } from '../../types/workbench';
import type { RankedWidgets, WidgetLayoutMap } from '@newlifex/cube';

/** 本皮肤卡片类型下的应用布局结果 */
export type RankedWidgetView = RankedWidgets<WorkbenchWidget>;

/** 设计稿默认节奏：主监控 + 系统信息居上，最近登录 / 个人概览 / 快捷入口居下 */
const DESIGN_WIDGET_ORDER = ['Monitor', 'SysInfo', 'LoginLog', 'Profile', 'QuickLink'];

/**
 * 无用户自定义排序时，把内置部件排成设计稿的两行节奏
 *
 * 未知业务部件保持后端顺序并排在已知部件之后，避免被误伤。
 */
export function arrangeWidgetsForDesign<T extends { name: string }>(widgets: T[]): T[] {
  const rankOf = (name: string): number => {
    const rank = DESIGN_WIDGET_ORDER.indexOf(name);
    return rank < 0 ? DESIGN_WIDGET_ORDER.length : rank;
  };

  return widgets
    .map((widget, index) => ({ widget, index, rank: rankOf(widget.name) }))
    .sort((a, b) => a.rank - b.rank || a.index - b.index)
    .map((item) => item.widget);
}

/** 用户布局里是否已有有效排序（没有时沿用设计稿默认顺序） */
export function hasWidgetSort(layout?: WidgetLayoutMap | null): boolean {
  return Object.values(layout ?? {}).some((item) => typeof item?.sort === 'number' && Number.isFinite(item.sort));
}
