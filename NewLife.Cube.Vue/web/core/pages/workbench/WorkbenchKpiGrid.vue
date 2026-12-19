<script setup lang="ts">
/**
 * 工作台 KPI 指标行
 *
 * 指标名称、数值、趋势与跳转地址全部来自 Dashboard 聚合响应；
 * 这里只按语义配色渲染浅底图标，并在有 url 时允许点击跳转。
 */
import type { Component } from 'vue';
import type { WorkbenchKpi } from '../../types/workbench';
import { iconForKpi } from './icons';
import { isLiveKpi, isNumericKpiValue } from './presentation';
import { normalizeKpiColor } from './widget';

defineOptions({ name: 'WorkbenchKpiGrid' });

defineProps<{
  /** 可见 KPI 列表 */
  kpis: WorkbenchKpi[];
}>();

const emit = defineEmits<{
  open: [kpi: WorkbenchKpi];
}>();

function kpiIcon(kpi: WorkbenchKpi): Component {
  return iconForKpi(kpi);
}
</script>

<template>
  <section v-if="kpis.length" class="wb-kpis" data-cy="workbench-kpis">
    <button
      v-for="kpi in kpis"
      :key="kpi.name"
      type="button"
      class="wb-kpi"
      :class="`wb-tone-${normalizeKpiColor(kpi.color)}`"
      :disabled="!kpi.url"
      :data-cy="`workbench-kpi-${kpi.name}`"
      @click="emit('open', kpi)"
    >
      <span class="wb-kpi-head">
        <span class="wb-kpi-icon" aria-hidden="true">
          <el-icon :size="15"><component :is="kpiIcon(kpi)" /></el-icon>
        </span>
        <span class="wb-kpi-label" :title="kpi.label">{{ kpi.label }}</span>
      </span>
      <strong
        class="wb-kpi-value"
        :class="{ 'wb-kpi-value--text': !isNumericKpiValue(kpi.value) }"
        :title="String(kpi.value)"
      >
        {{ kpi.value }}
      </strong>
      <span v-if="kpi.trend || isLiveKpi(kpi)" class="wb-kpi-foot">
        <span v-if="isLiveKpi(kpi)" class="wb-live-dot" aria-hidden="true" />
        <span class="wb-kpi-trend" :title="kpi.trend">{{ kpi.trend }}</span>
      </span>
    </button>
  </section>
</template>

<style lang="scss" scoped>
@use './tones';

.wb-kpis {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 12px;
}

.wb-kpi {
  display: flex;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
  min-height: 106px;
  padding: 13px 14px 11px;
  border: 1px solid var(--el-border-color);
  border-radius: 14px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
  color: var(--el-text-color-primary);
  font: inherit;
  text-align: left;
  cursor: pointer;
  box-sizing: border-box;
  transition:
    border-color 0.15s,
    box-shadow 0.15s;
}

.wb-kpi:hover:not(:disabled) {
  border-color: var(--el-border-color-dark);
  box-shadow: var(--wb-shadow-card-hover);
}

.wb-kpi:focus-visible {
  outline: 2px solid var(--wb-tone-color);
  outline-offset: 2px;
}

.wb-kpi:disabled {
  cursor: default;
}

.wb-kpi-head {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.wb-kpi-icon {
  display: grid;
  flex: none;
  place-items: center;
  width: 28px;
  height: 28px;
  border-radius: 9px;
  background: var(--wb-tone-soft);
  color: var(--wb-tone-color);
}

.wb-kpi-label {
  min-width: 0;
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 500;
  line-height: 1.3;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-kpi-value {
  margin-top: 1px;
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 27px;
  font-weight: 650;
  font-variant-numeric: tabular-nums;
  letter-spacing: -0.025em;
  line-height: 1.16;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-kpi-value--text {
  font-size: 21px;
  letter-spacing: -0.02em;
}

.wb-kpi-foot {
  display: flex;
  align-items: center;
  gap: 5px;
  min-width: 0;
  margin-top: auto;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.4;
}

.wb-kpi-trend {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-live-dot {
  flex: none;
  width: 5px;
  height: 5px;
  border-radius: 50%;
  background: var(--el-color-success);
  box-shadow: 0 0 0 2.5px color-mix(in srgb, var(--el-color-success) 16%, transparent);
}

@media (max-width: 1240px) {
  .wb-kpis {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

@media (max-width: 760px) {
  .wb-kpis {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 9px;
  }

  .wb-kpi {
    min-height: 98px;
    padding: 12px 12px 10px;
  }

  .wb-kpi-value {
    font-size: 24px;
  }

  .wb-kpi-value--text {
    font-size: 19px;
  }
}

@media (max-width: 360px) {
  .wb-kpis {
    grid-template-columns: 1fr;
  }
}
</style>
