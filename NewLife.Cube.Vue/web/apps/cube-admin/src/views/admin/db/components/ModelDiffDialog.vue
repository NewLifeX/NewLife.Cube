<script setup lang="ts">
/**
 * 模型差异弹窗：每张表一行并默认折叠，展开后展示差异字段与可直接复制的 XML。
 * 无实体模型时后端返回完整 Table XML（含索引）；有实体模型时返回新增列的 Column 片段。
 */
import { computed, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import type { DbDiffView } from '@newlifex/cube-vue/core/utils/dbSchema';
import { copyTextToClipboard } from '@newlifex/cube-vue/core/pages/statePage.logic';
import { diffRowKey, filterDiffTables, isAllDiffsExpanded } from '../modelDiff.logic';

defineOptions({ name: 'ModelDiffDialog' });

const props = defineProps<{
  modelValue: boolean;
  items: DbDiffView[];
  loading?: boolean;
}>();
const emit = defineEmits<{
  'update:modelValue': [value: boolean];
}>();

const { t } = useI18n();
const visible = computed({
  get: () => props.modelValue,
  set: (value: boolean) => emit('update:modelValue', value),
});

/** 已展开的表键；默认空数组即全部收起 */
const openedDiffs = ref<string[]>([]);
const filterKeyword = ref('');
const filteredDiffs = computed(() => filterDiffTables(props.items, filterKeyword.value));
const allDiffsOpened = computed(() => isAllDiffsExpanded(filteredDiffs.value, openedDiffs.value));

function resetView() {
  openedDiffs.value = [];
  filterKeyword.value = '';
}

function toggleAllDiffs() {
  openedDiffs.value = allDiffsOpened.value ? [] : filteredDiffs.value.map(diffRowKey);
}

async function copyXml(item: DbDiffView) {
  if (await copyTextToClipboard(item.xmlFragment)) {
    ElMessage.success(t('db.copied'));
  } else {
    ElMessage.error(t('db.copyFailed'));
  }
}
</script>

<template>
  <el-dialog v-model="visible" :title="t('db.diffTitle')" width="72%" top="6vh" @closed="resetView">
    <div v-loading="loading" class="diff-body">
      <el-empty v-if="!items.length" :description="t('db.diffEmpty')" />
      <template v-else>
        <div class="diff-toolbar">
          <el-input
            v-if="items.length > 1"
            v-model="filterKeyword"
            class="diff-filter"
            :placeholder="t('db.filterDiff')"
            clearable
          />
          <div class="diff-toolbar-summary">
            <span class="diff-summary">{{ t('db.diffSummary', { count: items.length }) }}</span>
            <el-button link type="primary" :disabled="!filteredDiffs.length" @click="toggleAllDiffs">
              {{ allDiffsOpened ? t('db.collapseAll') : t('db.expandAll') }}
            </el-button>
          </div>
        </div>

        <el-empty v-if="!filteredDiffs.length" :description="t('common.noData')" :image-size="64" />
        <el-collapse v-else v-model="openedDiffs" class="diff-list">
          <el-collapse-item v-for="item in filteredDiffs" :key="diffRowKey(item)" :name="diffRowKey(item)">
            <template #title>
              <div class="diff-row">
                <div class="diff-row-main">
                  <span class="diff-table-name">{{ item.name || item.tableName }}</span>
                  <span v-if="item.displayName && item.displayName !== item.name" class="diff-display-name">
                    {{ item.displayName }}
                  </span>
                  <code v-if="item.name && item.tableName && item.tableName !== item.name" class="diff-table-physical">
                    {{ item.tableName }}
                  </code>
                  <el-tag size="small" effect="plain" :type="item.hasEntityModel ? 'success' : 'warning'">
                    {{ item.hasEntityModel ? t('db.hasEntityModel') : t('db.noEntityModel') }}
                  </el-tag>
                </div>
                <span class="diff-field-count">{{ t('db.fieldCount', { count: item.extraColumns.length }) }}</span>
              </div>
            </template>
            <div class="diff-detail">
              <div class="diff-detail-head">
                <span class="diff-detail-hint">
                  {{ item.hasEntityModel ? t('db.extraColumns') : t('db.tableXmlHint') }}
                </span>
                <el-button size="small" text type="primary" @click="copyXml(item)">
                  {{ t('db.copyXml') }}
                </el-button>
              </div>
              <div v-if="item.hasEntityModel && item.extraColumns.length" class="diff-column-tags">
                <el-tag v-for="column in item.extraColumns" :key="column" size="small" effect="plain" type="info">
                  {{ column }}
                </el-tag>
              </div>
              <pre class="diff-xml"><code>{{ item.xmlFragment }}</code></pre>
            </div>
          </el-collapse-item>
        </el-collapse>
      </template>
    </div>
    <template #footer>
      <el-button @click="visible = false">{{ t('button.close') }}</el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.diff-body {
  min-height: 120px;
}

.diff-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 12px;
}

.diff-filter {
  flex: 1 1 280px;
  max-width: 360px;
}

.diff-toolbar-summary {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  margin-left: auto;
}

.diff-summary {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.diff-list {
  border-top: 1px solid var(--el-border-color-lighter);
}

.diff-list :deep(.el-collapse-item__header) {
  height: auto;
  min-height: 48px;
  padding: 6px 0;
  line-height: 1.5;
}

.diff-list :deep(.el-collapse-item__content) {
  padding-bottom: 16px;
}

.diff-row {
  display: flex;
  flex: 1 1 auto;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  min-width: 0;
  padding-right: 12px;
}

.diff-row-main {
  display: flex;
  flex: 1 1 auto;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.diff-table-name {
  font-size: 14px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.diff-display-name,
.diff-field-count {
  flex: none;
  font-size: 12px;
  font-weight: 400;
  color: var(--el-text-color-secondary);
}

.diff-table-physical {
  padding: 1px 6px;
  font-family: var(--el-font-family-mono, monospace);
  font-size: 12px;
  color: var(--el-text-color-regular);
  background: var(--el-fill-color-light);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: var(--el-border-radius-small);
}

.diff-detail-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 8px;
}

.diff-detail-hint {
  font-size: 13px;
  font-weight: 500;
  color: var(--el-text-color-regular);
}

.diff-column-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin-bottom: 10px;
}

.diff-xml {
  margin: 0;
  padding: 12px 14px;
  max-height: 320px;
  overflow: auto;
  font-family: var(--el-font-family-mono, monospace);
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-primary);
  white-space: pre;
  tab-size: 2;
  background: var(--el-fill-color-light);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: var(--el-border-radius-base);
}
</style>
