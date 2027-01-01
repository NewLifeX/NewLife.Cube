<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { InfoFilled, MagicStick, Refresh, RefreshLeft, Warning } from '@element-plus/icons-vue';
import {
  acceptAiSuggestion,
  errorMessage,
  executeDdl,
  fetchAiSuggestions,
  fetchPageDefinition,
  rejectAiSuggestion,
  type DataStudioAiSuggestion,
} from '../api';
import {
  formatRelativeTime,
  parseMetadataSuggestion,
  suggestionKindLabel,
  suggestionStatusLabel,
  suggestionStatusTag,
  type MetadataSuggestion,
} from '../datastudio.logic';
import {
  acceptActionLabel,
  acceptSuccessMessage,
  draftQueryOptions,
  joinDdlStatements,
  metadataColumnFlags,
  normalizeSuggestionKind,
  parseDdlSuggestionView,
  parseHtmlSuggestionView,
  parseSqlSuggestionView,
  parseFocusId,
  sameId,
  suggestionKindTone,
  type AiTab,
  type QueryOptionView,
} from '../ai/aiWorkbench.logic';
import AiCodeCard from '../ai/AiCodeCard.vue';
import AiKindIcon from '../ai/AiKindIcon.vue';
import AiSuggestionDetail from '../ai/AiSuggestionDetail.vue';

defineOptions({ name: 'AiSuggestionPanel' });

const props = withDefaults(defineProps<{ focusId?: number | null }>(), { focusId: null });
const emit = defineEmits<{
  changed: [];
  select: [id: number];
  'go-tab': [tab: AiTab];
  'go-versions': [pageCode: string];
}>();

const FOCUS_MAX_PAGES = 20;

const suggestions = ref<DataStudioAiSuggestion[]>([]);
const total = ref(0);
const loading = ref(false);
const loadError = ref('');
const filters = reactive({ kind: '', status: 'Pending', pageIndex: 1, pageSize: 20 });
const selectedId = ref<number | null>(null);
const selectedSnapshot = ref<DataStudioAiSuggestion | null>(null);
const focusMiss = ref<number | null>(null);

const kindFilters = [
  { value: '', label: '全部类型' },
  { value: 'metadata', label: '元数据' },
  { value: 'sql', label: 'SQL' },
  { value: 'html', label: 'HTML' },
  { value: 'ddl', label: 'DDL' },
];
const statusOptions = [
  { value: '', label: '全部状态' },
  { value: 'Pending', label: '待处理' },
  { value: 'Accepted', label: '已接受' },
  { value: 'Rejected', label: '已驳回' },
  { value: 'Executed', label: '已执行' },
  { value: 'Failed', label: '失败' },
];

let loadSeq = 0;

const selectedFromList = computed<DataStudioAiSuggestion | null>(
  () => suggestions.value.find((row) => sameId(row.id, selectedId.value)) ?? null,
);
const selected = computed<DataStudioAiSuggestion | null>(() => {
  if (selectedFromList.value) return selectedFromList.value;
  const snapshot = selectedSnapshot.value;
  return snapshot && sameId(snapshot.id, selectedId.value) ? snapshot : null;
});
const hasActiveFilters = computed(() => !!(filters.kind || filters.status));
const emptyDescription = computed(() =>
  hasActiveFilters.value
    ? '没有符合条件的建议。当前状态与类型下没有 AI 草稿，可以切换筛选，或去生成草稿发起一次新的生成。'
    : '暂无生成记录。AI 只生成草稿，生成后可在这里人工接受或驳回。',
);

function targetOf(row: DataStudioAiSuggestion): string {
  return row.targetName || suggestionKindLabel(row.kind) || '未命名建议';
}

function isRejected(row: DataStudioAiSuggestion): boolean {
  return (row.status || '').trim().toLowerCase() === 'rejected';
}

function isActive(row: DataStudioAiSuggestion): boolean {
  return selectedId.value !== null && sameId(row.id, selectedId.value);
}

