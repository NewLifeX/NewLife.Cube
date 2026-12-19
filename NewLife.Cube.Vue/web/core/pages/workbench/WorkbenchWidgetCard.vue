<script setup lang="ts">
/**
 * 工作台内容卡外壳
 *
 * 统一卡片边框、标题栏、拖动与隐藏入口；卡片主体由各业务部件渲染。
 * 拖动与隐藏只在布局编辑态开放，平时不展示操作控件。
 */
import { useI18n } from 'vue-i18n';
import { Hide, Rank } from '@element-plus/icons-vue';
import type { WorkbenchWidget } from '../../types/workbench';

defineOptions({ name: 'WorkbenchWidgetCard' });

defineProps<{
  /** 卡片元数据与数据 */
  widget: WorkbenchWidget;
  /** 12 栅格宽度 */
  span: number;
  /** 是否处于布局编辑态 */
  editing: boolean;
  /** 是否正在被拖动 */
  dragging: boolean;
}>();

const emit = defineEmits<{
  dragstart: [name: string];
  dragend: [];
  drop: [name: string];
  hide: [name: string];
}>();

const { t } = useI18n();
</script>

<template>
  <el-card
    class="wb-card"
    :class="{ 'is-editing': editing, 'is-dragging': dragging }"
    :style="{ '--wb-span': String(span) }"
    :draggable="editing"
    shadow="never"
    data-cy="workbench-widget"
    :data-widget="widget.name"
    @dragstart="emit('dragstart', widget.name)"
    @dragend="emit('dragend')"
    @dragover.prevent
    @drop.prevent="emit('drop', widget.name)"
  >
    <template #header>
      <div class="wb-card-header">
        <span class="wb-card-title" :title="widget.title">{{ widget.title }}</span>
        <span v-if="widget.category" class="wb-card-category">{{ widget.category }}</span>
        <span v-if="editing" class="wb-card-drag" aria-hidden="true">
          <el-icon :size="14"><Rank /></el-icon>
        </span>
        <el-button
          v-if="editing"
          class="wb-card-hide"
          link
          type="danger"
          :title="t('workbench.hideCard')"
          @click="emit('hide', widget.name)"
        >
          <el-icon :size="13" aria-hidden="true"><Hide /></el-icon>
          <span>{{ t('workbench.hideCard') }}</span>
        </el-button>
      </div>
    </template>

    <slot />
  </el-card>
</template>

<style lang="scss" scoped>
.wb-card {
  display: flex;
  flex-direction: column;
  grid-column: span var(--wb-span, 4);
  min-width: 0;
  overflow: hidden;
  border: 1px solid var(--el-border-color);
  border-radius: 15px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
  box-sizing: border-box;
  transition:
    border-color 0.15s,
    box-shadow 0.15s;
}

.wb-card:hover {
  border-color: var(--el-border-color-dark);
  box-shadow: var(--wb-shadow-card-hover);
}

.wb-card :deep(.el-card__header) {
  padding: 15px 18px 0;
  border-bottom: 0;
}

.wb-card :deep(.el-card__body) {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-height: 0;
  padding: 10px 18px 16px;
}

.wb-card-header {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.wb-card-title {
  min-width: 0;
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 15px;
  font-weight: 600;
  line-height: 1.35;
  letter-spacing: 0.005em;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-card-category {
  flex: none;
  max-width: 45%;
  overflow: hidden;
  padding: 1px 7px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 10px;
  line-height: 1.6;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-card-drag {
  display: inline-flex;
  flex: none;
  margin-left: auto;
  color: var(--el-text-color-placeholder);
}

.wb-card-hide {
  flex: none;
  font-size: 11px;
  font-weight: 400;
}

.wb-card-drag + .wb-card-hide {
  margin-left: 0;
}

.wb-card:not(.is-editing) .wb-card-hide {
  display: none;
}

.wb-card.is-editing {
  cursor: grab;
  outline: 1px dashed var(--el-color-primary-light-5);
  outline-offset: -4px;
}

.wb-card.is-editing:active {
  cursor: grabbing;
}

.wb-card.is-dragging {
  opacity: 0.55;
}

@media (max-width: 1100px) {
  .wb-card {
    grid-column: span 6;
  }

  .wb-card--wide {
    grid-column: span 12;
  }
}

@media (max-width: 760px) {
  .wb-card {
    grid-column: span 12;
  }

  .wb-card :deep(.el-card__header) {
    padding: 14px 14px 0;
  }

  .wb-card :deep(.el-card__body) {
    padding: 9px 14px 14px;
  }
}
</style>
