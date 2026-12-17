<script setup lang="ts">
/**
 * 标准列表演练场：用内存 HTTP 服务替代后端，把元数据、分页查询、统计和业务动作连起来。
 * 这是 CT 专用样例，不是生产系统的接口或实体契约。
 */
import { computed, markRaw, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessageBox } from 'element-plus';
import CubeTable from '../../components/CubeTable/CubeTable.vue';
import { createCubeEngine } from '../../engine/createCubeEngine';
import type { CubeEngineDeps, CubePageMeta } from '../../engine/types';
import type { PagePreset } from '../../engine/pagePreset';
import { density, initDensity, parseDensity, setDensity } from '../../components/CubeTable/useCubeDisplayDensity';
import type { CubeHttpLike } from '../../engine/types';

interface RecordItem { Id: number; Name: string; State: string; Quota: number; Code: string }
const meta: CubePageMeta = {
  setting: { enableAdd: true, enableSelect: true, doubleDelete: true },
  list: [
    { name: 'Id', displayName: '编号', typeName: 'Int32', primaryKey: true },
    { name: 'Name', displayName: '任务名称', typeName: 'String', required: true },
    { name: 'State', displayName: '状态', typeName: 'String' },
    { name: 'Quota', displayName: '额度', typeName: 'Int32' },
    { name: 'Code', displayName: '复核编号', typeName: 'String' },
  ],
  search: [
    { name: 'q', kind: 'keyword', displayName: '关键字', typeName: 'String' },
    { name: 'State', displayName: '状态', typeName: 'String', dataSource: { open: '待处理', done: '已完成' } },
  ],
  addForm: [{ name: 'Name', displayName: '任务名称', typeName: 'String', required: true }],
  editForm: [{ name: 'Name', displayName: '任务名称', typeName: 'String', required: true }],
  detail: [],
};
const relation = { id: 'inspect', title: '关联记录', route: '/inspect', context: (row: Record<string, unknown>) => row.Id ? { ItemId: row.Id } : {} };
const preset: PagePreset = {
  columns: { recommendation: { owner: 'guide', version: '1', visible: { Code: false } } },
  relations: [relation],
};
const canWrite = ref(true);
const page = ref(1);
const injectRule = ref(false);
const raw = ref([1, 2, 3].map(Id => ({
  Id, Name: `示例任务 ${Id}`, State: Id === 2 ? 'done' : 'open', Quota: Id * 10, Code: `C-${Id}`,
})));
const lastSuccess = ref<{ total: number; pending: number; at: string } | null>(null);
const pageLoading = ref(false);
const router = useRouter();
const routeKey = 'standard-list-guide';
const recommendations = [1, 2].map(version => ({ owner: 'guide', version: String(version), visible: { Code: false } }));
const chooseRecommendation = (version: number) => {
  // 模拟维护者调整推荐规则；复用公共列管理 API，不写入生产接口。
  const key = `cube-table:columns:${routeKey}:recommendation`;
  const stored = JSON.parse(localStorage.getItem(key) ?? '{}') as { schema?: string; visible?: Record<string, boolean> };
  localStorage.setItem(key, JSON.stringify({ ...stored, schema: `guide@${version}`, visible: { ...stored.visible, State: version === 2 } }));
  window.location.reload();
};
type ListReply = { code: number; message?: string; data: RecordItem[]; page: { totalCount: number }; stat: { total: number; pending: number; at: string } };
const respond = async (config: { url: string; method?: string; params?: Record<string, unknown>; data?: unknown }): Promise<Record<string, unknown>> => {
  const method = config.method ?? 'get';
  if (method === 'get') {
    if (config.url.endsWith('/meta')) return { code: 0, data: meta };
    if (/\/\d+$/.test(config.url)) return { code: 0, data: raw.value.find(row => row.Id === Number(config.url.split('/').pop())) ?? {} };
  }
  if (method === 'get') return load(config.params ?? {});
  if (!canWrite.value) return { code: 403, message: '当前角色为只读' };
  if (method === 'post') {
    raw.value = [{ ...(config.data as RecordItem), Id: Math.max(0, ...raw.value.map(row => row.Id)) + 1 }, ...raw.value];
  } else if (method === 'put') {
    const data = config.data as RecordItem;
    raw.value = raw.value.map(row => row.Id === data.Id ? { ...row, ...data } : row);
  } else if (method === 'delete') {
    const id = Number(config.url.split('/').pop());
    raw.value = raw.value.filter(row => row.Id !== id);
  }
  return { code: 0, data: null, message: '操作成功' };
};
/** 服务和列表共用同一个筛选器；当前页切片只影响行，不影响按筛选统计的总数。 */
const load = async (params: Record<string, unknown> = {}): Promise<ListReply> => {
  const q = String(params.q ?? '').toLowerCase();
  const state = String(params.State ?? '');
  const filtered = raw.value.filter(row => (!q || row.Name.toLowerCase().includes(q)) && (!state || row.State === state));
  const size = Number(params.pageSize ?? 2);
  const pageIndex = Math.max(1, Number(params.pageIndex ?? 1));
  const stat = { total: filtered.length, pending: filtered.filter(row => row.State === 'open').length, at: new Date().toISOString() };
  if (injectRule.value) throw new Error('统计服务暂不可用');
  return { code: 0, data: filtered.slice((pageIndex - 1) * size, pageIndex * size), page: { totalCount: filtered.length }, stat };
};
const http = Object.assign(async (config: Parameters<CubeHttpLike>[0]) => respond(config), {
  get: (url: string, config?: Record<string, unknown>) => respond({ url, ...config }),
  post: (url: string, data?: unknown) => respond({ url, data, method: 'post' }),
  put: (url: string, data?: unknown) => respond({ url, data, method: 'put' }),
  delete: (url: string) => respond({ url, method: 'delete' }),
}) as CubeHttpLike;
const deps: CubeEngineDeps = {
  getPage: async () => ({ ...meta, setting: { ...originalSetting, enableAdd: canWrite.value, enableSelect: canWrite.value, isReadOnly: !canWrite.value } }), http, notify: {},
  getDetail: async (_type, id) => raw.value.find(row => row.Id === id) ?? {},
  deleteSelect: async (_type, ids) => { raw.value = raw.value.filter(row => !ids.includes(row.Id)); },
  exportFile: async () => new Blob(['Name,Quota\n'], { type: 'text/csv' }),
};
const engine = markRaw(createCubeEngine({
  apiPrefix: '/api/Guide/Items', pageSize: 2,
  extraQuery: () => ({ State: pageState.value || undefined }),
}, deps));
const pageState = ref('');
const densityValue = computed({
  get: () => density.value,
  set: value => setDensity(parseDensity(value)),
});
const save = async () => { await engine.submitForm(); };
const saveDraft = () => { sessionStorage.setItem('guide-task-draft', JSON.stringify(engine.formModel)); };
const restore = () => { const text = sessionStorage.getItem('guide-task-draft'); if (text) Object.assign(engine.formModel, JSON.parse(text)); };
const begin = () => {
  engine.openCreate();
  Object.assign(engine.formModel, { Name: '', Id: undefined });
  restore();
};
const visible = computed(() => engine.listFields.value.filter(field => field.visible !== false && !field.hidden).slice(0, 3));
const current = computed(() => {
  const query = engine.listQuery?.value;
  return query ? queries.get(query as object) : undefined;
});
const metrics = computed(() => visible.value.map(field => ({ key: field.name, label: field.displayName || field.name,
  value: field.name === 'State' ? current.value?.pending ?? '—' : field.name === 'Quota' ? '参见列表' : current.value?.total ?? '—',
})));
onMounted(async () => {
  await engine.init();
  if (localStorage.getItem('guide-recommendation') === '2') injectRule.value = true;
});
watch(canWrite, async () => { await engine.reload(); });
const originalSetting = { ...meta.setting };
const queries = new WeakMap<object, { total: number; pending: number; at: string }>();
let connected = false;
const http = Object.assign(async (config: Parameters<CubeHttpLike>[0]) => {
  if (connected && config.url === '/api/Guide/Items' && (config.method ?? 'get') === 'get') {
    const reply = await load(config.params ?? {});
    const query: Record<string, unknown> = { ...(config.params ?? {}) };
    delete query.pageIndex; delete query.pageSize;
    queries.set(query, reply.stat);
    return reply;
  }
  return respond(config);
}, {
  get: (url: string, config?: Record<string, unknown>) => respond({ url, ...config }),
  post: (url: string, data?: unknown) => respond({ url, data, method: 'post' }),
  put: (url: string, data?: unknown) => respond({ url, data, method: 'put' }),
  delete: (url: string) => respond({ url, method: 'delete' }),
}) as CubeHttpLike;
const deps: CubeEngineDeps = {
  getPage: async () => ({ ...meta, setting: { ...originalSetting, enableAdd: canWrite.value, enableSelect: canWrite.value, isReadOnly: !canWrite.value } }), http, notify: {},
  getDetail: async (_type, id) => raw.value.find(row => row.Id === id) ?? {},
  deleteSelect: async (_type, ids) => { raw.value = raw.value.filter(row => !ids.includes(row.Id)); },
  exportFile: async () => new Blob(['Name,Quota\n'], { type: 'text/csv' }),
};
const pageState = ref('');
const engine = markRaw(createCubeEngine({ apiPrefix: '/api/Guide/Items', pageSize: 2, extraQuery: () => ({ State: pageState.value || undefined }) }, deps));
const pageState = ref('');
const visible = computed(() => (engine.listFields.value ?? []).filter(field => field.visible !== false && !field.hidden).slice(0, 3));
const metrics = computed(() => visible.value.map(field => ({
  key: field.name, label: field.displayName || field.name,
  value: field.name === 'State' ? lastSuccess.value?.pending ?? '—' : field.name === 'Quota' ? '参见列表' : lastSuccess.value?.total ?? '—',
})));
const previous = initDensity();
const densityValue = computed({
  get: () => density.value,
  set: value => setDensity(parseDensity(value)),
});
const save = async () => { await engine.submitForm(); await nextPage(); };
const saveDraft = () => { sessionStorage.setItem('guide-task-draft', JSON.stringify(engine.formModel)); };
const restore = () => { const text = sessionStorage.getItem('guide-task-draft'); if (text) Object.assign(engine.formModel, JSON.parse(text)); };
const begin = () => {
  engine.openCreate();
  Object.assign(engine.formModel, { Name: '', Id: undefined });
  restore();
};
const nextPage = async () => {
  const result = await load({ q: engine.keyword.value, State: pageState.value });
  if (!result) return;
  engine.list.value.splice(0, engine.list.value.length, ...result.data);
  engine.total.value = result.page.totalCount;
};
onMounted(async () => {
  await engine.init();
  pageState.value = String(engine.searchModel.State ?? '');
  if (localStorage.getItem('guide-recommendation') === '2') injectRule.value = true;
  await nextPage();
});
watch(canWrite, async value => {
  await engine.reload();
  pageState.value = String(engine.searchModel.State ?? '');
  await nextPage();
});
const mainStyle = computed(() => ({ minHeight: '680px', height: 'calc(100vh - 32px)' }));
onBeforeUnmount(() => { previous(); });
</script>

