<script setup lang="ts">
/**
 * 工作台 KPI 指标行
 *
 * 指标名称、数值、趋势与跳转地址全部来自 Dashboard 聚合响应；
 * 这里只按语义配色渲染浅底图标，并在有 url 时允许点击跳转。
 * 专注态（Focus workspace）只收起纯信息 KPI，把带 url 的 KPI 压成紧凑入口。
 */
import { computed, type Component } from 'vue';
import { ArrowRight } from '@element-plus/icons-vue';
import type { WorkbenchKpi } from '../../types/workbench';
import { FOCUS_OVERVIEW_IDS } from '../../composables/useFocusMode';
import { iconForKpi } from './icons';
import { isLinkedKpi, isLiveKpi, isNumericKpiValue } from './presentation';
import { normalizeKpiColor } from './widget';

defineOptions({ name: 'WorkbenchKpiGrid' });

const props = withDefaults(
  defineProps<{
    /** 可见 KPI 列表 */
    kpis: WorkbenchKpi[];
    /** 专注态：隐藏纯信息 KPI 卡，把带 url 的 KPI 压成紧凑可点击入口 */
    focusActive?: boolean;
  }>(),
  { focusActive: false },
);

const emit = defineEmits<{
  open: [kpi: WorkbenchKpi];
}>();

/** 带 url 的 KPI 才保留为可点击入口；继续通过 @open 走父级的 openKpi 行为 */
const linkedKpis = computed(() => props.kpis.filter(isLinkedKpi));

function kpiIcon(kpi: WorkbenchKpi): Component {
  return iconForKpi(kpi);
}
</script>

<template>
  <div v-if="kpis.length" class="wb-kpi-region">
    <section v-show="!focusActive" class="wb-kpis" :id="FOCUS_OVERVIEW_IDS.workbenchKpis" data-cy="workbench-kpis">
      <button
        v-for="kpi in kpis"
        :key="kpi.name"
        type="button"
        class="wb-kpi"
        :class="`wb-tone-${normalizeKpiColor(kpi.color)}`"
        :disabled="!isLinkedKpi(kpi)"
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

    <template v-if="linkedKpis.length">
      <div
        v-show="focusActive"
        class="wb-kpi-links"
        data-cy="workbench-kpi-links"
      >
        <button
          v-for="kpi in linkedKpis"
          :key="kpi.name"
          type="button"
          class="wb-kpi-link"
          :class="`wb-tone-${normalizeKpiColor(kpi.color)}`"
          :data-cy="`workbench-kpi-link-${kpi.name}`"
          :title="`${kpi.label}：${kpi.value}`"
          @click="emit('open', kpi)"
          @keydown.enter.prevent="emit('open', kpi)"
          @keydown.space.prevent="emit('open', kpi)"
        >
          <span class="wb-kpi-link-icon" aria-hidden="true">
            <el-icon :size="11"><component :is="kpiIcon(kpi)" /></el-icon>
          </span>
          <span class="wb-kpi-link-label">{{ kpi.label }}</span>
          <strong class="wb-kpi-link-value">{{ kpi.value }}</strong>
          <el-icon class="wb-kpi-link-arrow" :size="11" aria-hidden="true"><ArrowRight /></el-icon>
        </button>
      </div>
    </template>
  </div>
</template>

<style lang="scss" scoped>
@use './tones';

.wb-kpi-region {
  display: contents;
}

.wb-kpis {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 12px;
}

/* 专注态：可跳转 KPI 收成一行紧凑按钮，只保留标签 + 数值，视觉让位给工作区。 */
.wb-kpi-links {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  min-width: 0;
}

.wb-kpi-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 30px;
  max-width: 100%;
  margin: 0;
  padding: 0 10px 0 6px;
  border: 1px solid var(--el-border-color);
  border-radius: 999px;
  background: var(--el-bg-color);
  color: var(--el-text-color-regular);
  font: inherit;
  font-size: 12px;
  line-height: 1.2;
  white-space: nowrap;
  cursor: pointer;
  box-sizing: border-box;
  transition:
    border-color 0.15s,
    background-color 0.15s,
    color 0.15s;
}

.wb-kpi-link:hover {
  border-color: var(--el-color-primary-light-5);
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
}

.wb-kpi-link:focus-visible {
  outline: 2px solid var(--wb-tone-color);
  outline-offset: 2px;
}

.wb-kpi-link-icon {
  display: grid;
  flex: none;
  place-items: center;
  width: 18px;
  height: 18px;
  border-radius: 50%;
  background: var(--wb-tone-soft);
  color: var(--wb-tone-color);
}

.wb-kpi-link-label {
  min-width: 0;
  max-width: 9em;
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  text-overflow: ellipsis;
}

.wb-kpi-link-value {
  flex: none;
  color: inherit;
  font-size: 13px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.wb-kpi-link-arrow {
  flex: none;
  color: var(--el-text-color-placeholder);
}

.wb-kpi-link:hover .wb-kpi-link-arrow {
  color: var(--el-color-primary);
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

  .wb-kpi-link {
    height: 28px;
    padding: 0 8px 0 5px;
    font-size: 11px;
  }

  .wb-kpi-link-label {
    max-width: 8em;
    font-size: 10.5px;
  }

  .wb-kpi-link-value {
    font-size: 12px;
  }
}

@media (max-width: 360px) {
  .wb-kpis {
    grid-template-columns: 1fr;
  }
}
</style>
