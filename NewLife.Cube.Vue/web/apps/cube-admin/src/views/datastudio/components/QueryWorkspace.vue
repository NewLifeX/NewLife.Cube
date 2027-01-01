<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { InfoFilled, MagicStick, Plus, Refresh, Tickets } from '@element-plus/icons-vue';
import DataStudioPageShell from './DataStudioPage.vue';
import QueryDetailPanel from './QueryDetailPanel.vue';
import QueryFormDialog from './QueryFormDialog.vue';
import QueryPageDialog from './QueryPageDialog.vue';
import QueryPageHeader from './QueryPageHeader.vue';
import QueryPageList from './QueryPageList.vue';
import QueryTabs from './QueryTabs.vue';
import {
  createEntity,
  dataStudioApi,
  deleteEntity,
  errorMessage,
  fetchEntityList,
  fetchHtmlVersions,
  updateEntity,
  type DataStudioPage,
  type StudioDatabase,
  type StudioQuery,
  type StudioTable,
} from '../api';
import {
  PAGE_KIND_FILTERS,
  buildPageListItems,
  countPendingHtmlVersions,
  filterPageList,
  findPageIdByFocus,
  hasQueryFlag,
  pageKindCounts,
  pageTitle,
  queriesForPage,
  queryTitle,
  resolvePageRoute,
  type PageKindFilter,
  type PageListItem,
} from '../queries/queries.logic';
import { copyTextToClipboard } from '../queries/clipboard';

defineOptions({ name: 'QueryWorkspace' });

const route = useRoute();
const router = useRouter();

const pages = ref<DataStudioPage[]>([]);
const queries = ref<StudioQuery[]>([]);
const databases = ref<StudioDatabase[]>([]);
const tables = ref<StudioTable[]>([]);

const loading = ref(false);
const loaded = ref(false);
const error = ref('');
const queriesLoading = ref(false);

const kind = ref<PageKindFilter>('all');
const keyword = ref('');
const selectedPageId = ref('');
const selectedQueryId = ref('');

const pageDialogVisible = ref(false);
const editingPage = ref<DataStudioPage | null>(null);
const pageSaving = ref(false);
const pageDialogError = ref('');
const deletingPage = ref(false);
const togglingPage = ref(false);

const queryDialogVisible = ref(false);
const editingQuery = ref<StudioQuery | null>(null);
const querySaving = ref(false);
const queryDialogError = ref('');
const togglingQueryId = ref('');
const deletingQueryId = ref('');

const optionsLoaded = ref(false);
const optionsLoading = ref(false);
const optionsError = ref('');

const draftVersionCount = ref<number | null>(null);
const versionsLoading = ref(false);
const versionsError = ref('');

let queryRequestToken = 0;
let versionRequestToken = 0;

const counts = computed(() => pageKindCounts(pages.value));
const filteredPages = computed(() => filterPageList(pages.value, kind.value, keyword.value));
const pageItems = computed(() => buildPageListItems(filteredPages.value, queries.value));
const currentPage = computed<DataStudioPage | null>(() => {
  const matched = filteredPages.value.find((page) => String(page.id) === selectedPageId.value);
  return matched ?? filteredPages.value[0] ?? null;
});
const currentPageId = computed(() =>
  currentPage.value?.id !== undefined && currentPage.value?.id !== null ? String(currentPage.value.id) : '',
);
const currentPageTitle = computed(() => pageTitle(currentPage.value));
const pageQueries = computed(() => queriesForPage(queries.value, currentPage.value?.id));
const currentQuery = computed<StudioQuery | null>(() => {
  const matched = pageQueries.value.find((query) => String(query.id) === selectedQueryId.value);
  return matched ?? pageQueries.value[0] ?? null;
});
const currentQueryId = computed(() => {
  const query = currentQuery.value;
  if (!query) return '';
  return query.id !== undefined && query.id !== null ? String(query.id) : String(query.name ?? '');
});
const hasFilter = computed(() => kind.value !== 'all' || keyword.value.trim().length > 0);

