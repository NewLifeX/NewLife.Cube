<script setup lang="ts">
/**
 * 数据库管理（M3 自定义页）
 *
 * 元数据表达不了：数据库清单、表结构/实体结构诊断、模型差异与备份动作。
 * 数据全部来自 `DbController` 的 JSON 接口，状态与动作收在 `useDbAdmin`，本文件只做渲染。
 */
import { computed, onMounted, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { columnFlag, precisionText } from '@newlifex/cube-vue/core/utils/dbSchema';
import type { DbColumnView, DbItemView } from '@newlifex/cube-vue/core/utils/dbSchema';
import PageHelpButton from '@newlifex/cube-vue/core/views/components/PageHelpButton.vue';
import DatabaseListTable from './components/DatabaseListTable.vue';
import ModelDiffDialog from './components/ModelDiffDialog.vue';
import { useDbAdmin } from './useDbAdmin';

const { t } = useI18n();
const { databases, loading, acting, schemaVisible, schemaLoading, schemaMode, schemas, diffVisible, diffLoading, diffs, loadDatabases, openSchema, openDiff, compact, backup, downloadSchema } = useDbAdmin();

/** 表/实体结构：折叠项与过滤关键字。表多时默认全收起，按需展开 */
const openedSchemas = ref<string[]>([]);
const schemaFilter = ref('');

/** 按过滤关键字筛选表/实体，匹配名称、表名与显示名 */
const filteredSchemas = computed(() => {
  const keyword = schemaFilter.value.trim().toLowerCase();
  if (!keyword) return schemas.value;
  return schemas.value.filter(
    (item) =>
      String(item.name ?? '').toLowerCase().includes(keyword) ||
      String(item.tableName ?? '').toLowerCase().includes(keyword) ||
      String(item.displayName ?? '').toLowerCase().includes(keyword),
  );
});

/** 连接串详情：完整展示已脱敏的连接串，避免被表格省略号截断 */
const connVisible = ref(false);
const connRow = ref<DbItemView | null>(null);

function showConnection(row: DbItemView) {
  connRow.value = row;
  connVisible.value = true;
}

onMounted(() => loadDatabases());
</script>

<template>
  <div class="db-page">
    <el-card>
      <template #header>
        <div class="card-header">
          <span>{{ t('db.listTitle') }}</span>
          <div class="card-actions">
            <PageHelpButton :title="t('db.title')" :description="t('db.subtitle')" />
            <el-button size="small" :loading="loading" @click="loadDatabases()">
              {{ t('grid.refresh') }}
            </el-button>
          </div>
        </div>
      </template>

      <DatabaseListTable
        :items="databases"
        :loading="loading"
        :acting="acting"
        @open-schema="openSchema"
        @open-diff="openDiff"
        @show-connection="showConnection"
        @compact="compact"
        @backup="backup"
        @download="downloadSchema"
      />
    </el-card>

    <el-dialog v-model="connVisible" :title="`${t('db.connection')} - ${connRow?.name ?? ''}`" width="680px">
      <el-descriptions :column="1" border>
        <el-descriptions-item :label="t('db.type')">{{ connRow?.type || '-' }}</el-descriptions-item>
        <el-descriptions-item :label="t('db.version')">{{ connRow?.version || '-' }}</el-descriptions-item>
        <el-descriptions-item :label="t('db.driver')">{{ connRow?.driver || '-' }}</el-descriptions-item>
        <el-descriptions-item :label="t('db.connection')">
          <code class="conn-full">{{ connRow?.connStr || '-' }}</code>
        </el-descriptions-item>
      </el-descriptions>
      <p class="muted">{{ t('db.connectionMasked') }}</p>
      <template #footer>
        <el-button @click="connVisible = false">{{ t('button.close') }}</el-button>
      </template>
    </el-dialog>

    <el-dialog
      v-model="schemaVisible"
      :title="schemaMode === 'tables' ? t('db.tableStructureTitle') : t('db.entityStructureTitle')"
      width="80%"
      top="6vh"
    >
      <div v-loading="schemaLoading" class="schema-body">
        <el-empty v-if="!schemas.length" :description="t('common.noData')" />
        <!-- 表/实体可能有几百个，默认折叠并支持过滤，避免一次铺开几千行找不到目标 -->
        <el-input
          v-if="schemas.length > 8"
          v-model="schemaFilter"
          class="schema-filter"
          :placeholder="t('db.filterSchema')"
          clearable
        />
        <el-collapse v-model="openedSchemas">
          <el-collapse-item v-for="item in filteredSchemas" :key="item.tableName" :name="item.tableName">
            <template #title>
              <span class="schema-title">
                {{ item.displayName || item.name }}
                <span class="muted">({{ item.tableName }}) [{{ item.count }}]</span>
              </span>
            </template>
            <el-table class="schema-table" :data="item.columns" size="small" border max-height="360">
            <el-table-column prop="name" :label="t('db.columnName')" min-width="140" show-overflow-tooltip />
            <el-table-column prop="displayName" :label="t('db.displayName')" min-width="140" show-overflow-tooltip />
            <el-table-column prop="type" :label="t('db.dataType')" width="120" />
            <el-table-column :label="t('db.length')" width="80" align="center">
              <template #default="{ row }">{{ row.length || '' }}</template>
            </el-table-column>
            <el-table-column :label="t('db.precision')" width="110" align="center">
              <template #default="{ row }">{{ precisionText(row as DbColumnView) }}</template>
            </el-table-column>
            <el-table-column :label="t('db.keyFlag')" width="70" align="center">
              <template #default="{ row }">{{ columnFlag(row as DbColumnView) }}</template>
            </el-table-column>
            <el-table-column :label="t('db.nullable')" width="70" align="center">
              <template #default="{ row }">{{ row.nullable ? '' : 'N' }}</template>
            </el-table-column>
              <el-table-column prop="description" :label="t('db.description')" min-width="180" show-overflow-tooltip />
            </el-table>
          </el-collapse-item>
        </el-collapse>
      </div>
      <template #footer>
        <el-button @click="schemaVisible = false">{{ t('button.close') }}</el-button>
      </template>
    </el-dialog>

    <ModelDiffDialog v-model="diffVisible" :items="diffs" :loading="diffLoading" />
  </div>
</template>

<style scoped>
.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px 12px;
}

.card-actions {
  display: flex;
  align-items: center;
  gap: 4px;
}

.card-actions :deep(.el-button) {
  margin-left: 0;
}

.schema-table + .schema-table {
  margin-top: 16px;
}

.schema-title {
  /* 折叠标题内不需要额外下边距，由面板自身控制间距 */
  margin: 0 0 8px;
  font-size: 14px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.muted {
  margin-left: 6px;
  font-size: 12px;
  font-weight: 400;
  color: var(--el-text-color-secondary);
}

.conn-full {
  font-family: var(--el-font-family-mono, monospace);
  font-size: 12px;
  word-break: break-all;
}
</style>

.schema-filter {
  margin-bottom: 12px;
}