/** 列表刷新后尽量保留当前选中项；没有可保留项时选中第一行 */
function ensureSelection(): void {
  if (selectedId.value !== null) {
    if (suggestions.value.some((row) => sameId(row.id, selectedId.value))) return;
    if (selectedSnapshot.value && sameId(selectedSnapshot.value.id, selectedId.value)) return;
  }
  const first = suggestions.value[0];
  if (!first) {
    if (!selectedSnapshot.value) selectedId.value = null;
    return;
  }
  const firstId = parseFocusId(first.id);
  selectedSnapshot.value = null;
  selectedId.value = firstId;
  if (firstId !== null) emit('select', firstId);
}

function resetSelection(): void {
  selectedId.value = null;
  selectedSnapshot.value = null;
  focusMiss.value = null;
}

async function load(page = filters.pageIndex): Promise<void> {
  const seq = ++loadSeq;
  loading.value = true;
  loadError.value = '';
  focusMiss.value = null;
  try {
    const result = await fetchAiSuggestions({
      kind: filters.kind || undefined,
      status: filters.status || undefined,
      pageIndex: page,
      pageSize: filters.pageSize,
    });
    if (seq !== loadSeq) return;
    suggestions.value = result.data ?? [];
    total.value = Number(result.total) || 0;
    filters.pageIndex = page;
    ensureSelection();
  } catch (err) {
    if (seq !== loadSeq) return;
    loadError.value = errorMessage(err);
  } finally {
    if (seq === loadSeq) loading.value = false;
  }
}

/** 定位 URL focus=id：清空筛选并逐页查找，超过上限仍未找到时回落第一页并提示 */
async function locateFocus(id: number): Promise<void> {
  const seq = ++loadSeq;
  loading.value = true;
  loadError.value = '';
  focusMiss.value = null;
  try {
    let page = 1;
    const first = await fetchAiSuggestions({ pageIndex: 1, pageSize: filters.pageSize });
    if (seq !== loadSeq) return;
    let result = first;
    let found = (result.data ?? []).find((row) => sameId(row.id, id)) ?? null;
    const maxPages = Math.min(
      Math.max(1, Math.ceil((Number(result.total) || 0) / filters.pageSize)),
      FOCUS_MAX_PAGES,
    );
    while (!found && page < maxPages) {
      page += 1;
      result = await fetchAiSuggestions({ pageIndex: page, pageSize: filters.pageSize });
      if (seq !== loadSeq) return;
      found = (result.data ?? []).find((row) => sameId(row.id, id)) ?? null;
    }
    filters.kind = '';
    filters.status = '';
    if (found) {
      filters.pageIndex = page;
      suggestions.value = result.data ?? [];
      total.value = Number(result.total) || 0;
      selectedSnapshot.value = null;
      selectedId.value = parseFocusId(found.id);
    } else {
      filters.pageIndex = 1;
      suggestions.value = first.data ?? [];
      total.value = Number(first.total) || 0;
      selectedSnapshot.value = null;
      selectedId.value = null;
      focusMiss.value = id;
      ensureSelection();
    }
  } catch (err) {
    if (seq !== loadSeq) return;
    loadError.value = errorMessage(err);
  } finally {
    if (seq === loadSeq) loading.value = false;
  }
}

async function refresh(): Promise<void> {
  await load(filters.pageIndex);
}

function onKindChange(kind: string): void {
  if (filters.kind === kind) return;
  filters.kind = kind;
  filters.pageIndex = 1;
  resetSelection();
  void load(1);
}

function onStatusChange(): void {
  filters.pageIndex = 1;
  resetSelection();
  void load(1);
}

function onPageChange(page: number): void {
  if (page === filters.pageIndex) return;
  resetSelection();
  void load(page);
}

function clearFilters(): void {
  filters.kind = '';
  filters.status = '';
  filters.pageIndex = 1;
  resetSelection();
  void load(1);
}

