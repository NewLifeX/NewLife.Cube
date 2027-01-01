<script setup lang="ts">
import { ArrowRight } from '@element-plus/icons-vue';
import WorkbenchIcon from './WorkbenchIcon.vue';
import type { WorkbenchStatCard } from '../workbench/workbench.logic';

defineOptions({ name: 'WorkbenchStatCards' });

defineProps<{ cards: WorkbenchStatCard[] }>();

const emit = defineEmits<{ open: [link: string] }>();

function onOpen(card: WorkbenchStatCard): void {
  if (card.link) emit('open', card.link);
}
</script>

<template>
  <div class="ds-stat-grid">
    <button
      v-for="card in cards"
      :key="card.key"
      type="button"
      class="ds-stat-card wb-stat"
      :class="`wb-tone-${card.tone}`"
      @click="onOpen(card)"
    >
      <span class="wb-stat-top">
        <span class="wb-stat-icon"><WorkbenchIcon :name="card.icon" /></span>
        <el-icon class="wb-stat-arrow"><ArrowRight /></el-icon>
      </span>
      <span class="ds-stat-label">{{ card.label }}</span>
      <span class="ds-stat-value">{{ card.value }}<span class="wb-stat-unit">{{ card.unit }}</span></span>
      <span class="ds-stat-note wb-stat-detail">{{ card.detail }}</span>
      <span v-if="card.note" class="ds-stat-note wb-stat-note">{{ card.note }}</span>
      <span v-if="card.progress !== null" class="wb-progress" aria-hidden="true">
        <i :style="{ width: `${card.progress}%` }" />
      </span>
    </button>
  </div>
</template>

<style scoped>
.wb-stat {
  width: 100%;
  align-items: stretch;
  font: inherit;
  text-align: left;
  cursor: pointer;
  appearance: none;
  color: inherit;
}

.wb-stat:hover {
  background: var(--el-fill-color-lighter);
  border-color: var(--el-color-primary-light-5);
}

.wb-stat-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.wb-stat-icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 38px;
  height: 38px;
  font-size: 18px;
  border-radius: 11px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
}

.wb-stat-arrow {
  color: var(--el-text-color-placeholder);
  font-size: 14px;
}

.wb-stat-unit {
  margin-left: 4px;
  font-size: 12px;
  font-weight: 400;
  color: var(--el-text-color-secondary);
}

.wb-stat-detail {
  line-height: 1.6;
}

.wb-stat-note {
  margin-top: -2px;
}

.wb-progress {
  display: block;
  height: 4px;
  margin-top: 4px;
  overflow: hidden;
  background: var(--el-fill-color);
  border-radius: 999px;
}

.wb-progress i {
  display: block;
  height: 100%;
  background: var(--el-color-primary);
  border-radius: 999px;
}

.wb-tone-primary .wb-stat-icon {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.wb-tone-primary .wb-progress i {
  background: var(--el-color-primary);
}

.wb-tone-success .wb-stat-icon {
  color: var(--el-color-success);
  background: var(--el-color-success-light-9);
}

.wb-tone-success .wb-progress i {
  background: var(--el-color-success);
}

.wb-tone-info .wb-stat-icon {
  color: var(--el-color-info);
  background: var(--el-color-info-light-9);
}

.wb-tone-info .wb-progress i {
  background: var(--el-color-info);
}

.wb-tone-warning .wb-stat-icon {
  color: var(--el-color-warning);
  background: var(--el-color-warning-light-9);
}

.wb-tone-warning .wb-progress i {
  background: var(--el-color-warning);
}
</style>