async function loadWorkspace(options: { keepSelection?: boolean } = {}): Promise<void> {
  loading.value = true;
  error.value = '';
  try {
    const [pageResult, queryResult] = await Promise.all([
      fetchEntityList<DataStudioPage>(dataStudioApi.pages),
      fetchEntityList<StudioQuery>(dataStudioApi.queries),
    ]);
    pages.value = pageResult.data;
    queries.value = queryResult.data;
    loaded.value = true;
    if (!options.keepSelection) {
      const focusId = findPageIdByFocus(pages.value, route.query.focus);
      if (focusId) selectedPageId.value = focusId;
    }
  } catch (err) {
    error.value = errorMessage(err);
  } finally {
    loading.value = false;
  }
}

function refreshWorkspace(): void {
  void loadWorkspace({ keepSelection: loaded.value });
}

async function reloadQueries(): Promise<void> {
  const token = ++queryRequestToken;
  queriesLoading.value = true;
  try {
    const result = await fetchEntityList<StudioQuery>(dataStudioApi.queries);
    if (token !== queryRequestToken) return;
    queries.value = result.data;
  } catch (err) {
    if (token === queryRequestToken) ElMessage.error(errorMessage(err));
  } finally {
    if (token === queryRequestToken) queriesLoading.value = false;
  }
}

async function reloadPages(): Promise<void> {
  try {
    const result = await fetchEntityList<DataStudioPage>(dataStudioApi.pages);
    pages.value = result.data;
  } catch (err) {
    ElMessage.error(`页面列表刷新失败：${errorMessage(err)}`);
  }
}

function applyFocus(focus: unknown): void {
  const id = findPageIdByFocus(pages.value, focus);
  if (id) {
    selectedPageId.value = id;
    selectedQueryId.value = '';
  }
}

function selectPage(item: PageListItem): void {
  if (item.id === currentPageId.value) return;
  selectedPageId.value = item.id;
  selectedQueryId.value = '';
  void reloadQueries();
}

function setKeyword(value: string): void {
  keyword.value = value ?? '';
}

function setKind(value: PageKindFilter): void {
  kind.value = value;
  selectedQueryId.value = '';
}

function clearFilters(): void {
  kind.value = 'all';
  keyword.value = '';
  selectedQueryId.value = '';
}

function selectQuery(query: StudioQuery): void {
  selectedQueryId.value = query.id !== undefined && query.id !== null ? String(query.id) : String(query.name ?? '');
}

function openCreatePage(): void {
  editingPage.value = null;
  pageDialogError.value = '';
  pageDialogVisible.value = true;
}

function openEditPage(): void {
  if (!currentPage.value) return;
  editingPage.value = currentPage.value;
  pageDialogError.value = '';
  pageDialogVisible.value = true;
}

async function submitPage(payload: Record<string, unknown>): Promise<void> {
  if (pageSaving.value) return;
  const editing = editingPage.value;
  pageSaving.value = true;
  pageDialogError.value = '';
  try {
    if (editing?.id !== undefined && editing?.id !== null) {
      await updateEntity<DataStudioPage>(dataStudioApi.pages, editing.id, payload);
      ElMessage.success('页面已保存');
      pageDialogVisible.value = false;
      kind.value = 'all';
      keyword.value = '';
      selectedPageId.value = String(editing.id);
      await loadWorkspace({ keepSelection: true });
    } else {
      const created = await createEntity<DataStudioPage>(dataStudioApi.pages, payload);
      ElMessage.success('页面已创建');
      pageDialogVisible.value = false;
      kind.value = 'all';
      keyword.value = '';
      selectedQueryId.value = '';
      await loadWorkspace({ keepSelection: true });
      const createdId = created?.id !== undefined && created?.id !== null ? String(created.id) : '';
      const code = typeof payload.code === 'string' ? payload.code : '';
      const matched = pages.value.find(
        (page) => (createdId.length > 0 && String(page.id) === createdId) || (code.length > 0 && page.code === code),
      );
      selectedPageId.value =
        matched && matched.id !== undefined && matched.id !== null ? String(matched.id) : '';
    }
  } catch (err) {
    pageDialogError.value = errorMessage(err);
  } finally {
    pageSaving.value = false;
  }
}

