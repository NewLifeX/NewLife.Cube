/**
 * 工作台图标映射
 *
 * 后端只下发部件名 / FontAwesome 图标名，具体使用哪枚 Element Plus 图标由皮肤决定。
 * 所有图标都来自 `@element-plus/icons-vue`，不引入第二套图标库。
 */
import { markRaw, type Component } from 'vue';
import {
  Clock,
  DataLine,
  Document,
  Grid,
  Link,
  Monitor,
  Odometer,
  Setting,
  SwitchButton,
  TrendCharts,
  User,
  UserFilled,
  WarningFilled,
} from '@element-plus/icons-vue';
import type { WorkbenchKpi, WorkbenchQuickLink } from '../../types/workbench';

/** KPI 部件名 → 图标 */
const KPI_ICONS: Record<string, Component> = {
  UserCount: markRaw(UserFilled),
  TodayLogin: markRaw(SwitchButton),
  OnlineCount: markRaw(User),
  MaxOnline: markRaw(TrendCharts),
  Error24h: markRaw(WarningFilled),
  OnlineTime: markRaw(Clock),
};

/** FontAwesome 图标名 → Element Plus 图标，兼容菜单与外部业务部件 */
const FA_ICONS: Record<string, Component> = {
  'fa-users': markRaw(UserFilled),
  'fa-sign-in': markRaw(SwitchButton),
  'fa-user-circle-o': markRaw(User),
  'fa-user-circle': markRaw(User),
  'fa-signal': markRaw(TrendCharts),
  'fa-exclamation-triangle': markRaw(WarningFilled),
  'fa-clock-o': markRaw(Clock),
  'fa-server': markRaw(Monitor),
  'fa-th-large': markRaw(Grid),
  'fa-line-chart': markRaw(DataLine),
  'fa-tachometer': markRaw(Monitor),
  'fa-dashboard': markRaw(Odometer),
  'fa-cog': markRaw(Setting),
};

const FALLBACK_KPI_ICON = markRaw(Document);
const FALLBACK_LINK_ICON = markRaw(Link);

/** 取 KPI 图标，未知部件回退文档图标 */
export function iconForKpi(kpi: WorkbenchKpi): Component {
  return KPI_ICONS[kpi.name] || FALLBACK_KPI_ICON;
}

/** 取快捷入口图标（菜单图标通常是 FontAwesome 名），未知图标回退链接图标 */
export function iconForQuickLink(link: WorkbenchQuickLink): Component {
  return FA_ICONS[link.icon || ''] || FALLBACK_LINK_ICON;
}
