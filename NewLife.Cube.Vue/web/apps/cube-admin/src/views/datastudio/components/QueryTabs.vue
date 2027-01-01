<script setup lang="ts">
import { Lock } from '@element-plus/icons-vue';
import type { StudioQuery } from '../api';
import { queryTitle } from '../queries/queries.logic';

defineOptions({ name: 'QueryTabs' });

defineProps<{
  queries: StudioQuery[];
  selectedId: string;
}>();

const emit = defineEmits<{ select: [query: StudioQuery] }>();

function queryKey(query: StudioQuery): string {
  return String(query.id ?? query.name ?? '');
}

function isSelected(query: StudioQuery, selectedId: string): boolean {
  return queryKey(query) === selectedId;
}
</script>

<template>
  <div class="query-tabs" role="tablist" aria-label="页面查询">
    <button
      v-for="query in queries"
      :key="queryKey(query)"
      type="button"
      role="tab"
      class="query-tab"
      :class="{ 'is-active': isSelected(query, selectedId) }"
      :aria-selected="isSelected(query, selectedId)"
      @click="emit('select', query)"
    >
      <span class="query-tab-dot" :class="{ 'is-on': query.enable === true }" aria-hidden="true" />
      <span class="query-tab-name">{{ queryTitle(query) }}</span>
      <code class="query-tab-code">{{ query.name || '—' }}</code>
      <span class="ds-pill ds-pill-primary query-tab-pill">
        <el-icon><Lock /></el-icon>
        只读 SELECT
      </span>
      <span class="ds-pill query-tab-pill" :class="query.enable === true ? 'ds-pill-success' : 'ds-pill-warning'">
        {{ query.enable === true ? '已启用' : '停用' }}
      </span>
    </button>
  </div>
</template>

<style scoped>
.query-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  padding-bottom: 12px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.query-tab {
  display: inline-flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  padding: 7px 10px;
  font: inherit;
  text-align: left;
  cursor: pointer;
  color: var(--el-text-color-regular);
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.query-tab:hover {
  background: var(--el-fill-color-lighter);
  border-color: var(--el-color-primary-light-5);
}

.query-tab.is-active {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-color: var(--el-color-primary-light-5);
}

.query-tab-dot {
  width: 6px;
  height: 6px;
  background: var(--el-color-info);
  border-radius: 999px;
}

.query-tab-dot.is-on {
  background: var(--el-color-success);
}

.query-tab-name {
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-tab.is-active .query-tab-name {
  color: var(--el-color-primary);
}

.query-tab-code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 11px;
  color: var(--el-text-color-secondary);
}

.query-tab-pill {
  font-size: 11px;
  padding: 0 6px;
}

.query-tab-pill .el-icon {
  font-size: 11px;
}
</style>
