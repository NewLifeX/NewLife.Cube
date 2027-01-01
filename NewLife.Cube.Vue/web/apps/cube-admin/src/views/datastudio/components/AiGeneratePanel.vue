<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { CircleCheck, InfoFilled, MagicStick, User, Warning } from '@element-plus/icons-vue';
import {
  dataStudioApi,
  errorMessage,
  fetchCollection,
  suggestDdl,
  suggestHtml,
  suggestMetadata,
  suggestSql,
  type DataStudioAiSuggestion,
  type DataStudioPage,
  type DataStudioQuota,
  type DataStudioQuery,
  type StudioDatabase,
  type StudioTable,
} from '../api';
import { suggestionKindLabel } from '../datastudio.logic';
import { generationQuotaHint, quotaExhausted, sameId } from '../ai/aiWorkbench.logic';
import AiKindIcon from '../ai/AiKindIcon.vue';

defineOptions({ name: 'AiGeneratePanel' });

type GenerationKind = 'metadata' | 'sql' | 'html' | 'ddl';

const props = withDefaults(defineProps<{ quota?: DataStudioQuota | null }>(), { quota: null });
const emit = defineEmits<{ generated: [suggestion: DataStudioAiSuggestion] }>();

const tables = ref<StudioTable[]>([]);
const pages = ref<DataStudioPage[]>([]);
const queries = ref<DataStudioQuery[]>([]);
const databases = ref<StudioDatabase[]>([]);
const loading = ref(false);
const loadError = ref('');
const busy = ref<GenerationKind | ''>('');
const cardErrors = reactive<Record<GenerationKind, string>>({ metadata: '', sql: '', html: '', ddl: '' });

const metadataForm = reactive<{ tableId?: number; prompt: string }>({ tableId: undefined, prompt: '' });
const sqlForm = reactive<{ queryId?: number; prompt: string }>({ queryId: undefined, prompt: '' });
const htmlForm = reactive<{ pageId?: number; prompt: string }>({ pageId: undefined, prompt: '' });
const ddlForm = reactive<{ databaseId?: number; tableName: string; prompt: string }>({
  databaseId: undefined,
  tableName: '',
  prompt: '',
});

const enabledTables = computed(() => tables.value.filter((item) => item.enable !== false && item.id !== undefined && item.id !== null));
const draftQueries = computed(() =>
  queries.value.filter((item) => item.enable === false && item.id !== undefined && item.id !== null),
);
const customPages = computed(() =>
  pages.value.filter(
    (item) =>
      (item.kind || '').toLowerCase() === 'custom' && item.enable !== false && item.id !== undefined && item.id !== null,
  ),
);
const enabledDatabases = computed(() =>
  databases.value.filter((item) => item.enable !== false && item.id !== undefined && item.id !== null),
);

const metadataReady = computed(() => enabledTables.value.length > 0);
const sqlReady = computed(() => draftQueries.value.length > 0);
const htmlReady = computed(() => customPages.value.length > 0);
const ddlReady = computed(() => enabledDatabases.value.length > 0);
const quotaUsedUp = computed(() => quotaExhausted(props.quota));

const metadataQuotaHint = computed(() =>
  generationQuotaHint(props.quota, metadataReady.value, '需要先准备数据表'),
);
const sqlQuotaHint = computed(() => generationQuotaHint(props.quota, sqlReady.value, '需要先准备停用查询'));
const htmlQuotaHint = computed(() => generationQuotaHint(props.quota, htmlReady.value, '需要先准备自定义页面'));
const ddlQuotaHint = computed(() => generationQuotaHint(props.quota, ddlReady.value, '需要先准备数据连接'));

const selectedDraftQuery = computed(
  () => draftQueries.value.find((item) => sqlForm.queryId !== undefined && sameId(item.id, sqlForm.queryId)) ?? null,
);

function tableLabel(item: StudioTable): string {
  const code = item.name || '数据表';
  return item.displayName && item.displayName !== code ? `${item.displayName}（${code}）` : code;
}

function pageLabel(item: DataStudioPage): string {
  const name = item.displayName || item.name || '页面';
  return item.code ? `${name}（${item.code}）` : name;
}

function pageNameById(pageId: unknown): string {
  const page = pages.value.find((item) => sameId(item.id, pageId));
  return page ? page.displayName || page.name || page.code || '未命名页面' : '未知页面';
}

