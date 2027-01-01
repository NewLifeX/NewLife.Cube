<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  acceptAiSuggestion,
  errorMessage,
  executeDdl,
  fetchAiQuota,
  fetchAiSuggestions,
  fetchPageDefinition,
  rejectAiSuggestion,
  type DataStudioAiSuggestion,
  type DataStudioQuota,
} from '../api';
import {
  parseDdlSuggestion,
  parseHtmlSuggestion,
  parseMetadataSuggestion,
  parseSqlSuggestion,
  prettyJson,
  suggestionKindLabel,
  suggestionStatusLabel,
  suggestionStatusTag,
  type DdlSuggestion,
  type MetadataSuggestion,
  type SqlSuggestion,
} from '../datastudio.logic';

defineOptions({ name: 'AiSuggestionPanel' });

const emit = defineEmits<{ changed: [] }>();

const suggestions = ref<DataStudioAiSuggestion[]>([]);
const total = ref(0);
const loading = ref(false);
const quota = ref<DataStudioQuota | null>(null);
const filters = reactive({ kind: '', status: '', pageIndex: 1, pageSize: 20 });
const kindOptions = [
  { value: '', label: '全部类型' },
  { value: 'metadata', label: '元数据建议' },
  { value: 'sql', label: 'SQL 草稿' },
  { value: 'html', label: 'HTML 草稿' },
  { value: 'ddl', label: 'DDL 草稿' },
];
const statusOptions = [
  { value: '', label: '全部状态' },
  { value: 'Pending', label: '待处理' },
  { value: 'Accepted', label: '已接受' },
  { value: 'Rejected', label: '已驳回' },
  { value: 'Executed', label: '已执行' },
  { value: 'Failed', label: '失败' },
];

const acceptVisible = ref(false);
const acceptTarget = ref<DataStudioAiSuggestion | null>(null);
const accepting = ref(false);
const metadataDraft = ref<MetadataSuggestion>({ table: {}, columns: [] });
const selectedColumns = ref<string[]>([]);
const applyTable = ref(true);
const htmlAllowList = ref<string[]>([]);
const htmlQueryOptions = ref<{ name: string; label: string }[]>([]);

const rejectVisible = ref(false);
const rejectTarget = ref<DataStudioAiSuggestion | null>(null);
const rejectRemark = ref('');
const detailsVisible = ref(false);
const detailsTarget = ref<DataStudioAiSuggestion | null>(null);

const acceptTitle = computed(() => `接受${suggestionKindLabel(acceptTarget.value?.kind)} #${acceptTarget.value?.id ?? ''}`);
const sqlPreview = computed<SqlSuggestion>(() => parseSqlSuggestion(acceptTarget.value?.resultJson));
const ddlPreview = computed<DdlSuggestion>(() => parseDdlSuggestion(acceptTarget.value?.resultJson));
const detailsJson = computed(() => prettyJson(detailsTarget.value?.resultJson));
const metadataFlags = (column: MetadataSuggestion['columns'][number]) => {
  const flags: string[] = [];
  if (column.showInList) flags.push('列表');
  if (column.showInSearch) flags.push('搜索');
  if (column.showInAddForm) flags.push('新增');
  if (column.showInEditForm) flags.push('编辑');
  if (column.showInDetailForm) flags.push('详情');
  if (column.itemType) flags.push(`控件:${column.itemType}`);
  if (column.width) flags.push(`宽度:${column.width}`);
  return flags.join(' / ') || '展示/显示名建议';
};

async function loadQuota(): Promise<void> {
  try {
    quota.value = await fetchAiQuota();
  } catch {
    quota.value = null;
  }
}

async function load(page = filters.pageIndex): Promise<void> {
  loading.value = true;
  try {
    const result = await fetchAiSuggestions({
      kind: filters.kind || undefined,
      status: filters.status || undefined,
      pageIndex: page,
      pageSize: filters.pageSize,
    });
    suggestions.value = result.data;
    total.value = result.total;
    filters.pageIndex = page;
  } catch (err) {
    ElMessage.error(errorMessage(err));
    suggestions.value = [];
    total.value = 0;
  } finally {
    loading.value = false;
  }
}

async function refresh(): Promise<void> {
  await Promise.all([load(filters.pageIndex), loadQuota()]);
  emit('changed');
}

function search(): void {
  void load(1);
}