function selectRow(row: DataStudioAiSuggestion): void {
  const id = parseFocusId(row.id);
  if (id === null) return;
  selectedId.value = id;
  selectedSnapshot.value = null;
  focusMiss.value = null;
  emit('select', id);
}

/** 接受 / 驳回后保留更新后的选中项，切到全部状态刷新列表并回到第一页 */
async function reloadAfterMutation(updated: DataStudioAiSuggestion | null | undefined): Promise<void> {
  if (updated) {
    const id = parseFocusId(updated.id);
    if (id !== null) {
      selectedId.value = id;
      selectedSnapshot.value = updated;
    }
  }
  filters.status = '';
  filters.pageIndex = 1;
  await load(1);
}

/* ---------- 接受建议 ---------- */
const acceptVisible = ref(false);
const acceptTarget = ref<DataStudioAiSuggestion | null>(null);
const accepting = ref(false);
const acceptError = ref('');
const acceptKind = computed(() => normalizeSuggestionKind(acceptTarget.value?.kind));
const acceptTitle = computed(() => {
  const target = acceptTarget.value;
  return target ? `接受${suggestionKindLabel(target.kind)} #${target.id ?? ''}` : '接受建议';
});
const acceptSqlView = computed(() => parseSqlSuggestionView(acceptTarget.value?.resultJson));
const acceptHtmlView = computed(() => parseHtmlSuggestionView(acceptTarget.value?.resultJson));
const acceptDdlView = computed(() => parseDdlSuggestionView(acceptTarget.value?.resultJson));
const acceptDdlStatements = computed(() => joinDdlStatements(acceptDdlView.value.statements));
const acceptDdlRollback = computed(() => joinDdlStatements(acceptDdlView.value.rollback));

const metadataDraft = ref<MetadataSuggestion>({ table: {}, columns: [] });
const selectedColumns = ref<string[]>([]);
const applyTable = ref(true);
const hasMetadataTableSuggestion = computed(
  () => !!(metadataDraft.value.table.displayName || metadataDraft.value.table.description),
);
const htmlAllowList = ref<string[]>([]);
const htmlQueryOptions = ref<QueryOptionView[]>([]);
const htmlQueryLoading = ref(false);
const htmlQueryError = ref('');
let htmlQuerySeq = 0;

async function loadHtmlQueryOptions(row: DataStudioAiSuggestion): Promise<void> {
  const seq = ++htmlQuerySeq;
  const pageCode = row.targetName || '';
  htmlQueryOptions.value = [];
  htmlQueryError.value = '';
  if (!pageCode) {
    htmlQueryError.value = '无法确定目标页面编码';
    return;
  }
  htmlQueryLoading.value = true;
  try {
    const definition = await fetchPageDefinition(pageCode);
    if (seq !== htmlQuerySeq) return;
    htmlQueryOptions.value = draftQueryOptions(definition);
  } catch (err) {
    if (seq !== htmlQuerySeq) return;
    htmlQueryError.value = errorMessage(err);
  } finally {
    if (seq === htmlQuerySeq) htmlQueryLoading.value = false;
  }
}

function openAccept(row: DataStudioAiSuggestion): void {
  const rowKind = normalizeSuggestionKind(row.kind);
  acceptTarget.value = row;
  acceptError.value = '';
  metadataDraft.value = { table: {}, columns: [] };
  selectedColumns.value = [];
  applyTable.value = true;
  htmlAllowList.value = [];
  htmlQueryOptions.value = [];
  htmlQueryError.value = '';
  htmlQueryLoading.value = false;
  acceptVisible.value = true;
  if (rowKind === 'metadata') {
    metadataDraft.value = parseMetadataSuggestion(row.resultJson);
    selectedColumns.value = metadataDraft.value.columns.map((column) => column.name);
    applyTable.value = hasMetadataTableSuggestion.value;
  } else if (rowKind === 'html') {
    void loadHtmlQueryOptions(row);
  }
}

