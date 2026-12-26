<script setup lang="ts">
/**
 * CubeTable 新增/编辑/查看弹层（内置默认实现）
 *
 * 与命令式 `openListFormDialog` 的区别：**声明式**，弹层就在 `CubeTable` 组件树内，
 * 直接消费 `ctx.dialogVisible / ctx.formModel / ctx.submitForm`，
 * 不再需要 `Teleport` + 手工取数那套补偿（`docs/architecture/cube-engine.md` §8.3）。
 *
 * 打开方式跟随全局表单设置（`useFormSurface`）：默认右侧抽屉、保留列表上下文；
 * 设置中心切到居中弹窗时复用同一份表单主体、校验、保存、取消与草稿处理。
 * 表单体复用 `FormContent.vue`（字段 → 控件的唯一分发点），本组件只管容器与动作。
 */
import { computed, onBeforeUnmount, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElDialog, ElDrawer } from 'element-plus';
import { useMenuStore } from '../../stores/menu';
import { renderMenuTitle } from '../../utils/menuHelpers';
import FormContent from '../../views/components/FormContent.vue';
import FormSurfaceShell from '../../views/components/FormSurfaceShell.vue';
import FormSurfaceFooter from '../../views/components/FormSurfaceFooter.vue';
import { useFormSurface } from '../../composables/useFormSurface';
import { isRequiredField } from '../../utils/fieldControl';
import { registerAiFillTarget } from '../ai/aiFormBridge';
import { confirmDiscardUnsaved } from '../../utils/formLeave';
import { resolveKey } from '../../utils/url';
import { dialogShapeFor } from './cubeTable.logic';
import { readDraft, removeSavedDraft, removeDraft, writeDraft, type FormDraft } from '../../utils/formDraft';
import type { CubeEngineContext } from '../../engine/types';

const props = defineProps<{ ctx: CubeEngineContext; draftScope?: string }>();
const emit = defineEmits<{ discarded: []; approvedSaved: [] }>();
const { formSurface } = useFormSurface();

/** FormContent 暴露的校验入口 */
const formRef = ref<{ validate?: () => boolean } | null>(null);
// 保存请求未返回时关闭弹窗不会清草稿；只有点击取消才丢弃当前草稿。

const saving = ref(false);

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
const { locale } = useI18n();

/** 设计稿标题是「新增用户」这类动作 + 当前菜单名，菜单名来自服务端而不是前端字段词表 */
const surfaceTitle = computed(() => {
  const base = dialogTitle.value;
  let entity = '';
  try {
    const menu = useMenuStore().activeMenu;
    entity = menu ? renderMenuTitle(menu) : '';
  } catch {
    entity = '';
  }
  if (!entity || base.includes(entity)) return base;
  return String(locale.value).toLowerCase().startsWith('zh') ? `${base}${entity}` : `${base} ${entity}`;
});

const surfaceSubtitle = computed(() => {
  try {
    return useMenuStore().activeMenu?.remark ?? '';
  } catch {
    return '';
  }
});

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

/** 有必填字段时才展示底部必填图例 */
const hasRequired = computed(() =>
  props.ctx.formFields.value.some((field) => isRequiredField(field, props.ctx.formModel)),
);

/** 骨架行数：字段多时不必等量渲染，8 行足够表示「在加载」 */
const skeletonRows = computed(() => Math.min(props.ctx.formFields.value.length || 4, 8));

/** 当前全局表单打开方式：drawer=右侧抽屉 / modal=居中弹窗 */
const surface = computed(() => formSurface.value);

/**
 * 外层容器 props 按打开方式收敛，表单主体与底部操作条共用同一份。
 * 抽屉宽度 680px（三列时 920px）；弹窗沿用字段数分档宽度，手机端由全局样式占满视口。
 */
const containerProps = computed(() =>
  surface.value === 'drawer'
    ? {
        size: shape.value.columns >= 3 ? 'min(920px, 100vw)' : 'min(680px, 100vw)',
        direction: 'rtl' as const,
        withHeader: false,
        showClose: false,
      }
    : {
        width: shape.value.width,
        alignCenter: true,
        showClose: false,
      },
);

async function beforeClose(done: () => void): Promise<void> {
  if (submitting.value || saving.value || readonly.value) {
    done();
    return;
  }
  if (await confirmDiscardUnsaved()) done();
}

/** 页头关闭按钮：与点遮罩 / ESC 走同一套未保存确认 */
async function requestClose(): Promise<void> {
  if (submitting.value || saving.value || readonly.value) {
    dialogVisible.value = false;
    return;
  }
  if (await confirmDiscardUnsaved()) dialogVisible.value = false;
}

async function onCancel(): Promise<void> {
  if (submitting.value || saving.value) return;
  if (!readonly.value) {
    if (!(await confirmDiscardUnsaved())) return;
    const scope = props.draftScope;
    if (scope) removeDraft(sessionStorage, scope);
    emit('discarded');
  }
  props.ctx.closeDialog();
}

function onModelInput(value: Record<string, unknown>): void {
  // FormContent 聚合 emit 整个对象，回写同一个响应式模型（口径同 openListFormDialog）
  Object.assign(props.ctx.formModel, value);
}
</script>

<template>
  <!-- 抽屉与弹窗共用同一份 FormSurfaceShell / FormContent / FormSurfaceFooter -->
  <component
    :is="surface === 'drawer' ? ElDrawer : ElDialog"
    v-model="dialogVisible"
    v-bind="containerProps"
    :title="surfaceTitle"
    :before-close="beforeClose"
    :close-on-click-modal="false"
    append-to-body
    :class="['ctfd', 'cube-form-surface', `cube-form-surface--${surface}`]"
  >
    <FormSurfaceShell :title="surfaceTitle" :subtitle="surfaceSubtitle || undefined" @close="requestClose">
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
        description-mode="help"
        embedded
        @update:model-value="onModelInput"
      />
      <template #footer>
        <FormSurfaceFooter
          :loading="Boolean(submitting || saving)"
          :readonly="readonly"
          :show-required-hint="hasRequired"
          @submit="submit"
          @cancel="onCancel"
        >
          <template #extra>
            <slot name="form-footer" :ctx="ctx" />
          </template>
        </FormSurfaceFooter>
      </template>
    </FormSurfaceShell>
  </component>
</template>
