<script setup lang="ts">
/**
 * 图表画布：按需注册 ECharts 组件的薄封装
 *
 * 卡片与弹窗共用这一处注册表，新增图型时只改这里；中国地图 GeoJSON 首次出现 map 系列时加载。
 */
import { ref, watch } from 'vue';
import VChart from 'vue-echarts';
import { use, registerMap } from 'echarts/core';
import {
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent,
  DataZoomComponent,
  ToolboxComponent,
  MarkLineComponent,
  MarkPointComponent,
  MarkAreaComponent,
  VisualMapComponent,
} from 'echarts/components';
import { BarChart, LineChart, PieChart, BoxplotChart, CandlestickChart, ScatterChart, MapChart, GaugeChart } from 'echarts/charts';
import { LabelLayout } from 'echarts/features';
import { CanvasRenderer } from 'echarts/renderers';
import { loadChinaGeoJson } from '../../utils/chinaMap';
import { CHINA_MAP_NAME, normalizeMapOption } from '@newlifex/cube';

use([
  TitleComponent,
  TooltipComponent,
  LegendComponent,
  GridComponent,
  DataZoomComponent,
  ToolboxComponent,
  MarkLineComponent,
  MarkPointComponent,
  MarkAreaComponent,
  VisualMapComponent,
  BarChart,
  LineChart,
  PieChart,
  BoxplotChart,
  CandlestickChart,
  ScatterChart,
  MapChart,
  GaugeChart,
  LabelLayout,
  CanvasRenderer,
]);

const props = withDefaults(defineProps<{ option: Record<string, unknown> }>(), {});

const mapReady = ref(false);

function hasMap(option: Record<string, unknown>): boolean {
  const series = option.series;
  return Array.isArray(series) && series.some((s) => (s as Record<string, unknown>)?.type === 'map');
}

async function ensureMap(option: Record<string, unknown>) {
  if (mapReady.value || !hasMap(option)) return;
  try {
    const geo = await loadChinaGeoJson();
    registerMap(CHINA_MAP_NAME, geo as Parameters<typeof registerMap>[1]);
    mapReady.value = true;
  } catch {
    mapReady.value = false;
  }
}

watch(() => props.option, (value) => void ensureMap(value), { immediate: true });

function normalized(option: Record<string, unknown>): Record<string, unknown> {
  return normalizeMapOption(option) as Record<string, unknown>;
}
</script>

<template>
  <VChart class="cv-canvas" :option="normalized(option)" autoresize />
</template>

<style scoped>
.cv-canvas {
  width: 100%;
  height: 100%;
  min-height: 180px;
}
</style>
