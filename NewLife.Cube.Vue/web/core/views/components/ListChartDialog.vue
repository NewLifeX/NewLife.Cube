<script setup lang="ts">
/**
 * 图表弹窗：逐个渲染 ECharts option
 *
 * 后端 `chart` 返回的就是 option 本身；渲染与地图注册统一交给 `ChartCanvas`，
 * 弹窗只负责布局与空状态。由 `ListChartButton` 懒加载。
 */
import { defineAsyncComponent } from 'vue';
import { useI18n } from 'vue-i18n';

const ChartCanvas = defineAsyncComponent(() => import('./ChartCanvas.vue'));

const props = withDefaults(
  defineProps<{
    visible?: boolean;
    charts?: Record<string, unknown>[];
  }>(),
  { visible: false, charts: () => [] },
);

const emit = defineEmits<{ (e: 'update:visible', value: boolean): void }>();

const { t } = useI18n();

function close() {
  emit('update:visible', false);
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
    <div v-if="props.charts.length === 0" class="chart-empty">{{ t('listChart.empty') }}</div>
    <div v-else class="chart-list">
      <div v-for="(item, idx) in props.charts" :key="idx" class="chart-item">
        <ChartCanvas :option="item" />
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
  max-height: 70vh;
  overflow-y: auto;
}
.chart-item {
  height: 340px;
  margin-bottom: 12px;
}
</style>