function openAccept(row: DataStudioAiSuggestion): void {
  acceptTarget.value = row;
  const kind = (row.kind || '').toLowerCase();
  metadataDraft.value = { table: {}, columns: [] };
  selectedColumns.value = [];
  applyTable.value = true;
  htmlAllowList.value = [];
  htmlQueryOptions.value = [];
  acceptVisible.value = true;
  if (kind === 'metadata') {
    metadataDraft.value = parseMetadataSuggestion(row.resultJson);
    selectedColumns.value = metadataDraft.value.columns.map((column) => column.name);
    applyTable.value = !!(metadataDraft.value.table.displayName || metadataDraft.value.table.description);
  } else if (kind === 'html' && row.targetName) {
    void fetchPageDefinition(row.targetName)
      .then((definition) => {
        htmlQueryOptions.value = (definition.queries ?? []).map((query) => ({
          name: query.name,
          label: query.displayName || query.name,
        }));
      })
      .catch(() => {
        htmlQueryOptions.value = [];
      });
  }
}

async function confirmAccept(): Promise<void> {
  const target = acceptTarget.value;
  if (!target || target.id == null || accepting.value) return;
  const kind = (target.kind || '').toLowerCase();
  if (kind === 'metadata' && !applyTable.value && selectedColumns.value.length === 0) {
    ElMessage.warning('请至少选择一个字段建议或表级建议');
    return;
  }

  accepting.value = true;
  try {
    await acceptAiSuggestion(target.id, {
      columns: kind === 'metadata' ? selectedColumns.value : undefined,
      applyTable: kind === 'metadata' ? applyTable.value : undefined,
      allowList: kind === 'html' ? htmlAllowList.value : undefined,
    });
    ElMessage.success(kind === 'ddl' ? 'DDL 草稿已审批，请确认后再执行' : '已接受建议');
    acceptVisible.value = false;
    await refresh();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    accepting.value = false;
  }
}

function openReject(row: DataStudioAiSuggestion): void {
  rejectTarget.value = row;
  rejectRemark.value = '';
  rejectVisible.value = true;
}

async function confirmReject(): Promise<void> {
  const target = rejectTarget.value;
  if (!target || target.id == null) return;
  try {
    await rejectAiSuggestion(target.id, rejectRemark.value || undefined);
    ElMessage.success('已驳回');
    rejectVisible.value = false;
    await refresh();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  }
}

async function runDdl(row: DataStudioAiSuggestion): Promise<void> {
  if (row.id == null) return;
  try {
    await ElMessageBox.confirm(
      '将在目标数据库执行已审批的 DDL，执行前会把表结构与回滚语句写入备份文件。该操作不可自动撤销，确认继续？',
      '执行 DDL',
      { type: 'warning', confirmButtonText: '执行', cancelButtonText: '取消' },
    );
  } catch {
    return;
  }
  try {
    await executeDdl(row.id);
    ElMessage.success('DDL 已执行');
    await refresh();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  }
}

function openDetails(row: DataStudioAiSuggestion): void {
  detailsTarget.value = row;
  detailsVisible.value = true;
}

function quotaText(): string {
  if (!quota.value) return '配额未知';
  const day = quota.value.dayRemaining < 0 ? '不限' : `今日剩余 ${quota.value.dayRemaining}`;
  const minute = quota.value.minuteRemaining < 0 ? '每分钟不限' : `每分钟剩余 ${quota.value.minuteRemaining}`;
  return `${day} · ${minute}`;
}

onMounted(() => void refresh());
</script>

