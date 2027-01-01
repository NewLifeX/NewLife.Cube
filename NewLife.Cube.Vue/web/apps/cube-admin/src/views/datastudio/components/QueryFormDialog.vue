<script setup lang="ts">
import { computed, nextTick, reactive, ref, watch } from 'vue';
import type { FormInstance, FormRules } from 'element-plus';
import type { DataStudioPage, StudioDatabase, StudioQuery, StudioTable } from '../api';
import {
  buildDatabaseOptions,
  buildQueryPayload,
  buildTableOptions,
  createQueryFormState,
  pageTitle,
  queryFieldsError,
  queryNameError,
  queryParametersError,
  queryToForm,
  toFiniteNumber,
  validateQueryForm,
  type QueryFormState,
} from '../queries/queries.logic';

defineOptions({ name: 'QueryFormDialog' });

const props = defineProps<{
  modelValue: boolean;
  query?: StudioQuery | null;
  page?: DataStudioPage | null;
  databases?: StudioDatabase[];
  tables?: StudioTable[];
  optionsLoading?: boolean;
  optionsError?: string;
  submitting?: boolean;
  error?: string;
}>();

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  submit: [payload: Record<string, unknown>];
  'retry-options': [];
}>();

const formRef = ref<FormInstance>();
const form = reactive<QueryFormState>(createQueryFormState());
const localError = ref('');

const isEdit = computed(() => props.query?.id !== undefined && props.query?.id !== null);
const title = computed(() => (isEdit.value ? '编辑查询' : '新建查询'));
const pageLabel = computed(() => pageTitle(props.page ?? null));
const subtitle = computed(() =>
  isEdit.value
    ? '修改查询定义；停用草稿不会自动启用，启用前由服务端重新校验只读 SQL、参数与字段白名单。'
    : `查询将归属于页面「${pageLabel.value}」；新查询默认停用，复核 SQL 后再启用。`,
);
const databaseOptions = computed(() => buildDatabaseOptions(props.databases ?? []));
const tableOptions = computed(() => buildTableOptions(props.tables ?? [], form.databaseId));
const errorText = computed(() => localError.value || props.error || '');

