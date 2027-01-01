<script setup lang="ts">
/** 数据连接管理工作区：加载连接与引用数据表统计，搜索/类型筛选，测试、编辑与删除 */
import { computed, onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { InfoFilled, Plus, Search } from '@element-plus/icons-vue';
import {
  dataStudioApi,
  deleteEntity,
  errorMessage,
  fetchCollection,
  testDatabaseConnection,
  type DataStudioConnectionTestResult,
  type StudioDatabase,
  type StudioTable,
} from '../api';
import DataStudioPage from '../components/DataStudioPage.vue';
import ConnectionFormDialog from '../components/ConnectionFormDialog.vue';
import ConnectionCard from './ConnectionCard.vue';
import {
  connectionTitle,
  countConnectionKinds,
  countTablesByDatabase,
  describeConnectionTest,
  filterConnections,
  sortConnections,
  tableCountOf,
  tablesPathForDatabase,
  type ConnectionFilter,
} from './connections.logic';

defineOptions({ name: 'ConnectionsWorkspace' });

const router = useRouter();

const connections = ref<StudioDatabase[]>([]);
const tables = ref<StudioTable[]>([]);
const loading = ref(false);
const loaded = ref(false);
const loadError = ref('');
const connectionFilter = ref<ConnectionFilter>('all');
const keyword = ref('');
const testingKey = ref('');
const deletingKey = ref('');
const testResults = reactive<Record<string, DataStudioConnectionTestResult>>({});
const actionErrors = reactive<Record<string, string>>({});
const dialogVisible = ref(false);
const editingConnection = ref<StudioDatabase | null>(null);

const kindCounts = computed(() => countConnectionKinds(connections.value));
const tableCounts = computed(() => countTablesByDatabase(tables.value));
const visibleConnections = computed(() =>
  filterConnections(connections.value, connectionFilter.value, keyword.value),
);
const filterOptions = computed<Array<{ value: ConnectionFilter; label: string; count: number }>>(
  () => [
    { value: 'all', label: '全部', count: kindCounts.value.all },
    { value: 'auto', label: '自动同步', count: kindCounts.value.auto },
    { value: 'manual', label: '手工连接', count: kindCounts.value.manual },
  ],
);

async function fetchAllTables(): Promise<StudioTable[]> {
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

async function load(): Promise<void> {
  loading.value = true;
  loadError.value = '';
  try {
    const [databaseResult, allTables] = await Promise.all([
      fetchCollection<StudioDatabase>(dataStudioApi.databases),
      fetchAllTables(),
    ]);
    connections.value = sortConnections(databaseResult.data);
    tables.value = allTables;
    loaded.value = true;
  } catch (err) {
    loadError.value = errorMessage(err);
  } finally {
    loading.value = false;
  }
}

function refresh(): void {
  void load();
}

function showAll(): void {
  connectionFilter.value = 'all';
  keyword.value = '';
}

function openCreate(): void {
  editingConnection.value = null;
  dialogVisible.value = true;
}

function openEdit(connection: StudioDatabase): void {
  editingConnection.value = connection;
  dialogVisible.value = true;
}

async function handleSaved(mode: 'create' | 'edit', id?: number | string): Promise<void> {
  if (id != null) {
    delete testResults[String(id)];
    delete actionErrors[String(id)];
  }
  if (mode === 'create') {
    connectionFilter.value = 'all';
    keyword.value = '';
  }
  await load();
}

async function runTest(connection: StudioDatabase): Promise<void> {
  if (connection.id == null) return;
  if (testingKey.value) {
    ElMessage.info('已有连接正在测试，请稍候');
    return;
  }
  const key = String(connection.id);
  testingKey.value = key;
  delete actionErrors[key];
  try {
    const result = await testDatabaseConnection(connection.id);
    testResults[key] = result;
    const view = describeConnectionTest(result);
    if (result.success)
      ElMessage.success(`「${connectionTitle(connection)}」${view?.text ?? '连接正常'}`);
    else ElMessage.error(`「${connectionTitle(connection)}」${view?.text ?? '连接失败'}`);
  } catch (err) {
    const message = errorMessage(err);
    testResults[key] = { success: false, message };
    ElMessage.error(`「${connectionTitle(connection)}」测试失败：${message}`);
  } finally {
    testingKey.value = '';
  }
}

async function removeConnection(connection: StudioDatabase): Promise<void> {
  if (connection.id == null) return;
  if (!connection.isManual) {
    ElMessage.warning('自动同步连接由配置中心管理，不能在数据工坊删除');
    return;
  }
  const key = String(connection.id);
  const count = tableCountOf(tableCounts.value, connection.id).total;
  const message =
    count > 0
      ? `该连接下仍有 ${count} 张数据表引用。后端会拒绝删除；请先在数据表中解除引用或迁移，再删除连接。如果只是暂时不用，可以编辑连接并停用。`
      : '将删除该手工连接及其加密保存的连接串，操作不可撤销。如果只是暂时不用，建议编辑连接并停用。';
  try {
    await ElMessageBox.confirm(message, `删除数据连接「${connectionTitle(connection)}」？`, {
      type: 'warning',
      confirmButtonText: '确认删除',
      cancelButtonText: '取消',
    });
  } catch {
    return;
  }
  deletingKey.value = key;
  delete actionErrors[key];
  try {
    await deleteEntity(dataStudioApi.databases, connection.id);
    delete testResults[key];
    ElMessage.success(`已删除数据连接「${connectionTitle(connection)}」`);
    await load();
    if (connectionFilter.value === 'manual' && !connections.value.some((item) => item.isManual)) {
      connectionFilter.value = 'all';
    }
  } catch (err) {
    const messageText = errorMessage(err);
    actionErrors[key] = messageText;
    ElMessage.error(messageText);
  } finally {
    deletingKey.value = '';
  }
}

function goTables(connection: StudioDatabase): void {
  if (connection.id == null) return;
  void router.push(tablesPathForDatabase(connection.id));
}

onMounted(() => {
  void load();
});
</script>

<template>
  <DataStudioPage
    eyebrow="数据来源"
    title="数据连接"
    description="区分两种连接：自动同步连接只登记连接名，连接串由配置中心维护；手工连接会把连接字符串加密保存，保存后不再回显明文。删除或停用连接前，请先确认其下数据表的引用关系。"
  >
    <template #actions>
      <el-button type="primary" :icon="Plus" @click="openCreate">新建连接</el-button>
    </template>

    <el-alert type="info" :closable="false" show-icon title="连接串安全">
      <span>
        自动同步连接<b>不保存连接串</b>；手工连接使用服务端密钥<b>加密保存</b>，列表与详情接口都不会返回明文。测试连接只验证可用性，不会修改配置。
      </span>
    </el-alert>

    <div class="ds-conn-toolbar">
      <div class="ds-seg" role="group" aria-label="按连接类型筛选">
        <button
          v-for="item in filterOptions"
          :key="item.value"
          type="button"
          class="ds-seg-btn"
          :class="{ 'is-active': connectionFilter === item.value }"
          :aria-pressed="connectionFilter === item.value"
          @click="connectionFilter = item.value"
        >
          {{ item.label }}<span class="ds-seg-count">{{ item.count }}</span>
        </button>
      </div>
      <el-input
        v-model="keyword"
        class="ds-conn-search"
        placeholder="搜索名称、连接名或类型"
        clearable
        :prefix-icon="Search"
      />
      <span class="ds-muted ds-conn-note">
        <el-icon><InfoFilled /></el-icon>
        自动同步连接来自配置中心；手工连接仅用于无法在配置中心登记的库
      </span>
    </div>

    <el-alert v-if="loadError" type="error" :closable="false" show-icon :title="loadError">
      <el-button size="small" type="primary" :loading="loading" @click="refresh">重试</el-button>
    </el-alert>

    <div v-if="loading && !loaded" class="ds-card ds-conn-loading">
      <el-skeleton :rows="6" animated />
    </div>
    <div v-else-if="loaded && connections.length === 0" class="ds-card">
      <el-empty :image-size="96">
        <template #description>
          <div class="ds-empty-title">还没有数据连接</div>
          <div class="ds-empty-desc">
            数据连接是数据表与查询的数据来源。自动同步连接来自配置中心，也可以新建一个手工连接。
          </div>
        </template>
        <el-button type="primary" :icon="Plus" @click="openCreate">新建连接</el-button>
      </el-empty>
    </div>
    <div v-else-if="loaded && visibleConnections.length === 0" class="ds-card">
      <el-empty :image-size="96">
        <template #description>
          <div class="ds-empty-title">这个分类下还没有连接</div>
          <div class="ds-empty-desc">
            可以切换分类查看全部连接，或调整搜索关键字，也可以新建一个数据连接。
          </div>
        </template>
        <el-button type="primary" :icon="Plus" @click="openCreate">新建连接</el-button>
        <el-button @click="showAll">查看全部连接</el-button>
      </el-empty>
    </div>
    <div v-else-if="loaded" class="ds-conn-grid">
      <ConnectionCard
        v-for="item in visibleConnections"
        :key="String(item.id)"
        :connection="item"
        :table-count="tableCountOf(tableCounts, item.id)"
        :testing="testingKey === String(item.id)"
        :test-result="testResults[String(item.id)]"
        :action-error="actionErrors[String(item.id)]"
        :deleting="deletingKey === String(item.id)"
        @test="runTest(item)"
        @edit="openEdit(item)"
        @delete="removeConnection(item)"
        @view-tables="goTables(item)"
      />
    </div>

    <ConnectionFormDialog
      v-model="dialogVisible"
      :connection="editingConnection"
      :connections="connections"
      @saved="handleSaved"
    />
  </DataStudioPage>
</template>

<style scoped>
.ds-conn-toolbar {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.ds-conn-search {
  width: 240px;
  max-width: 100%;
}

.ds-conn-note {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  margin-left: auto;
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

.ds-conn-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 12px;
  align-items: stretch;
}

.ds-conn-loading {
  padding: 20px 16px;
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
  .ds-conn-search {
    width: 100%;
  }

  .ds-conn-note {
    margin-left: 0;
  }

  .ds-conn-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
