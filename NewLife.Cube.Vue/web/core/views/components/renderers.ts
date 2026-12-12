/**
 * 图表渲染器注册表
 *
 * 后端 `meta.charts[].renderer` 决定用哪个库画。**缺省（不写）用默认渲染器**，
 * 因为后端不知道前端装了什么，写死会缩小接口适用范围。
 *
 * 新增渲染器只需在这里登记一行；同名声明在别的页面自动生效。
 * 未登记的渲染器名 → 该卡片显示「不支持的渲染器」，不影响同页其他图表。
 */
import { defineAsyncComponent, type Component } from 'vue';

/** 默认渲染器。不写 renderer 时用它（魔方十余年的主渲染器） */
export const DEFAULT_RENDERER = 'echarts';

/**
 * 渲染器表。key 与后端 `renderer` 字段值一致（小写）。
 * 值用异步组件：ECharts 与 AntV 都体量大，未出现对应图型时不进首屏包。
 */
const registry: Record<string, Component> = {
  echarts: defineAsyncComponent(() => import('./ChartCanvas.vue')),
  antv: defineAsyncComponent(() => import('./AntvCanvas.vue')),
};

/** 已登记的渲染器名。用于诊断与「本端支持哪些」的展示 */
export function supportedRenderers(): string[] {
  return Object.keys(registry);
}

/** 按声明解析渲染器组件；返回 null 表示本端不支持 */
export function resolveRenderer(name: string | undefined): Component | null {
  const key = (name ?? '').trim().toLowerCase() || DEFAULT_RENDERER;
  return registry[key] ?? null;
}
