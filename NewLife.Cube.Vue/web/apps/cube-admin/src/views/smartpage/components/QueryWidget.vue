<script setup lang="ts">
import { computed } from 'vue';
import type { SmartPagePageDefinition, SmartPageQueryResult, SmartPageWidget } from '../api';
import {
  buildEChartsOption,
  formatCellValue,
  statValue,
  widgetFields,
  widgetSpan,
  widgetTitle,
} from '../smartpage.logic';
import QueryChart from './QueryChart.vue';

defineOptions({ name: 'QueryWidget' });

const props = withDefaults(
  defineProps<{
    widget: SmartPageWidget;
    definition: SmartPagePageDefinition;
    result?: SmartPageQueryResult;
    error?: string;
    loading?: boolean;
  }>(),
  { result: undefined, error: '', loading: false },
);

const title = computed(() => widgetTitle(props.widget, props.definition));
const isStat = computed(() => props.widget.type === 'stat');
const fields = computed(() => widgetFields(props.widget, props.result));
const chartOption = computed(() => buildEChartsOption(props.widget, props.result));
const stat = computed(() => statValue(props.widget, props.result));
const gridStyle = computed(() => ({ gridColumn: `span ${widgetSpan(props.widget)}` }));
</script>

<template>
  <el-card class="sp-widget" shadow="never" :style="gridStyle">
    <template #header>
      <div class="sp-widget-header">
        <span class="sp-widget-title">{{ title }}</span>
        <span v-if="props.result" class="sp-widget-meta">{{ props.result.total }} 行</span>
      </div>
    </template>
    <el-alert v-if="props.error" :title="props.error" type="warning" :closable="false" show-icon />
    <div v-else v-loading="props.loading" class="sp-widget-body">
      <div v-if="isStat" class="sp-stat">
        <div class="sp-stat-value">{{ stat.value }}</div>
        <div class="sp-stat-label">{{ stat.label }}</div>
      </div>
      <QueryChart v-else-if="chartOption" :option="chartOption" />
      <el-table
        v-else
        :data="props.result?.rows ?? []"
        size="small"
        border
        max-height="360"
        empty-text="暂无数据"
      >
        <el-table-column
          v-for="field in fields"
          :key="field.name"
          :label="field.label || field.name"
          min-width="120"
          show-overflow-tooltip
        >
          <template #default="{ row }">{{ formatCellValue(row[field.name]) }}</template>
        </el-table-column>
      </el-table>
      <div v-if="props.result?.truncated" class="sp-widget-note">结果已按最大行数截断，仅展示部分数据</div>
      <div v-if="props.result" class="sp-widget-note">
        {{ props.result.cached ? '命中缓存' : `耗时 ${props.result.elapsedMs} ms` }}
        <span v-if="props.result.maxRows"> · 最多 {{ props.result.maxRows }} 行</span>
      </div>
    </div>
  </el-card>
</template>

<style scoped>
.sp-widget {
  min-width: 0;
}
.sp-widget-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}
.sp-widget-title {
  font-weight: 600;
  color: var(--el-text-color-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.sp-widget-meta {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  flex-shrink: 0;
}
.sp-widget-body {
  min-height: 80px;
}
.sp-widget-note {
  margin-top: 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sp-stat {
  padding: 16px 4px;
  text-align: center;
}
.sp-stat-value {
  font-size: 30px;
  font-weight: 700;
  line-height: 1.2;
  color: var(--el-text-color-primary);
  word-break: break-all;
}
.sp-stat-label {
  margin-top: 8px;
  font-size: 13px;
  color: var(--el-text-color-secondary);
}
@media (max-width: 960px) {
  .sp-widget {
    grid-column: 1 / -1 !important;
  }
}
</style>
