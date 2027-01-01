<script setup lang="ts">
import { Promotion } from '@element-plus/icons-vue';
import WorkbenchIcon from './WorkbenchIcon.vue';
import type { WorkbenchQuickEntry } from '../workbench/workbench.logic';

defineOptions({ name: 'WorkbenchQuickPanel' });

defineProps<{ entries: readonly WorkbenchQuickEntry[] }>();

const emit = defineEmits<{ open: [link: string] }>();
</script>

<template>
  <section class="ds-card wb-quick-panel">
    <div class="ds-card-head">
      <h2 class="ds-section-title wb-panel-title">
        <el-icon><Promotion /></el-icon>
        快捷入口
      </h2>
      <span class="ds-muted">常用动作一步直达</span>
    </div>
    <div class="wb-quick-grid">
      <button
        v-for="entry in entries"
        :key="entry.key"
        type="button"
        class="wb-quick"
        @click="emit('open', entry.link)"
      >
        <span class="wb-quick-icon"><WorkbenchIcon :name="entry.icon" /></span>
        <span class="wb-quick-title">{{ entry.title }}</span>
        <span class="wb-quick-desc">{{ entry.description }}</span>
      </button>
    </div>
  </section>
</template>

<style scoped>
.wb-quick-panel {
  min-width: 0;
}

.wb-panel-title {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.wb-quick-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
}

.wb-quick {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 4px;
  padding: 12px;
  font: inherit;
  text-align: left;
  cursor: pointer;
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
  color: inherit;
}

.wb-quick:hover {
  background: var(--el-fill-color-lighter);
  border-color: var(--el-color-primary-light-5);
}

.wb-quick-icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 30px;
  height: 30px;
  font-size: 15px;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 8px;
}

.wb-quick-title {
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.wb-quick-desc {
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}
</style>
