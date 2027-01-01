<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { useRouter } from 'vue-router';
import {
  ArrowRight,
  Check,
  Close,
  Document,
  InfoFilled,
  Plus,
  Refresh,
  RefreshLeft,
  Upload,
  View,
  Warning,
} from '@element-plus/icons-vue';
import {
  approveHtmlVersion,
  createHtmlDraft,
  dataStudioApi,
  errorMessage,
  fetchCollection,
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
import { formatDateTime, versionStatusTag } from '../datastudio.logic';
import {
  currentPublishedVersion,
  draftQueryOptions,
  isDialogDismissed,
  sortVersionRows,
  versionActor,
  versionDisplayLabel,
  versionRowActions,
} from '../ai/aiWorkbench.logic';
import AiCodeCard from '../ai/AiCodeCard.vue';

defineOptions({ name: 'HtmlVersionPanel' });

const props = withDefaults(defineProps<{ initialCode?: string }>(), { initialCode: '' });

const router = useRouter();

const pages = ref<DataStudioPage[]>([]);
const loadingPages = ref(false);
const pageError = ref('');
const selectedCode = ref('');
const versions = ref<DataStudioHtmlVersion[]>([]);
const loadingVersions = ref(false);
const definition = ref<DataStudioPageDefinition | null>(null);
const definitionError = ref('');
const actionError = ref('');
const acting = ref('');
let initialApplied = false;
let versionSeq = 0;

const draftVisible = ref(false);
const saving = ref(false);
const draftError = ref('');
const draft = reactive<{ content: string; allowList: string[]; remark: string }>({
  content: '',
  allowList: [],
  remark: '',
});

const previewVisible = ref(false);
const previewTarget = ref<DataStudioHtmlVersion | null>(null);

const customPages = computed(() =>
  pages.value.filter((page) => (page.kind || '').toLowerCase() === 'custom' && !!page.code),
);
const selectedPage = computed(() => customPages.value.find((page) => page.code === selectedCode.value) ?? null);
const publishedRow = computed(() => versions.value.find((item) => item.published) ?? null);
const publishedVersionNumber = computed(() => currentPublishedVersion(selectedPage.value, versions.value));
const draftCount = computed(
  () => versions.value.filter((item) => (item.status || '').trim().toLowerCase() === 'draft').length,
);
const queryOptions = computed(() => draftQueryOptions(definition.value));
const previewTitle = computed(() =>
  previewTarget.value ? `版本 v${previewTarget.value.version}` : '版本详情',
);

function rowClassName({ row }: { row: DataStudioHtmlVersion }): string {
  return row.published ? 'ds-ai-version-published-row' : '';
}

function actionsOf(row: DataStudioHtmlVersion): ReturnType<typeof versionRowActions> {
  return versionRowActions(row, publishedVersionNumber.value);
}

async function loadVersions(): Promise<void> {
  const code = selectedCode.value;
  const seq = ++versionSeq;
  actionError.value = '';
  definitionError.value = '';
  if (!code) {
    versions.value = [];
    definition.value = null;
    loadingVersions.value = false;
    return;
  }
  loadingVersions.value = true;
  const [listResult, definitionResult] = await Promise.allSettled([
    fetchHtmlVersions(code),
    fetchPageDefinition(code),
  ]);
  if (seq !== versionSeq) return;
  if (listResult.status === 'fulfilled') {
    versions.value = sortVersionRows(listResult.value ?? []);
  } else {
    versions.value = [];
    actionError.value = errorMessage(listResult.reason);
  }
  if (definitionResult.status === 'fulfilled') {
    definition.value = definitionResult.value;
  } else {
    definition.value = null;
    definitionError.value = errorMessage(definitionResult.reason);
  }
  loadingVersions.value = false;
}

async function loadPages(): Promise<void> {
  loadingPages.value = true;
  pageError.value = '';
  try {
    const result = await fetchCollection<DataStudioPage>(dataStudioApi.pages);
    pages.value = result.data ?? [];
    const codes = customPages.value.map((page) => page.code).filter((code): code is string => !!code);
    if (!initialApplied && props.initialCode && codes.includes(props.initialCode)) {
      selectedCode.value = props.initialCode;
      initialApplied = true;
    } else if (!selectedCode.value || !codes.includes(selectedCode.value)) {
      selectedCode.value = codes[0] || '';
    }
    if (selectedCode.value) {
      await loadVersions();
    } else {
      versionSeq += 1;
      versions.value = [];
      definition.value = null;
      definitionError.value = '';
      actionError.value = '';
    }
  } catch (err) {
    pageError.value = errorMessage(err);
  } finally {
    loadingPages.value = false;
  }
}

async function refresh(): Promise<void> {
  await loadPages();
}

function onPageChange(): void {
  initialApplied = true;
  void loadVersions();
}

function openDraft(): void {
  if (!selectedCode.value || loadingVersions.value) return;
  draft.content = '';
  draft.allowList = [];
  draft.remark = '';
  draftError.value = '';
  draftVisible.value = true;
}

async function saveDraft(): Promise<void> {
  if (saving.value) return;
  const code = selectedCode.value;
  if (!code) return;
  if (!draft.content.trim()) {
    ElMessage.warning('请填写 HTML 内容');
    return;
  }
  saving.value = true;
  draftError.value = '';
  try {
    const version = await createHtmlDraft(code, {
      content: draft.content,
      actionAllowList: draft.allowList,
      remark: draft.remark.trim() || undefined,
    });
    ElMessage.success(`已创建草稿 v${version.version}，仍需人工审批与发布`);
    draftVisible.value = false;
    await loadVersions();
  } catch (err) {
    draftError.value = errorMessage(err);
  } finally {
    saving.value = false;
  }
}

async function runVersionAction(key: string, task: () => Promise<void>): Promise<void> {
  if (acting.value) return;
  acting.value = key;
  actionError.value = '';
  try {
    await task();
  } catch (err) {
    // 请求层已统一提示一次，这里保留面板内错误信息，不再重复 toast
    actionError.value = errorMessage(err);
  } finally {
    acting.value = '';
  }
}

async function approve(row: DataStudioHtmlVersion): Promise<void> {
  const code = selectedCode.value;
  if (!code || acting.value) return;
  let remark: string | undefined;
  try {
    const result = await ElMessageBox.prompt(
      '审批通过只代表内容获批，不会自动发布；发布后前台立即生效。可填写审批备注（可选）。',
      `审批通过版本 v${row.version}`,
      {
        inputType: 'textarea',
        inputPlaceholder: '例如：版式与品牌规范一致，同意发布',
        confirmButtonText: '审批通过',
        cancelButtonText: '取消',
      },
    );
    remark = result.value?.trim() || undefined;
  } catch (err) {
    if (!isDialogDismissed(err)) actionError.value = errorMessage(err);
    return;
  }
  await runVersionAction(`approve-${row.version}`, async () => {
    await approveHtmlVersion(code, row.version, remark);
    ElMessage.success(`v${row.version} 已审批通过，可发布或回滚`);
    await loadVersions();
  });
}

async function reject(row: DataStudioHtmlVersion): Promise<void> {
  const code = selectedCode.value;
  if (!code || acting.value) return;
  let remark = '';
  try {
    const result = await ElMessageBox.prompt(
      '驳回后该草稿版本不会生效，前台继续使用当前已发布版本。请填写驳回原因。',
      `驳回版本 v${row.version}`,
      {
        inputType: 'textarea',
        inputPlaceholder: '例如：动作白名单过宽，包含不属于本页的查询',
        confirmButtonText: '确认驳回',
        cancelButtonText: '取消',
        inputValidator: (value: string) => (value && value.trim() ? true : '请填写驳回原因'),
      },
    );
    remark = String(result.value ?? '').trim();
  } catch (err) {
    if (!isDialogDismissed(err)) actionError.value = errorMessage(err);
    return;
  }
  if (!remark) return;
  await runVersionAction(`reject-${row.version}`, async () => {
    await rejectHtmlVersion(code, row.version, remark);
    ElMessage.success(`v${row.version} 已驳回，未影响当前发布版本`);
    await loadVersions();
  });
}

async function publish(row: DataStudioHtmlVersion): Promise<void> {
  const code = selectedCode.value;
  if (!code || acting.value) return;
  const current = publishedRow.value;
  try {
    await ElMessageBox.confirm(
      `发布后，v${row.version} 将成为当前生效版本${current ? `，替换当前发布的 v${current.version}` : ''}。已发布版本内容不可修改；如需调整，请创建新的草稿版本并重新审批。确认发布？`,
      `发布版本 v${row.version}`,
      { type: 'warning', confirmButtonText: '确认发布', cancelButtonText: '取消' },
    );
  } catch (err) {
    if (!isDialogDismissed(err)) actionError.value = errorMessage(err);
    return;
  }
  await runVersionAction(`publish-${row.version}`, async () => {
    await publishHtmlVersion(code, row.version);
    ElMessage.success(`v${row.version} 已发布并立即生效`);
    await refresh();
  });
}

async function rollback(row: DataStudioHtmlVersion): Promise<void> {
  const code = selectedCode.value;
  if (!code || acting.value) return;
  const current = publishedRow.value;
  try {
    await ElMessageBox.confirm(
      `确认将「${selectedPage.value?.displayName || selectedPage.value?.name || selectedPage.value?.code || '当前页面'}」回滚到 v${row.version}？当前发布的${current ? ` v${current.version}` : '版本'}将被替换，前台立即恢复为 v${row.version} 的内容。回滚不会删除任何版本或审批记录。`,
      `回滚到版本 v${row.version}`,
      { type: 'warning', confirmButtonText: '确认回滚', cancelButtonText: '取消' },
    );
  } catch (err) {
    if (!isDialogDismissed(err)) actionError.value = errorMessage(err);
    return;
  }
  await runVersionAction(`rollback-${row.version}`, async () => {
    await rollbackHtmlVersion(code, row.version);
    ElMessage.success(`已回滚到 v${row.version}，前台立即生效`);
    await refresh();
  });
}

async function offline(): Promise<void> {
  const code = selectedCode.value;
  if (!code || acting.value || !selectedPage.value?.enable) return;
  try {
    await ElMessageBox.confirm(
      '下线后页面立即不可访问，已有版本与审批记录保留。确认下线页面？',
      '下线页面',
      { type: 'warning', confirmButtonText: '下线页面', cancelButtonText: '取消' },
    );
  } catch (err) {
    if (!isDialogDismissed(err)) actionError.value = errorMessage(err);
    return;
  }
  await runVersionAction('offline', async () => {
    await offlineHtmlPage(code);
    ElMessage.success('页面已下线，前台立即不可访问');
    await refresh();
  });
}

async function online(): Promise<void> {
  const code = selectedCode.value;
  const published = publishedRow.value;
  if (!code || acting.value || !selectedPage.value || selectedPage.value.enable || !published) return;
  try {
    await ElMessageBox.confirm(
      `重新上线将发布当前已审批的 v${published.version}，前台立即恢复访问。确认重新上线？`,
      '重新上线页面',
      { type: 'warning', confirmButtonText: '确认上线', cancelButtonText: '取消' },
    );
  } catch (err) {
    if (!isDialogDismissed(err)) actionError.value = errorMessage(err);
    return;
  }
  await runVersionAction('online', async () => {
    await publishHtmlVersion(code, published.version);
    ElMessage.success(`v${published.version} 已重新上线，前台立即恢复访问`);
    await refresh();
  });
}

function view(row: DataStudioHtmlVersion): void {
  previewTarget.value = row;
  previewVisible.value = true;
}

function goQueries(): void {
  void router.push('/DataStudio/StudioPage');
}

watch(
  () => props.initialCode,
  (code) => {
    if (!code) return;
    if (customPages.value.some((page) => page.code === code) && selectedCode.value !== code) {
      initialApplied = true;
      selectedCode.value = code;
      void loadVersions();
    }
  },
);

onMounted(() => void loadPages());
</script>

<template>
  <div v-loading="loadingPages" class="ds-version-panel ds-ai-versions">
    <div class="ds-card ds-ai-version-note">
      <el-icon><InfoFilled /></el-icon>
      <div class="ds-ai-version-note-body">
        <b>自定义 HTML 页面发布流程：</b>创建草稿 → 审批通过 → 发布（或回滚到历史已审批版本）。已发布版本内容不可修改，发布前必须人工审批；查询权限跟随页面菜单，动作白名单只允许调用本页已启用的查询。
        <div class="ds-ai-version-flow">
          <span class="ds-ai-flow-step">创建草稿</span>
          <el-icon><ArrowRight /></el-icon>
          <span class="ds-ai-flow-step">人工审批</span>
          <el-icon><ArrowRight /></el-icon>
          <span class="ds-ai-flow-step">发布 / 回滚</span>
        </div>
      </div>
    </div>

    <el-alert v-if="pageError" type="error" :title="pageError" :closable="false" show-icon>
      <el-button link type="primary" @click="loadPages">重新加载</el-button>
    </el-alert>
    <el-alert v-if="actionError" type="error" :title="actionError" show-icon @close="actionError = ''" />

    <template v-if="customPages.length">
      <section class="ds-card ds-ai-version-toolbar" aria-label="HTML 版本工具栏">
        <span class="ds-ai-version-label">
          <el-icon><Document /></el-icon>
          自定义页面
        </span>
        <el-select
          v-model="selectedCode"
          filterable
          placeholder="选择自定义页面"
          aria-label="选择自定义页面"
          @change="onPageChange"
        >
          <el-option
            v-for="item in customPages"
            :key="item.code || ''"
            :label="`${item.displayName || item.name || item.code}（${item.code}）`"
            :value="item.code || ''"
          />
        </el-select>
        <span v-if="selectedPage" class="ds-ai-version-state">
          <span class="ds-pill" :class="selectedPage.enable ? 'ds-pill-success' : ''">
            {{ selectedPage.enable ? '已上线' : '已下线' }}
          </span>
          <span>当前发布版本 <b>{{ publishedVersionNumber ? `v${publishedVersionNumber}` : '未发布' }}</b></span>
          <span v-if="draftCount" class="ds-pill ds-pill-warning">{{ draftCount }} 个草稿待审批</span>
        </span>
        <span class="ds-ai-version-spacer"></span>
        <el-button
          type="primary"
          :icon="Plus"
          :disabled="!selectedCode || loadingVersions"
          @click="openDraft"
        >
          新建草稿
        </el-button>
        <el-button
          v-if="selectedPage?.enable"
          type="danger"
          plain
          :icon="Warning"
          :disabled="!!acting || loadingVersions"
          @click="offline"
        >
          下线页面
        </el-button>
        <el-button
          v-else-if="selectedPage && publishedRow"
          type="primary"
          plain
          :icon="Upload"
          :disabled="!!acting || loadingVersions"
          @click="online"
        >
          重新上线
        </el-button>
        <el-button :icon="Refresh" :loading="loadingPages || loadingVersions" aria-label="刷新版本列表" @click="refresh">
          刷新
        </el-button>
      </section>

      <section class="ds-card ds-ai-version-table-card" aria-label="HTML 版本列表">
        <el-table
          v-loading="loadingVersions"
          :data="versions"
          row-key="id"
          :row-class-name="rowClassName"
          style="width: 100%"
        >
          <el-table-column label="版本" width="78">
            <template #default="{ row }">
              <span class="ds-ai-version-version">v{{ row.version }}</span>
            </template>
          </el-table-column>
          <el-table-column label="状态" width="140">
            <template #default="{ row }">
              <el-tag size="small" round :type="versionStatusTag(row.status)">
                {{ versionDisplayLabel(row.status) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="发布" width="106">
            <template #default="{ row }">
              <span v-if="row.published" class="ds-pill ds-pill-success">当前发布</span>
              <span v-else class="ds-ai-hint">—</span>
            </template>
          </el-table-column>
          <el-table-column label="动作白名单" min-width="180">
            <template #default="{ row }">
              <div v-if="row.actionAllowList?.length" class="ds-ai-allow-tags">
                <code v-for="name in row.actionAllowList" :key="name" class="ds-ai-allow-code">{{ name }}</code>
              </div>
              <span v-else class="ds-ai-hint">无（不能调用数据）</span>
            </template>
          </el-table-column>
          <el-table-column label="审批 / 创建" min-width="165">
            <template #default="{ row }">
              <div class="ds-ai-version-actor">
                <span>{{ versionActor(row).name }} · {{ versionActor(row).time }}</span>
              </div>
            </template>
          </el-table-column>
          <el-table-column label="说明" min-width="190">
            <template #default="{ row }">
              <div class="ds-ai-version-remark">{{ row.remark || '—' }}</div>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="260" fixed="right">
            <template #default="{ row }">
              <div class="ds-ai-version-actions">
                <el-button
                  v-if="actionsOf(row).includes('approve')"
                  link
                  type="primary"
                  size="small"
                  :icon="Check"
                  :loading="acting === `approve-${row.version}`"
                  :disabled="!!acting"
                  @click="approve(row)"
                >
                  审批通过
                </el-button>
                <el-button
                  v-if="actionsOf(row).includes('reject')"
                  link
                  type="danger"
                  size="small"
                  :icon="Close"
                  :disabled="!!acting"
                  @click="reject(row)"
                >
                  驳回
                </el-button>
                <el-button
                  v-if="actionsOf(row).includes('publish')"
                  link
                  type="primary"
                  size="small"
                  :icon="Upload"
                  :loading="acting === `publish-${row.version}`"
                  :disabled="!!acting"
                  @click="publish(row)"
                >
                  发布此版本
                </el-button>
                <el-button
                  v-if="actionsOf(row).includes('rollback')"
                  link
                  type="warning"
                  size="small"
                  :icon="RefreshLeft"
                  :loading="acting === `rollback-${row.version}`"
                  :disabled="!!acting"
                  @click="rollback(row)"
                >
                  回滚到此版本
                </el-button>
                <el-button link size="small" :icon="View" @click="view(row)">查看</el-button>
              </div>
            </template>
          </el-table-column>
          <template #empty>
            <div class="ds-ai-version-empty">
              <el-empty :image-size="72" description="还没有版本记录">
                <div class="ds-ai-hint">
                  新建草稿后需要人工审批与发布；发布前不会影响前台，当前页面也还没有任何已发布版本。
                </div>
                <el-button
                  type="primary"
                  size="small"
                  :icon="Plus"
                  :disabled="!selectedCode"
                  @click="openDraft"
                >
                  新建草稿
                </el-button>
              </el-empty>
            </div>
          </template>
        </el-table>
      </section>
    </template>

    <section v-else-if="!pageError && !loadingPages" class="ds-card">
      <el-empty description="还没有自定义 HTML 页面">
        <div class="ds-ai-hint">请先在「查询与看板」新建 Kind=custom 的页面，再回来创建草稿版本并走审批与发布流程。</div>
        <el-button type="primary" @click="goQueries">去查询与看板</el-button>
      </el-empty>
    </section>

    <!-- 新建草稿 -->
    <el-dialog
      v-model="draftVisible"
      title="新建 HTML 草稿版本"
      width="min(960px, 94vw)"
      top="5vh"
      class="ds-ai-draft-dialog"
      destroy-on-close
    >
      <div v-if="selectedPage" class="ds-ai-dialog-meta">
        <span>页面 <b>{{ selectedPage.displayName || selectedPage.name || selectedPage.code }}</b>（{{ selectedPage.code }}）</span>
        <span>当前发布版本 <b>{{ publishedVersionNumber ? `v${publishedVersionNumber}` : '未发布' }}</b></span>
      </div>
      <div class="ds-ai-draft-grid">
        <el-form label-position="top" @submit.prevent>
          <el-form-item label="HTML 内容" required>
            <el-input
              v-model="draft.content"
              class="ds-ai-code-input"
              type="textarea"
              :rows="18"
              resize="vertical"
              placeholder="粘贴或编写完整 HTML（内联 CSS 与 JavaScript）；页面在 sandbox iframe 中运行，不能访问同源与外网。"
            />
            <div class="ds-ai-hint">
              共 {{ draft.content.length }} 字符。已发布版本内容不可修改，每次保存都会生成新的草稿版本。
            </div>
          </el-form-item>
        </el-form>
        <el-form label-position="top" class="ds-ai-draft-side" @submit.prevent>
          <el-form-item label="动作白名单">
            <div v-loading="loadingVersions" class="ds-ai-subcard">
              <div v-if="definitionError" class="ds-ai-hint">
                读取页面启用查询失败：{{ definitionError }}；当前无法选择动作白名单。
              </div>
              <el-checkbox-group v-else-if="queryOptions.length" v-model="draft.allowList" class="ds-ai-check-list">
                <el-checkbox v-for="query in queryOptions" :key="query.name" :value="query.name">
                  {{ query.label }}（{{ query.name }}）
                </el-checkbox>
              </el-checkbox-group>
              <div v-else class="ds-ai-hint">该页面暂无启用的查询；不勾选则页面无法调用数据接口。</div>
            </div>
            <div class="ds-ai-hint">只列出该页面已启用的查询；发布后仅白名单内的查询可被页面调用。</div>
          </el-form-item>
          <el-form-item label="版本说明（可选）">
            <el-input v-model="draft.remark" placeholder="版本说明" maxlength="500" />
          </el-form-item>
        </el-form>
      </div>
      <el-alert v-if="draftError" class="ds-ai-draft-error" :title="draftError" type="error" :closable="false" show-icon />
      <template #footer>
        <div class="ds-ai-dialog-footer">
          <el-button :disabled="saving" @click="draftVisible = false">取消</el-button>
          <el-button type="primary" :loading="saving" @click="saveDraft">保存草稿</el-button>
        </div>
      </template>
    </el-dialog>

    <!-- 查看版本内容 -->
    <el-dialog
      v-model="previewVisible"
      :title="previewTitle"
      width="min(860px, 94vw)"
      top="6vh"
      class="ds-ai-draft-dialog"
      destroy-on-close
    >
      <template v-if="previewTarget">
        <div class="ds-ai-dialog-meta">
          <span>版本 <b>v{{ previewTarget.version }}</b></span>
          <span>状态 <b>{{ versionDisplayLabel(previewTarget.status) }}</b></span>
          <span v-if="previewTarget.published">发布 <b>当前发布</b></span>
          <span v-if="previewTarget.approvedBy">审批人 <b>{{ previewTarget.approvedBy }}</b></span>
          <span v-if="previewTarget.approvedTime">审批时间 <b>{{ formatDateTime(previewTarget.approvedTime) }}</b></span>
          <span v-if="previewTarget.createUser">创建人 <b>{{ previewTarget.createUser }}</b></span>
          <span v-if="previewTarget.createTime">创建时间 <b>{{ formatDateTime(previewTarget.createTime) }}</b></span>
          <span v-if="previewTarget.remark">说明 <b>{{ previewTarget.remark }}</b></span>
        </div>
        <div class="ds-ai-section" style="margin-top: 0">
          <div class="ds-ai-section-head">
            <h4>动作白名单</h4>
            <span class="ds-ai-hint">仅允许调用本页已启用的查询</span>
          </div>
          <div v-if="previewTarget.actionAllowList?.length" class="ds-ai-allow-tags">
            <code v-for="name in previewTarget.actionAllowList ?? []" :key="name" class="ds-ai-allow-code">{{ name }}</code>
          </div>
          <div v-else class="ds-ai-hint">无（不能调用数据接口）</div>
        </div>
        <div class="ds-ai-section">
          <AiCodeCard label="版本 HTML 内容（不可修改）" lang="HTML" :code="previewTarget.content" tall />
        </div>
      </template>
    </el-dialog>
  </div>
</template>