function sqlQueryLabel(item: DataStudioQuery): string {
  const queryName = item.name || '查询';
  const queryDisplay = item.displayName && item.displayName !== queryName ? `${item.displayName}（${queryName}）` : queryName;
  return `${pageNameById(item.pageId)} / ${queryDisplay}`;
}

function databaseLabel(item: StudioDatabase): string {
  const name = item.displayName || item.name || '数据连接';
  return item.dbType ? `${name} · ${item.dbType}` : name;
}

function selectDefaults(): void {
  const tableIds = enabledTables.value.map((item) => Number(item.id));
  if (metadataForm.tableId === undefined || !tableIds.includes(Number(metadataForm.tableId))) {
    metadataForm.tableId = tableIds[0];
  }
  const queryIds = draftQueries.value.map((item) => Number(item.id));
  if (sqlForm.queryId === undefined || !queryIds.includes(Number(sqlForm.queryId))) {
    sqlForm.queryId = queryIds[0];
  }
  const pageIds = customPages.value.map((item) => Number(item.id));
  if (htmlForm.pageId === undefined || !pageIds.includes(Number(htmlForm.pageId))) {
    htmlForm.pageId = pageIds[0];
  }
  const databaseIds = enabledDatabases.value.map((item) => Number(item.id));
  if (ddlForm.databaseId === undefined || !databaseIds.includes(Number(ddlForm.databaseId))) {
    ddlForm.databaseId = databaseIds[0];
  }
}

async function load(): Promise<void> {
  if (loading.value) return;
  loading.value = true;
  loadError.value = '';
  try {
    const failures: string[] = [];
    const readTables = async (): Promise<StudioTable[]> => {
      try {
        const result = await fetchCollection<StudioTable>(dataStudioApi.tables);
        return result.data ?? [];
      } catch (err) {
        failures.push(errorMessage(err));
        return tables.value;
      }
    };
    const readPages = async (): Promise<DataStudioPage[]> => {
      try {
        const result = await fetchCollection<DataStudioPage>(dataStudioApi.pages);
        return result.data ?? [];
      } catch (err) {
        failures.push(errorMessage(err));
        return pages.value;
      }
    };
    const readQueries = async (): Promise<DataStudioQuery[]> => {
      try {
        const result = await fetchCollection<DataStudioQuery>(dataStudioApi.queries);
        return result.data ?? [];
      } catch (err) {
        failures.push(errorMessage(err));
        return queries.value;
      }
    };
    const readDatabases = async (): Promise<StudioDatabase[]> => {
      try {
        const result = await fetchCollection<StudioDatabase>(dataStudioApi.databases);
        return result.data ?? [];
      } catch (err) {
        failures.push(errorMessage(err));
        return databases.value;
      }
    };
    const [tableList, pageList, queryList, databaseList] = await Promise.all([
      readTables(),
      readPages(),
      readQueries(),
      readDatabases(),
    ]);
    tables.value = tableList;
    pages.value = pageList;
    queries.value = queryList;
    databases.value = databaseList;
    selectDefaults();
    if (failures.length) loadError.value = Array.from(new Set(failures)).join('；');
  } catch (err) {
    loadError.value = errorMessage(err);
  } finally {
    loading.value = false;
  }
}

function buttonDisabled(kind: GenerationKind, ready: boolean): boolean {
  return !ready || quotaUsedUp.value || (!!busy.value && busy.value !== kind);
}

async function run(kind: GenerationKind, action: () => Promise<DataStudioAiSuggestion>): Promise<void> {
  if (busy.value) return;
  busy.value = kind;
  cardErrors[kind] = '';
  try {
    const suggestion = await action();
    ElMessage.success(`已生成${suggestionKindLabel(suggestion.kind || kind)}，等待人工接受`);
    emit('generated', suggestion);
  } catch (err) {
    // 请求层已统一提示一次，这里保留卡片内的错误信息，不再重复 toast
    cardErrors[kind] = errorMessage(err);
  } finally {
    busy.value = '';
  }
}

function generateMetadata(): void {
  if (busy.value) return;
  const tableId = metadataForm.tableId;
  if (tableId === undefined || tableId === null) {
    ElMessage.warning('请选择目标数据表');
    return;
  }
  void run('metadata', () =>
    suggestMetadata({ tableId, prompt: metadataForm.prompt.trim() || undefined }),
  );
}

