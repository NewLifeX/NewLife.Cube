<script setup lang="ts">
/** 数据表管理工作区：加载数据表/连接/字段计数，客户端筛选分页，新建数据表与打开字段抽屉 */
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { useRoute } from 'vue-router';
import { ElMessage } from 'element-plus';
import { Grid, Lock, Plus, Refresh, Search, Setting, View } from '@element-plus/icons-vue';
import {
  dataStudioApi,
  errorMessage,
  fetchCollection,
  updateEntity,
  type StudioColumn,
  type StudioDatabase,
  type StudioTable,
} from '../api';
import DataStudioPage from '../components/DataStudioPage.vue';
import TableFieldDrawer from '../components/TableFieldDrawer.vue';
import TableCreateDialog from './TableCreateDialog.vue';
import {
  ALL_CONNECTIONS,
  UNLINKED_CONNECTION,
  columnCountOf,
  connectionName,
  countColumnsByTable,
  countTableStatus,
  createDefaultTableFilters,
  existingDatabaseIds,
  filterTables,
  findConnection,
  hasActiveTableFilters,
  hasRowPermission,
  normalizeConnectionFilter,
  paginateList,
  rowPermissionTooltip,
  sortTablesBySort,
  tableTitle,
  type TableFilters,
  type TablePermissionFilter,
  type TableStatusFilter,
} from './tables.logic';
import { splitRoleNames } from './tableSettings.logic';

defineOptions({ name: 'TablesWorkspace' });

interface CreatedTableRef {
  id?: number | string;
  name: string;
  databaseId: number;
}

const route = useRoute();

const databases = ref<StudioDatabase[]>([]);
const tables = ref<StudioTable[]>([]);
const columns = ref<StudioColumn[]>([]);
const loading = ref(false);
const loaded = ref(false);
const loadError = ref('');
const togglingKey = ref('');
const createVisible = ref(false);
const drawerVisible = ref(false);
const selectedTableId = ref<number | null>(null);

const filters = reactive<TableFilters>(createDefaultTableFilters(route.query.databaseId));

const databaseIds = computed(() => existingDatabaseIds(databases.value));
const filteredTables = computed(() =>
  filterTables(sortTablesBySort(tables.value), filters, databaseIds.value),
);
const paged = computed(() => paginateList(filteredTables.value, filters.page, filters.pageSize));
const columnCounts = computed(() => countColumnsByTable(columns.value));
const globalStatusCounts = computed(() => countTableStatus(tables.value));
const summaryCounts = computed(() => countTableStatus(filteredTables.value));
const filteredActive = computed(() => hasActiveTableFilters(filters));
const selectedTable = computed(() =>
  selectedTableId.value == null
    ? null
    : (tables.value.find((table) => Number(table.id) === selectedTableId.value) ?? null),
);
const defaultDatabaseId = computed(() => {
  if (filters.connectionId === ALL_CONNECTIONS || filters.connectionId === UNLINKED_CONNECTION)
    return null;
  const id = Number(filters.connectionId);
  return Number.isFinite(id) ? id : null;
});
const connectionFilterOptions = computed(() => [
  { value: ALL_CONNECTIONS, label: '全部连接' },
  ...databases.value.map((database) => ({
    value: String(database.id),
    label: connectionName(database),
  })),
  { value: UNLINKED_CONNECTION, label: '未关联连接' },
]);
const statusOptions = computed<Array<{ value: TableStatusFilter; label: string; count: number }>>(
  () => [
    { value: 'all', label: '全部', count: globalStatusCounts.value.total },
    { value: 'enabled', label: '已启用', count: globalStatusCounts.value.enabled },
    { value: 'disabled', label: '已停用', count: globalStatusCounts.value.disabled },
  ],
);
const permissionOptions: Array<{ value: TablePermissionFilter; label: string }> = [
  { value: 'all', label: '权限：全部' },
  { value: 'configured', label: '已配置行级权限' },
  { value: 'none', label: '未配置行级权限' },
];

watch(
  () => filters.keyword,
  () => {
    filters.page = 1;
  },
);