async function togglePageEnable(value: boolean): Promise<void> {
  const page = currentPage.value;
  if (!page || page.id === undefined || page.id === null || togglingPage.value) return;
  togglingPage.value = true;
  try {
    await updateEntity<DataStudioPage>(dataStudioApi.pages, page.id, { enable: value });
    const target = pages.value.find((item) => String(item.id) === String(page.id));
    if (target) target.enable = value;
    ElMessage.success(value ? '页面已启用' : '页面已停用');
    await reloadPages();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    togglingPage.value = false;
  }
}

async function removePage(): Promise<void> {
  const page = currentPage.value;
  if (!page || page.id === undefined || page.id === null || deletingPage.value) return;
  const queryCount = pageQueries.value.length;
  try {
    await ElMessageBox.confirm(
      `删除后该页面下的 ${queryCount} 条查询与 HTML 版本将一并清理，且不可恢复。`,
      `删除页面「${pageTitle(page)}」`,
      { type: 'warning', confirmButtonText: '删除', cancelButtonText: '取消' },
    );
  } catch (err) {
    if (err !== 'cancel' && err !== 'close') ElMessage.error(errorMessage(err));
    return;
  }
  deletingPage.value = true;
  try {
    await deleteEntity(dataStudioApi.pages, page.id);
    ElMessage.success('页面已删除');
    selectedPageId.value = '';
    selectedQueryId.value = '';
    await loadWorkspace({ keepSelection: true });
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    deletingPage.value = false;
  }
}

async function copyPageRoute(): Promise<void> {
  const routeText = resolvePageRoute(currentPage.value);
  if (!routeText) {
    ElMessage.warning('该页面还没有可复制的路由');
    return;
  }
  const ok = await copyTextToClipboard(routeText);
  if (ok) ElMessage.success(`已复制路由：${routeText}`);
  else ElMessage.error('复制失败，请手动复制路由');
}

function openPageRoute(): void {
  const routeText = resolvePageRoute(currentPage.value);
  if (!routeText) {
    ElMessage.warning('该页面还没有可访问的路由');
    return;
  }
  window.open(routeText, '_blank', 'noopener');
}

function goAiVersions(): void {
  void router.push('/DataStudio/Ai?tab=versions');
}

function goAiGenerate(): void {
  void router.push('/DataStudio/Ai?tab=generate');
}

async function loadQueryOptions(force = false): Promise<void> {
  if (optionsLoading.value) return;
  if (optionsLoaded.value && !force) return;
  optionsLoading.value = true;
  optionsError.value = '';
  try {
    const [databaseResult, tableResult] = await Promise.all([
      fetchEntityList<StudioDatabase>(dataStudioApi.databases),
      fetchEntityList<StudioTable>(dataStudioApi.tables),
    ]);
    databases.value = databaseResult.data;
    tables.value = tableResult.data;
    optionsLoaded.value = true;
  } catch (err) {
    optionsError.value = errorMessage(err);
  } finally {
    optionsLoading.value = false;
  }
}

function retryOptions(): void {
  void loadQueryOptions(true);
}

function openCreateQuery(): void {
  if (!currentPage.value) {
    ElMessage.warning('请先选择或新建一个页面');
    return;
  }
  editingQuery.value = null;
  queryDialogError.value = '';
  queryDialogVisible.value = true;
  void loadQueryOptions();
}

function openEditQuery(query: StudioQuery): void {
  editingQuery.value = query;
  queryDialogError.value = '';
  queryDialogVisible.value = true;
  void loadQueryOptions();
}

function editCurrentQuery(): void {
  if (currentQuery.value) openEditQuery(currentQuery.value);
}

