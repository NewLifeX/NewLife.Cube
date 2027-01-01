<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  approveHtmlVersion,
  createHtmlDraft,
  errorMessage,
  fetchEntityList,
  fetchHtmlVersions,
  fetchPageDefinition,
  offlineHtmlPage,
  publishHtmlVersion,
  rejectHtmlVersion,
  rollbackHtmlVersion,
  type DataStudioHtmlVersion,
  type DataStudioPage,
  type DataStudioPageDefinition,
} from '../api';
import { versionStatusLabel, versionStatusTag } from '../datastudio.logic';

defineOptions({ name: 'HtmlVersionPanel' });

const pages = ref<DataStudioPage[]>([]);
const loadingPages = ref(false);
const selectedCode = ref('');
const versions = ref<DataStudioHtmlVersion[]>([]);
const loadingVersions = ref(false);
const definition = ref<DataStudioPageDefinition | null>(null);
const draftVisible = ref(false);
const saving = ref(false);
const draft = reactive<{ content: string; allowList: string[]; remark: string }>({
  content: '',
  allowList: [],
  remark: '',
});
const previewVisible = ref(false);
const previewContent = ref('');
const previewTitle = ref('');

const customPages = computed(() => pages.value.filter((page) => (page.kind || '').toLowerCase() === 'custom'));
const selectedPage = computed(() => customPages.value.find((page) => page.code === selectedCode.value));
const queryOptions = computed(() => (definition.value?.queries ?? []).map((query) => ({ name: query.name, label: query.displayName || query.name })));

async function loadPages(): Promise<void> {
  loadingPages.value = true;
  try {
    const result = await fetchEntityList<DataStudioPage>('/api/DataStudio/StudioPage');
    pages.value = result.data;
    if (!selectedCode.value || !customPages.value.some((page) => page.code === selectedCode.value)) {
      selectedCode.value = customPages.value[0]?.code || '';
    }
    if (selectedCode.value) await loadVersions();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    loadingPages.value = false;
  }
}

async function loadVersions(): Promise<void> {
  const code = selectedCode.value;
  if (!code) {
    versions.value = [];
    definition.value = null;
    return;
  }
  loadingVersions.value = true;
  try {
    const [list, pageDefinition] = await Promise.all([fetchHtmlVersions(code), fetchPageDefinition(code)]);
    versions.value = list;
    definition.value = pageDefinition;
  } catch (err) {
    versions.value = [];
    definition.value = null;
    ElMessage.error(errorMessage(err));
  } finally {
    loadingVersions.value = false;
  }
}

async function refresh(): Promise<void> {
  await loadPages();
}

function openDraft(): void {
  draft.content = '';
  draft.allowList = [];
  draft.remark = '';
  draftVisible.value = true;
}

async function saveDraft(): Promise<void> {
  if (!selectedCode.value) return;
  if (!draft.content.trim()) {
    ElMessage.warning('请填写 HTML 内容');
    return;
  }
  saving.value = true;
  try {
    const version = await createHtmlDraft(selectedCode.value, {
      content: draft.content,
      actionAllowList: draft.allowList,
      remark: draft.remark || undefined,
    });
    ElMessage.success(`已创建草稿 v${version.version}`);
    draftVisible.value = false;
    await loadVersions();
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    saving.value = false;
  }
}

async function approve(row: DataStudioHtmlVersion): Promise<void> {
  try {
    const result = await ElMessageBox.prompt('审批备注（可选）', `审批通过 v${row.version}`, {
      inputType: 'textarea',
      inputPlaceholder: '审批备注（可选）',
      confirmButtonText: '审批通过',
      cancelButtonText: '取消',
    });
    await approveHtmlVersion(selectedCode.value, row.version, result.value || undefined);
    ElMessage.success('已审批通过');
    await loadVersions();
  } catch (err) {
    if (err !== 'cancel' && err !== 'close') ElMessage.error(errorMessage(err));
  }
}

async function reject(row: DataStudioHtmlVersion): Promise<void> {
  try {
    const result = await ElMessageBox.prompt('驳回原因（可选）', `驳回 v${row.version}`, {
      inputType: 'textarea',
      inputPlaceholder: '驳回原因（可选）',
      confirmButtonText: '驳回',
      cancelButtonText: '取消',
    });
    await rejectHtmlVersion(selectedCode.value, row.version, result.value || undefined);
    ElMessage.success('已驳回');
    await loadVersions();
  } catch (err) {
    if (err !== 'cancel' && err !== 'close') ElMessage.error(errorMessage(err));
  }
}

async function publish(row: DataStudioHtmlVersion): Promise<void> {
  try {
    await ElMessageBox.confirm(`确认发布版本 v${row.version}？发布后前台立即生效。`, '发布版本', {
      type: 'warning',
      confirmButtonText: '发布',
      cancelButtonText: '取消',
    });
    await publishHtmlVersion(selectedCode.value, row.version);
    ElMessage.success('发布成功');
    await refresh();
  } catch (err) {
    if (err !== 'cancel' && err !== 'close') ElMessage.error(errorMessage(err));
  }
}

async function rollback(row: DataStudioHtmlVersion): Promise<void> {
  try {
    await ElMessageBox.confirm(`确认回滚到版本 v${row.version}？`, '回滚版本', {
      type: 'warning',
      confirmButtonText: '回滚',
      cancelButtonText: '取消',
    });
    await rollbackHtmlVersion(selectedCode.value, row.version);
    ElMessage.success('已回滚');
    await refresh();
  } catch (err) {
    if (err !== 'cancel' && err !== 'close') ElMessage.error(errorMessage(err));
  }
}