watch(
  () => paged.value.page,
  (page) => {
    if (filters.page !== page) filters.page = page;
  },
);

watch(
  () => route.query.databaseId,
  (value) => {
    const next = normalizeConnectionFilter(value);
    if (next === filters.connectionId) return;
    filters.connectionId = next;
    filters.page = 1;
  },
);

async function loadAllColumns(): Promise<StudioColumn[]> {
  const rows: StudioColumn[] = [];
  const pageSize = 500;
  for (let pageIndex = 1; pageIndex <= 20; pageIndex++) {
    const result = await fetchCollection<StudioColumn>(dataStudioApi.columns, {
      pageIndex,
      pageSize,
    });
    rows.push(...result.data);
    if (result.data.length < pageSize) break;
    if (result.total > 0 && rows.length >= result.total) break;
  }
  return rows;
}

async function loadAllTables(): Promise<StudioTable[]> {
  const rows: StudioTable[] = [];
  const pageSize = 500;
  for (let pageIndex = 1; pageIndex <= 40; pageIndex++) {
    const result = await fetchCollection<StudioTable>(dataStudioApi.tables, {
      pageIndex,
      pageSize,
    });
    rows.push(...result.data);
    if (result.data.length < pageSize) break;
    if (result.total > 0 && rows.length >= result.total) break;
  }
  return rows;
}

function sanitizeConnectionFilter(): void {
  const current = filters.connectionId;
  if (current === ALL_CONNECTIONS || current === UNLINKED_CONNECTION) return;
  if (!databases.value.some((database) => String(database.id) === current)) {
    filters.connectionId = ALL_CONNECTIONS;
    filters.page = 1;
  }
}

async function loadAll(): Promise<void> {
  loading.value = true;
  loadError.value = '';
  try {
    const [databaseResult, allTables, allColumns] = await Promise.all([
      fetchCollection<StudioDatabase>(dataStudioApi.databases),
      loadAllTables(),
      loadAllColumns(),
    ]);
    databases.value = databaseResult.data;
    tables.value = allTables;
    columns.value = allColumns;
    loaded.value = true;
    sanitizeConnectionFilter();
  } catch (err) {
    loadError.value = errorMessage(err);
  } finally {
    loading.value = false;
  }
}

function refresh(): void {
  void loadAll();
}

function setConnection(value: string): void {
  filters.connectionId = value;
  filters.page = 1;
}

function setStatus(value: TableStatusFilter): void {
  filters.status = value;
  filters.page = 1;
}

function setPermission(value: TablePermissionFilter): void {
  filters.permission = value;
  filters.page = 1;
}

function setPage(page: number): void {
  filters.page = page;
}

function clearFilters(): void {
  filters.keyword = '';
  filters.connectionId = ALL_CONNECTIONS;
  filters.status = 'all';
  filters.permission = 'all';
  filters.page = 1;
}

function openCreate(): void {
  createVisible.value = true;
}

function openDrawer(table: StudioTable): void {
  if (table.id == null) return;
  selectedTableId.value = Number(table.id);
  drawerVisible.value = true;
}

function openDataPage(table: StudioTable): void {
  if (!table.name) return;
  window.open(`/DataStudio/Data/${encodeURIComponent(table.name)}`, '_blank', 'noopener');
}

async function handleCreated(created: CreatedTableRef): Promise<void> {
  filters.keyword = '';
  filters.connectionId = ALL_CONNECTIONS;
  filters.status = 'all';
  filters.permission = 'all';
  filters.page = 1;
  await loadAll();
  const target =
    created.id != null
      ? tables.value.find((table) => String(table.id) === String(created.id))
      : tables.value.find(
          (table) =>
            table.name === created.name && Number(table.databaseId) === Number(created.databaseId),
        );
  if (target) openDrawer(target);
}

async function handleDrawerChanged(): Promise<void> {
  await loadAll();
}

async function handleTableDeleted(): Promise<void> {
  drawerVisible.value = false;
  selectedTableId.value = null;
  await loadAll();
}

