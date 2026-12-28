<script setup lang="ts">
/**
 * 数据库连接列表
 *
 * 列宽按常见桌面宽度收敛：连接串和元信息列可截断并悬浮查看完整值；
 * “模型差异”作为只读诊断主操作直显，维护与下载动作收进“更多”下拉，避免挤占列表宽度。
 */
import { useI18n } from 'vue-i18n';
import { ArrowDown, View } from '@element-plus/icons-vue';
import type { DbItemView } from '@newlifex/cube-vue/core/utils/dbSchema';

defineOptions({ name: 'DatabaseListTable' });

const props = defineProps<{
  items: DbItemView[];
  loading?: boolean;
  acting?: string;
}>();
const emit = defineEmits<{
  'open-schema': [mode: 'tables' | 'entities', name: string];
  'open-diff': [name: string];
  'show-connection': [row: DbItemView];
  compact: [name: string];
  backup: [name: string, compress: boolean];
  download: [name: string];
}>();

const { t } = useI18n();

function isRowBusy(name?: string) {
  return !!name && !!props.acting && props.acting.startsWith(`${name}:`);
}

function runAction(command: string, row: DbItemView) {
  if (!row.name) return;
  if (command === 'backup') emit('backup', row.name, false);
  else if (command === 'compress') emit('backup', row.name, true);
  else if (command === 'download') emit('download', row.name);
  else if (command === 'compact') emit('compact', row.name);
}
</script>

<template>
  <el-table v-loading="loading" :data="items" class="db-list-table" size="small" border>
    <el-table-column prop="name" :label="t('common.name')" min-width="100" show-overflow-tooltip />
    <el-table-column prop="connStr" :label="t('db.connection')" min-width="170">
      <template #default="{ row }">
        <div class="conn-cell">
          <el-tooltip :content="row.connStr || '-'" placement="top" :show-after="300">
            <span class="conn-text">{{ row.connStr || '-' }}</span>
          </el-tooltip>
          <el-tooltip v-if="row.connStr" :content="t('db.connectionDetail')" placement="top" :show-after="300">
            <el-button
              link
              type="primary"
              class="conn-more"
              :aria-label="t('db.connectionDetail')"
              @click="emit('show-connection', row as DbItemView)"
            >
              <el-icon><View /></el-icon>
            </el-button>
          </el-tooltip>
        </div>
      </template>
    </el-table-column>
    <el-table-column prop="typeName" :label="t('db.type')" min-width="80" show-overflow-tooltip />
    <el-table-column prop="version" :label="t('db.version')" min-width="82" show-overflow-tooltip />
    <el-table-column prop="driver" :label="t('db.driver')" min-width="126">
      <template #default="{ row }">
        <el-tooltip
          :content="row.driverVersion ? `${row.driver || '-'} · ${row.driverVersion}` : row.driver || '-'"
          placement="top"
          :show-after="300"
        >
          <div class="driver-cell">
            <span class="driver-name">{{ row.driver || '-' }}</span>
            <span v-if="row.driverVersion" class="driver-version">{{ row.driverVersion }}</span>
          </div>
        </el-tooltip>
      </template>
    </el-table-column>
    <el-table-column :label="t('db.entities')" width="66" align="center">
      <template #default="{ row }">
        <el-link type="primary" @click="emit('open-schema', 'entities', row.name)">{{ row.entities }}</el-link>
      </template>
    </el-table-column>
    <el-table-column :label="t('db.tables')" width="64" align="center">
      <template #default="{ row }">
        <el-link type="primary" @click="emit('open-schema', 'tables', row.name)">{{ row.tables }}</el-link>
      </template>
    </el-table-column>
    <el-table-column prop="backups" :label="t('db.backups')" width="70" align="center" />
    <el-table-column :label="t('common.actions')" width="196" fixed="right">
      <template #default="{ row }">
        <div class="row-actions">
          <el-button link type="primary" data-action="diff" @click="emit('open-diff', row.name)">
            {{ t('db.viewDiff') }}
          </el-button>
          <el-dropdown
            trigger="click"
            :disabled="!!acting || !row.name"
            @command="(command: string) => runAction(command, row as DbItemView)"
          >
            <el-button
              link
              type="primary"
              :loading="isRowBusy(row.name)"
              :disabled="!!acting || !row.name"
              data-action="more"
              aria-haspopup="menu"
            >
              {{ t('grid.more') }}<el-icon class="el-icon--right"><ArrowDown /></el-icon>
            </el-button>
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item command="backup" data-action="backup" :disabled="!!acting">
                  {{ t('db.backup') }}
                </el-dropdown-item>
                <el-dropdown-item command="compress" data-action="compress" :disabled="!!acting">
                  {{ t('db.backupAndCompress') }}
                </el-dropdown-item>
                <el-dropdown-item command="download" data-action="download" :disabled="!!acting">
                  {{ t('db.downloadSchema') }}
                </el-dropdown-item>
                <el-dropdown-item command="compact" data-action="compact" divided :disabled="!!acting">
                  {{ t('db.compact') }}
                </el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </div>
      </template>
    </el-table-column>
  </el-table>
</template>

<style scoped>
.row-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 4px;
  row-gap: 2px;
}

.row-actions :deep(.el-button + .el-button) {
  margin-left: 0;
}

.conn-cell {
  display: flex;
  align-items: center;
  gap: 8px;
  max-width: 100%;
  min-width: 0;
}

.conn-text {
  flex: 1 1 auto;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
  font-size: 12px;
}

.conn-more {
  flex: none;
}

.driver-cell {
  min-width: 0;
  line-height: 1.35;
}

.driver-name {
  display: block;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.driver-version {
  display: block;
  font-size: 11px;
  color: var(--el-text-color-secondary);
}
</style>
