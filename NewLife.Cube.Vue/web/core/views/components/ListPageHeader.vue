<script setup lang="ts">
import { buildBreadcrumb } from '../../layouts/ConsoleLayout/console.logic';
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

const sectionTitle = computed(() => {
  const chain = buildBreadcrumb(menuStore.activeMenu ?? undefined);
  return chain.length > 1 ? renderMenuTitle(chain[chain.length - 2]) : '';
});

const pageTitle = computed(() => {
  if (props.title) return props.title;
  const active = menuStore.activeMenu;
  return (active && renderMenuTitle(active)) || '';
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
    <div class="lph-copy">
      <div v-if="sectionTitle" class="lph-kicker">{{ sectionTitle }}</div>
      <h1 class="lph-title">{{ pageTitle }}</h1>
      <p v-if="description || totalText" class="lph-subtitle">
        <span v-if="description">{{ description }}</span>
        <span v-if="description && totalText" class="lph-sep" aria-hidden="true">·</span>
        <span v-if="totalText" class="lph-total">{{ totalText }}</span>
      </p>
    </div>
  </header>
</template>

<style lang="scss" scoped>
/**
 * 页头：左对齐标题 + 说明；右侧动作由 CubeTable 的页头动作区承载（导入 / 新增）。
 */
.list-page-header {
  min-width: 0;
}

.lph-copy {
  min-width: 0;
}

.lph-kicker {
  margin-bottom: 2px;
  color: var(--cube-layout-menu-item-active-color);
  font-size: 10.5px;
  font-weight: 600;
  letter-spacing: 0.12em;
}

.lph-title {
  font-family: var(--el-font-family);
  font-size: 24px;
  font-weight: 650;
  color: var(--el-text-color-primary);
  letter-spacing: -0.01em;
  margin: 0;
  line-height: 1.28;
}

.lph-subtitle {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 4px;
  font-family: var(--el-font-family);
  font-size: 13px;
  font-weight: 400;
  color: var(--el-text-color-secondary);
  margin: 4px 0 0;
  line-height: 1.6;
}

.lph-sep {
  color: var(--el-text-color-placeholder);
}

.lph-total {
  color: var(--el-text-color-regular);
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}
</style>
