<script setup lang="ts">
import { ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { QuestionFilled } from '@element-plus/icons-vue';

withDefaults(
  defineProps<{
    title?: string;
    description: string;
  }>(),
  { title: '' },
);

const { t } = useI18n();
const open = ref(false);
</script>

<template>
  <el-popover v-model:visible="open" trigger="click" placement="bottom-end" :width="360" :show-after="0">
    <template #reference>
      <span class="page-help-trigger-ref">
        <button
          type="button"
          class="page-help-trigger"
          :aria-label="t('listPage.help')"
          :title="t('listPage.help')"
          aria-haspopup="dialog"
          :aria-expanded="open"
          data-role="page-help"
          @click.stop="open = !open"
        >
          <el-icon aria-hidden="true"><QuestionFilled /></el-icon>
        </button>
      </span>
    </template>
    <div class="page-help-content">
      <p v-if="title" class="page-help-title">{{ title }}</p>
      <p class="page-help-desc">{{ description }}</p>
    </div>
  </el-popover>
</template>

<style scoped>
.page-help-trigger {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 32px;
  height: 32px;
  margin: 0;
  padding: 0;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-size: 16px;
  cursor: pointer;
}

.page-help-trigger-ref {
  display: inline-flex;
}

.page-help-trigger:hover,
.page-help-trigger:focus-visible {
  background: var(--el-fill-color-light);
  color: var(--el-color-primary);
}

.page-help-trigger:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.page-help-content {
  color: var(--el-text-color-regular);
  font-family: var(--el-font-family);
}

.page-help-title {
  margin: 0 0 6px;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
  line-height: 1.5;
}

.page-help-desc {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.65;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
}
</style>
