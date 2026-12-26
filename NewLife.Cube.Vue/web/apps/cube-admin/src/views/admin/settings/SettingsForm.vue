<script setup lang="ts">
/**
 * 设置中心单对象配置表单：字段来自共享的 `/meta`（避免与导航标题重复请求），
 * 取值与保存仍走各自的 `GET/PUT /api/Admin/{controller}`。
 *
 * 页面头部的「保存设置 / 恢复上次保存」通过 defineExpose 调用这里的 save/restore；
 * 「表单打开方式」只改草稿，点「保存设置」且服务端保存成功后才经 useFormSurface 生效。
 */
import { computed, ref, watch } from 'vue';
import { useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import request from '@newlifex/cube-vue/core/utils/request';
import { routeToApiPrefix } from '@newlifex/cube-vue/core/utils/url';
import { serializeSubmitModel, normalizeEmptyTextValues, isRequiredField } from '@newlifex/cube-vue/core/utils/fieldControl';
import { cleanRowForUpdate } from '@newlifex/cube-vue/core/engine/logic';
import { backendFieldsToFormFields } from '@newlifex/cube-vue/core/utils/fieldMeta';
import { useFormSurface, type FormSurface } from '@newlifex/cube-vue/core/composables/useFormSurface';
import FormContent from '@newlifex/cube-vue/core/views/components/FormContent.vue';
import FormSurfacePreference from './FormSurfacePreference.vue';
import { cloneSettingsModel, isSettingsModelDirty, withMapKeyVisibility } from './settings.logic';
import { installSettingsMessages } from './settings.messages';
import type { BackendField } from '@newlifex/cube-vue/core/engine/types';

defineOptions({ name: 'SettingsForm' });

installSettingsMessages();

interface Props {
  /** 当前配置页的 /meta 载荷 */
  meta?: Record<string, any>;
  /** 是否展示「表单打开方式」草稿卡（当前放在 Cube 设置页） */
  showSurface?: boolean;
}

const props = withDefaults(defineProps<Props>(), { meta: undefined, showSurface: false });

const route = useRoute();
const { t } = useI18n();
const { formSurface, setFormSurface } = useFormSurface();

const apiPrefix = computed(() => routeToApiPrefix(String(route.path)));
/** 地图服务商只显示对应密钥框；隐藏不影响模型与提交字段（见 withMapKeyVisibility） */
const fields = computed(() =>
  withMapKeyVisibility(backendFieldsToFormFields((props.meta?.form ?? []) as BackendField[])),
);
/** 是否存在必填项。配置页字段全部可选时为 false，不再展示「* 为必填字段」图例 */
const hasRequiredField = computed(() => fields.value.some((field) => isRequiredField(field)));

const model = ref<Record<string, any>>({});
const savedModel = ref<Record<string, any>>({});
const surfaceDraft = ref<FormSurface>(formSurface.value);
const loading = ref(false);
const loaded = ref(false);
const error = ref(false);
const saving = ref(false);
/** FormContent 暴露的校验入口 */
const formRef = ref<{ validate?: () => boolean } | null>(null);

const modelDirty = computed(() => isSettingsModelDirty(model.value, savedModel.value));
const surfaceDirty = computed(() => props.showSurface && surfaceDraft.value !== formSurface.value);

/** 有未保存的字段或表单打开方式草稿 */
const dirty = computed(() => loaded.value && (modelDirty.value || surfaceDirty.value));

async function load() {
  loading.value = true;
  error.value = false;
  loaded.value = false;
  try {
    const res: any = await request({ url: apiPrefix.value, method: 'get' });
    const next = cleanRowForUpdate((res?.data ?? {}) as Record<string, unknown>);
    model.value = next;
    savedModel.value = cloneSettingsModel(next);
    surfaceDraft.value = formSurface.value;
    loaded.value = true;
  } catch {
    error.value = true;
  } finally {
    loading.value = false;
  }
}

/** 放弃未保存的字段修改与表单打开方式草稿，回到上次加载 / 保存的状态 */
function restore(): void {
  if (!loaded.value) return;
  model.value = cloneSettingsModel(savedModel.value);
  surfaceDraft.value = formSurface.value;
}

async function save() {
  if (saving.value || !loaded.value) return;
  if (formRef.value?.validate && !formRef.value.validate()) return;

  saving.value = true;
  try {
    // 文本字段的空值统一转空串：配置模型的 String 属性不可空，null 会被隐式 [Required] 拒收
    const payload = cleanRowForUpdate(serializeSubmitModel(
      normalizeEmptyTextValues(model.value, fields.value),
      fields.value,
    ));
    await request({ url: apiPrefix.value, method: 'put', data: payload });
    savedModel.value = cloneSettingsModel(model.value);
    // 只有服务端保存成功后才让草稿生效；失败时保留草稿与未保存状态
    if (props.showSurface) setFormSurface(surfaceDraft.value);
    ElMessage.success(t('common.saveSuccess'));
  } catch {
    /* 错误已由 request 拦截器提示 */
  } finally {
    saving.value = false;
  }
}

watch([() => props.meta, apiPrefix], () => void load(), { immediate: true });

defineExpose({ dirty, saving, save, restore });
</script>

<template>
  <div v-loading="loading" class="settings-form">
    <div v-if="error" class="settings-unavailable">{{ t('settingsCenter.unavailable') }}</div>
    <template v-else-if="loaded">
      <FormContent
        ref="formRef"
        :fields="fields"
        :model-value="model"
        :api-prefix="apiPrefix"
        @update:model-value="(value: Record<string, any>) => (model = value)"
      />
      <FormSurfacePreference
        v-if="showSurface"
        v-model="surfaceDraft"
        :effective="formSurface"
        data-testid="settings-form-surface"
      />
      <p v-if="hasRequiredField" class="settings-form-legend">* {{ t('form.requiredMark') }}</p>
    </template>
  </div>
</template>

<style lang="scss" scoped>
.settings-form {
  min-height: 160px;
}

.settings-unavailable {
  padding: 48px 0;
  color: var(--el-text-color-secondary);
  text-align: center;
}

/* 嵌在设置面板卡片里：去掉 FormContent 自己的卡片边框，让字段块与卡片融为一体 */
.settings-form :deep(.form-content) {
  border: 0;
  border-radius: 0;
  background: transparent;
  box-shadow: none;
  overflow: visible;
}

.settings-form :deep(.fmc-header) {
  padding: 0 0 12px;
  margin-bottom: 16px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.settings-form :deep(.fmc-header--tabs) {
  padding: 0;
}

.settings-form :deep(.fmc-body) {
  padding: 0;
}

.settings-form :deep(.fmc-group + .fmc-group) {
  border-top-color: var(--el-border-color-lighter);
}

.settings-form :deep(.fmc-title) {
  margin: 0;
  font-family: inherit;
  font-size: 14px;
  font-weight: 600;
}

.settings-form :deep(.fmc-grid) {
  gap: 16px 20px;
}

.settings-form :deep(.fmc-label) {
  margin-bottom: 6px;
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  font-weight: 500;
}

.settings-form-legend {
  margin: 14px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
</style>