async function toggleTableEnable(
  table: StudioTable,
  value: string | number | boolean,
): Promise<void> {
  if (table.id == null || togglingKey.value) return;
  const key = String(table.id);
  const next = Boolean(value);
  togglingKey.value = key;
  try {
    await updateEntity<StudioTable>(dataStudioApi.tables, table.id, { Enable: next });
    const target = tables.value.find((item) => String(item.id) === key);
    if (target) target.enable = next;
    ElMessage.success(
      next ? `已启用数据表「${tableTitle(table)}」` : `已停用数据表「${tableTitle(table)}」`,
    );
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    togglingKey.value = '';
  }
}

onMounted(() => {
  void loadAll();
});
</script>

<template>
  <DataStudioPage
    eyebrow="元数据资源"
    title="数据表"
    description="数据表是字段配置的入口。点击任意一行打开字段抽屉，按 展示 / 表单 / 校验 / 权限 分组配置字段；表级的行级权限与豁免角色在同一抽屉的「表设置与行级权限」中维护。"
  >
    <template #actions>
      <el-button :icon="Refresh" :loading="loading" @click="refresh">刷新</el-button>
      <el-button type="primary" :icon="Plus" @click="openCreate">新建数据表</el-button>
    </template>

    <div class="ds-card ds-filter-bar">
      <el-input
        v-model="filters.keyword"
        class="ds-filter-search"
        placeholder="搜索名称、资源编码或物理表"
        clearable
        :prefix-icon="Search"
      />
      <el-select
        :model-value="filters.connectionId"
        class="ds-filter-conn"
        filterable
        aria-label="按所属连接筛选"
        @update:model-value="setConnection"
      >
        <el-option
          v-for="item in connectionFilterOptions"
          :key="item.value"
          :label="item.label"
          :value="item.value"
        />
      </el-select>
      <div class="ds-seg" role="group" aria-label="按启用状态筛选">
        <button
          v-for="item in statusOptions"
          :key="item.value"
          type="button"
          class="ds-seg-btn"
          :class="{ 'is-active': filters.status === item.value }"
          :aria-pressed="filters.status === item.value"
          @click="setStatus(item.value)"
        >
          {{ item.label }}<span class="ds-seg-count">{{ item.count }}</span>
        </button>
      </div>
      <el-select
        :model-value="filters.permission"
        class="ds-filter-perm"
        aria-label="按行级权限筛选"
        @update:model-value="setPermission"
      >
        <el-option
          v-for="item in permissionOptions"
          :key="item.value"
          :label="item.label"
          :value="item.value"
        />
      </el-select>
      <el-button link :disabled="!filteredActive" @click="clearFilters">清空筛选</el-button>
    </div>

    <div class="ds-card ds-table-card">
      <el-alert
        v-if="loadError"
        type="error"
        :closable="false"
        show-icon
        :title="loadError"
        class="ds-load-error"
      >
        <el-button size="small" type="primary" :loading="loading" @click="refresh">重试</el-button>
      </el-alert>

      <div v-if="loading && !loaded" class="ds-initial-loading">
        <el-skeleton :rows="6" animated />
      </div>
      <el-empty v-else-if="loaded && tables.length === 0" :image-size="96">
        <template #description>
          <div class="ds-empty-title">还没有登记数据表</div>
          <div class="ds-empty-desc">
            数据表是字段配置的入口。先登记一个物理表或视图，再为它配置字段与行级权限。
          </div>
        </template>
        <el-button type="primary" :icon="Plus" @click="openCreate">新建数据表</el-button>
      </el-empty>
      <el-empty v-else-if="loaded && paged.total === 0" :image-size="96">
        <template #description>
          <div class="ds-empty-title">没有找到匹配的数据表</div>
          <div class="ds-empty-desc">
            当前筛选条件下没有数据表。可以清空筛选，或调整关键字、所属连接与权限条件。
          </div>
        </template>
        <el-button type="primary" :icon="Refresh" @click="clearFilters">清空筛选</el-button>
        <el-button :icon="Plus" @click="openCreate">新建数据表</el-button>
      </el-empty>
      <template v-else-if="loaded">
        <div class="ds-table-summary">
          <div class="ds-table-summary-left">
            <span class="ds-pill ds-pill-success"
              >已启用 <b>{{ summaryCounts.enabled }}</b></span
            >
            <span class="ds-pill"
              >已停用 <b>{{ summaryCounts.disabled }}</b></span
            >
            <span class="ds-pill ds-pill-primary"
              >行级权限已配置 <b>{{ summaryCounts.configured }}</b></span
            >
            <span v-if="filteredActive" class="ds-pill">筛选生效中</span>
          </div>
          <span class="ds-muted ds-toolbar-hint">点击任意一行打开字段配置抽屉</span>
        </div>

        <el-table
          v-loading="loading"
          :data="paged.rows"
          row-key="id"
          class="ds-table"
          row-class-name="ds-table-row"
          @row-click="openDrawer"
        >
          <el-table-column label="数据表" min-width="200">
            <template #default="{ row }">
              <div class="ds-table-name">
                <span class="ds-table-icon"
                  ><el-icon><Grid /></el-icon
                ></span>
                <div class="ds-table-name-text">
                  <div class="ds-table-name-title">
                    {{ tableTitle(row) }}
                    <span
                      v-if="hasRowPermission(row)"
                      class="ds-pill ds-pill-primary ds-table-badge"
                    >
                      <el-icon><Lock /></el-icon>行级
                    </span>
                  </div>
                  <div class="ds-table-code">{{ row.name || '—' }}</div>
                </div>
              </div>
            </template>
          </el-table-column>
          <el-table-column label="所属连接" min-width="140">
            <template #default="{ row }">
              <span class="ds-conn-ref">{{
                connectionName(findConnection(databases, row.databaseId))
              }}</span>
            </template>
          </el-table-column>
          <el-table-column label="物理表" min-width="170">
            <template #default="{ row }">
              <code class="ds-phys-name">{{ row.tableName || '—' }}</code>
            </template>
          </el-table-column>
          <el-table-column label="字段数" width="100">
            <template #default="{ row }">
              <div class="ds-field-count">
                <span class="ds-strong">{{ columnCountOf(columnCounts, row.id).total }}</span>
                <span class="ds-muted">{{ columnCountOf(columnCounts, row.id).enabled }} 启用</span>
              </div>
            </template>
          </el-table-column>
          <el-table-column label="行级权限" min-width="150">
            <template #default="{ row }">
              <el-tooltip :content="rowPermissionTooltip(row)" placement="top" :show-after="200">
                <span v-if="hasRowPermission(row)" class="ds-perm-cell">
                  <span class="ds-pill ds-pill-primary"
                    ><el-icon><Lock /></el-icon>已配置</span
                  >
                  <span v-if="splitRoleNames(row.systemRoles).length" class="ds-muted">
                    {{ splitRoleNames(row.systemRoles).length }} 角色豁免
                  </span>
                </span>
                <span v-else class="ds-pill">未配置</span>
              </el-tooltip>
            </template>
          </el-table-column>
          <el-table-column label="状态" width="140">
            <template #default="{ row }">
              <span class="ds-state-cell" @click.stop>
                <el-switch
                  :model-value="Boolean(row.enable)"
                  :loading="togglingKey === String(row.id)"
                  :aria-label="row.enable ? '停用数据表' : '启用数据表'"
                  @change="(value: string | number | boolean) => toggleTableEnable(row, value)"
                />
                <span class="ds-state-text" :class="{ 'is-off': !row.enable }">
                  {{ row.enable ? '已启用' : '已停用' }}
                </span>
              </span>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="210" fixed="right">
            <template #default="{ row }">
              <el-button
                link
                type="primary"
                size="small"
                :icon="View"
                @click.stop="openDataPage(row)"
              >
                打开数据页
              </el-button>
              <el-button
                size="small"
                type="primary"
                plain
                :icon="Setting"
                @click.stop="openDrawer(row)"
              >
                配置字段
              </el-button>
            </template>
          </el-table-column>
        </el-table>

        <div class="ds-table-pager">
          <span class="ds-muted">
            共 <b class="ds-strong">{{ paged.total }}</b> 条 · 每页 {{ filters.pageSize }} 条<span
              v-if="filteredActive"
            >
              · 已筛选</span
            >
          </span>
          <el-pagination
            background
            layout="prev, pager, next"
            :total="paged.total"
            :page-size="filters.pageSize"
            :current-page="paged.page"
            @current-change="setPage"
          />
        </div>
      </template>
    </div>

    <TableCreateDialog
      v-model="createVisible"
      :databases="databases"
      :tables="tables"
      :default-database-id="defaultDatabaseId"
      @created="handleCreated"
    />
    <TableFieldDrawer
      v-model="drawerVisible"
      :table="selectedTable"
      :databases="databases"
      @changed="handleDrawerChanged"
      @deleted="handleTableDeleted"
    />
  </DataStudioPage>