function removeCurrentQuery(): void {
  const query = currentQuery.value;
  if (query) void removeQuery(query);
}

async function submitQuery(payload: Record<string, unknown>): Promise<void> {
  if (querySaving.value) return;
  const editing = editingQuery.value;
  const pageId = payload.pageId;
  const name = typeof payload.name === 'string' ? payload.name : '';
  querySaving.value = true;
  queryDialogError.value = '';
  try {
    if (editing?.id !== undefined && editing?.id !== null) {
      await updateEntity<StudioQuery>(dataStudioApi.queries, editing.id, payload);
      ElMessage.success('查询已保存');
      queryDialogVisible.value = false;
      selectedQueryId.value = String(editing.id);
      await reloadQueries();
    } else {
      const created = await createEntity<StudioQuery>(dataStudioApi.queries, payload);
      ElMessage.success(
        payload.enable === true ? '查询已创建并启用' : '查询已创建（停用）；复核 SQL 后再手动启用',
      );
      queryDialogVisible.value = false;
      await reloadQueries();
      const createdId = created?.id !== undefined && created?.id !== null ? String(created.id) : '';
      const matched =
        (createdId.length > 0 ? queries.value.find((query) => String(query.id) === createdId) : undefined) ??
        queries.value.find((query) => String(query.pageId ?? '') === String(pageId ?? '') && query.name === name);
      selectedQueryId.value =
        matched && matched.id !== undefined && matched.id !== null ? String(matched.id) : '';
    }
  } catch (err) {
    queryDialogError.value = errorMessage(err);
  } finally {
    querySaving.value = false;
  }
}

async function toggleQueryEnable(query: StudioQuery, value: boolean): Promise<void> {
  if (query.id === undefined || query.id === null || togglingQueryId.value) return;
  togglingQueryId.value = String(query.id);
  try {
    await updateEntity<StudioQuery>(dataStudioApi.queries, query.id, { enable: value });
    const target = queries.value.find((item) => String(item.id) === String(query.id));
    if (target) target.enable = value;
    ElMessage.success(value ? '查询已启用' : '查询已停用');
    await reloadQueries();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    togglingQueryId.value = '';
  }
}

async function removeQuery(query: StudioQuery): Promise<void> {
  if (query.id === undefined || query.id === null || deletingQueryId.value) return;
  try {
    await ElMessageBox.confirm(
      `删除查询「${queryTitle(query)}」后不可恢复${query.enable === true ? '，页面将无法再调用它' : ''}。`,
      '删除查询',
      { type: 'warning', confirmButtonText: '删除', cancelButtonText: '取消' },
    );
  } catch (err) {
    if (err !== 'cancel' && err !== 'close') ElMessage.error(errorMessage(err));
    return;
  }
  deletingQueryId.value = String(query.id);
  try {
    await deleteEntity(dataStudioApi.queries, query.id);
    ElMessage.success('查询已删除');
    if (selectedQueryId.value === String(query.id)) selectedQueryId.value = '';
    await reloadQueries();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    deletingQueryId.value = '';
  }
}

async function loadDraftVersions(): Promise<void> {
  const token = ++versionRequestToken;
  const page = currentPage.value;
  draftVersionCount.value = null;
  versionsError.value = '';
  if (!page || (page.kind || '').toLowerCase() !== 'custom' || !page.code) {
    versionsLoading.value = false;
    return;
  }
  versionsLoading.value = true;
  try {
    const versions = await fetchHtmlVersions(page.code);
    if (token !== versionRequestToken) return;
    draftVersionCount.value = countPendingHtmlVersions(versions);
  } catch (err) {
    if (token === versionRequestToken) versionsError.value = errorMessage(err);
  } finally {
    if (token === versionRequestToken) versionsLoading.value = false;
  }
}

watch(
  () => route.query.focus,
  (focus) => applyFocus(focus),
);

watch(
  () => route.query.create,
  (create) => {
    if (hasQueryFlag(create, '1') && !pageDialogVisible.value) openCreatePage();
  },
);