function generateSql(): void {
  if (busy.value) return;
  const query = selectedDraftQuery.value;
  const queryId = query?.id;
  const pageId = query?.pageId;
  if (queryId === undefined || queryId === null) {
    ElMessage.warning('请选择停用状态的查询草稿');
    return;
  }
  if (pageId === undefined || pageId === null) {
    ElMessage.warning('该查询缺少所属页面，无法生成 SQL');
    return;
  }
  void run('sql', () =>
    suggestSql({ pageId, queryId, prompt: sqlForm.prompt.trim() || undefined }),
  );
}

function generateHtml(): void {
  if (busy.value) return;
  const pageId = htmlForm.pageId;
  if (pageId === undefined || pageId === null) {
    ElMessage.warning('请选择自定义页面');
    return;
  }
  void run('html', () => suggestHtml({ pageId, prompt: htmlForm.prompt.trim() || undefined }));
}

function generateDdl(): void {
  if (busy.value) return;
  const databaseId = ddlForm.databaseId;
  if (databaseId === undefined || databaseId === null) {
    ElMessage.warning('请选择数据连接');
    return;
  }
  void run('ddl', () =>
    suggestDdl({
      databaseId,
      tableName: ddlForm.tableName.trim() || undefined,
      prompt: ddlForm.prompt.trim() || undefined,
    }),
  );
}

onMounted(() => void load());
</script>

