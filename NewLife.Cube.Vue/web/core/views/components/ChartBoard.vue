<script setup lang="ts">
/**
 * 图表看板：把 `meta.charts` 中 `mode: 'card'` 的声明按 24 栅格排成卡片区
 *
 * 每张卡片独立取数与刷新（ChartCard 负责），本组件只管布局与「有没有」。
 */
import { computed } from 'vue';
import ChartCard from './ChartCard.vue';
import type { CubeChartItem } from '../../engine/types';

const props = withDefaults(
  defineProps<{
    items?: CubeChartItem[];
    /** 实体前缀 */
    api?: string;
    /** 页面查询条件 */
    query?: Record<string, unknown>;
  }>(),
  { items: () => [], api: '', query: undefined },
);

const cards = computed(() => (props.items ?? []).filter((item) => item.mode === 'card'));
</script>

<template>
  <div v-if="cards.length" class="cv-board">
    <ChartCard v-for="item in cards" :key="item.key" :item="item" :api="api" :query="query" />
  </div>
</template>

<style scoped>
.cv-board {
  display: grid;
  grid-template-columns: repeat(24, minmax(0, 1fr));
  gap: 12px;
  margin-bottom: 16px;
}
@media (max-width: 768px) {
  .cv-board {
    grid-template-columns: 1fr;
  }
  .cv-board > * {
    grid-column: 1 / -1 !important;
    grid-row: auto !important;
  }
}
</style>