<template>
  <div class="ds-ai-panel">
    <div class="ds-toolbar">
      <div class="ds-toolbar-left">
        <el-select v-model="filters.kind" placeholder="全部类型" style="width: 140px" @change="search">
          <el-option v-for="item in kindOptions" :key="item.value" :label="item.label" :value="item.value" />
        </el-select>
        <el-select v-model="filters.status" placeholder="全部状态" style="width: 130px" @change="search">
          <el-option v-for="item in statusOptions" :key="item.value" :label="item.label" :value="item.value" />
        </el-select>
        <el-tag type="info" effect="plain">{{ quotaText() }}</el-tag>
      </div>
      <el-button :loading="loading" @click="refresh">刷新</el-button>
    </div>

    <el-table v-loading="loading" :data="suggestions" border stripe row-key="id" empty-text="暂无生成记录">
      <el-table-column prop="id" label="#" width="70" />
      <el-table-column label="类型" width="110">
        <template #default="{ row }">
          <el-tag size="small" effect="plain">{{ suggestionKindLabel(row.kind) }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column label="目标" min-width="140" show-overflow-tooltip>
        <template #default="{ row }">{{ row.targetName || '—' }}</template>
      </el-table-column>
      <el-table-column label="状态" width="100">
        <template #default="{ row }">
          <el-tag size="small" :type="suggestionStatusTag(row.status)">{{ suggestionStatusLabel(row.status) }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="model" label="模型" width="120" show-overflow-tooltip />
      <el-table-column prop="createUser" label="创建人" width="110" />
      <el-table-column label="时间" width="170">
        <template #default="{ row }">{{ row.createTime || '—' }}</template>
      </el-table-column>
      <el-table-column label="操作" width="250" fixed="right">
        <template #default="{ row }">
          <el-button v-if="row.status === 'Pending'" link type="primary" @click="openAccept(row)">接受</el-button>
          <el-button v-if="row.status === 'Pending'" link type="danger" @click="openReject(row)">驳回</el-button>
          <el-button v-if="row.kind === 'ddl' && row.status === 'Accepted'" link type="warning" @click="runDdl(row)">执行 DDL</el-button>
          <el-button link @click="openDetails(row)">详情</el-button>
        </template>
      </el-table-column>
    </el-table>

    <div class="ds-pager">
      <el-pagination
        layout="total, prev, pager, next"
        :total="total"
        :page-size="filters.pageSize"
        :current-page="filters.pageIndex"
        @current-change="(page: number) => load(page)"
      />
    </div>

    <el-dialog v-model="acceptVisible" :title="acceptTitle" width="760px" destroy-on-close>
      <template v-if="acceptTarget?.kind === 'metadata'">
        <el-alert type="info" :closable="false" show-icon title="只会应用勾选的字段与表级建议，其余保持原样；不会修改数据库表结构。" />
        <div v-if="metadataDraft.table.displayName || metadataDraft.table.description" class="ds-accept-block">
          <el-checkbox v-model="applyTable">应用表级建议</el-checkbox>
          <div class="ds-hint">
            显示名：{{ metadataDraft.table.displayName || '—' }}；说明：{{ metadataDraft.table.description || '—' }}
          </div>
        </div>
        <el-checkbox-group v-model="selectedColumns" class="ds-accept-list">
          <div v-for="column in metadataDraft.columns" :key="column.name" class="ds-accept-row">
            <el-checkbox :value="column.name">{{ column.name }}</el-checkbox>
            <div class="ds-accept-desc">
              <div>{{ column.displayName || '（未建议显示名）' }}<span v-if="column.description">：{{ column.description }}</span></div>
              <div class="ds-hint">{{ metadataFlags(column) }}</div>
            </div>
          </div>
        </el-checkbox-group>
        <el-empty v-if="metadataDraft.columns.length === 0" description="该建议只包含表级信息" :image-size="60" />
      </template>

      <template v-else-if="acceptTarget?.kind === 'sql'">
        <el-alert type="warning" :closable="false" show-icon title="接受后只写入这条停用的查询草稿，不会自动启用或发布；请在查询管理里人工复核并启用。" />
        <pre class="ds-pre">{{ sqlPreview.sql || '（无 SQL）' }}</pre>
        <div class="ds-hint">参数：{{ sqlPreview.parameters.length }} 个；字段：{{ sqlPreview.fields.length }} 个。{{ sqlPreview.notes }}</div>
        <div v-if="sqlPreview.notes" class="ds-hint">{{ sqlPreview.notes }}</div>
      </template>

      <template v-else-if="acceptTarget?.kind === 'html'">
        <el-alert type="warning" :closable="false" show-icon title="接受后创建一个新的草稿版本，不会自动审批或发布。请在「页面版本」中编辑、审批并发布。" />
        <div class="ds-accept-block">
          <div class="ds-label">允许页面调用的查询（动作白名单）</div>
          <el-checkbox-group v-model="htmlAllowList">
            <el-checkbox v-for="query in htmlQueryOptions" :key="query.name" :value="query.name">{{ query.label }}（{{ query.name }}）</el-checkbox>
          </el-checkbox-group>
          <div v-if="htmlQueryOptions.length === 0" class="ds-hint">该页面暂无启用的查询；草稿版本将不能调用任何数据接口。</div>
        </div>
        <pre class="ds-pre ds-pre--short">{{ parseHtmlSuggestion(acceptTarget?.resultJson).html?.slice(0, 600) || '（无内容）' }}</pre>
      </template>

      <template v-else-if="acceptTarget?.kind === 'ddl'">
        <el-alert type="warning" :closable="false" show-icon title="接受只代表审批通过；还需在列表中点击「执行 DDL」才会真正执行。" />
        <div class="ds-accept-block">
          <div class="ds-label">目标表：{{ ddlPreview.tableName || '—' }}（{{ ddlPreview.databaseName || '未知连接' }}）</div>
          <div class="ds-hint">{{ ddlPreview.summary }}</div>
          <pre class="ds-pre">{{ ddlPreview.statements.join(';\n') || '（无语句）' }}</pre>
          <div class="ds-hint">参考回滚：{{ ddlPreview.rollback.join('；') || '无' }}</div>
        </div>
      </template>

      <template #footer>
        <el-button @click="acceptVisible = false">取消</el-button>
        <el-button type="primary" :loading="accepting" @click="confirmAccept">
          {{ acceptTarget?.kind === 'ddl' ? '审批通过' : '确认接受' }}
        </el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="rejectVisible" title="驳回建议" width="460px">
      <el-input v-model="rejectRemark" type="textarea" :rows="3" placeholder="驳回原因（可选）" />
      <template #footer>
        <el-button @click="rejectVisible = false">取消</el-button>
        <el-button type="danger" @click="confirmReject">确认驳回</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="detailsVisible" title="建议详情" width="760px" destroy-on-close>
      <el-descriptions v-if="detailsTarget" :column="2" border size="small">
        <el-descriptions-item label="编号">{{ detailsTarget.id }}</el-descriptions-item>
        <el-descriptions-item label="类型">{{ suggestionKindLabel(detailsTarget.kind) }}</el-descriptions-item>
        <el-descriptions-item label="目标">{{ detailsTarget.targetName || '—' }}</el-descriptions-item>
        <el-descriptions-item label="状态">{{ suggestionStatusLabel(detailsTarget.status) }}</el-descriptions-item>
        <el-descriptions-item label="模型">{{ detailsTarget.model || '—' }}</el-descriptions-item>
        <el-descriptions-item label="创建时间">{{ detailsTarget.createTime || '—' }}</el-descriptions-item>
        <el-descriptions-item label="审核人">{{ detailsTarget.reviewedBy || '—' }}</el-descriptions-item>
        <el-descriptions-item label="审核时间">{{ detailsTarget.reviewedTime || '—' }}</el-descriptions-item>
        <el-descriptions-item label="执行人">{{ detailsTarget.executedBy || '—' }}</el-descriptions-item>
        <el-descriptions-item label="执行时间">{{ detailsTarget.executedTime || '—' }}</el-descriptions-item>
        <el-descriptions-item v-if="detailsTarget.backupPath" label="备份文件" :span="2">{{ detailsTarget.backupPath }}</el-descriptions-item>
        <el-descriptions-item v-if="detailsTarget.prompt" label="用户要求" :span="2">{{ detailsTarget.prompt }}</el-descriptions-item>
        <el-descriptions-item v-if="detailsTarget.remark" label="备注" :span="2">{{ detailsTarget.remark }}</el-descriptions-item>
      </el-descriptions>
      <pre class="ds-pre">{{ detailsJson || '（无结果）' }}</pre>
    </el-dialog>
  </div>
</template>

<style scoped>
.ds-ai-panel {
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.ds-toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}
.ds-toolbar-left {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.ds-pager {
  display: flex;
  justify-content: flex-end;
}
.ds-accept-block {
  margin: 12px 0;
}
.ds-accept-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
  margin-top: 10px;
}
.ds-accept-row {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  padding: 8px 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  background: var(--el-fill-color-extra-light);
}
.ds-accept-desc {
  flex: 1;
  min-width: 0;
  line-height: 1.6;
  color: var(--el-text-color-primary);
}
.ds-hint {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.5;
}
.ds-label {
  font-weight: 600;
  color: var(--el-text-color-primary);
  margin-bottom: 8px;
}
.ds-pre {
  margin: 10px 0;
  padding: 12px;
  max-height: 300px;
  overflow: auto;
  font-size: 12px;
  line-height: 1.6;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-primary);
  white-space: pre-wrap;
  word-break: break-word;
}
.ds-pre--short {
  max-height: 180px;
}
</style>
