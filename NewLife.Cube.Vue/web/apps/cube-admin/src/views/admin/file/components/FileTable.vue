<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import type { TableInstance } from 'element-plus';
import { useI18n } from 'vue-i18n';
import {
  ArrowRight,
  ArrowUp,
  CopyDocument,
  Delete,
  Download,
  EditPen,
  FolderOpened,
  MoreFilled,
  Rank,
} from '@element-plus/icons-vue';
import { fileKindMeta } from '../fileKindMeta';
import {
  canCompress,
  canDecompress,
  formatFileTime,
  kindOf,
  rowKeyOf,
  type FileEntry,
  type FileRowAction,
} from '../fileManager.logic';

defineOptions({ name: 'FileTable' });

const props = defineProps<{
  entries: FileEntry[];
  loading: boolean;
  filtered: boolean;
}>();

const emit = defineEmits<{
  open: [row: FileEntry];
  goUp: [];
  action: [action: FileRowAction, row: FileEntry];
  clearFilter: [];
}>();

const { t } = useI18n();

/** 大目录一次只渲染一页，目录再深也不会让浏览器因数千个按钮和图标卡住 */
const page = ref(1);
const pageSize = ref(100);
const tableRef = ref<TableInstance>();

const total = computed(() =>
  props.entries.reduce((count, row) => count + (row.isParent ? 0 : 1), 0),
);

const pagedEntries = computed(() => {
  const hasParent = props.entries[0]?.isParent === true;
  const content = hasParent ? props.entries.slice(1) : props.entries;
  const start = (page.value - 1) * pageSize.value;
  const rows = content.slice(start, start + pageSize.value);
  return hasParent && page.value === 1 ? [props.entries[0], ...rows] : rows;
});

watch(
  () => props.entries,
  () => {
    page.value = 1;
  },
);

watch(pageSize, () => {
  page.value = 1;
});

function onPageChange() {
  tableRef.value?.setScrollTop(0);
}

function rowKind(row: FileEntry) {
  return fileKindMeta(kindOf(row.name));
}

function onCommand(command: string | number | object, row: FileEntry) {
  emit('action', command as FileRowAction, row);
}
</script>

