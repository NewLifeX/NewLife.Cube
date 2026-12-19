<script setup lang="ts">
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';
import { formBreadcrumbText, useFormBreadcrumbs } from './useFormBreadcrumbs';

interface Props {
  title?: string;
  subtitle?: string;
  /** 自定义分组路径（默认取当前菜单的上级链） */
  kicker?: string;
}

const props = withDefaults(defineProps<Props>(), {
  title: undefined,
  subtitle: undefined,
  kicker: undefined,
});
const { t } = useI18n();
const breadcrumbs = useFormBreadcrumbs();

/** 菜单链的最后一项是当前页面本身，页头只把上级链作为分组路径。 */
const breadcrumbText = computed(() => props.kicker ?? formBreadcrumbText(breadcrumbs.value.slice(0, -1)));

const pageTitle = computed(() => {
  if (props.title) return props.title;
  const active = breadcrumbs.value[breadcrumbs.value.length - 1];
  return (active && renderMenuTitle(active)) || '';
});

/** 未显式传入说明时，沿用当前菜单的后端本地化描述（与列表页头同口径） */
const description = computed(() => {
  if (props.subtitle) return props.subtitle;
  return breadcrumbs.value[breadcrumbs.value.length - 1]?.remark ?? '';
});
</script>

<template>
  <header class="form-page-header">
    <div class="fph-main">
      <nav v-if="breadcrumbText" class="fph-breadcrumb" :aria-label="t('common.breadcrumb')">
        <span class="bc-item bc-item--active">{{ breadcrumbText }}</span>
      </nav>
      <div class="fph-heading">
        <h1 class="fph-title">{{ pageTitle }}</h1>
        <p v-if="description" class="fph-subtitle">{{ description }}</p>
      </div>
    </div>
    <div v-if="$slots.actions" class="fph-actions">
      <slot name="actions" />
    </div>
  </header>
</template>

<style lang="scss" scoped>
.form-page-header {
  display: flex;
  flex: none;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  padding: 4px 0 2px;
}

.fph-main {
  display: flex;
  min-width: 0;
  flex-direction: column;
  gap: 4px;
}

.fph-breadcrumb {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 4px;
}

.bc-item {
  display: inline-flex;
  align-items: center;
  font-size: 11.5px;
  font-weight: 600;
  line-height: 1.6;
  letter-spacing: 0.04em;
  color: var(--el-color-primary);
}

.fph-heading {
  display: flex;
  flex-direction: column;
  gap: 5px;
}

.fph-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 24px;
  font-weight: 650;
  line-height: 1.28;
  letter-spacing: -0.01em;
}

.fph-subtitle {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  line-height: 1.6;
}

.fph-actions {
  display: flex;
  flex: none;
  align-items: center;
  gap: 8px;
}

@media (max-width: 760px) {
  .fph-title {
    font-size: 21px;
  }
}
</style>
