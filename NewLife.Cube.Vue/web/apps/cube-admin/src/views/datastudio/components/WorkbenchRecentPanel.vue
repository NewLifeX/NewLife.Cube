<script setup lang="ts">
import { Clock } from '@element-plus/icons-vue';
import WorkbenchIcon from './WorkbenchIcon.vue';
import type { WorkbenchRecentItem } from '../workbench/workbench.logic';

defineOptions({ name: 'WorkbenchRecentPanel' });

defineProps<{ items: WorkbenchRecentItem[] }>();

const emit = defineEmits<{ open: [link: string] }>();
</script>

<template>
  <section class="ds-card wb-recent-panel">
    <div class="ds-card-head">
      <h2 class="ds-section-title wb-panel-title">
        <el-icon><Clock /></el-icon>
        最近更新
      </h2>
      <span class="ds-muted">今天与最近 7 天的配置、发布与同步记录</span>
    </div>

    <el-empty v-if="items.length === 0" :image-size="64" description="暂无最近更新">
      <p class="ds-muted wb-empty-note">配置、发布与同步记录会显示在这里。</p>
    </el-empty>

    <div v-else class="wb-recent-list">
      <button
        v-for="item in items"
        :key="item.id"
        type="button"
        class="wb-recent"
        @click="emit('open', item.link)"
      >
        <span class="wb-recent-icon" :class="`wb-tone-${item.tone}`">
          <WorkbenchIcon :name="item.icon" />
        </span>
        <span class="wb-recent-main">
          <span class="wb-recent-title">
            <strong>{{ item.title }}</strong>
            <span v-if="item.description" class="wb-recent-desc">· {{ item.description }}</span>
          </span>
          <span class="ds-muted wb-recent-meta">{{ item.typeLabel }}</span>
        </span>
        <span class="ds-muted wb-recent-time">{{ item.time }}</span>
      </button>
    </div>
  </section>
</template>

<style scoped>
.wb-recent-panel {
  min-width: 0;
}

.wb-panel-title {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.wb-empty-note {
  margin: 0;
  text-align: center;
}

.wb-recent-list {
  display: flex;
  flex-direction: column;
}

.wb-recent {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  width: 100%;
  padding: 10px 6px;
  font: inherit;
  text-align: left;
  cursor: pointer;
  background: transparent;
  border: 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
  color: inherit;
}

.wb-recent:last-child {
  border-bottom: 0;
}

.wb-recent:hover {
  background: var(--el-fill-color-lighter);
}

.wb-recent-icon {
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

.wb-recent-icon.wb-tone-primary {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.wb-recent-icon.wb-tone-success {
  color: var(--el-color-success);
  background: var(--el-color-success-light-9);
}

.wb-recent-icon.wb-tone-warning {
  color: var(--el-color-warning);
  background: var(--el-color-warning-light-9);
}

.wb-recent-icon.wb-tone-info {
  color: var(--el-color-info);
  background: var(--el-color-info-light-9);
}

.wb-recent-icon.wb-tone-danger {
  color: var(--el-color-danger);
  background: var(--el-color-danger-light-9);
}

.wb-recent-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.wb-recent-title {
  font-size: 13px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
  word-break: break-word;
}

.wb-recent-title strong {
  color: var(--el-text-color-primary);
  font-weight: 600;
}

.wb-recent-desc {
  margin-left: 4px;
  color: var(--el-text-color-secondary);
}

.wb-recent-meta {
  font-size: 11px;
}

.wb-recent-time {
  flex-shrink: 0;
  padding-top: 2px;
  white-space: nowrap;
}
</style>
