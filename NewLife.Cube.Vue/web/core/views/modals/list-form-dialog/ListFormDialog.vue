<script setup lang="ts">
/**
 * 列表页表单弹层内容组件（右侧抽屉 / 居中弹窗共用）
 *
 * 封装 FormContent 用于命令式弹窗：页头 + 滚动表单 + 粘性底部操作条都在这里，
 * 外层容器由 useModal 的 drawer / dialog 承载，两种打开方式共用同一份主体、
 * 校验、提交与取消行为。
 *
 * 支持 Section 覆盖机制：接受 routePath 参数，从全局 PageSectionRegistryKey
 * 获取 FormContent 等组件的覆盖注入，与 form.vue 行为一致（但弹窗通过 Teleport
 * 渲染到 body，不在列表页的组件树中，因此需要自行处理 provide）。
 */
import { inject, provide, defineAsyncComponent, computed, ref } from 'vue';
import type { Component } from 'vue';
import { useI18n } from 'vue-i18n';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';
import {
  FormContentKey,
  PageSectionRegistryKey,
  SectionKeyMap,
} from '@newlifex/cube-vue/core/composables/useSections';
import DefaultFormContent from '@newlifex/cube-vue/core/views/components/FormContent.vue';
import { isRequiredField } from '@newlifex/cube-vue/core/utils/fieldControl';
import type { FieldMeta } from '@newlifex/cube-vue/core/types/field';
import FormSurfaceShell from '../../components/FormSurfaceShell.vue';
import FormSurfaceFooter from '../../components/FormSurfaceFooter.vue';

export interface ListFormDialogData {
  fields: FieldMeta[];
  modelValue: Record<string, unknown>;
  apiPrefix?: string;
  /** add=新增 / edit=编辑 / view=查看（只读） */
  mode: 'add' | 'edit' | 'view';
  /** 路由路径，用于 Section 覆盖机制查找对应覆盖组件 */
  routePath?: string;
  /** 栅格列数，默认 2 */
  columns?: number;
  /** 详情加载中（edit / view 模式下由 openListFormDialog 拉详情时置 true） */
  loading?: boolean;
  /** 弹层标题（缺省按 mode 显示新增 / 编辑 / 查看） */
  title?: string;
  /** 保存请求进行中：按钮禁用并展示加载态 */
  submitting?: boolean;
}

const props = defineProps<ListFormDialogData>();

const emit = defineEmits<{
  'update:modelValue': [val: Record<string, unknown>];
  /** 请求关闭弹层（取消 / 查看模式的关闭） */
  cancelRequest: [];
  /** 表单校验通过后请求保存（由 openListFormDialog 接到 useModal 的确认） */
  submitRequest: [];
}>();

const { t, locale } = useI18n();

/** 查看模式下表单整体只读 */
const readonly = computed(() => props.mode === 'view');

/** 弹层右侧提示只说明本次动作，不再复述所属模块的简介。 */
const surfaceHint = computed(() => {
  if (props.mode === 'view') return t('formSurface.hintView');
  return t(props.mode === 'edit' ? 'formSurface.hintEdit' : 'formSurface.hintAdd');
});

const titleText = computed(() => {
  if (props.title) return props.title;
  const base =
    props.mode === 'add'
      ? t('engine.add')
      : props.mode === 'edit'
        ? t('engine.edit')
        : t('engine.view');
  let entity = '';
  try {
    const menu = useMenuStore().activeMenu;
    entity = menu ? renderMenuTitle(menu) : '';
  } catch {
    entity = '';
  }
  if (!entity || base.includes(entity)) return base;
  return String(locale.value).toLowerCase().startsWith('zh')
    ? `${base}${entity}`
    : `${base} ${entity}`;
});

/** 有必填字段时才展示底部必填图例 */
const hasRequired = computed(() =>
  props.fields.some((field) => isRequiredField(field, props.modelValue ?? {})),
);

/** FormContent 暴露的校验入口 */
const formRef = ref<{ validate?: () => boolean } | null>(null);

function handleCancel(): void {
  emit('cancelRequest');
}

function handleSubmit(): void {
  if (readonly.value || props.loading || props.submitting) return;
  if (formRef.value?.validate && !formRef.value.validate()) return;
  emit('submitRequest');
}

// ── Section 覆盖机制：与 form.vue 一致 ─────────────────────────
const registry = inject(
  PageSectionRegistryKey,
  {} as Record<string, Record<string, () => Promise<{ default: unknown }>>>,
);
if (props.routePath) {
  /** 将路由路径转为小写以匹配 Section 注册表键 */
  const normalizedPath = props.routePath.toLowerCase();
  const pageOverrides = registry[normalizedPath] ?? {};
  for (const [name, loader] of Object.entries(pageOverrides)) {
    const key = SectionKeyMap[name];
    if (key) {
      provide(key, defineAsyncComponent(loader as () => Promise<{ default: Component }>));
    }
  }
}

const FormContentComp = inject(FormContentKey, DefaultFormContent);
</script>

<template>
  <FormSurfaceShell :title="titleText" :subtitle="surfaceHint" @close="handleCancel">
    <!-- 详情加载中先出骨架，避免「先渲染空表单再回填」造成的闪烁与误输入 -->
    <el-skeleton v-if="loading" :rows="Math.min(fields.length || 4, 8)" animated />
    <component
      v-else
      :is="FormContentComp"
      ref="formRef"
      :fields="fields"
      :model-value="modelValue"
      :api-prefix="apiPrefix"
      :columns="columns"
      :disabled="readonly"
      :readonly="readonly"
      description-mode="help"
      embedded
      @update:model-value="emit('update:modelValue', $event)"
    />
    <template #footer>
      <FormSurfaceFooter
        :loading="Boolean(props.submitting || props.loading)"
        :readonly="readonly"
        :show-required-hint="hasRequired"
        @submit="handleSubmit"
        @cancel="handleCancel"
      />
    </template>
  </FormSurfaceShell>
</template>
