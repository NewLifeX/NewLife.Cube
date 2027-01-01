<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import {
  errorMessage,
  fetchEntityList,
  suggestDdl,
  suggestHtml,
  suggestMetadata,
  suggestSql,
  type DataStudioAiSuggestion,
  type StudioDatabase,
  type DataStudioPage,
  type DataStudioQuery,
  type StudioTable,
} from '../api';

defineOptions({ name: 'AiGeneratePanel' });

const emit = defineEmits<{ generated: [DataStudioAiSuggestion] }>();

const tables = ref<StudioTable[]>([]);
const pages = ref<DataStudioPage[]>([]);
const queries = ref<DataStudioQuery[]>([]);
const databases = ref<StudioDatabase[]>([]);
const loading = ref(false);
const busy = ref('');

const metadataForm = reactive<{ tableId?: number; prompt: string }>({ tableId: undefined, prompt: '' });
const sqlForm = reactive<{ pageId?: number; queryId?: number; prompt: string }>({ pageId: undefined, queryId: undefined, prompt: '' });
const htmlForm = reactive<{ pageId?: number; prompt: string }>({ pageId: undefined, prompt: '' });
const ddlForm = reactive<{ databaseId?: number; tableName: string; prompt: string }>({ databaseId: undefined, tableName: '', prompt: '' });

const customPages = computed(() => pages.value.filter((page) => (page.kind || '').toLowerCase() === 'custom'));
const draftQueries = computed(() => queries.value.filter((query) => !query.enable && Number(query.pageId) === Number(sqlForm.pageId)));

async function load(): Promise<void> {
  loading.value = true;
  try {
    const [tableList, pageList, queryList, dbList] = await Promise.all([
      safeList<StudioTable>('/api/DataStudio/StudioTable'),
      safeList<DataStudioPage>('/api/DataStudio/StudioPage'),
      safeList<DataStudioQuery>('/api/DataStudio/StudioQuery'),
      safeList<StudioDatabase>('/api/DataStudio/StudioDatabase'),
    ]);
    tables.value = tableList;
    pages.value = pageList;
    queries.value = queryList;
    databases.value = dbList;
  } finally {
    loading.value = false;
  }
}

async function safeList<T>(url: string): Promise<T[]> {
  try {
    return (await fetchEntityList<T>(url)).data;
  } catch {
    return [];
  }
}

const optionLabel = (
  item: { displayName?: string | null; name?: string | null; code?: string | null },
  fallback: string,
) =>
  item.displayName || item.name || item.code || fallback;

async function run(kind: string, action: () => Promise<DataStudioAiSuggestion>): Promise<void> {
  if (busy.value) return;
  busy.value = kind;
  try {
    const suggestion = await action();
    ElMessage.success(`已生成建议 #${suggestion.id}，请人工接受或驳回`);
    emit('generated', suggestion);
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    busy.value = '';
  }
}

function generateMetadata(): void {
  if (!metadataForm.tableId) {
    ElMessage.warning('请选择数据表');
    return;
  }
  void run('metadata', () => suggestMetadata({ tableId: metadataForm.tableId!, prompt: metadataForm.prompt || undefined }));
}

function generateSql(): void {
  if (!sqlForm.pageId || !sqlForm.queryId) {
    ElMessage.warning('请选择页面和停用状态的查询草稿');
    return;
  }
  void run('sql', () => suggestSql({ pageId: sqlForm.pageId!, queryId: sqlForm.queryId!, prompt: sqlForm.prompt || undefined }));
}

function generateHtml(): void {
  if (!htmlForm.pageId) {
    ElMessage.warning('请选择自定义页面');
    return;
  }
  void run('html', () => suggestHtml({ pageId: htmlForm.pageId!, prompt: htmlForm.prompt || undefined }));
}

function generateDdl(): void {
  if (!ddlForm.databaseId) {
    ElMessage.warning('请选择数据连接');
    return;
  }
  void run('ddl', () => suggestDdl({ databaseId: ddlForm.databaseId!, tableName: ddlForm.tableName || undefined, prompt: ddlForm.prompt || undefined }));
}

const entries = [
  { path: '/DataStudio/StudioDatabase', title: '数据连接', desc: '自动连接只保存名称；手工连接加密保存并按需注册' },
  { path: '/DataStudio/StudioTable', title: '数据表', desc: '登记无实体表、物理表名、行级过滤与豁免角色' },
  { path: '/DataStudio/StudioColumn', title: '字段', desc: '显示、搜索、表单、敏感脱敏与控件配置' },
  { path: '/DataStudio/StudioQuery', title: '查询', desc: '只读 SQL 模板、参数声明与结果字段白名单' },
  { path: '/DataStudio/StudioPage', title: '页面', desc: '查询页、看板布局与自定义 HTML 页面' },
];

onMounted(() => void load());
</script>