watch(
  () => `${currentPage.value?.id ?? ''}|${currentPage.value?.kind ?? ''}|${currentPage.value?.code ?? ''}`,
  () => void loadDraftVersions(),
  { immediate: true },
);

onMounted(() => {
  if (hasQueryFlag(route.query.create, '1')) openCreatePage();
  void loadWorkspace();
});
</script>

<template>
  <DataStudioPageShell
    eyebrow="页面与查询"
    title="查询与看板"
    description="页面承载查询：查询从属于页面，权限跟随页面菜单，不单独挂一级菜单。标准查询页、数据看板与自定义 HTML 页面都在这里管理；只读 SQL 由服务端强制保护。"
  >
    <template #actions>
      <el-button :icon="Refresh" :loading="loading" @click="refreshWorkspace">刷新</el-button>
      <el-button type="primary" :icon="Plus" @click="openCreatePage">新建页面</el-button>
    </template>

    <div v-if="error" class="ds-card query-error">
      <el-alert type="error" :closable="false" show-icon :title="error" />
      <el-button type="primary" :loading="loading" @click="refreshWorkspace">重新加载</el-button>
    </div>

    <div class="query-toolbar-row">
      <div class="query-seg" role="group" aria-label="按页面类型筛选">
        <button
          v-for="option in PAGE_KIND_FILTERS"
          :key="option.value"
          type="button"
          class="query-seg-item"
          :class="{ 'is-active': kind === option.value }"
          :aria-pressed="kind === option.value"
          @click="setKind(option.value)"
        >
          {{ option.label }}
          <span class="query-seg-count">{{ counts[option.value] }}</span>
        </button>
      </div>
      <span class="query-filter-note">
        <el-icon><InfoFilled /></el-icon>
        查询的授权跟随页面菜单：能进入页面，才能调用页面下的查询
      </span>
    </div>

    <div v-if="loading && !loaded" class="ds-two-col query-layout">
      <div class="ds-card"><el-skeleton animated :rows="6" /></div>
      <div class="ds-card"><el-skeleton animated :rows="8" /></div>
    </div>

    <div v-else-if="loaded" v-loading="loading" class="ds-two-col query-layout">
      <QueryPageList
        :items="pageItems"
        :selected-id="currentPageId"
        :keyword="keyword"
        :has-any-page="pages.length > 0"
        :has-filter="hasFilter"
        @select="selectPage"
        @update:keyword="setKeyword"
        @create="openCreatePage"
        @clear-filters="clearFilters"
      />

      <div v-loading="queriesLoading" class="query-detail-col">
        <template v-if="currentPage">
          <QueryPageHeader
            :page="currentPage"
            :query-count="pageQueries.length"
            :toggling="togglingPage"
            :deleting="deletingPage"
            :draft-version-count="draftVersionCount"
            :versions-loading="versionsLoading"
            :versions-error="versionsError"
            @edit="openEditPage"
            @remove="removePage"
            @toggle="togglePageEnable"
            @copy="copyPageRoute"
            @open="openPageRoute"
            @approve="goAiVersions"
            @retry-versions="loadDraftVersions"
          />

          <section class="ds-card query-area">
            <div class="ds-card-head query-area-head">
              <div class="query-area-head-main">
                <h2 class="ds-section-title query-area-title">
                  <el-icon><Tickets /></el-icon>
                  页面查询
                  <span class="ds-pill">{{ pageQueries.length }}</span>
                </h2>
                <p class="query-area-sub">
                  查询归属于「{{ currentPageTitle }}」，权限跟随页面菜单，不单独挂菜单；只读 SQL 受服务端保护。
                </p>
              </div>
              <el-button size="small" :icon="Plus" @click="openCreateQuery">新建查询</el-button>
            </div>

            <template v-if="pageQueries.length > 0">
              <QueryTabs :queries="pageQueries" :selected-id="currentQueryId" @select="selectQuery" />
              <QueryDetailPanel
                v-if="currentQuery"
                :query="currentQuery"
                :page-title="currentPageTitle"
                :toggling="togglingQueryId === currentQueryId"
                :deleting="deletingQueryId === currentQueryId"
                @edit="editCurrentQuery"
                @remove="removeCurrentQuery"
                @toggle="toggleQueryEnable"
                @go-ai="goAiGenerate"
              />
            </template>

            <el-empty v-else :image-size="72" description="这个页面还没有查询">
              <p class="query-empty-hint">
                先创建一条只读查询，或让 AI 起草 SQL 草稿。新查询默认为停用状态，需人工复核后再启用；查询会自动归属到当前页面。
              </p>
              <div class="query-empty-actions">
                <el-button type="primary" :icon="Plus" @click="openCreateQuery">新建查询</el-button>
                <el-button :icon="MagicStick" @click="goAiGenerate">让 AI 起草 SQL 草稿</el-button>
              </div>
            </el-empty>
          </section>
        </template>

        <section v-else class="ds-card query-empty-card">
          <el-empty :image-size="72" :description="pages.length === 0 ? '还没有页面' : '这个分类下还没有页面'">
            <p class="query-empty-hint">
              {{
                pages.length === 0
                  ? '创建第一个标准查询页、数据看板或自定义 HTML 页面，再为它添加只读查询。'
                  : '切换页面类型，或新建一个页面。'
              }}
            </p>
            <div class="query-empty-actions">
              <el-button type="primary" :icon="Plus" @click="openCreatePage">新建页面</el-button>
              <el-button v-if="hasFilter && pages.length > 0" @click="clearFilters">查看全部页面</el-button>
            </div>
          </el-empty>
        </section>
      </div>
    </div>

    <QueryPageDialog
      v-model="pageDialogVisible"
      :page="editingPage"
      :submitting="pageSaving"
      :error="pageDialogError"
      @submit="submitPage"
    />
    <QueryFormDialog
      v-model="queryDialogVisible"
      :query="editingQuery"
      :page="currentPage"
      :databases="databases"
      :tables="tables"
      :options-loading="optionsLoading"
      :options-error="optionsError"
      :submitting="querySaving"
      :error="queryDialogError"
      @submit="submitQuery"
      @retry-options="retryOptions"
    />
  </DataStudioPageShell>
