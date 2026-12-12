<script setup lang="ts">
/**
 * AntV G2Plot 画布
 *
 * 后端 `renderer: "antv"` 的图表走这里。G2Plot 是「图型 + 数据 + 配置」模型，
 * 与 ECharts 的整份 option 不同，因此后端为 antv 声明的图需返回 G2Plot 配置：
 *
 * ```jsonc
 * { "type": "Area", "options": { "data": [...], "xField": "date", "yField": "value" } }
 * ```
 *
 * 只按需引入看板用到的图型，未用到的类型不会打进产物。
 */
import { onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { Area, Bar, Column, Gauge, Line } from '@antv/g2plot';

/** G2Plot 配置声明：type 为图型名，options 透传给对应构造函数 */
interface AntvConfig {
  type?: string;
  options?: Record<string, unknown>;
}

/**
 * 从当前页面读取主题色，喂给 G2Plot 的 theme。
 *
 * G2Plot 默认是白底深字的浅色主题；魔方后台可切深色，
 * 直接用默认主题会白底配白字、图看不见。这里读计算样式里的 Element Plus 变量，
 * 不硬编码颜色，跟随主题自动适配。
 */
function readTheme(): Record<string, unknown> {
  const style = getComputedStyle(document.documentElement);
  const pick = (name: string, fallback: string) => style.getPropertyValue(name).trim() || fallback;
  const bg = pick('--el-bg-color', '#ffffff');
  const text = pick('--el-text-color-regular', '#333333');
  const primary = pick('--el-color-primary', '#409eff');

  return {
    // G2Plot 的 theme 接受对象，颜色按语义覆盖
    styleSheet: {
      backgroundColor: 'transparent',
      brandColor: primary,
      paletteQualitative10: [primary, '#67C23A', '#E6A23C', '#F56C6C', '#909399', '#9B59B6', '#16A085', '#2C3E50'],
    },
    axis: {
      label: { style: { fill: text, fontSize: 11 } },
      line: { style: { stroke: text, opacity: 0.25 } },
      tickLine: { style: { stroke: text, opacity: 0.25 } },
      grid: { line: { style: { stroke: text, opacity: 0.15 } } },
    },
    legend: { text: { style: { fill: text } } },
    label: { style: { fill: text } },
    tooltip: {
      domStyles: {
        'g2-tooltip': { backgroundColor: bg, color: text },
      },
    },
  };
}

const props = defineProps<{ option: Record<string, unknown> }>();

const root = ref<HTMLElement | null>(null);
/** G2Plot 实例，销毁前必须 destroy 否则重复渲染会叠加 canvas */
interface PlotInstance {
  destroy: () => void;
  render?: () => void;
}
let plot: PlotInstance | null = null;

/** 图型名 → 构造器。各图型的 options 类型互不相同，这里按结构存储后转型调用 */
const PLOTS: Record<string, new (el: HTMLElement, options: never) => PlotInstance> = {
  area: Area,
  bar: Bar,
  column: Column,
  gauge: Gauge,
  line: Line,
};

function config(): AntvConfig {
  return (props.option ?? {}) as AntvConfig;
}

function render() {
  const el = root.value;
  if (!el) return;

  const { type, options } = config();
  const Plot = PLOTS[(type ?? '').toLowerCase()];
  if (!Plot) return;

  plot?.destroy();

  // G2Plot 不认 autoFit 之外的零尺寸容器：卡片按栅格布局后高度可能还没算出来。
  // 这里显式量一次容器尺寸传进去，量不到就交给 autoFit，避免仪表盘这类依赖固定高度的图空着。
  const width = el.clientWidth;
  const height = el.clientHeight;
  const size = width > 0 && height > 0 ? { width, height } : { autoFit: true };

  // 各图型 options 结构不同，注册表已按 never 收敛，此处一次性转型
  plot = new Plot(el, { ...size, ...(options ?? {}) } as never);
  setTimeout(() => plot?.render?.(), 0);
}

function destroy() {
  plot?.destroy();
  plot = null;
}

onMounted(render);
onBeforeUnmount(destroy);
watch(() => props.option, render, { deep: false });
</script>

<template>
  <div ref="root" class="antv-canvas" />
</template>

<style scoped>
.antv-canvas {
  width: 100%;
  height: 100%;
  /* 卡片高度由栅格 layout.height 决定；这里保底，避免容器塌成 0 让 G2Plot 画不出来 */
  min-height: 200px;
}
</style>