<template>
  <div v-loading="loading" class="ds-generate">
    <el-alert
      type="info"
      :closable="false"
      show-icon
      title="AI 只生成草稿，不会自动修改元数据、发布页面或执行 DDL；所有结果都需要人工接受与审批。"
    />

    <div class="ds-generate-grid">
      <el-card shadow="never">
        <template #header><span class="ds-card-title">元数据建议</span></template>
        <el-form label-position="top">
          <el-form-item label="数据表">
            <el-select v-model="metadataForm.tableId" filterable placeholder="选择数据表" style="width: 100%">
              <el-option v-for="item in tables" :key="String(item.id)" :label="optionLabel(item, '数据表') + ` (${item.name})`" :value="Number(item.id)" />
            </el-select>
          </el-form-item>
          <el-form-item label="补充要求（可选）">
            <el-input v-model="metadataForm.prompt" type="textarea" :rows="2" placeholder="例如：面向财务人员，金额字段用千分位展示" />
          </el-form-item>
          <el-button type="primary" :loading="busy === 'metadata'" @click="generateMetadata">生成元数据建议</el-button>
        </el-form>
      </el-card>

      <el-card shadow="never">
        <template #header><span class="ds-card-title">SQL 草稿</span></template>
        <el-form label-position="top">
          <el-form-item label="页面">
            <el-select v-model="sqlForm.pageId" filterable placeholder="选择页面" style="width: 100%" @change="sqlForm.queryId = undefined">
              <el-option v-for="item in pages" :key="String(item.id)" :label="optionLabel(item, '页面') + ` (${item.code})`" :value="Number(item.id)" />
            </el-select>
          </el-form-item>
          <el-form-item label="停用的查询">
            <el-select v-model="sqlForm.queryId" filterable placeholder="选择草稿查询" style="width: 100%">
              <el-option v-for="item in draftQueries" :key="String(item.id)" :label="optionLabel(item, '查询') + ` (${item.name})`" :value="Number(item.id)" />
            </el-select>
            <div v-if="sqlForm.pageId && draftQueries.length === 0" class="ds-hint">
              该页面没有停用的查询。请先在「查询」管理中创建或停用一条查询，再让 AI 起草 SQL。
            </div>
          </el-form-item>
          <el-form-item label="查询需求（可选）">
            <el-input v-model="sqlForm.prompt" type="textarea" :rows="2" placeholder="例如：按状态筛选订单，展示订单号、客户、金额，最多 200 行" />
          </el-form-item>
          <el-button type="primary" :loading="busy === 'sql'" @click="generateSql">生成 SQL 草稿</el-button>
        </el-form>
      </el-card>

      <el-card shadow="never">
        <template #header><span class="ds-card-title">自定义 HTML 草稿</span></template>
        <el-form label-position="top">
          <el-form-item label="自定义页面">
            <el-select v-model="htmlForm.pageId" filterable placeholder="选择自定义页面" style="width: 100%">
              <el-option v-for="item in customPages" :key="String(item.id)" :label="optionLabel(item, '页面') + ` (${item.code})`" :value="Number(item.id)" />
            </el-select>
          </el-form-item>
          <el-form-item label="页面需求（可选）">
            <el-input v-model="htmlForm.prompt" type="textarea" :rows="3" placeholder="例如：做一个按状态筛选的订单列表，顶部显示订单总数和总金额" />
          </el-form-item>
          <el-button type="primary" :loading="busy === 'html'" @click="generateHtml">生成 HTML 草稿</el-button>
        </el-form>
      </el-card>

      <el-card shadow="never">
        <template #header><span class="ds-card-title">AI 建模 / DDL 草稿</span></template>
        <el-form label-position="top">
          <el-form-item label="数据连接">
            <el-select v-model="ddlForm.databaseId" filterable placeholder="选择连接" style="width: 100%">
              <el-option v-for="item in databases" :key="String(item.id)" :label="optionLabel(item, '连接') + ` (${item.name})`" :value="Number(item.id)" />
            </el-select>
          </el-form-item>
          <el-form-item label="目标表名（可选）">
            <el-input v-model="ddlForm.tableName" placeholder="留空则由 AI 根据需求给出" />
          </el-form-item>
          <el-form-item label="建模需求（可选）">
            <el-input v-model="ddlForm.prompt" type="textarea" :rows="2" placeholder="例如：新建客户表 Customers，包含编号、名称、联系电话、启用状态" />
          </el-form-item>
          <el-button type="primary" :loading="busy === 'ddl'" @click="generateDdl">生成 DDL 草稿</el-button>
          <el-alert
            class="ds-ddl-warning"
            type="warning"
            :closable="false"
            title="仅允许 CREATE TABLE / CREATE INDEX / ALTER TABLE ADD COLUMN。审批后还需点击执行，执行前自动备份表结构。"
          />
        </el-form>
      </el-card>
    </div>

    <el-card shadow="never" class="ds-entries">
      <template #header><span class="ds-card-title">元数据管理入口</span></template>
      <div class="ds-entry-grid">
        <router-link v-for="entry in entries" :key="entry.path" :to="entry.path" class="ds-entry">
          <div class="ds-entry-title">{{ entry.title }}</div>
          <div class="ds-entry-desc">{{ entry.desc }}</div>
        </router-link>
      </div>
    </el-card>
  </div>
</template>

<style scoped>
.ds-generate {
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.ds-generate-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}
.ds-card-title {
  font-weight: 600;
  color: var(--el-text-color-primary);
}
.ds-hint {
  margin-top: 6px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.5;
}
.ds-ddl-warning {
  margin-top: 12px;
}
.ds-entry-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: 10px;
}
.ds-entry {
  display: block;
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  text-decoration: none;
  background: var(--el-fill-color-extra-light);
}
.ds-entry:hover {
  border-color: var(--el-color-primary);
}
.ds-entry-title {
  font-weight: 600;
  color: var(--el-color-primary);
  margin-bottom: 6px;
}
.ds-entry-desc {
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}
@media (max-width: 960px) {
  .ds-generate-grid {
    grid-template-columns: 1fr;
  }
}
</style>
