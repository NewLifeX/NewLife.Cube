<script setup lang="ts">
/**
 * 单对象/配置页（对应后端 ObjectController / ConfigController）。
 * - GET  apiPrefix            -> 单对象（{code,data}）
 * - GET  apiPrefix/meta -> 页面设置与编辑表单字段
 * - PUT  apiPrefix            -> 保存
 * 与列表页（index.vue）共用 FormContent 渲染，由 AutoPage 根据响应形态自动分流。
 */
import { ref, onMounted, onBeforeUnmount, computed } from 'vue';
import { useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import request from '@newlifex/cube-vue/core/utils/request';
import { routeToApiPrefix } from '@newlifex/cube-vue/core/utils/url';
import { serializeSubmitModel, normalizeEmptyTextValues, isRequiredField } from '@newlifex/cube-vue/core/utils/fieldControl';
import { cleanRowForUpdate } from '@newlifex/cube-vue/core/engine/logic';
import { formSnapshot, isFormDirty, useUnsavedLeave } from '@newlifex/cube-vue/core/utils/formLeave';
import { registerAiFillTarget } from '@newlifex/cube-vue/core/components/ai/aiFormBridge';
import { resolveKey } from '@newlifex/cube-vue/core/utils/url';
import type { FieldMeta } from '@newlifex/cube-vue/core/types/field';
import FormContent from './components/FormContent.vue';
import FormActions from './components/FormActions.vue';
import FormPageHeader from './components/FormPageHeader.vue';
import FormPageLayout from './components/FormPageLayout.vue';
import { backendFieldsToFormFields } from '../utils/fieldMeta';
import type { BackendField } from '../engine/types';

const props = withDefaults(defineProps<{ data?: any; apiPrefix?: string; title?: string }>(), {});
const route = useRoute();
const { t } = useI18n();
const apiPrefix = computed(() => props.apiPrefix || routeToApiPrefix(String(route.path)));

const fields = ref<FieldMeta[]>([]);
/** 是否存在必填项。全部可选（如配置页）时不展示「* 为必填字段」图例 */
const hasRequiredField = computed(() => fields.value.some((field) => isRequiredField(field)));
const model = ref<Record<string, any>>({});
const loading = ref(false);
const saving = ref(false);
/** FormContent 暴露的校验入口 */
const formRef = ref<{ validate?: () => boolean } | null>(null);

async function load() {
  loading.value = true;
  try {
    const objRes: any = await request({ url: apiPrefix.value, method: 'get' });
    model.value = cleanRowForUpdate((objRes?.data ?? {}) as Record<string, unknown>);
    const fldRes: any = await request({ url: `${apiPrefix.value}/meta`, method: 'get' });
    const meta = (fldRes?.data ?? fldRes) as {
      form?: BackendField[];
      /** 旧服务端字段 */
      editForm?: BackendField[];
    };
    // 新服务端：单对象页只有 form；旧服务端 editForm 保留兼容
    const raw = Array.isArray(meta?.form) ? meta.form : Array.isArray(meta?.editForm) ? meta.editForm : [];
    // 过滤主键与只读字段（与列表编辑表单一致）
    fields.value = backendFieldsToFormFields(raw);
    captureForm();
  } catch (e) {
    console.error('[ObjectPage] load failed', e);
  } finally {
    loading.value = false;
  }
}

async function handleSubmit() {
  if (saving.value) return;
  if (formRef.value?.validate && !formRef.value.validate()) return;

  saving.value = true;
  try {
    // 文本字段的空值统一转空串：配置模型的 String 属性不可空，null 会被隐式 [Required] 拒收
    const payload = cleanRowForUpdate(serializeSubmitModel(
      normalizeEmptyTextValues(model.value, fields.value),
      fields.value,
    ));
    await request({ url: apiPrefix.value, method: 'put', data: payload });
    captureForm();
    ElMessage.success(t('common.saveSuccess'));
  } catch (e) {
    /* 错误已由 request 拦截器提示 */
  } finally {
    saving.value = false;
  }
}

const savedSnap = ref('');
const leaveReady = ref(false);
function captureForm(): void {
  savedSnap.value = formSnapshot(model.value);
  leaveReady.value = true;
}
useUnsavedLeave(() => leaveReady.value && isFormDirty(model.value, savedSnap.value));

let unregisterFill: (() => void) | null = null;
onMounted(() => {
  unregisterFill = registerAiFillTarget((values) => {
    for (const [key, value] of Object.entries(values)) model.value[resolveKey(model.value, key)] = value;
  });
});
onBeforeUnmount(() => unregisterFill?.());

onMounted(load);
</script>

<template>
  <FormPageLayout class="object-page">
    <template #header>
      <FormPageHeader
        :title="props.title || (route.meta?.title as string) || t('objectPage.settings')"
      />
    </template>
    <div v-loading="loading" class="object-form">
      <FormContent
        ref="formRef"
        :fields="fields"
        :model-value="model"
        :api-prefix="apiPrefix"
        description-mode="help"
        @update:model-value="(v: Record<string, any>) => (model = v)"
      />
    </div>
    <template #actions>
      <FormActions
        :loading="saving"
        :show-continue="false"
        :show-required-hint="hasRequiredField"
        @submit="handleSubmit"
        @cancel="load"
      />
    </template>
  </FormPageLayout>
</template>

<style lang="scss" scoped>
.object-page {
  padding: 0;
}
</style>