<template>
  <div class="file-list" v-loading="props.loading">
    <el-table
      ref="tableRef"
      :data="pagedEntries"
      :row-key="rowKeyOf"
      class="file-table"
      :max-height="'calc(100vh - 446px)'"
    >
      <el-table-column :label="t('fileManager.fileName')" min-width="190">
        <template #default="{ row }">
          <button
            v-if="row.isParent"
            type="button"
            class="file-name file-name--button file-name--parent"
            :title="row.path || '/'"
            @click="emit('goUp')"
          >
            <el-icon class="file-kind-icon file-kind-icon--dir"><ArrowUp /></el-icon>
            <span class="file-name__text">{{ t('fileManager.parentDirectory') }}</span>
          </button>
          <button
            v-else-if="row.isDirectory"
            type="button"
            class="file-name file-name--button file-name--dir"
            :title="row.name"
            @click="emit('open', row as FileEntry)"
          >
            <el-icon class="file-kind-icon file-kind-icon--dir"><FolderOpened /></el-icon>
            <span class="file-name__text">{{ row.name }}</span>
            <el-icon class="file-name__go"><ArrowRight /></el-icon>
          </button>
          <span v-else class="file-name" :title="row.name">
            <el-icon class="file-kind-icon" :style="{ color: rowKind(row as FileEntry).color }">
              <component :is="rowKind(row as FileEntry).icon" />
            </el-icon>
            <span class="file-name__text">{{ row.name }}</span>
          </span>
        </template>
      </el-table-column>

      <el-table-column :label="t('fileManager.size')" width="88" align="right">
        <template #default="{ row }">
          <span class="file-size">{{ row.size || '—' }}</span>
        </template>
      </el-table-column>

      <el-table-column :label="t('fileManager.modified')" width="152">
        <template #default="{ row }">
          <span class="file-time">{{ formatFileTime(row.modified) }}</span>
        </template>
      </el-table-column>

      <el-table-column :label="t('fileManager.type')" width="92">
        <template #default="{ row }">
          <span v-if="row.isParent" class="file-type-muted">—</span>
          <span v-else-if="row.isDirectory" class="file-type-dir">{{
            t('fileManager.directory')
          }}</span>
          <span v-else class="file-type" :style="{ color: rowKind(row as FileEntry).color }">
            {{ row.type || t('fileManager.kind.other') }}
          </span>
        </template>
      </el-table-column>

      <el-table-column :label="t('common.actions')" width="140">
        <template #default="{ row }">
          <span v-if="row.isParent" class="file-actions-empty">—</span>

          <!-- 目录只有复制、移动、重命名、删除四个动作，用紧凑图标按钮直接呈现 -->
          <span v-else-if="row.isDirectory" class="file-actions">
            <el-button
              link
              type="primary"
              size="small"
              class="file-action-icon"
              :icon="CopyDocument"
              :title="t('fileManager.copy')"
              :aria-label="t('fileManager.copy')"
              data-action="copy"
              @click="emit('action', 'copy', row as FileEntry)"
            />
            <el-button
              link
              type="primary"
              size="small"
              class="file-action-icon"
              :icon="Rank"
              :title="t('fileManager.move')"
              :aria-label="t('fileManager.move')"
              data-action="move"
              @click="emit('action', 'move', row as FileEntry)"
            />
            <el-button
              link
              type="primary"
              size="small"
              class="file-action-icon"
              :icon="EditPen"
              :title="t('fileManager.rename')"
              :aria-label="t('fileManager.rename')"
              data-action="rename"
              @click="emit('action', 'rename', row as FileEntry)"
            />
            <el-button
              link
              type="danger"
              size="small"
              class="file-action-icon"
              :icon="Delete"
              :title="t('button.delete')"
              :aria-label="t('button.delete')"
              data-action="delete"
              @click="emit('action', 'delete', row as FileEntry)"
            />
          </span>

          <!-- 文件：常用下载/解压直显，其余动作收入“更多”，紧凑图标按钮避免横向溢出 -->
          <span v-else class="file-actions">
            <el-button
              link
              type="primary"
              size="small"
              class="file-action-icon"
              :icon="Download"
              :title="t('fileManager.download')"
              :aria-label="t('fileManager.download')"
              data-action="download"
              @click="emit('action', 'download', row as FileEntry)"
            />
            <el-button
              v-if="canDecompress(row as FileEntry)"
              link
              type="primary"
              size="small"
              class="file-action-icon"
              :icon="FolderOpened"
              :title="t('fileManager.decompress')"
              :aria-label="t('fileManager.decompress')"
              data-action="decompress"
              @click="emit('action', 'decompress', row as FileEntry)"
            />
            <el-dropdown
              trigger="click"
              @command="(command) => onCommand(command, row as FileEntry)"
            >
              <el-button
                link
                type="primary"
                size="small"
                class="file-action-icon"
                :icon="MoreFilled"
                :title="t('grid.more')"
                :aria-label="t('grid.more')"
                data-action="more"
                aria-haspopup="menu"
              />
              <template #dropdown>
                <el-dropdown-menu>
                  <el-dropdown-item
                    v-if="canCompress(row as FileEntry)"
                    command="compress"
                    data-action="compress"
                  >
                    {{ t('fileManager.compress') }}
                  </el-dropdown-item>
                  <el-dropdown-item command="copy" data-action="copy">{{
                    t('fileManager.copy')
                  }}</el-dropdown-item>
                  <el-dropdown-item command="move" data-action="move">{{
                    t('fileManager.move')
                  }}</el-dropdown-item>
                  <el-dropdown-item command="rename" data-action="rename">{{
                    t('fileManager.rename')
                  }}</el-dropdown-item>
                  <el-dropdown-item command="delete" data-action="delete" divided>
                    {{ t('button.delete') }}
                  </el-dropdown-item>
                </el-dropdown-menu>
              </template>
            </el-dropdown>
          </span>
        </template>
      </el-table-column>

      <template #empty>
        <el-empty
          :description="
            props.filtered ? t('fileManager.emptyFiltered') : t('fileManager.emptyDirectory')
          "
          :image-size="72"
        >
          <el-button v-if="props.filtered" type="primary" plain @click="emit('clearFilter')">
            {{ t('fileManager.clearFilter') }}
          </el-button>
        </el-empty>
      </template>
    </el-table>
    <div v-if="total > pageSize" class="file-pagination">
      <el-pagination
        v-model:current-page="page"
        v-model:page-size="pageSize"
        :page-sizes="[50, 100, 200]"
        :total="total"
        layout="total, sizes, prev, pager, next"
        small
        background
        @current-change="onPageChange"
      />
    </div>
  </div>
</template>

<style scoped>
.file-list {
  margin-top: 10px;
  min-height: 180px;
}

.file-table {
  width: 100%;
}

.file-table :deep(.cell) {
  padding: 0 8px;
}

.file-pagination {
  display: flex;
  justify-content: flex-end;
  margin-top: 10px;
}

.file-kind-icon {
  display: inline-flex;
  flex-shrink: 0;
  font-size: 18px;
}

.file-kind-icon--dir {
  font-size: 19px;
  color: var(--el-color-primary);
}

.file-name {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
  max-width: 100%;
  color: var(--el-text-color-primary);
  vertical-align: middle;
}

.file-name--button {
  width: 100%;
  padding: 0;
  border: none;
  background: transparent;
  font: inherit;
  text-align: left;
  cursor: pointer;
}

.file-name--parent {
  color: var(--el-text-color-secondary);
}

.file-name--button:hover .file-name__text {
  color: var(--el-color-primary);
}

.file-name--button:focus-visible {
  outline: 2px solid var(--el-color-primary-light-5);
  outline-offset: 2px;
  border-radius: 3px;
}

.file-name__text {
  overflow: hidden;
  white-space: nowrap;
  text-overflow: ellipsis;
}

.file-name__go {
  flex-shrink: 0;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
  opacity: 0;
  transition:
    opacity 0.15s,
    color 0.15s;
}

.file-name--dir:hover .file-name__go {
  color: var(--el-color-primary);
  opacity: 1;
}

.file-size,
.file-time {
  color: var(--el-text-color-regular);
  font-variant-numeric: tabular-nums;
}

.file-type {
  font-size: 12px;
  font-weight: 500;
}

.file-type-dir,
.file-type-muted {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.file-actions {
  display: inline-flex;
  flex-wrap: nowrap;
  align-items: center;
  gap: 2px;
}

.file-actions .el-button + .el-button {
  margin-left: 0;
}

.file-actions-empty {
  color: var(--el-text-color-placeholder);
}

.file-action-icon {
  width: 26px;
  height: 26px;
  padding: 0;
}
</style>