async function confirmAccept(): Promise<void> {
  const target = acceptTarget.value;
  if (!target || accepting.value) return;
  const targetKind = normalizeSuggestionKind(target.kind);
  if (targetKind === 'metadata' && !applyTable.value && selectedColumns.value.length === 0) {
    ElMessage.warning('请至少选择一个字段建议或表级建议');
    return;
  }
  const id = target.id;
  if (id === undefined || id === null) {
    acceptError.value = '缺少建议编号，无法接受';
    return;
  }
  accepting.value = true;
  acceptError.value = '';
  try {
    const updated = await acceptAiSuggestion(id, {
      columns: targetKind === 'metadata' ? selectedColumns.value : undefined,
      applyTable: targetKind === 'metadata' ? applyTable.value : undefined,
      allowList: targetKind === 'html' ? htmlAllowList.value : undefined,
    });
    acceptVisible.value = false;
    ElMessage.success(acceptSuccessMessage(targetKind));
    await reloadAfterMutation(updated);
    emit('changed');
  } catch (err) {
    acceptError.value = errorMessage(err);
  } finally {
    accepting.value = false;
  }
}

/* ---------- 驳回建议 ---------- */
const rejectVisible = ref(false);
const rejectTarget = ref<DataStudioAiSuggestion | null>(null);
const rejectRemark = ref('');
const rejecting = ref(false);
const rejectError = ref('');
const rejectTitle = computed(() => {
  const target = rejectTarget.value;
  return target ? `驳回${suggestionKindLabel(target.kind)}` : '驳回建议';
});

function openReject(row: DataStudioAiSuggestion): void {
  rejectTarget.value = row;
  rejectRemark.value = '';
  rejectError.value = '';
  rejectVisible.value = true;
}

async function confirmReject(): Promise<void> {
  const target = rejectTarget.value;
  if (!target || rejecting.value) return;
  const remark = rejectRemark.value.trim();
  if (!remark) {
    rejectError.value = '请填写驳回原因';
    return;
  }
  const id = target.id;
  if (id === undefined || id === null) {
    rejectError.value = '缺少建议编号，无法驳回';
    return;
  }
  rejecting.value = true;
  rejectError.value = '';
  try {
    const updated = await rejectAiSuggestion(id, remark);
    rejectVisible.value = false;
    ElMessage.success('已驳回建议，未写入任何数据');
    await reloadAfterMutation(updated ?? { ...target, status: 'Rejected', remark });
    emit('changed');
  } catch (err) {
    rejectError.value = errorMessage(err);
  } finally {
    rejecting.value = false;
  }
}

/* ---------- 执行 DDL 二次确认 ---------- */
const ddlVisible = ref(false);
const ddlTarget = ref<DataStudioAiSuggestion | null>(null);
const ddlAcknowledged = ref(false);
const ddlExecuting = ref(false);
const ddlError = ref('');
const ddlView = computed(() => parseDdlSuggestionView(ddlTarget.value?.resultJson));
const ddlStatementsText = computed(() => joinDdlStatements(ddlView.value.statements));
const ddlRollbackText = computed(() => joinDdlStatements(ddlView.value.rollback));
const ddlTitle = computed(() => `执行 DDL 到「${ddlView.value.databaseName || '目标连接'}」？`);

function openDdlConfirm(row: DataStudioAiSuggestion): void {
  if (normalizeSuggestionKind(row.kind) !== 'ddl') return;
  if ((row.status || '').trim().toLowerCase() !== 'accepted') return;
  ddlTarget.value = row;
  ddlAcknowledged.value = false;
  ddlError.value = '';
  ddlVisible.value = true;
}