</template>

<style scoped>
.ds-filter-bar {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  padding: 12px 16px;
}

.ds-filter-search {
  width: 280px;
  max-width: 100%;
}

.ds-filter-conn {
  width: 190px;
}

.ds-filter-perm {
  width: 170px;
}

.ds-seg {
  display: inline-flex;
  align-items: center;
  gap: 2px;
  padding: 2px;
  background: var(--el-fill-color-light);
  border-radius: 8px;
}

.ds-seg-btn {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px 10px;
  font: inherit;
  font-size: 13px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
  background: transparent;
  border: none;
  border-radius: 6px;
  cursor: pointer;
  white-space: nowrap;
}

.ds-seg-btn:hover {
  color: var(--el-color-primary);
}

.ds-seg-btn.is-active {
  font-weight: 600;
  color: var(--el-color-primary);
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);
}

.ds-seg-count {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.ds-seg-btn.is-active .ds-seg-count {
  color: var(--el-color-primary);
}

.ds-table-card {
  padding: 0;
  overflow: hidden;
}

.ds-load-error {
  margin: 12px 16px 0;
  width: auto;
}

.ds-initial-loading {
  padding: 20px 16px;
}

.ds-table-summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  flex-wrap: wrap;
  padding: 12px 16px;
}

.ds-table-summary-left {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
}

