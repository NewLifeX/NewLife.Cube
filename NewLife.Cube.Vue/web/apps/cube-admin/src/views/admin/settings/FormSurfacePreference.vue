<script setup lang="ts">
/**
 * 「表单打开方式」双预览选择控件。
 *
 * 只负责展示与选择草稿；真正的持久化在 SettingsForm 里经 `useFormSurface().setFormSurface`
 * 于「保存设置」成功后执行，因此点击选项不会立即影响全站表单。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { Check, InfoFilled } from '@element-plus/icons-vue';
import type { FormSurface } from '@newlifex/cube-vue/core/composables/useFormSurface';

defineOptions({ name: 'FormSurfacePreference' });

const props = defineProps<{
  /** 当前草稿选择 */
  modelValue: FormSurface;
  /** 已保存、当前生效的方式 */
  effective: FormSurface;
}>();

const emit = defineEmits<{ 'update:modelValue': [value: FormSurface] }>();
const { t } = useI18n();

const options = computed<Array<{ value: FormSurface; title: string; description: string }>>(() => [
  {
    value: 'drawer',
    title: t('settingsPage.surface.drawer'),
    description: t('settingsPage.surface.drawerDesc'),
  },
  {
    value: 'modal',
    title: t('settingsPage.surface.modal'),
    description: t('settingsPage.surface.modalDesc'),
  },
]);

const changed = computed(() => props.modelValue !== props.effective);
const currentLabel = computed(() =>
  props.effective === 'modal' ? t('settingsPage.surface.modal') : t('settingsPage.surface.drawer'),
);

function choose(value: FormSurface): void {
  if (props.modelValue !== value) emit('update:modelValue', value);
}
</script>

<template>
  <section class="form-surface-block" data-form-surface>
    <header class="surface-head">
      <div class="surface-head-copy">
        <h3>{{ t('settingsPage.surface.title') }}</h3>
        <p>{{ t('settingsPage.surface.desc') }}</p>
      </div>
      <span class="surface-state" :class="{ 'is-dirty': changed }" role="status">
        {{ changed ? t('settingsPage.surface.pending') : t('settingsPage.surface.effectiveNow', { name: currentLabel }) }}
      </span>
    </header>

    <div class="form-surface-options" role="radiogroup" :aria-label="t('settingsPage.surface.groupLabel')">
      <button
        v-for="option in options"
        :key="option.value"
        type="button"
        class="surface-option"
        :class="{ 'is-active': modelValue === option.value }"
        role="radio"
        :aria-checked="modelValue === option.value"
        :data-form-surface-option="option.value"
        @click="choose(option.value)"
      >
        <span class="surface-preview" :class="option.value === 'drawer' ? 'drawer-preview' : 'modal-preview'" aria-hidden="true">
          <span class="surface-page"><i /><i /><i /><i /></span>
          <span v-if="option.value === 'modal'" class="surface-dim" />
          <span class="surface-panel"><b /><i /><i /><i /><em v-if="option.value === 'drawer'" /></span>
        </span>
        <span class="surface-copy">
          <strong>
            {{ option.title }}
            <small v-if="option.value === 'drawer'">{{ t('settingsPage.surface.recommended') }}</small>
          </strong>
          <span>{{ option.description }}</span>
        </span>
        <span class="surface-radio" aria-hidden="true">
          <el-icon><Check /></el-icon>
        </span>
      </button>
    </div>

    <div class="scope-note" role="note">
      <el-icon class="scope-note-icon"><InfoFilled /></el-icon>
      <p>
        {{ t('settingsPage.surface.note') }}
        <strong>{{ t('settingsPage.surface.localOnly') }}</strong>
      </p>
    </div>
  </section>
</template>

<style lang="scss" scoped>
.form-surface-block {
  padding: 18px 0 6px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.surface-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 12px;
}

.surface-head-copy h3 {
  margin: 0 0 4px;
  color: var(--el-text-color-primary);
  font-size: 14px;
  font-weight: 600;
}

.surface-head-copy p {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.65;
}

.surface-state {
  flex: none;
  max-width: 240px;
  padding: 2px 8px;
  border-radius: 999px;
  background: color-mix(in srgb, var(--el-color-success) 12%, transparent);
  color: var(--el-color-success);
  font-size: 12px;
  line-height: 1.6;
  white-space: nowrap;
}

.surface-state.is-dirty {
  background: color-mix(in srgb, var(--el-color-warning) 14%, transparent);
  color: var(--el-color-warning);
}