const rules: FormRules = {
  name: [
    {
      validator: (_rule, value, callback) => {
        const message = queryNameError(typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  databaseId: [
    {
      validator: (_rule, value, callback) => {
        const message = toFiniteNumber(value) > 0 ? '' : '请选择所属数据连接';
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'change',
    },
  ],
  sql: [
    {
      validator: (_rule, value, callback) => {
        const text = typeof value === 'string' ? value : '';
        const message = form.enable && !text.trim() ? '启用查询前请先填写 SQL 模板' : '';
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  parameters: [
    {
      validator: (_rule, value, callback) => {
        const message = queryParametersError(typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  fields: [
    {
      validator: (_rule, value, callback) => {
        const message = queryFieldsError(typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
};

watch(
  () => props.modelValue,
  (open) => {
    if (!open) return;
    Object.assign(form, queryToForm(props.query ?? null, props.page?.id ?? 0));
    localError.value = '';
    nextTick(() => formRef.value?.clearValidate());
  },
  { immediate: true },
);

function close(): void {
  if (props.submitting) return;
  emit('update:modelValue', false);
}

function onVisibleChange(value: boolean): void {
  if (!value) close();
}

function onDatabaseChange(): void {
  const available = buildTableOptions(props.tables ?? [], form.databaseId);
  if (form.tableId !== 0 && !available.some((option) => option.id === form.tableId)) {
    form.tableId = 0;
  }
}

function onEnableChange(): void {
  const instance = formRef.value;
  if (!instance) return;
  void instance.validateField('sql').catch(() => undefined);
}

async function save(): Promise<void> {
  if (props.submitting) return;
  localError.value = '';
  try {
    await formRef.value?.validate();
  } catch {
    return;
  }
  const validation = validateQueryForm(form);
  if (!validation.valid) {
    localError.value = Object.values(validation.errors)[0] ?? '请检查表单内容';
    return;
  }
  emit('submit', buildQueryPayload(form));
}
</script>

<template>
  <el-dialog
    :model-value="props.modelValue"
    class="query-dialog"
    width="min(760px, 94vw)"
    append-to-body
    :close-on-click-modal="false"
    :close-on-press-escape="!props.submitting"
    :show-close="!props.submitting"
    @update:model-value="onVisibleChange"
  >
    <template #header>
      <div class="query-dialog-header">
        <div class="query-dialog-title">{{ title }}</div>
        <div class="ds-muted query-dialog-sub">{{ subtitle }}</div>
      </div>
    </template>

    <div class="query-form-context">
      <span class="ds-muted">所属页面</span>
      <span class="ds-pill ds-pill-primary">{{ pageLabel }}</span>
      <span v-if="props.query?.name" class="ds-muted">当前查询编码 <code>{{ props.query.name }}</code></span>
    </div>

    <div v-if="props.optionsError" class="query-dialog-options-error">
      <el-alert
        type="error"
        :closable="false"
        show-icon
        :title="`数据连接或数据表加载失败：${props.optionsError}`"
      />
      <el-button size="small" :loading="props.optionsLoading" @click="emit('retry-options')">重试加载选项</el-button>
    </div>

    <el-form ref="formRef" :model="form" :rules="rules" label-position="top" @submit.prevent="save">
      <div class="ds-form-grid">
        <el-form-item label="查询编码" prop="name">
          <el-input v-model="form.name" maxlength="100" placeholder="例如 order_detail" autocomplete="off" />
          <div class="ds-muted query-form-hint">字母、下划线或 # 开头，可含数字、下划线、$ 与 #；页面内唯一。</div>
        </el-form-item>
        <el-form-item label="显示名" prop="displayName">
          <el-input v-model="form.displayName" maxlength="100" placeholder="例如 订单明细列表" autocomplete="off" />
        </el-form-item>
        <el-form-item label="所属连接" prop="databaseId">
          <el-select
            v-model="form.databaseId"
            class="query-select"
            filterable
            placeholder="选择数据连接"
            :loading="props.optionsLoading"
            @change="onDatabaseChange"
          >
            <el-option v-for="option in databaseOptions" :key="option.id" :label="option.label" :value="option.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="数据表（可选）" prop="tableId">
          <el-select
            v-model="form.tableId"
            class="query-select"
            filterable
            :disabled="!form.databaseId"
            placeholder="先选择数据连接"
          >
            <el-option label="不指定数据表" :value="0" />
            <el-option v-for="option in tableOptions" :key="option.id" :label="option.label" :value="option.id" />
          </el-select>
        </el-form-item>
        <el-form-item class="ds-span-2" label="SQL 模板" prop="sql">
          <el-input
            v-model="form.sql"
            class="query-sql-input"
            type="textarea"
            :rows="8"
            placeholder="SELECT ... FROM ... WHERE Status = @Status"
          />
          <div class="ds-muted query-form-hint">
            只允许单条只读 SELECT；SQL 中的 @name 参数必须在参数定义里声明，保存时由服务端校验。
          </div>
        </el-form-item>
        <el-form-item label="参数定义 JSON（可选）" prop="parameters">
          <el-input
            v-model="form.parameters"
            type="textarea"
            :rows="4"
            placeholder='[{"name":"Status","label":"订单状态","type":"String","required":false}]'
          />
          <div class="ds-muted query-form-hint">JSON 数组；支持 name、label、type、required、default、description。</div>
        </el-form-item>
        <el-form-item label="结果字段白名单 JSON（可选）" prop="fields">
          <el-input
            v-model="form.fields"
            type="textarea"
            :rows="4"
            placeholder='[{"name":"OrderNo","label":"订单号","type":"String"}]'
          />
          <div class="ds-muted query-form-hint">JSON 数组，元素为字段名或字段对象；留空时返回 SQL 实际列。</div>
        </el-form-item>
        <el-form-item label="超时（秒）" prop="timeout">
          <el-input-number v-model="form.timeout" :min="0" :step="1" controls-position="right" class="query-number" />
        </el-form-item>
        <el-form-item label="最大行数" prop="maxRows">
          <el-input-number v-model="form.maxRows" :min="0" :step="1" controls-position="right" class="query-number" />
        </el-form-item>
        <el-form-item label="缓存秒数" prop="cacheSeconds">
          <el-input-number
            v-model="form.cacheSeconds"
            :min="0"
            :step="1"
            controls-position="right"
            class="query-number"
          />
        </el-form-item>
        <el-form-item label="排序" prop="sort">
          <el-input-number v-model="form.sort" :min="0" :step="1" controls-position="right" class="query-number" />
        </el-form-item>
        <el-form-item class="ds-span-2" label="启用" prop="enable">
          <el-switch v-model="form.enable" @change="onEnableChange" />
          <span class="ds-muted query-form-hint query-inline-hint">
            新查询默认停用；启用前请确认只读 SQL、参数与字段白名单已复核。
          </span>
        </el-form-item>
        <el-form-item class="ds-span-2" label="说明（可选）" prop="description">
          <el-input
            v-model="form.description"
            type="textarea"
            :rows="2"
            maxlength="500"
            show-word-limit
            placeholder="说明查询用途、口径与注意事项"
          />
        </el-form-item>
      </div>

      <div class="query-dialog-note">
        超时 / 最大行数填 0 使用服务端默认值；缓存秒数填 0 表示不缓存。停用草稿不会被页面调用，也不会自动启用。
      </div>

      <el-alert
        v-if="errorText"
        class="query-dialog-error"
        type="error"
        :closable="false"
        show-icon
        :title="errorText"
      />
    </el-form>

    <template #footer>
      <el-button :disabled="props.submitting" @click="close">取消</el-button>
      <el-button type="primary" :loading="props.submitting" @click="save">
        {{ isEdit ? '保存修改' : '创建查询' }}
      </el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.query-dialog-header {
  display: flex;
  flex-direction: column;
  gap: 4px;
  padding-right: 24px;
}

.query-dialog-title {
  font-size: 16px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-dialog-sub {
  line-height: 1.6;
}

.query-form-context {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  margin-bottom: 10px;
  font-size: 12px;
}

.query-form-context code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  color: var(--el-text-color-regular);
}

.query-dialog-options-error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 8px;
  margin-bottom: 10px;
}

.query-form-hint {
  width: 100%;
  margin-top: 4px;
  line-height: 1.5;
}

.query-inline-hint {
  width: auto;
  margin: 0 0 0 8px;
}

.query-select,
.query-number {
  width: 100%;
}

.query-sql-input :deep(.el-textarea__inner) {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  line-height: 1.7;
}

.query-dialog-note {
  padding: 8px 10px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-lighter);
  border-radius: 8px;
}

.query-dialog-error {
  margin-top: 12px;
}
</style>
