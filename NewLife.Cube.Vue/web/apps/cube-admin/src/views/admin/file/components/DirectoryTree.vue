<script setup lang="ts">
import { useI18n } from 'vue-i18n';
import { ArrowDown, ArrowRight, Folder, FolderOpened, Loading } from '@element-plus/icons-vue';
import type { DirectoryTreeRow } from '../fileManager.logic';

defineOptions({ name: 'DirectoryTree' });

const props = defineProps<{
  nodes: DirectoryTreeRow[];
  currentKey: string;
}>();

const emit = defineEmits<{
  select: [path: string];
  toggle: [key: string];
}>();

const { t } = useI18n();

function toggleLabel(node: DirectoryTreeRow): string {
  return `${node.expanded ? t('fileManager.collapse') : t('fileManager.expand')} ${node.label}`;
}
</script>

<template>
  <nav class="directory-tree" :aria-label="t('fileManager.directory')">
    <ul class="directory-tree__list" role="tree">
      <li
        v-for="node in props.nodes"
        :key="node.key"
        class="directory-tree__item"
        role="treeitem"
        :aria-expanded="node.hasChildren ? node.expanded : undefined"
        :aria-level="node.depth + 1"
      >
        <div
          class="directory-node"
          :class="{ 'is-current': node.key === props.currentKey, 'is-root': node.depth === 0 }"
          :style="{ paddingInlineStart: `${node.depth * 16 + 4}px` }"
        >
          <button
            v-if="node.hasChildren"
            type="button"
            class="directory-node__toggle"
            :aria-label="toggleLabel(node)"
            :disabled="node.loading"
            @click.stop="emit('toggle', node.key)"
          >
            <el-icon :class="{ 'is-loading': node.loading }">
              <Loading v-if="node.loading" />
              <ArrowDown v-else-if="node.expanded" />
              <ArrowRight v-else />
            </el-icon>
          </button>
          <span v-else class="directory-node__toggle-spacer" aria-hidden="true" />
          <button
            type="button"
            class="directory-node__label"
            :aria-current="node.key === props.currentKey ? 'location' : undefined"
            :title="node.depth === 0 ? '/' : node.path"
            @click="emit('select', node.path)"
          >
            <el-icon class="directory-node__icon">
              <FolderOpened v-if="node.expanded" />
              <Folder v-else />
            </el-icon>
            <span class="directory-node__text">{{ node.label }}</span>
          </button>
        </div>
      </li>
    </ul>
    <p v-if="props.nodes.length === 1 && !props.nodes[0]?.loading" class="directory-tree__empty">
      {{ t('grid.empty') }}
    </p>
  </nav>
</template>

<style scoped>
.directory-tree {
  min-height: 120px;
}

.directory-tree__list {
  margin: 0;
  padding: 0;
  list-style: none;
}

.directory-node {
  display: flex;
  align-items: center;
  gap: 2px;
  min-height: 32px;
  border-radius: 6px;
  color: var(--el-text-color-regular);
  transition: background-color 0.15s;
}

.directory-node:hover {
  background: var(--el-fill-color-light);
}

.directory-node:focus-within {
  outline: 2px solid var(--el-color-primary-light-5);
  outline-offset: -2px;
}

.directory-node.is-current {
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-weight: 500;
}

.directory-node.is-root {
  font-weight: 500;
}

.directory-node__toggle,
.directory-node__label {
  border: none;
  background: transparent;
  font: inherit;
  color: inherit;
  cursor: pointer;
}

.directory-node__toggle {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex: 0 0 auto;
  width: 24px;
  height: 26px;
  padding: 0;
  border-radius: 4px;
  color: var(--el-text-color-secondary);
}

.directory-node__toggle:hover:not(:disabled) {
  background: var(--el-fill-color-dark);
  color: var(--el-text-color-primary);
}

.directory-node__toggle:disabled {
  cursor: default;
}

.directory-node__toggle-spacer {
  flex: 0 0 auto;
  width: 24px;
}

.directory-node__label {
  display: flex;
  align-items: center;
  gap: 6px;
  flex: 1 1 auto;
  min-width: 0;
  min-height: 32px;
  padding: 0 8px 0 0;
  text-align: left;
}

.directory-node__label:focus-visible {
  outline: none;
}

.directory-node__icon {
  flex: 0 0 auto;
  font-size: 18px;
  color: var(--el-color-primary);
}

.directory-node.is-current .directory-node__icon {
  color: var(--el-color-primary);
}

.directory-node__text {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  line-height: 22px;
}

.directory-tree__empty {
  margin: 4px 0 0;
  padding: 8px 12px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
</style>
