<script setup lang="ts">
/**
 * CubeTable 新增/编辑/查看弹窗（内置默认实现）
 *
 * 与命令式 `openListFormDialog` 的区别：**声明式**，弹窗就在 `CubeTable` 组件树内，
 * 直接消费 `ctx.dialogVisible / ctx.formModel / ctx.submitForm`，
 * 不再需要 `Teleport` + 手工取数那套补偿（`docs/architecture/cube-engine.md` §8.3）。
 *
 * 表单体复用 `FormContent.vue`（字段 → 控件的唯一分发点），本组件只管容器与动作。
 */
import { computed, onBeforeUnmount, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import FormContent from '../../views/components/FormContent.vue';
import { registerAiFillTarget } from '../ai/aiFormBridge';
import { confirmDiscardUnsaved } from '../../utils/formLeave';
import { resolveKey } from '../../utils/url';
import { dialogShapeFor } from './cubeTable.logic';
import { readDraft, removeSavedDraft, removeDraft, writeDraft, type FormDraft } from '../../utils/formDraft';
import type { CubeEngineContext } from '../../engine/types';

const props = defineProps<{ ctx: CubeEngineContext; draftScope?: string }>();
const emit = defineEmits<{ discarded: []; approvedSaved: [] }>();
const { t } = useI18n();

/** FormContent 暴露的校验入口 */
const formRef = ref<{ validate?: () => boolean } | null>(null);
    // 保存请求未返回时关闭弹窗不会清草稿；只有点击取消才丢弃当前草稿。

async function submit(): Promise<void> {
  if (formRef.value?.validate && !formRef.value.validate()) return;
  const scope = props.draftScope;
  let attempted: FormDraft | undefined;
  try {
    if (scope) {
      const current = readDraft(sessionStorage, scope);
      const submitted = writeDraft(sessionStorage, scope, { ...props.ctx.formModel });
      attempted = current?.revision === submitted.revision && Object.keys(current.values).length === Object.keys(submitted.values).length ? current : submitted;
    }
  } catch { /* 会话存储不可用时仍允许用户正常提交表单 */ }
  let succeeded = false;
  saving.value = true;
  try { succeeded = await props.ctx.submitForm(); } catch { /* 引擎向上抛错时仍保留当前输入。 */ }
  saving.value = false;
  if (succeeded) {
    if (scope && attempted && readDraft(sessionStorage, scope)?.revision === attempted.revision) removeSavedDraft(sessionStorage, scope, attempted.revision);
    if (scope) emit('approvedSaved');
  }
}

/**
 * 直接取引擎上下文里的 Ref 来绑（`docs/architecture/cube-engine.md` §8.7 的意图）。
 * 模板里写 `v-model="ctx.dialogVisible.value"` 会被 `vue/no-mutating-props` 拦下 ——
 * 它确实是在改 prop 对象上的属性；这里换成局部 Ref，写入照样落到引擎，依赖方向也更干净。
 * 不用 `toRefs(props.ctx)`：上下文是普通对象而不是 reactive，toRefs 会告警。
 */
const dialogVisible = props.ctx.dialogVisible;
const dialogTitle = props.ctx.dialogTitle;
const formLoading = props.ctx.formLoading;
const formFields = props.ctx.formFields;
const submitting = props.ctx.submitting;

const readonly = computed(() => props.ctx.formMode.value === 'view');

/** AI 填表：弹窗打开且可写时注册目标，关闭/卸载时注销，fill_form 只作用于当前弹窗表单 */
let unregisterFill: (() => void) | null = null;
watch(
  [dialogVisible, () => props.ctx.formMode.value],
  ([open, mode]) => {
    const writable = open && mode !== 'view';
    if (writable && !unregisterFill) {
      unregisterFill = registerAiFillTarget((values) => {
        // AI 按元数据字段名（PascalCase）返回，写入模型实际存在的键，避免大小写双键
        const model = props.ctx.formModel;
        for (const [key, value] of Object.entries(values)) model[resolveKey(model, key)] = value;
      });
    } else if (!writable && unregisterFill) {
      unregisterFill();
      unregisterFill = null;
    }
  },
  { immediate: true },
);
onBeforeUnmount(() => {
  unregisterFill?.();
  unregisterFill = null;
});

/** 页面预设的表单布局；未配置时按字段数自适应 */
const formPreset = computed(() => props.ctx.preset?.value?.form);
const shape = computed(() => {
  const base = dialogShapeFor(props.ctx.formFields.value.length);
  const columns = formPreset.value?.columns;
  return columns ? { ...base, columns } : base;
});
/** 骨架行数：字段多时不必等量渲染，8 行足够表示「在加载」 */
const skeletonRows = computed(() => Math.min(props.ctx.formFields.value.length || 4, 8));

const saving = ref(false);

async function beforeClose(done: () => void): Promise<void> {
  if (submitting.value || readonly.value) {
    done();
    return;
  }
  if (await confirmDiscardUnsaved()) done();
}

async function onCancel(): Promise<void> {
  if (submitting.value || saving.value || readonly.value) return;
  if (!(await confirmDiscardUnsaved())) return;
  const scope = props.draftScope;
  if (scope) removeDraft(sessionStorage, scope);
  emit('discarded');
  props.ctx.closeDialog();
}

function onModelInput(value: Record<string, unknown>): void {
  // FormContent 聚合 emit 整个对象，回写同一个响应式模型（口径同 openListFormDialog）
  Object.assign(props.ctx.formModel, value);
}
</script>

<template>
  <el-dialog
    v-model="dialogVisible"
    :title="dialogTitle"
    :width="shape.width"
    :close-on-click-modal="false"
    :before-close="beforeClose"
    append-to-body
    class="ctfd"
  >
    <!-- 详情回源中：此时渲染表单会让用户先敲进默认值、再被回包覆盖（静默丢数据） -->
    <el-skeleton v-if="formLoading" :rows="skeletonRows" animated />
    <FormContent
      v-else
      ref="formRef"
      :fields="formFields"
      :model-value="ctx.formModel"
      :api-prefix="ctx.apiPrefix.value"
      :columns="shape.columns"
      :group-by="formPreset?.groupBy ?? 'auto'"
      :disabled="readonly"
      @update:model-value="onModelInput"
    />

    <template #footer>
      <slot name="form-footer" :ctx="ctx" />
      <el-button @click="onCancel">{{ t('button.cancel') }}</el-button>
      <el-button v-if="readonly" type="primary" @click="ctx.closeDialog()">{{ t('button.close') }}</el-button>
      <el-button
        v-else
        type="primary"
        :loading="submitting"
        :disabled="formLoading"
        @click="submit"
      >
        {{ t('button.save') }}
      </el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.ctfd :deep(.el-dialog__body) {
  padding-top: 8px;
}
</style>