<template>
  <div class="ds-generate ds-ai-generate">
    <el-alert
      v-if="loadError"
      type="error"
      :closable="false"
      show-icon
      :title="`部分基础数据加载失败：${loadError}`"
    >
      <el-button link type="primary" :loading="loading" @click="load">重新加载</el-button>
    </el-alert>

    <div class="ds-ai-gen-grid">
      <!-- 元数据建议 -->
      <section class="ds-card ds-ai-gen-card">
        <header class="ds-ai-gen-head">
          <AiKindIcon kind="metadata" />
          <div>
            <h3 class="ds-ai-gen-title">元数据建议</h3>
            <div class="ds-ai-gen-desc">为数据表补全字段显示名、列表与搜索配置；只改展示配置，不改物理表。</div>
          </div>
        </header>
        <div class="ds-ai-gen-body">
          <div v-if="!metadataReady" class="ds-ai-callout ds-ai-callout--warning">
            <el-icon><Warning /></el-icon>
            <div class="ds-ai-callout-body">暂无可用数据表，请先在「数据表」中登记并启用。</div>
          </div>
          <el-form label-position="top" @submit.prevent>
            <el-form-item label="目标数据表" required>
              <el-select
                v-model="metadataForm.tableId"
                filterable
                :loading="loading"
                :disabled="!metadataReady"
                placeholder="选择目标数据表"
              >
                <el-option
                  v-for="item in enabledTables"
                  :key="String(item.id)"
                  :label="tableLabel(item)"
                  :value="Number(item.id)"
                />
              </el-select>
            </el-form-item>
            <el-form-item label="补充要求（可选）">
              <el-input
                v-model="metadataForm.prompt"
                type="textarea"
                :rows="2"
                maxlength="2000"
                placeholder="例如：面向财务人员，金额字段用“订单金额”展示"
              />
            </el-form-item>
          </el-form>
        </div>
        <el-alert
          v-if="cardErrors.metadata"
          class="ds-ai-gen-alert"
          type="error"
          :title="cardErrors.metadata"
          :closable="false"
          show-icon
        />
        <footer class="ds-ai-gen-foot">
          <span class="ds-ai-gen-quota">{{ metadataQuotaHint }}</span>
          <el-button
            type="primary"
            :icon="MagicStick"
            :loading="busy === 'metadata'"
            :disabled="buttonDisabled('metadata', metadataReady)"
            @click="generateMetadata"
          >
            生成元数据建议
          </el-button>
        </footer>
      </section>

      <!-- SQL 草稿 -->
      <section class="ds-card ds-ai-gen-card">
        <header class="ds-ai-gen-head">
          <AiKindIcon kind="sql" />
          <div>
            <h3 class="ds-ai-gen-title">SQL 草稿</h3>
            <div class="ds-ai-gen-desc">只为页面下已停用的查询起草只读 SQL；不会自动启用，只写停用草稿。</div>
          </div>
        </header>
        <div class="ds-ai-gen-body">
          <div v-if="!sqlReady" class="ds-ai-callout ds-ai-callout--warning">
            <el-icon><Warning /></el-icon>
            <div class="ds-ai-callout-body">
              <b>暂无可生成的查询：</b>该功能只针对停用的查询草稿。请先到「查询与看板」停用或新建一条查询，再回来生成 SQL。
            </div>
          </div>
          <el-form label-position="top" @submit.prevent>
            <el-form-item label="目标查询（停用草稿）" required>
              <el-select
                v-model="sqlForm.queryId"
                filterable
                :loading="loading"
                :disabled="!sqlReady"
                placeholder="选择停用查询"
              >
                <el-option
                  v-for="item in draftQueries"
                  :key="String(item.id)"
                  :label="sqlQueryLabel(item)"
                  :value="Number(item.id)"
                />
              </el-select>
              <div v-if="sqlReady" class="ds-ai-gen-hint ds-ai-gap-top">
                <el-icon><InfoFilled /></el-icon>
                只列出停用状态的查询；在「查询与看板」停用查询后才会出现在这里。
              </div>
            </el-form-item>
            <el-form-item label="查询需求（可选）">
              <el-input
                v-model="sqlForm.prompt"
                type="textarea"
                :rows="2"
                maxlength="2000"
                :disabled="!sqlReady"
                placeholder="例如：按状态汇总订单数量与金额，只统计当前租户，按金额倒序"
              />
            </el-form-item>
          </el-form>
        </div>
        <el-alert
          v-if="cardErrors.sql"
          class="ds-ai-gen-alert"
          type="error"
          :title="cardErrors.sql"
          :closable="false"
          show-icon
        />
        <footer class="ds-ai-gen-foot">
          <span class="ds-ai-gen-quota">{{ sqlQuotaHint }}</span>
          <el-button
            type="primary"
            :icon="MagicStick"
            :loading="busy === 'sql'"
            :disabled="buttonDisabled('sql', sqlReady)"
            @click="generateSql"
          >
            生成 SQL 草稿
          </el-button>
        </footer>
      </section>

      <!-- 自定义 HTML 草稿 -->
      <section class="ds-card ds-ai-gen-card">
        <header class="ds-ai-gen-head">
          <AiKindIcon kind="html" />
          <div>
            <h3 class="ds-ai-gen-title">自定义 HTML 草稿</h3>
            <div class="ds-ai-gen-desc">为自定义页面起草 HTML。接受后生成新的草稿版本，仍需人工审批与发布。</div>
          </div>
        </header>
        <div class="ds-ai-gen-body">
          <div v-if="!htmlReady" class="ds-ai-callout ds-ai-callout--warning">
            <el-icon><Warning /></el-icon>
            <div class="ds-ai-callout-body">还没有启用的自定义 HTML 页面，请先到「查询与看板」新建一个自定义页面。</div>
          </div>
          <el-form label-position="top" @submit.prevent>
            <el-form-item label="自定义页面" required>
              <el-select
                v-model="htmlForm.pageId"
                filterable
                :loading="loading"
                :disabled="!htmlReady"
                placeholder="选择自定义页面"
              >
                <el-option
                  v-for="item in customPages"
                  :key="String(item.id)"
                  :label="pageLabel(item)"
                  :value="Number(item.id)"
                />
              </el-select>
            </el-form-item>
            <el-form-item label="页面需求（可选）">
              <el-input
                v-model="htmlForm.prompt"
                type="textarea"
                :rows="2"
                maxlength="2000"
                :disabled="!htmlReady"
                placeholder="例如：首页改版，顶部欢迎语 + 订单概览卡片 + 回访数据入口"
              />
            </el-form-item>
          </el-form>
          <div class="ds-ai-gen-hint">
            <el-icon><InfoFilled /></el-icon>
            <span>草稿中的动作白名单只包含当前页面已启用的查询；不勾选任何查询时将无法调用数据接口。</span>
          </div>
        </div>
        <el-alert
          v-if="cardErrors.html"
          class="ds-ai-gen-alert"
          type="error"
          :title="cardErrors.html"
          :closable="false"
          show-icon
        />
        <footer class="ds-ai-gen-foot">
          <span class="ds-ai-gen-quota">{{ htmlQuotaHint }}</span>
          <el-button
            type="primary"
            :icon="MagicStick"
            :loading="busy === 'html'"
            :disabled="buttonDisabled('html', htmlReady)"
            @click="generateHtml"
          >
            生成 HTML 草稿
          </el-button>
        </footer>
      </section>

      <!-- AI 建模 / DDL 草稿 -->
      <section class="ds-card ds-ai-gen-card">
        <header class="ds-ai-gen-head">
          <AiKindIcon kind="ddl" />
          <div>
            <h3 class="ds-ai-gen-title">AI 建模 / DDL 草稿</h3>
            <div class="ds-ai-gen-desc">仅限 CREATE TABLE / CREATE INDEX / ALTER TABLE ADD COLUMN；审批后还需单独执行。</div>
          </div>
        </header>
        <div class="ds-ai-gen-body">
          <div v-if="!ddlReady" class="ds-ai-callout ds-ai-callout--warning">
            <el-icon><Warning /></el-icon>
            <div class="ds-ai-callout-body">暂无可用数据连接，请先在「数据连接」中登记并启用。</div>
          </div>
          <el-form label-position="top" @submit.prevent>
            <div class="ds-form-grid">
              <el-form-item label="目标连接" required>
                <el-select
                  v-model="ddlForm.databaseId"
                  filterable
                  :loading="loading"
                  :disabled="!ddlReady"
                  placeholder="选择连接"
                >
                  <el-option
                    v-for="item in enabledDatabases"
                    :key="String(item.id)"
                    :label="databaseLabel(item)"
                    :value="Number(item.id)"
                  />
                </el-select>
              </el-form-item>
              <el-form-item label="目标表名（可选）">
                <el-input v-model="ddlForm.tableName" placeholder="留空由 AI 生成，如 dbo.OrdersArchive" />
              </el-form-item>
            </div>
            <el-form-item label="建模需求（可选）">
              <el-input
                v-model="ddlForm.prompt"
                type="textarea"
                :rows="2"
                maxlength="2000"
                placeholder="例如：新建客户表 Customers，包含编号、名称、联系电话、启用状态"
              />
            </el-form-item>
          </el-form>
          <div class="ds-ai-gen-hint is-warn">
            <el-icon><Warning /></el-icon>
            <span>接受只代表审批通过；执行前自动备份表结构与回滚语句，仍需单独点击「执行 DDL」并二次确认。</span>
          </div>
        </div>
        <el-alert
          v-if="cardErrors.ddl"
          class="ds-ai-gen-alert"
          type="error"
          :title="cardErrors.ddl"
          :closable="false"
          show-icon
        />
        <footer class="ds-ai-gen-foot">
          <span class="ds-ai-gen-quota">{{ ddlQuotaHint }}</span>
          <el-button
            type="primary"
            :icon="MagicStick"
            :loading="busy === 'ddl'"
            :disabled="buttonDisabled('ddl', ddlReady)"
            @click="generateDdl"
          >
            生成 DDL 草稿
          </el-button>
        </footer>
      </section>

      <!-- 生成之后会发生什么 -->
      <section class="ds-card ds-ai-gen-tips">
        <div class="ds-ai-gen-tips-head">
          <h2>
            <el-icon><InfoFilled /></el-icon>
            生成之后会发生什么
          </h2>
          <span class="ds-ai-hint">AI 只写草稿，生效的每一步都要人工确认</span>
        </div>
        <div class="ds-ai-gen-tips-grid">
          <div class="ds-ai-gen-tip">
            <el-icon><MagicStick /></el-icon>
            <div>
              <b>1. 生成草稿</b>消耗 1 次配额；每分钟与每日均有上限，接受与驳回不消耗配额。
            </div>
          </div>
          <div class="ds-ai-gen-tip">
            <el-icon><User /></el-icon>
            <div>
              <b>2. 人工接受</b>元数据写入展示配置；SQL 写入停用草稿；HTML 创建草稿版本；DDL 仅代表审批通过。
            </div>
          </div>
          <div class="ds-ai-gen-tip">
            <el-icon><CircleCheck /></el-icon>
            <div>
              <b>3. 生效仍需一步</b>SQL 需人工启用；HTML 需审批并发布；DDL 需再执行并确认；全程留痕可追溯。
            </div>
          </div>
        </div>
      </section>
    </div>

  </div>
</template>
