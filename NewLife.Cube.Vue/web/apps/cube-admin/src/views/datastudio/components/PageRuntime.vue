<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import {
  errorMessage,
  fetchPageDefinition,
  runQuery,
  type DataStudioPageDefinition,
  type DataStudioQueryResult,
} from '../api';
import {
  buildQueryParams,
  collectQueryParams,
  findQuery,
  isBooleanParam,
  isDateParam,
  normalizeWidgets,
} from '../datastudio.logic';
import HtmlSandbox from './HtmlSandbox.vue';
import QueryWidget from './QueryWidget.vue';

defineOptions({ name: 'PageRuntime' });

const props = defineProps<{ pageCode: string }>();
const definition = ref<DataStudioPageDefinition | null>(null);
const loading = ref(false);
const refreshing = ref(false);
const error = ref('');
const results = reactive<Record<string, DataStudioQueryResult | undefined>>({});
const queryErrors = reactive<Record<string, string>>({});
const queryLoading = reactive<Record<string, boolean>>({});
const paramModel = reactive<Record<string, any>>({});

const isCustom = computed(() => (definition.value?.kind || '').toLowerCase() === 'custom');
const widgets = computed(() => (definition.value ? normalizeWidgets(definition.value) : []));
const paramDefs = computed(() => (definition.value ? collectQueryParams(definition.value) : []));
const kindLabel = computed(() => (definition.value?.kind === 'dashboard' ? '看板页' : '查询页'));

function resetState(): void {
  for (const key of Object.keys(results)) delete results[key];
  for (const key of Object.keys(queryErrors)) delete queryErrors[key];
  for (const key of Object.keys(queryLoading)) delete queryLoading[key];
  for (const key of Object.keys(paramModel)) delete paramModel[key];
}

function initParams(): void {
  for (const param of paramDefs.value) {
    if (param.default !== undefined && param.default !== null) paramModel[param.name] = param.default;
    else if (typeof paramModel[param.name] === 'undefined') paramModel[param.name] = '';
  }
}

async function refresh(): Promise<void> {
  const current = definition.value;
  if (!current || isCustom.value) return;
  refreshing.value = true;
  const names = [...new Set(widgets.value.map((item) => item.query))];
  await Promise.all(
    names.map(async (name) => {
      const query = findQuery(current, name);
      if (!query) {
        queryErrors[name] = '页面布局引用了不存在的查询';
        return;
      }
      queryLoading[name] = true;
      try {
        results[name] = await runQuery(current.code, name, { params: buildQueryParams(query, paramModel) });
        queryErrors[name] = '';
      } catch (err) {
        queryErrors[name] = errorMessage(err);
      } finally {
        queryLoading[name] = false;
      }
    }),
  );
  refreshing.value = false;
}

async function load(): Promise<void> {
  loading.value = true;
  error.value = '';
  definition.value = null;
  resetState();
  try {
    definition.value = await fetchPageDefinition(props.pageCode);
    initParams();
    loading.value = false;
    if (!isCustom.value) await refresh();
  } catch (err) {
    error.value = errorMessage(err);
    loading.value = false;
  }
}

onMounted(() => void load());
watch(() => props.pageCode, () => void load());
</script>

<template>
  <HtmlSandbox v-if="isCustom" :page-code="props.pageCode" />
  <div v-else class="ds-runtime">
    <header class="ds-runtime-header">
      <div class="ds-runtime-title">
        <h2>{{ definition?.displayName || props.pageCode }}</h2>
        <span class="ds-runtime-sub">{{ kindLabel }} · {{ widgets.length }} 个展示块</span>
      </div>
      <el-button type="primary" :loading="refreshing" :disabled="loading || !definition" @click="refresh">刷新数据</el-button>
    </header>
    <el-alert v-if="error" :title="error" type="error" :closable="false" show-icon />
    <div v-else-if="loading" class="ds-runtime-loading">正在加载页面定义…</div>
    <template v-else-if="definition">
      <el-card v-if="paramDefs.length" class="ds-params" shadow="never">
        <el-form :inline="true" @submit.prevent>
          <el-form-item v-for="param in paramDefs" :key="param.name" :label="param.label || param.name">
            <el-select
              v-if="isBooleanParam(param)"
              v-model="paramModel[param.name]"
              clearable
              placeholder="全部"
              style="width: 140px"
            >
              <el-option label="是" :value="true" />
              <el-option label="否" :value="false" />
            </el-select>
            <el-date-picker
              v-else-if="isDateParam(param)"
              v-model="paramModel[param.name]"
              type="datetime"
              value-format="YYYY-MM-DD HH:mm:ss"
              placeholder="选择时间"
              clearable
            />
            <el-input
              v-else
              v-model="paramModel[param.name]"
              clearable
              :placeholder="param.required ? '必填' : '全部'"
              style="width: 200px"
              @keyup.enter="refresh"
            />
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="refreshing" @click="refresh">查询</el-button>
          </el-form-item>
        </el-form>
      </el-card>
      <el-empty v-if="widgets.length === 0" description="页面尚未配置查询或展示块" />
      <div v-else class="ds-widget-grid">
        <QueryWidget
          v-for="(widget, index) in widgets"
          :key="`${widget.query}-${index}`"
          :widget="widget"
          :definition="definition"
          :result="results[widget.query]"
          :error="queryErrors[widget.query]"
          :loading="queryLoading[widget.query] || false"
        />
      </div>
    </template>
  </div>
</template>

<style scoped>
.ds-runtime {
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.ds-runtime-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}
.ds-runtime-title {
  display: flex;
  align-items: baseline;
  gap: 10px;
  flex-wrap: wrap;
}
.ds-runtime-title h2 {
  margin: 0;
  font-size: 18px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}
.ds-runtime-sub {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.ds-runtime-loading {
  padding: 40px;
  text-align: center;
  color: var(--el-text-color-secondary);
}
.ds-widget-grid {
  display: grid;
  grid-template-columns: repeat(24, minmax(0, 1fr));
  gap: 12px;
}
@media (max-width: 960px) {
  .ds-widget-grid {
    grid-template-columns: 1fr;
  }
}
</style>
