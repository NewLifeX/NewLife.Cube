<script setup lang="ts">
import { computed, nextTick, reactive, ref, watch } from 'vue';
import type { FormInstance, FormRules } from 'element-plus';
import type { DataStudioPage } from '../api';
import {
  PAGE_KIND_OPTIONS,
  buildPagePayload,
  createPageFormState,
  pageCodeError,
  pageDescriptionError,
  pageDisplayNameError,
  pageLayoutError,
  pageNameError,
  pageRouteError,
  pageToForm,
  validatePageForm,
  type PageFormState,
} from '../queries/queries.logic';

defineOptions({ name: 'QueryPageDialog' });

const props = defineProps<{
  modelValue: boolean;
  page?: DataStudioPage | null;
  submitting?: boolean;
  error?: string;
}>();

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  submit: [payload: Record<string, unknown>];
}>();

const formRef = ref<FormInstance>();
const form = reactive<PageFormState>(createPageFormState());
const localError = ref('');

const isEdit = computed(() => props.page?.id !== undefined && props.page?.id !== null);
const title = computed(() => (isEdit.value ? '编辑页面' : '新建页面'));
const subtitle = computed(() =>
  isEdit.value
    ? '修改页面的编码、类型、路由、布局与启用状态，保存后页面菜单同步更新。'
    : '先选择页面类型。页面创建后默认启用，再为它添加查询或 HTML 草稿。',
);
const kindHint = computed(() => PAGE_KIND_OPTIONS.find((option) => option.value === form.kind)?.description ?? '');
const errorText = computed(() => localError.value || props.error || '');

const rules: FormRules = {
  code: [
    {
      validator: (_rule, value, callback) => {
        const message = pageCodeError(typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  name: [
    {
      validator: (_rule, value, callback) => {
        const message = pageNameError(typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  displayName: [
    {
      validator: (_rule, value, callback) => {
        const message = pageDisplayNameError(typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  route: [
    {
      validator: (_rule, value, callback) => {
        const message = pageRouteError(typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  layout: [
    {
      validator: (_rule, value, callback) => {
        const message = pageLayoutError(form.kind, typeof value === 'string' ? value : '');
        if (message) callback(new Error(message));
        else callback();
      },
      trigger: 'blur',
    },
  ],
  description: [
    {
      validator: (_rule, value, callback) => {
        const message = pageDescriptionError(typeof value === 'string' ? value : '');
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
    Object.assign(form, pageToForm(props.page ?? null));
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

async function save(): Promise<void> {
  if (props.submitting) return;
  localError.value = '';
  try {
    await formRef.value?.validate();
  } catch {
    return;
  }
  const validation = validatePageForm(form);
  if (!validation.valid) {
    localError.value = Object.values(validation.errors)[0] ?? '请检查表单内容';
    return;
  }
  emit('submit', buildPagePayload(form));
}
</script>

<template>
  <el-dialog
    :model-value="props.modelValue"
    class="query-dialog"
    width="min(680px, 94vw)"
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

    <el-form ref="formRef" :model="form" :rules="rules" label-position="top" @submit.prevent="save">
      <div class="ds-form-grid">
        <el-form-item label="页面编码" prop="code">
          <el-input v-model="form.code" maxlength="50" placeholder="例如 order-archive" autocomplete="off" />
          <div class="ds-muted query-form-hint">字母开头，可含数字、下划线与连字符，全局唯一。</div>
        </el-form-item>
        <el-form-item label="页面名称" prop="name">
          <el-input v-model="form.name" maxlength="100" placeholder="例如 订单归档查询" autocomplete="off" />
        </el-form-item>
        <el-form-item label="显示名" prop="displayName">
          <el-input v-model="form.displayName" maxlength="100" placeholder="留空时使用页面名称" autocomplete="off" />
        </el-form-item>
        <el-form-item label="页面类型" prop="kind">
          <el-radio-group v-model="form.kind">
            <el-radio-button v-for="option in PAGE_KIND_OPTIONS" :key="option.value" :value="option.value">
              {{ option.label }}
            </el-radio-button>
          </el-radio-group>
          <div class="ds-muted query-form-hint">{{ kindHint }}</div>
        </el-form-item>
        <el-form-item class="ds-span-2" label="路由" prop="route">
          <el-input v-model="form.route" maxlength="200" placeholder="/DataStudio/Page/{code}" autocomplete="off" />
          <div class="ds-muted query-form-hint">可空；留空时访问路由为 /DataStudio/Page/{code}。</div>
        </el-form-item>
        <el-form-item v-if="form.kind === 'dashboard'" class="ds-span-2" label="布局 JSON（可选）" prop="layout">
          <el-input
            v-model="form.layout"
            type="textarea"
            :rows="4"
            placeholder='例如 {"widgets":[{"query":"orders","type":"table","title":"订单明细"}]}'
          />
          <div class="ds-muted query-form-hint">仅数据看板使用；留空时每个查询自动生成一张表格卡片。必须为 JSON 对象。</div>
        </el-form-item>
        <el-form-item label="排序" prop="sort">
          <el-input-number v-model="form.sort" :min="0" :step="1" controls-position="right" class="query-number" />
        </el-form-item>
        <el-form-item label="启用" prop="enable">
          <el-switch v-model="form.enable" />
          <span class="ds-muted query-form-hint query-inline-hint">创建后立即启用并可被菜单访问</span>
        </el-form-item>
        <el-form-item class="ds-span-2" label="说明（可选）" prop="description">
          <el-input
            v-model="form.description"
            type="textarea"
            :rows="2"
            maxlength="500"
            show-word-limit
            placeholder="这个页面面向谁、用来做什么"
          />
        </el-form-item>
      </div>

      <div class="query-dialog-note">
        新页面不会自动生成查询或发布内容：标准页 / 看板创建后请添加查询，自定义 HTML 创建后请创建草稿版本并走审批发布流程。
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
        {{ isEdit ? '保存修改' : '创建页面' }}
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

.query-form-hint {
  width: 100%;
  margin-top: 4px;
  line-height: 1.5;
}

.query-inline-hint {
  width: auto;
  margin: 0 0 0 8px;
}

.query-number {
  width: 100%;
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
