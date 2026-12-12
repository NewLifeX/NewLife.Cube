/**
 * 页面可视化区（图表 / 数字卡片）的纯逻辑工具
 *
 * 实现已下沉到框架无关的 `@newlifex/cube` 图表模块，Vue 与 React 皮肤共用同一份，
 * 避免地址推导、参数合并、布局计算在两套皮肤里各写一遍后逐渐漂移。
 * 本文件保留为 Vue 侧的稳定入口，现有 `@newlifex/cube-vue/core/utils/visual` 引用无需改动。
 */
export {
  chartUrl,
  cardUrl,
  mergeQuery,
  stripQuery,
  layoutStyle,
  splitCharts,
  pickZone,
  unwrapData,
  resolveCardLink,
} from '@newlifex/cube';

export type { CubeCardValue } from '../engine/types';
export { groupDialogCharts, type ChartGroup } from '../views/components/listChart.logic';
