<script setup lang="ts">
import { ArrowRight, List } from '@element-plus/icons-vue';
import WorkbenchIcon from './WorkbenchIcon.vue';
import type { WorkbenchTodo } from '../workbench/workbench.logic';

defineOptions({ name: 'WorkbenchTodoPanel' });

defineProps<{ todos: WorkbenchTodo[] }>();

const emit = defineEmits<{ open: [link: string] }>();
</script>

<template>
  <section class="ds-card wb-todo-panel">
    <div class="ds-card-head">
      <h2 class="ds-section-title wb-panel-title">
        <el-icon><List /></el-icon>
        待办与提醒
        <span class="ds-pill">{{ todos.length }}</span>
      </h2>
      <span class="ds-muted">按优先级排列，点击即可直达处理位置</span>
    </div>

    <el-empty v-if="todos.length === 0" :image-size="64" description="待办已清空">
      <p class="ds-muted wb-empty-note">AI 建议、停用的数据表、查询草稿与 HTML 版本都已处理完毕。</p>
    </el-empty>

    <div v-else class="wb-todo-list">
      <div v-for="todo in todos" :key="todo.key" class="wb-todo">
        <button type="button" class="wb-todo-head" @click="emit('open', todo.link)">
          <span class="wb-todo-icon" :class="`wb-tone-${todo.tone}`">
            <WorkbenchIcon :name="todo.icon" />
          </span>
          <span class="wb-todo-main">
            <span class="wb-todo-title">
              {{ todo.title }}
              <span class="wb-count">{{ todo.count }}</span>
            </span>
            <span class="wb-todo-desc">{{ todo.description }}</span>
          </span>
          <span class="wb-todo-action">
            {{ todo.actionLabel }}
            <el-icon><ArrowRight /></el-icon>
          </span>
        </button>

        <ul v-if="todo.entries.length > 0" class="wb-entries">
          <li v-for="entry in todo.entries" :key="entry.id">
            <button type="button" class="wb-entry" @click="emit('open', entry.link)">
              <span class="wb-entry-main">
                <span class="wb-entry-title">{{ entry.title }}</span>
                <span class="wb-entry-desc">{{ entry.subtitle }}</span>
              </span>
              <span class="ds-pill wb-entry-tag">{{ entry.tag }}</span>
              <span class="ds-muted wb-entry-time">{{ entry.time }}</span>
              <el-icon class="wb-entry-arrow"><ArrowRight /></el-icon>
            </button>
          </li>
        </ul>

        <div v-if="todo.moreCount > 0" class="wb-more">
          <span class="ds-muted">还有 {{ todo.moreCount }} 条未展示</span>
          <el-button link type="primary" size="small" @click="emit('open', todo.link)">前往处理</el-button>
        </div>
      </div>
    </div>
  </section>
</template>

<style scoped>
.wb-todo-panel {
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

.wb-todo-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.wb-todo {
  padding: 10px 12px;
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.wb-todo-head {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  width: 100%;
  padding: 0;
  font: inherit;
  text-align: left;
  cursor: pointer;
  background: transparent;
  border: 0;
  color: inherit;
}

.wb-todo-head:hover .wb-todo-title {
  color: var(--el-color-primary);
}

.wb-todo-icon {
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  width: 34px;
  height: 34px;
  font-size: 16px;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 9px;
}

.wb-todo-icon.wb-tone-primary {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.wb-todo-icon.wb-tone-success {
  color: var(--el-color-success);
  background: var(--el-color-success-light-9);
}

.wb-todo-icon.wb-tone-warning {
  color: var(--el-color-warning);
  background: var(--el-color-warning-light-9);
}

.wb-todo-icon.wb-tone-info {
  color: var(--el-color-info);
  background: var(--el-color-info-light-9);
}

.wb-todo-icon.wb-tone-danger {
  color: var(--el-color-danger);
  background: var(--el-color-danger-light-9);
}

.wb-todo-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 3px;
  min-width: 0;
}

.wb-todo-title {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.wb-count {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 18px;
  height: 18px;
  padding: 0 5px;
  font-size: 11px;
  font-weight: 600;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color);
  border-radius: 999px;
}

.wb-todo-desc {
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
  word-break: break-word;
}

.wb-todo-action {
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  gap: 2px;
  font-size: 12px;
  color: var(--el-color-primary);
  white-space: nowrap;
}

.wb-entries {
  display: flex;
  flex-direction: column;
  gap: 4px;
  margin: 8px 0 0;
  padding: 8px 0 0 44px;
  list-style: none;
  border-top: 1px dashed var(--el-border-color-lighter);
}

.wb-entry {
  display: flex;
  align-items: center;
  gap: 8px;
  width: 100%;
  padding: 5px 8px;
  font: inherit;
  text-align: left;
  cursor: pointer;
  background: transparent;
  border: 0;
  border-radius: 8px;
  color: inherit;
}

.wb-entry:hover {
  background: var(--el-fill-color-lighter);
}

.wb-entry-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.wb-entry-title {
  font-size: 13px;
  color: var(--el-text-color-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-entry-desc {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-entry-tag {
  flex-shrink: 0;
}

.wb-entry-time {
  flex-shrink: 0;
  white-space: nowrap;
}

.wb-entry-arrow {
  flex-shrink: 0;
  font-size: 12px;
  color: var(--el-text-color-placeholder);
}

.wb-more {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 2px;
  padding: 6px 4px 0 44px;
}

@media (max-width: 640px) {
  .wb-entries {
    padding-left: 0;
  }

  .wb-entry {
    flex-wrap: wrap;
  }

  .wb-entry-time {
    order: 3;
  }

  .wb-more {
    padding-left: 0;
  }
}
</style>
