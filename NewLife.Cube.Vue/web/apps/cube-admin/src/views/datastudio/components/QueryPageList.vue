<script setup lang="ts">
import { computed, type Component } from 'vue';
import { DataLine, Grid, InfoFilled, Monitor, Plus, Search, Tickets } from '@element-plus/icons-vue';
import type { PageListItem } from '../queries/queries.logic';

defineOptions({ name: 'QueryPageList' });

const props = defineProps<{
  items: PageListItem[];
  selectedId: string;
  keyword: string;
  hasAnyPage: boolean;
  hasFilter: boolean;
}>();

const emit = defineEmits<{
  select: [item: PageListItem];
  'update:keyword': [value: string];
  create: [];
  'clear-filters': [];
}>();

const kindIcons: Record<string, Component> = {
  query: Grid,
  dashboard: DataLine,
  custom: Monitor,
};

function kindIcon(kind: string): Component {
  return kindIcons[kind] ?? Grid;
}

function onKeyword(value: string): void {
  emit('update:keyword', value ?? '');
}

const emptyDescription = computed(() => (props.hasAnyPage ? '没有符合条件的页面' : '还没有页面'));
</script>

<template>
  <aside class="ds-card query-list-card" aria-label="页面列表">
    <div class="ds-card-head query-list-head">
      <span class="ds-section-title query-list-title">
        <el-icon><Tickets /></el-icon>
        页面列表
        <span class="ds-pill">{{ items.length }}</span>
      </span>
    </div>

    <el-input
      :model-value="keyword"
      class="query-list-search"
      placeholder="搜索显示名或编码"
      clearable
      :prefix-icon="Search"
      @update:model-value="onKeyword"
    />

    <div v-if="items.length > 0" class="ds-side-list query-page-list">
      <button
        v-for="item in items"
        :key="item.id"
        type="button"
        class="ds-side-item query-page-item"
        :class="{ 'ds-side-item-active': item.id === selectedId, 'is-dim': !item.enabled }"
        :title="item.title"
        :aria-current="item.id === selectedId ? 'true' : undefined"
        @click="emit('select', item)"
      >
        <span class="query-page-item-icon" :class="`query-tone-${item.kindTone}`">
          <el-icon><component :is="kindIcon(item.kind)" /></el-icon>
        </span>
        <span class="query-page-item-main">
          <span class="query-page-item-name">{{ item.title }}</span>
          <span class="query-page-item-meta">
            <span class="ds-pill" :class="`ds-pill-${item.kindTag}`">{{ item.kindLabel }}</span>
            <span>{{ item.queryCount }} 个查询</span>
          </span>
          <span class="query-page-item-foot">
            <code v-if="item.code" class="query-page-item-code">{{ item.code }}</code>
            <span class="ds-muted" :title="item.updatedFull">{{ item.updatedText }}</span>
          </span>
        </span>
        <span
          class="ds-pill query-page-item-state"
          :class="item.enabled ? 'ds-pill-success' : ''"
        >
          {{ item.enabled ? '已启用' : '已停用' }}
        </span>
      </button>
    </div>

    <el-empty v-else :image-size="64" :description="emptyDescription">
      <div class="query-list-empty-actions">
        <el-button v-if="hasFilter && hasAnyPage" size="small" @click="emit('clear-filters')">清除筛选</el-button>
        <el-button size="small" type="primary" :icon="Plus" @click="emit('create')">新建页面</el-button>
      </div>
    </el-empty>

    <div class="query-list-foot">
      <el-icon><InfoFilled /></el-icon>
      <span>先选择页面，再管理它下面的查询。数据列不再单独出现在菜单里，字段配置请前往「数据表」。</span>
    </div>
  </aside>
</template>

<style scoped>
.query-list-card {
  min-width: 0;
}

.query-list-head {
  margin-bottom: 10px;
}

.query-list-title {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.query-list-search {
  margin-bottom: 10px;
}

.query-page-list {
  gap: 4px;
}

.query-page-item {
  position: relative;
  display: flex;
  flex-direction: row;
  align-items: flex-start;
  gap: 8px;
  width: 100%;
  padding: 9px 10px;
}

.query-page-item.is-dim {
  opacity: 0.72;
}

.query-page-item-icon {
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  width: 30px;
  height: 30px;
  font-size: 15px;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 8px;
}

.query-page-item-icon.query-tone-primary {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.query-page-item-icon.query-tone-success {
  color: var(--el-color-success);
  background: var(--el-color-success-light-9);
}

.query-page-item-icon.query-tone-info {
  color: var(--el-color-info);
  background: var(--el-color-info-light-9);
}

.query-page-item-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 3px;
  min-width: 0;
}

.query-page-item-name {
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.query-page-item-meta {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 5px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.query-page-item-meta .ds-pill {
  font-size: 11px;
  padding: 0 6px;
}

.query-page-item-foot {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  font-size: 11px;
}

.query-page-item-code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 11px;
  color: var(--el-text-color-secondary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.query-page-item-state {
  flex-shrink: 0;
  font-size: 11px;
  padding: 0 6px;
}

.query-list-empty-actions {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 8px;
}

.query-list-foot {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  margin-top: 12px;
  padding-top: 10px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
  border-top: 1px solid var(--el-border-color-lighter);
}

.query-list-foot .el-icon {
  flex-shrink: 0;
  margin-top: 3px;
}
</style>