.form-surface-options {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.surface-option {
  position: relative;
  display: flex;
  align-items: flex-start;
  gap: 12px;
  width: 100%;
  padding: 12px;
  border: 1px solid var(--el-border-color);
  border-radius: 12px;
  background: var(--el-bg-color-overlay);
  color: var(--el-text-color-regular);
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition:
    border-color 0.15s,
    background-color 0.15s,
    box-shadow 0.15s;
}

.surface-option:hover {
  border-color: var(--el-border-color-darker);
  background: var(--el-fill-color-light);
}

.surface-option:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 2px;
}

.surface-option.is-active {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  box-shadow: 0 0 0 2px var(--wb-focus-ring);
}

.surface-preview {
  position: relative;
  width: 104px;
  height: 72px;
  flex: none;
  overflow: hidden;
  border: 1px solid var(--el-border-color);
  border-radius: 9px;
  background: var(--el-fill-color-light);
}

.surface-page {
  position: absolute;
  inset: 0;
  display: flex;
  flex-direction: column;
  gap: 5px;
  padding: 6px 6px 6px 22px;
  background: linear-gradient(90deg, var(--el-fill-color-dark) 0 18px, var(--el-fill-color-light) 18px);
}

.surface-page i {
  display: block;
  height: 4px;
  border-radius: 2px;
  background: var(--el-border-color);
  opacity: 0.8;
}

.surface-page i:nth-child(1) {
  width: 42%;
  height: 5px;
}

.surface-page i:nth-child(2) {
  width: 64%;
}

.surface-page i:nth-child(3) {
  width: 56%;
}

.surface-page i:nth-child(4) {
  width: 68%;
}

.surface-panel {
  position: absolute;
  display: flex;
  flex-direction: column;
  gap: 4px;
  background: var(--el-bg-color-overlay);
}

.surface-panel b {
  display: block;
  width: 48%;
  height: 5px;
  margin-bottom: 1px;
  border-radius: 2px;
  background: var(--el-text-color-placeholder);
  opacity: 0.75;
}

.surface-panel i {
  display: block;
  height: 7px;
  border: 1px solid var(--el-border-color);
  border-radius: 2px;
  background: var(--el-fill-color-light);
}

.surface-panel em {
  display: block;
  width: 40%;
  height: 8px;
  margin-top: auto;
  margin-left: auto;
  border-radius: 3px;
  background: var(--el-color-primary);
  opacity: 0.86;
}

.drawer-preview .surface-panel {
  top: 0;
  right: 0;
  bottom: 0;
  width: 49%;
  padding: 8px 6px 6px;
  border-left: 1px solid var(--el-border-color);
}

.modal-preview .surface-page {
  opacity: 0.76;
}

.modal-preview .surface-dim {
  position: absolute;
  inset: 0;
  display: block;
  background: color-mix(in srgb, var(--el-text-color-primary) 22%, transparent);
}

.modal-preview .surface-panel {
  top: 17%;
  right: 9%;
  bottom: 15%;
  left: 23%;
  padding: 6px 5px 5px;
  border: 1px solid var(--el-border-color);
  border-radius: 5px;
  box-shadow: var(--el-box-shadow-light);
}

.modal-preview .surface-panel em {
  display: none;
}

.surface-copy {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
}

.surface-copy strong {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 5px;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
}

.surface-copy strong small {
  padding: 1px 6px;
  border-radius: 4px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 11px;
  font-weight: 500;
}

.surface-copy > span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.65;
}

.surface-radio {
  display: grid;
  place-items: center;
  width: 18px;
  height: 18px;
  flex: none;
  border: 1.5px solid var(--el-border-color-darker);
  border-radius: 50%;
  background: var(--el-bg-color-overlay);
  color: transparent;
  font-size: 12px;
}

.surface-option.is-active .surface-radio {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary);
  color: var(--el-color-white);
}

.scope-note {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  margin-top: 12px;
  padding: 10px 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.65;
}

.scope-note-icon {
  flex: none;
  margin-top: 2px;
  color: var(--el-text-color-placeholder);
}

.scope-note p {
  margin: 0;
}

.scope-note strong {
  color: var(--el-text-color-regular);
  font-weight: 600;
}

@media (max-width: 760px) {
  .surface-head {
    flex-direction: column;
    gap: 6px;
  }

  .form-surface-options {
    grid-template-columns: 1fr;
  }
}
</style>
