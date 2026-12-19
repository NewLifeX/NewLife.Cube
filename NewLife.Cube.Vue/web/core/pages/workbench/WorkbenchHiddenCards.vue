<script setup lang="ts">
/**
 * 工作台布局编辑态的隐藏卡片面板
 *
 * 列出被隐藏的卡片，点击「恢复」把它们追加回可见卡片列表。
 */
import { useI18n } from 'vue-i18n';
import { Plus } from '@element-plus/icons-vue';
import type { WorkbenchWidget } from '../../types/workbench';

defineOptions({ name: 'WorkbenchHiddenCards' });

defineProps<{
  /** 隐藏的卡片 */
  widgets: WorkbenchWidget[];
}>();

const emit = defineEmits<{
  show: [name: string];
}>();

const { t } = useI18n();
</script>

<template>
  <section class="wb-hidden" data-cy="workbench-hidden">
    <h3 class="wb-hidden-title">{{ t('workbench.hiddenCards') }}</h3>
    <div v-if="widgets.length" class="wb-hidden-list">
      <el-button
        v-for="widget in widgets"
        :key="widget.name"
        class="wb-hidden-item"
        size="small"
        @click="emit('show', widget.name)"
      >
        <el-icon :size="12" aria-hidden="true"><Plus /></el-icon>
        <span>{{ widget.title }} · {{ t('workbench.showCard') }}</span>
      </el-button>
    </div>
    <p v-else class="wb-hidden-empty">{{ t('workbench.noHiddenCards') }}</p>
  </section>
</template>

<style lang="scss" scoped>
.wb-hidden {
  padding: 12px 16px 13px;
  border: 1px dashed var(--el-border-color-dark);
  border-radius: 12px;
  background: var(--el-fill-color-light);
}

.wb-hidden-title {
  margin: 0 0 8px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 600;
}

.wb-hidden-list {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.wb-hidden-item {
  height: 28px;
  padding: 0 10px;
  font-size: 12px;
}

.wb-hidden-empty {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
</style>