async function confirmDdlExecute(): Promise<void> {
  const target = ddlTarget.value;
  if (!target || ddlExecuting.value || !ddlAcknowledged.value) return;
  const id = target.id;
  if (id === undefined || id === null) {
    ddlError.value = '缺少建议编号，无法执行';
    return;
  }
  ddlExecuting.value = true;
  ddlError.value = '';
  try {
    const updated = await executeDdl(id);
    ddlVisible.value = false;
    ElMessage.success('DDL 已执行，表结构与回滚语句已备份；请前往数据表登记新表');
    await reloadAfterMutation(updated);
  } catch (err) {
    ddlError.value = errorMessage(err);
    // 执行失败时后端会把建议标记为 Failed 并写入失败原因，刷新当前页同步状态
    await load(filters.pageIndex);
  } finally {
    ddlExecuting.value = false;
  }
}

function onGoVersions(pageCode: string): void {
  emit('go-versions', pageCode);
}

watch(
  () => props.focusId,
  (id) => {
    if (id === null || id === undefined) return;
    if (selectedId.value !== null && sameId(selectedId.value, id) && selectedFromList.value) return;
    void locateFocus(id);
  },
);

onMounted(() => {
  if (props.focusId !== null && props.focusId !== undefined) void locateFocus(props.focusId);
  else void load(1);
});
</script>

