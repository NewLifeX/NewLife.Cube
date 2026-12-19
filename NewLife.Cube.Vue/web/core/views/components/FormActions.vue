<script setup lang="ts">
import { useI18n } from 'vue-i18n';

interface Props {
  showContinue?: boolean;
  /** 是否展示「* 为必填字段」图例。表单没有必填项时由调用方关闭，避免出现无意义的说明 */
  showRequiredHint?: boolean;
  /** 提交中。为 true 时禁用全部按钮，避免重复提交 */
  loading?: boolean;
}

withDefaults(defineProps<Props>(), {
  showContinue: true,
  showRequiredHint: true,
  loading: false,
});

const emit = defineEmits<{
  submit: [];
  continue: [];
  cancel: [];
}>();

const { t } = useI18n();
</script>

<template>
  <div class="form-actions">
    <span v-if="showRequiredHint" class="fa-hint">* {{ t('form.requiredMark') }}</span>
    <div class="fa-buttons">
      <button
        class="fa-btn fa-btn--cancel"
        type="button"
        :disabled="loading"
        @click="emit('cancel')"
      >
        {{ t('button.cancel') }}
      </button>
      <button
        v-if="showContinue"
        class="fa-btn fa-btn--continue"
        type="button"
        :disabled="loading"
        @click="emit('continue')"
      >
        {{ t('form.saveAndContinue') }}
      </button>
      <button
        class="fa-btn fa-btn--primary"
        type="button"
        :disabled="loading"
        @click="emit('submit')"
      >
        {{ t('button.save') }}
      </button>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.form-actions {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  box-sizing: border-box;
  padding: 12px 16px;
  background: var(--el-bg-color-overlay);
  border: 1px solid var(--el-border-color-light);
  border-radius: 12px;
  box-shadow: var(--el-box-shadow-light);
}

.fa-hint {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.fa-buttons {
  display: flex;
  align-items: center;
  gap: 8px;
}

.fa-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 36px;
  padding: 0 16px;
  border: 1px solid transparent;
  border-radius: 8px;
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
  transition:
    background-color 0.15s ease,
    border-color 0.15s ease,
    color 0.15s ease;

  &--primary {
    background: var(--el-color-primary);
    color: var(--el-color-white);
    border-color: var(--el-color-primary);

    &:hover {
      background: var(--el-color-primary-dark-2);
      border-color: var(--el-color-primary-dark-2);
    }
  }

  &--continue {
    background: var(--el-color-primary-light-9);
    color: var(--el-color-primary);
    border-color: var(--el-color-primary-light-8);

    &:hover {
      background: var(--el-color-primary-light-8);
    }
  }

  &--cancel {
    background: var(--el-bg-color-overlay);
    border-color: var(--el-border-color-light);
    color: var(--el-text-color-regular);

    &:hover {
      background: var(--el-fill-color-light);
    }
  }

  &:disabled {
    cursor: not-allowed;
    opacity: 0.6;
  }
}
</style>
