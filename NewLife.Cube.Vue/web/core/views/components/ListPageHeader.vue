<script setup lang="ts">
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';
import { tryUseCubeContext } from '@newlifex/cube-vue/core/engine/useCubeEngine';

interface Props {
  title?: string;
  subtitle?: string;
}

const props = defineProps<Props>();
const menuStore = useMenuStore();
const { t } = useI18n();
/** 列表页里由 CubeTable 提供引擎；脱离列表（独立页头）时没有上下文，只显示标题说明 */
const ctx = tryUseCubeContext();

const pageTitle = computed(() => {
  if (props.title) return props.title;
  const active = menuStore.activeMenu;
  return (active && renderMenuTitle(active)) || '';
});

/** 页头小标题取上级菜单名，对齐设计稿「成员与权限」这类分组眉题 */
const pageKicker = computed(() => {
  const parent = menuStore.activeMenu?.parentMenu;
  return parent ? renderMenuTitle(parent) : '';
});

// 说明文字：优先取传入 subtitle，否则取当前菜单的本地化描述（后端按当前语言下发 remark）
const description = computed(() => props.subtitle ?? menuStore.activeMenu?.remark ?? '');
/** 列表总数并入说明行，与设计稿「说明 + 共 N 条」同一行；未加载时留空 */
const totalText = computed(() => {
  const total = ctx?.total.value ?? 0;
  if (total <= 0) return '';
  return t('grid.total', { total: total.toLocaleString(), unit: t('grid.unit') });
});
</script>

<template>
  <header class="list-page-header">
    <div class="lph-left">
      <span v-if="pageKicker" class="lph-kicker">{{ pageKicker }}</span>
      <h1 class="lph-title" :title="pageTitle">{{ pageTitle }}</h1>
    </div>
    <div v-if="description || totalText" class="lph-right">
      <span v-if="description" class="lph-desc" :title="description">{{ description }}</span>
      <span v-if="description && totalText" class="lph-sep" aria-hidden="true">·</span>
      <span v-if="totalText" class="lph-total">{{ totalText }}</span>
    </div>
  </header>
</template>

<style lang="scss" scoped>
/**
 * 页头：严格单行。左侧分组眉题 + 标题；右侧说明 + 总数。
 * 说明与标题都不换行，超长省略；窄屏隐藏说明与眉题，只留标题和总数。
 * 导入按钮由 CubeTable 的页头动作区承载，与页头独立。
 */
.list-page-header {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 16px;
  min-width: 0;
}

.lph-left {
  display: flex;
  align-items: baseline;
  gap: 10px;
  flex: 0 1 auto;
  min-width: 0;
}

.lph-kicker {
  flex: none;
  color: var(--el-color-primary);
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 0.08em;
  line-height: 1;
  white-space: nowrap;
}

.lph-title {
  flex: 0 1 auto;
  min-width: 4em;
  font-family: var(--el-font-family);
  font-size: 24px;
  font-weight: 650;
  color: var(--el-text-color-primary);
  letter-spacing: -0.01em;
  margin: 0;
  line-height: 1.25;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.lph-right {
  display: flex;
  align-items: baseline;
  justify-content: flex-end;
  flex: 0 1 auto;
  gap: 5px;
  min-width: 0;
  margin-left: auto;
  font-family: var(--el-font-family);
  font-size: 13px;
  font-weight: 400;
  line-height: 1.5;
}

.lph-desc {
  min-width: 0;
  color: var(--el-text-color-secondary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.lph-sep {
  flex: none;
  color: var(--el-text-color-placeholder);
}

.lph-total {
  flex: none;
  white-space: nowrap;
  color: var(--el-text-color-regular);
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

@media (max-width: 760px) {
  .list-page-header {
    gap: 10px;
  }

  .lph-kicker,
  .lph-desc,
  .lph-sep {
    display: none;
  }

  .lph-title {
    font-size: 20px;
    line-height: 1.3;
  }

  .lph-right {
    font-size: 12px;
  }
}
</style>