.ds-table-summary b {
  font-weight: 700;
}

.ds-toolbar-hint {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

.ds-table-card :deep(.el-table th.el-table__cell) {
  font-weight: 600;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-light);
}

.ds-table-card :deep(.ds-table-row) {
  cursor: pointer;
}

.ds-table-name {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.ds-table-icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex: none;
  width: 32px;
  height: 32px;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 8px;
}

.ds-table-name-text {
  min-width: 0;
}

.ds-table-name-title {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
  font-weight: 600;
  line-height: 1.5;
  color: var(--el-text-color-primary);
}

.ds-table-badge {
  padding: 0 6px;
}

.ds-table-code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  line-height: 1.4;
  color: var(--el-text-color-secondary);
}

.ds-conn-ref {
  color: var(--el-text-color-regular);
}

.ds-phys-name {
  padding: 1px 5px;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  color: var(--el-text-color-regular);
  background: var(--el-fill-color-light);
  border-radius: 4px;
}

.ds-field-count {
  display: flex;
  flex-direction: column;
  line-height: 1.4;
}

.ds-perm-cell {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
}

.ds-state-cell {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  cursor: default;
}

.ds-state-text {
  font-size: 12px;
  white-space: nowrap;
  color: var(--el-color-success);
}

.ds-state-text.is-off {
  color: var(--el-text-color-secondary);
}

.ds-table-pager {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
  padding: 12px 16px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.ds-empty-title {
  font-size: 14px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.ds-empty-desc {
  max-width: 420px;
  margin: 4px auto 0;
  font-size: 12px;
  line-height: 1.7;
  color: var(--el-text-color-secondary);
}

@media (max-width: 900px) {
  .ds-filter-search {
    width: 100%;
  }

  .ds-filter-conn,
  .ds-filter-perm {
    flex: 1;
    min-width: 150px;
  }
}
</style>