async function offline(): Promise<void> {
  if (!selectedCode.value) return;
  try {
    await ElMessageBox.confirm('下线后页面立即不可访问，已有版本与审批记录保留。确认下线？', '下线页面', {
      type: 'warning',
      confirmButtonText: '下线',
      cancelButtonText: '取消',
    });
    await offlineHtmlPage(selectedCode.value);
    ElMessage.success('页面已下线');
    await refresh();
  } catch (err) {
    if (err !== 'cancel' && err !== 'close') ElMessage.error(errorMessage(err));
  }
}

function preview(row: DataStudioHtmlVersion): void {
  previewTitle.value = `版本 v${row.version}`;
  previewContent.value = row.content;
  previewVisible.value = true;
}

onMounted(() => void loadPages());
</script>

<template>
  <div v-loading="loadingPages" class="ds-version-panel">
    <el-alert
      type="info"
      :closable="false"
      show-icon
      title="自定义 HTML 页面流程：创建草稿 → 审批通过 → 发布（或回滚到历史已审批版本）。已发布版本内容不可修改，发布前必须人工审批。"
    />
    <div class="ds-toolbar">
      <div class="ds-toolbar-left">
        <el-select v-model="selectedCode" filterable placeholder="选择自定义页面" style="width: 280px" @change="loadVersions">
          <el-option
            v-for="item in customPages"
            :key="item.code || String(item.id ?? '')"
            :label="`${item.displayName || item.name || item.code}（${item.code}）`"
            :value="item.code || ''"
          />
        </el-select>
        <el-tag v-if="selectedPage" :type="selectedPage.enable ? 'success' : 'info'">
          {{ selectedPage.enable ? '已启用' : '已下线' }}
        </el-tag>
        <el-tag v-if="selectedPage" type="warning" effect="plain">
          已发布版本：{{ selectedPage.publishedVersion || '未发布' }}
        </el-tag>
      </div>
      <div class="ds-toolbar-right">
        <el-button type="primary" :disabled="!selectedCode" @click="openDraft">新建草稿</el-button>
        <el-button :disabled="!selectedCode || !selectedPage?.enable" @click="offline">下线页面</el-button>
        <el-button :loading="loadingVersions" @click="loadVersions">刷新</el-button>
      </div>
    </div>

    <el-empty v-if="customPages.length === 0" description="暂无自定义页面。请在页面管理中创建 Kind=custom 的页面后，再来管理 HTML 版本。" />

    <el-table v-else v-loading="loadingVersions" :data="versions" border stripe row-key="id" empty-text="暂无版本，请先新建草稿">
      <el-table-column label="版本" width="80">
        <template #default="{ row }">v{{ row.version }}</template>
      </el-table-column>
      <el-table-column label="状态" width="100">
        <template #default="{ row }">
          <el-tag size="small" :type="versionStatusTag(row.status)">{{ versionStatusLabel(row.status) }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column label="发布" width="90">
        <template #default="{ row }">
          <el-tag v-if="row.published" size="small" type="success">已发布</el-tag>
          <span v-else class="ds-hint">—</span>
        </template>
      </el-table-column>
      <el-table-column label="动作白名单" min-width="150" show-overflow-tooltip>
        <template #default="{ row }">{{ (row.actionAllowList || []).join('、') || '（无）' }}</template>
      </el-table-column>
      <el-table-column prop="createUser" label="创建人" width="110" />
      <el-table-column label="创建时间" width="170">
        <template #default="{ row }">{{ row.createTime || '—' }}</template>
      </el-table-column>
      <el-table-column prop="approvedBy" label="审批人" width="110" />
      <el-table-column prop="remark" label="备注" min-width="140" show-overflow-tooltip />
      <el-table-column label="操作" width="270" fixed="right">
        <template #default="{ row }">
          <el-button link @click="preview(row)">查看</el-button>
          <el-button v-if="row.status === 'Draft'" link type="primary" @click="approve(row)">审批</el-button>
          <el-button v-if="row.status === 'Draft'" link type="danger" @click="reject(row)">驳回</el-button>
          <el-button v-if="row.status === 'Approved' && !row.published" link type="success" @click="selectedPage?.publishedVersion ? rollback(row) : publish(row)">
            {{ selectedPage?.publishedVersion ? '回滚到此版本' : '发布' }}
          </el-button>
        </template>
      </el-table-column>
    </el-table>

    <el-dialog v-model="draftVisible" title="新建 HTML 草稿版本" width="820px" destroy-on-close>
      <el-form label-position="top">
        <el-form-item label="HTML 内容">
          <el-input v-model="draft.content" type="textarea" :rows="16" placeholder="粘贴或编写完整 HTML（内联 CSS 与 JavaScript）；页面在 sandbox iframe 中运行，不能访问同源与外网。" />
        </el-form-item>
        <el-form-item label="动作白名单">
          <el-checkbox-group v-model="draft.allowList">
            <el-checkbox v-for="query in queryOptions" :key="query.name" :value="query.name">
              {{ query.label }}（{{ query.name }}）
            </el-checkbox>
          </el-checkbox-group>
          <div v-if="queryOptions.length === 0" class="ds-hint">该页面暂无启用查询；不勾选则页面无法调用数据接口。</div>
        </el-form-item>
        <el-form-item label="备注（可选）">
          <el-input v-model="draft.remark" placeholder="版本说明" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="draftVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="saveDraft">保存草稿</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="previewVisible" :title="previewTitle" width="820px">
      <pre class="ds-pre">{{ previewContent }}</pre>
    </el-dialog>
  </div>
</template>

<style scoped>
.ds-version-panel {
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
.ds-toolbar-left,
.ds-toolbar-right {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.ds-hint {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.5;
}
.ds-pre {
  margin: 0;
  padding: 12px;
  max-height: 60vh;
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
</style>