<template>
  <div class="ds-ai-panel">
    <div class="ds-two-col ds-ai-suggest-layout">
      <section class="ds-card ds-ai-suggest-list" aria-label="AI 建议列表">
        <div class="ds-ai-list-head">
          <div class="ds-ai-list-head-row">
            <span class="ds-ai-list-title">
              建议列表
              <span class="ds-ai-count">{{ total }}</span>
            </span>
            <el-tooltip content="刷新建议列表" placement="top">
              <el-button
                circle
                size="small"
                :icon="Refresh"
                :loading="loading"
                aria-label="刷新建议列表"
                @click="refresh"
              />
            </el-tooltip>
          </div>
          <el-select
            v-model="filters.status"
            placeholder="全部状态"
            aria-label="按状态筛选"
            style="width: 100%"
            @change="onStatusChange"
          >
            <el-option v-for="option in statusOptions" :key="option.value" :label="option.label" :value="option.value" />
          </el-select>
          <div class="ds-ai-list-filters" role="group" aria-label="按类型筛选">
            <button
              v-for="item in kindFilters"
              :key="item.value"
              type="button"
              class="ds-ai-chip"
              :class="{ 'is-active': filters.kind === item.value }"
              :aria-pressed="filters.kind === item.value"
              @click="onKindChange(item.value)"
            >
              {{ item.label }}
            </button>
          </div>
        </div>

        <el-alert v-if="loadError" class="ds-ai-list-alert" type="error" :title="loadError" :closable="false" show-icon />
        <el-alert
          v-if="focusMiss !== null"
          class="ds-ai-list-alert"
          type="warning"
          :title="`未找到编号 #${focusMiss} 的建议，可能已删除。`"
          show-icon
          @close="focusMiss = null"
        />

        <div v-loading="loading" class="ds-ai-list-scroll">
          <template v-if="suggestions.length">
            <button
              v-for="(item, index) in suggestions"
              :key="item.id ?? `${item.kind || 'suggestion'}-${index}`"
              type="button"
              class="ds-ai-suggest-item"
              :class="{ 'is-active': isActive(item), 'is-dim': isRejected(item) }"
              :aria-pressed="isActive(item)"
              @click="selectRow(item)"
            >
              <AiKindIcon :kind="item.kind" />
              <span class="ds-ai-suggest-main">
                <span class="ds-ai-suggest-title">{{ targetOf(item) }}</span>
                <span v-if="item.prompt" class="ds-ai-suggest-prompt">{{ item.prompt }}</span>
                <span class="ds-ai-suggest-meta">
                  <span class="ds-pill ds-ai-kind-pill" :class="`is-${suggestionKindTone(item.kind)}`">
                    {{ suggestionKindLabel(item.kind) }}
                  </span>
                  <span>{{ formatRelativeTime(item.createTime) }}</span>
                  <span>{{ item.createUser || '—' }}</span>
                  <span>模型 {{ item.model || '—' }}</span>
                </span>
              </span>
              <span class="ds-ai-suggest-status">
                <span class="ds-ai-status" :class="`is-${suggestionStatusTag(item.status)}`">
                  {{ suggestionStatusLabel(item.status) }}
                </span>
              </span>
            </button>
          </template>
          <div v-else-if="!loading" class="ds-ai-list-empty">
            <el-empty :image-size="72" :description="emptyDescription">
              <div class="ds-ai-empty-actions">
                <el-button v-if="hasActiveFilters" :icon="RefreshLeft" @click="clearFilters">清空筛选</el-button>
                <el-button type="primary" :icon="MagicStick" @click="emit('go-tab', 'generate')">去生成草稿</el-button>
              </div>
            </el-empty>
          </div>
        </div>

        <div v-if="total > filters.pageSize" class="ds-ai-list-foot">
          <el-pagination
            size="small"
            background
            layout="prev, pager, next"
            :total="total"
            :page-size="filters.pageSize"
            :current-page="filters.pageIndex"
            @current-change="onPageChange"
          />
        </div>
      </section>

      <AiSuggestionDetail
        v-if="selected"
        :key="selected.id ?? 'selected'"
        :suggestion="selected"
        @accept="openAccept"
        @reject="openReject"
        @execute-ddl="openDdlConfirm"
        @go-generate="emit('go-tab', 'generate')"
        @go-versions="onGoVersions"
      />
      <section v-else class="ds-card ds-ai-detail-empty" aria-label="建议详情">
        <el-empty :image-size="72" description="选择一条建议查看详情">
          <div class="ds-ai-hint">左侧列表会展示 AI 生成的元数据、SQL、HTML 与 DDL 草稿。所有草稿都需要人工接受后才生效。</div>
        </el-empty>
      </section>
    </div>

    <!-- 接受建议 -->
    <el-dialog
      v-model="acceptVisible"
      :title="acceptTitle"
      width="min(840px, 94vw)"
      top="6vh"
      class="ds-ai-draft-dialog"
      destroy-on-close
    >
      <div v-if="acceptTarget" class="ds-ai-dialog-meta">
        <span>目标 <b>{{ acceptTarget.targetName || '—' }}</b></span>
        <span v-if="acceptKind === 'ddl' && acceptDdlView.tableName">目标表 <b>{{ acceptDdlView.tableName }}</b></span>
      </div>

      <template v-if="acceptKind === 'metadata'">
        <div class="ds-ai-callout ds-ai-callout--info">
          <el-icon><InfoFilled /></el-icon>
          <div class="ds-ai-callout-body">
            只会应用勾选的字段与表级建议，其余保持原样；<b>不会修改数据库表结构</b>。
          </div>
        </div>
        <div v-if="hasMetadataTableSuggestion" class="ds-ai-subcard ds-ai-gap-top">
          <el-checkbox v-model="applyTable">应用表级建议</el-checkbox>
          <div class="ds-ai-hint">
            显示名：{{ metadataDraft.table.displayName || '—' }}；说明：{{ metadataDraft.table.description || '—' }}
          </div>
        </div>
        <el-checkbox-group v-if="metadataDraft.columns.length" v-model="selectedColumns" class="ds-ai-accept-list">
          <div v-for="column in metadataDraft.columns" :key="column.name" class="ds-ai-accept-row">
            <el-checkbox :value="column.name">{{ column.name }}</el-checkbox>
            <div class="ds-ai-accept-desc">
              <div class="ds-ai-accept-name">
                {{ column.displayName || '（未建议显示名）' }}<span v-if="column.description">：{{ column.description }}</span>
              </div>
              <div class="ds-ai-field-chips ds-ai-gap-top">
                <span
                  v-for="flag in metadataColumnFlags(column)"
                  :key="flag.label"
                  class="ds-pill"
                  :class="flag.on ? 'ds-ai-flag-on' : 'ds-ai-flag-off'"
                >
                  {{ flag.label }}
                </span>
              </div>
            </div>
          </div>
        </el-checkbox-group>
        <el-empty
          v-if="metadataDraft.columns.length === 0"
          :image-size="56"
          :description="hasMetadataTableSuggestion ? '该建议只包含表级信息，没有字段级变更' : '该建议没有可接受的字段或表级变更'"
        />
      </template>

      <template v-else-if="acceptKind === 'sql'">
        <div class="ds-ai-callout ds-ai-callout--warning">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            接受后只写入这条<b>停用的查询草稿</b>，不会自动启用或发布；请到「查询与看板」人工复核 SQL 与结果字段后再启用。
          </div>
        </div>
        <div class="ds-ai-section">
          <AiCodeCard label="将要写入的 SQL" lang="SQL" :code="acceptSqlView.sql" />
          <div class="ds-ai-hint ds-ai-gap-top">
            参数 {{ acceptSqlView.parameters.length }} 个；结果字段 {{ acceptSqlView.fields.length }} 个。{{
              acceptSqlView.notes
            }}
          </div>
        </div>
      </template>

      <template v-else-if="acceptKind === 'html'">
        <div class="ds-ai-callout ds-ai-callout--warning">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            接受后创建一个新的草稿版本，<b>不会自动审批或发布</b>；请在「HTML 版本」中审批通过、再发布。
          </div>
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>允许页面调用的查询（动作白名单）</h4>
            <span class="ds-ai-hint">仅列出本页已启用的查询</span>
          </div>
          <div v-loading="htmlQueryLoading" class="ds-ai-subcard">
            <el-checkbox-group v-if="htmlQueryOptions.length" v-model="htmlAllowList" class="ds-ai-check-list">
              <el-checkbox v-for="query in htmlQueryOptions" :key="query.name" :value="query.name">
                {{ query.label }}（{{ query.name }}）
              </el-checkbox>
            </el-checkbox-group>
            <div v-else-if="!htmlQueryLoading" class="ds-ai-hint">
              {{
                htmlQueryError
                  ? `读取页面查询失败：${htmlQueryError}`
                  : '该页面暂无启用的查询；草稿版本将不能调用任何数据接口。'
              }}
            </div>
          </div>
          <div v-if="htmlAllowList.length === 0" class="ds-ai-hint ds-ai-gap-top">
            未勾选任何查询时，草稿版本将不能调用数据接口。
          </div>
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>HTML 草稿内容</h4>
            <span class="ds-ai-hint">共 {{ acceptHtmlView.html.length }} 字符</span>
          </div>
          <AiCodeCard label="AI 草稿 · HTML" lang="HTML" :code="acceptHtmlView.html" tall />
        </div>
      </template>

      <template v-else-if="acceptKind === 'ddl'">
        <div class="ds-ai-callout ds-ai-callout--warning">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            接受只代表<b>审批通过</b>，不会立即执行；还需在建议详情中点击「执行 DDL」并二次确认，执行前会自动备份表结构与回滚语句。
          </div>
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>待审批语句</h4>
            <span class="ds-ai-hint">{{ acceptDdlView.tableName || '—' }} · {{ acceptDdlView.databaseName || '未知连接' }}</span>
          </div>
          <AiCodeCard label="DDL 预览" lang="SQL" :code="acceptDdlStatements" />
        </div>
        <div v-if="acceptDdlRollback" class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>参考回滚</h4>
          </div>
          <AiCodeCard label="回滚语句" lang="SQL" :code="acceptDdlRollback" />
        </div>
        <div v-if="acceptDdlView.summary" class="ds-ai-hint ds-ai-gap-top">{{ acceptDdlView.summary }}</div>
      </template>

      <el-alert v-if="acceptError" class="ds-ai-draft-error" :title="acceptError" type="error" :closable="false" show-icon />

      <template #footer>
        <div class="ds-ai-dialog-footer">
          <el-button :disabled="accepting" @click="acceptVisible = false">取消</el-button>
          <el-button
            :type="acceptKind === 'ddl' ? 'warning' : 'primary'"
            :loading="accepting"
            @click="confirmAccept"
          >
            {{ acceptActionLabel(acceptKind) }}
          </el-button>
        </div>
      </template>
    </el-dialog>

    <!-- 驳回建议 -->
    <el-dialog
      v-model="rejectVisible"
      :title="rejectTitle"
      width="min(480px, 94vw)"
      class="ds-ai-draft-dialog"
      destroy-on-close
    >
      <div v-if="rejectTarget" class="ds-ai-dialog-meta">
        <span>目标 <b>{{ rejectTarget.targetName || '—' }}</b></span>
      </div>
      <p class="ds-ai-dialog-note">
        驳回后不会写入任何数据，也不会消耗配额。请填写驳回原因，方便后续生成时改进提示词。
      </p>
      <el-form label-position="top" @submit.prevent>
        <el-form-item label="驳回原因" required>
          <el-input
            v-model="rejectRemark"
            type="textarea"
            :rows="3"
            maxlength="500"
            show-word-limit
            placeholder="例如：查询没有限定租户，存在越权风险"
            @input="rejectError = ''"
          />
        </el-form-item>
      </el-form>
      <el-alert v-if="rejectError" class="ds-ai-draft-error" :title="rejectError" type="error" :closable="false" show-icon />
      <template #footer>
        <div class="ds-ai-dialog-footer">
          <el-button :disabled="rejecting" @click="rejectVisible = false">取消</el-button>
          <el-button type="danger" :loading="rejecting" @click="confirmReject">确认驳回</el-button>
        </div>
      </template>
    </el-dialog>

    <!-- 执行 DDL 二次确认 -->
    <el-dialog
      v-model="ddlVisible"
      :title="ddlTitle"
      width="min(760px, 94vw)"
      top="6vh"
      class="ds-ai-draft-dialog"
      :close-on-click-modal="false"
    >
      <div class="ds-ai-dialog-meta">
        <span><b>物理结构变更 · 不可自动撤销</b></span>
      </div>
      <p class="ds-ai-dialog-note">
        以下语句将立即在 <b>{{ ddlView.databaseName || '目标连接' }}</b> 执行，目标表：<b>{{ ddlView.tableName || '—' }}</b>。
      </p>
      <AiCodeCard label="待执行语句" lang="SQL" :code="ddlStatementsText" />
      <div class="ds-ai-section">
        <div class="ds-ai-section-head">
          <h4>回滚语句（执行前写入备份）</h4>
        </div>
        <AiCodeCard label="回滚语句" lang="SQL" :code="ddlRollbackText" />
      </div>
      <div class="ds-ai-callout ds-ai-callout--danger ds-ai-gap-top">
        <el-icon><Warning /></el-icon>
        <div class="ds-ai-callout-body">
          <b>风险提示：</b>DDL 会在物理数据库直接执行，无法自动撤销；执行前会把表结构与回滚语句写入备份文件。执行完成后，还需要到「数据表」登记新表才能被数据工坊读取。
        </div>
      </div>
      <el-checkbox v-model="ddlAcknowledged" class="ds-ai-ddl-check">
        我已知悉：DDL 将立即在目标数据库执行，可能导致表结构变化且无法自动撤销
      </el-checkbox>
      <el-alert v-if="ddlError" class="ds-ai-draft-error" :title="ddlError" type="error" :closable="false" show-icon />
      <template #footer>
        <div class="ds-ai-dialog-footer">
          <el-button :disabled="ddlExecuting" @click="ddlVisible = false">取消</el-button>
          <el-button
            type="danger"
            :disabled="!ddlAcknowledged"
            :loading="ddlExecuting"
            @click="confirmDdlExecute"
          >
            确认执行 DDL
          </el-button>
        </div>
      </template>
    </el-dialog>
  </div>
</template>
