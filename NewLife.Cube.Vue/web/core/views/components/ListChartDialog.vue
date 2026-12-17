<script setup lang="ts">
/**
 * 图表弹窗：按声明逐张渲染 ECharts option
 *
 * 后端 `chart` 返回的就是 option 本身；渲染与地图注册统一交给 `ChartCanvas`，
 * 弹窗只负责「标题网格 + 布局 + 空状态」。由 `ListChartButton` 懒加载。
 *
 * 多张图排成两列（单张占满整行），每张图带自己的声明标题，方便一次对比多张图。
 */
import { computed, defineAsyncComponent } from 'vue';
import { useI18n } from 'vue-i18n';
import { localizeChartData, type ChartEntry } from './listChart.logic';

const ChartCanvas = defineAsyncComponent(() => import('./ChartCanvas.vue'));

const props = withDefaults(
  defineProps<{
    visible?: boolean;
    charts?: ChartEntry[];
    failed?: boolean;
  }>(),
  { visible: false, charts: () => [], failed: false },
);

const emit = defineEmits<{ (e: 'update:visible', value: boolean): void }>();

const { t } = useI18n();

/** 单张图整行；多张两列排布 */
const single = computed(() => props.charts.length <= 1);
const charts = computed(() => props.charts.map((item) => ({
  ...item,
  option: localizeChartData(item.option, (key) => t(key)) ?? {},
})));

function close() {
  emit('update:visible', false);
}
</script>

<template>
  <el-dialog
    :model-value="visible"
    :title="t('listChart.title')"
    width="960px"
    destroy-on-close
    @update:model-value="(v: boolean) => emit('update:visible', v)"
  >
    <div v-if="props.charts.length === 0" class="chart-empty">{{ t(props.failed ? 'listChart.loadFailed' : 'listChart.empty') }}</div>
    <div v-else class="chart-grid" :class="{ 'chart-grid--single': single }">
      <section v-for="item in charts" :key="item.key" class="chart-panel">
        <h4 v-if="!single" class="chart-panel__title">{{ item.title || item.key }}</h4>
        <div class="chart-panel__canvas">
          <ChartCanvas :option="item.option" />
        </div>
      </section>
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

.chart-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
  max-height: 72vh;
  overflow-y: auto;
}

.chart-grid--single {
  grid-template-columns: minmax(0, 1fr);
}

.chart-panel {
  min-width: 0;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  overflow: hidden;
}

.chart-panel__title {
  margin: 0;
  padding: 8px 12px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.chart-panel__canvas {
  height: 340px;
}

@media (max-width: 900px) {
  .chart-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
