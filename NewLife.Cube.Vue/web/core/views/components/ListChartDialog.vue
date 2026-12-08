<script setup lang="ts">
/**
 * 图表弹窗（charts 数据渲染）
 *
 * 后端 `charts` 返回 ECharts 配置数组（每个元素含 title / option），
 * 本组件按需注册常用 ECharts 组件并逐个渲染。
 * 由列表页懒加载（defineAsyncComponent），仅在点击「图表」时载入 echarts。
 */
import VChart from 'vue-echarts';
import { useI18n } from 'vue-i18n';
import { ref as vueRef, watch } from 'vue';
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
import { BarChart, LineChart, PieChart, BoxplotChart, CandlestickChart, ScatterChart, MapChart } from 'echarts/charts';
import { LabelLayout } from 'echarts/features';
import { CanvasRenderer } from 'echarts/renderers';
import { loadChinaGeoJson, CHINA_MAP_NAME, toProvinceShortName } from '../../utils/chinaMap';

// 后端 charts 用到的图型都要注册，否则对应图表渲染成空白（MVC 用完整包，这里按需注册）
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
  LabelLayout,
  CanvasRenderer,
]);

/**
 * 图表项：后端 `charts` 返回的就是 ECharts option 本身（`title` / `tooltip` / `xAxis` / `series` …），
 * 不是 `{ title, option }` 包装体。
 */
type ChartItem = Record<string, unknown> & {
  /** ECharts 标题允许字符串、`{ text }` 对象或数组三种写法 */
  title?: string | { text?: string } | Array<string | { text?: string }>;
};

const props = withDefaults(
  defineProps<{
    visible?: boolean;
    charts?: ChartItem[];
  }>(),
  {
    visible: false,
    charts: () => [],
  },
);

const emit = defineEmits<{ (e: 'update:visible', value: boolean): void }>();

/** 关闭弹窗 */
function close() {
  emit('update:visible', false);
}

const { t } = useI18n();

/** 中国地图注册状态：charts 里出现 map 类型时才拉 GeoJSON，离线数据不走网络 */
const mapReady = vueRef(false);

/** 是否含地图图表 */
function hasMapChart(): boolean {
  return props.charts.some((item) => {
    const series = item.series;
    return Array.isArray(series) && series.some((s) => (s as Record<string, unknown>)?.type === 'map');
  });
}

/** 注册中国地图。GeoJSON 随包发布，首次渲染地图时才异步加载 */
async function ensureMap(): Promise<void> {
  if (mapReady.value || !hasMapChart()) return;
  try {
    const geo = await loadChinaGeoJson();
    registerMap(CHINA_MAP_NAME, geo as Parameters<typeof registerMap>[1]);
    mapReady.value = true;
  } catch {
    mapReady.value = false;
  }
}

watch(
  () => props.visible,
  (visible) => {
    if (visible) void ensureMap();
  },
  { immediate: true },
);

/**
 * 地图数据对齐 GeoJSON 简称。
 *
 * 地区库给的是「北京市」「内蒙古自治区」，GeoJSON 用「北京」「内蒙古」，
 * 不改名的话地图上不会有任何区域被着色。
 *
 * @param item 原始 ECharts option
 * @returns 地图系列已完成简称归一后的 option；非地图图表原样返回
 */
function normalizeMapOption(item: ChartItem): ChartItem {
  const series = item.series;
  if (!Array.isArray(series)) return item;

  const next = series.map((one) => {
    const s = one as Record<string, unknown>;
    if (s?.type !== 'map' || !Array.isArray(s.data)) return one;
    return {
      ...s,
      data: (s.data as Array<Record<string, unknown>>).map((d) => ({
        ...d,
        name: toProvinceShortName(String(d.name ?? '')),
      })),
    };
  });
  return { ...item, series: next };
}
</script>

<template>
  <el-dialog
    :model-value="visible"
    :title="t('listChart.title')"
    width="880px"
    destroy-on-close
    @update:model-value="(v: boolean) => emit('update:visible', v)"
  >
      <div v-if="charts.length === 0" class="chart-empty">{{ t('listChart.empty') }}</div>
    <div v-else class="chart-list">
      <!-- 每项就是一个完整 ECharts option（标题由 ECharts 自己画在画布里） -->
      <div v-for="(item, idx) in charts" :key="idx" class="chart-item">
        <VChart
          v-if="item.series && Array.isArray(item.series) && (item.series as Array<Record<string, unknown>>).some((s) => s?.type === 'map') && !mapReady"
          class="chart-item__canvas"
          :option="{ title: item.title, graphic: { type: 'text', left: 'center', top: 'middle', style: { text: t('listChart.mapLoading'), fill: '#909399' } } }"
        />
        <VChart v-else class="chart-item__canvas" :option="normalizeMapOption(item)" autoresize />
      </div>
    </div>
    <template #footer>
        <el-button @click="close">{{ t('button.close') }}</el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.chart-empty {
  padding: 40px 0;
  text-align: center;
  color: var(--el-text-color-secondary);
  font-size: 14px;
}

.chart-list {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.chart-item {
  border: 1px solid var(--el-border-color-light);
  border-radius: var(--el-border-radius-base);
  padding: 12px 16px;
}

.chart-item__canvas {
  height: 320px;
  width: 100%;
}
</style>