</template>

<style scoped>
.query-error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 12px;
}

.query-toolbar-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.query-seg {
  display: inline-flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 4px;
  padding: 4px;
  background: var(--el-fill-color-light);
  border-radius: 10px;
}

.query-seg-item {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px;
  font: inherit;
  font-size: 13px;
  cursor: pointer;
  color: var(--el-text-color-regular);
  background: transparent;
  border: 1px solid transparent;
  border-radius: 8px;
}

.query-seg-item:hover {
  background: var(--el-fill-color);
}

.query-seg-item.is-active {
  font-weight: 600;
  color: var(--el-color-primary);
  background: var(--el-bg-color);
  border-color: var(--el-border-color-lighter);
}

.query-seg-count {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 18px;
  height: 18px;
  padding: 0 5px;
  font-size: 11px;
  font-weight: 400;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color);
  border-radius: 999px;
}

.query-seg-item.is-active .query-seg-count {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.query-filter-note {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
}

.query-layout {
  align-items: start;
}

.query-detail-col {
  display: flex;
  flex-direction: column;
  gap: 12px;
  min-width: 0;
}

.query-area {
  min-width: 0;
}

.query-area-head {
  align-items: flex-start;
  gap: 12px;
}

.query-area-head-main {
  min-width: 0;
}

.query-area-title {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.query-area-sub {
  margin: 6px 0 0;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
}

.query-empty-hint {
  max-width: 520px;
  margin: 0 auto 12px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
  text-align: center;
}

.query-empty-actions {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 8px;
  margin-top: 10px;
}

.query-empty-card {
  display: flex;
  flex-direction: column;
  justify-content: center;
  min-height: 280px;
}
</style>