<template>
  <main class="guide-list-page" :style="mainStyle">
    <section aria-label="演练控制">
      <button class="gallery-density" aria-label="列表密度" @click="densityValue = densityValue === 'compact' ? 'medium' : 'compact'">{{ densityValue }}</button>
      <label><input v-model="canWrite" type="checkbox" role="switch"> 允许写入</label>
      <button @click="begin">demo-add</button>
      <button @click="injectRule = true">模拟接口故障</button>
      <a href="/inspect">查看记录详情</a>
    </section>
    <CubeTable :context="engine" :metrics="metrics" :grid="{ rowActions: false }" :show-add="canWrite">
      <template #search><div>筛选</div></template>
      <template #metrics-extra>
        <div class="ctm-list-caption">{{ visible.map(field => field.displayName || field.name).join(' · ') }}</div>
        <div class="ctm-list-note" role="status" v-if="engine.listFailed?.value">{{ engine.error.value }} · 上次成功统计：{{ current?.total ?? '—' }}（保留旧值）；统计暂不可用。</div>
        <div class="ctm-list-note" role="status" v-else>{{ current ? `统计口径：一页之内的已完成项不计入待处理。截至 ${current.at}` : '统计尚未返回' }}</div>
      </template>
      <template #col-Name="{ row, column, value }"><span :title="String(value)">{{ row.Name }}</span></template>
      <template #row-actions-extra="{ row }">
        <button v-if="canWrite" @click="engine.openEdit(row)">复核</button>
      </template>
      <template #form-footer="{ ctx }">
        <button @click="saveDraft">暂存本页输入</button>
        <button @click="save">保存任务</button>
      </template>
    </CubeTable>
  </main>
</template>

<style scoped>
.guide-list-page { height: 680px; }
.ctm-context { padding: 4px 12px; }
.ctm-list-caption { font-size: 13px; color: var(--el-text-color-regular); }
.ctm-list-note { font-size: 12px; color: var(--el-text-color-secondary); }
</style>
