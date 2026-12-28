<script setup lang="ts">
import { computed, inject } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElIcon } from 'element-plus';
import { ArrowDown, ArrowUp } from '@element-plus/icons-vue';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';
import { tryUseCubeContext } from '@newlifex/cube-vue/core/engine/useCubeEngine';
import {
  FOCUS_OVERVIEW_IDS,
  focusOverviewIdsKey,
  useFocusMode,
} from '../../composables/useFocusMode';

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

/** 列表页专注操作：页头说明、眉题与下方概览卡片共享同一个会话开关。 */
const { active: focusActive, toggle: toggleFocus } = useFocusMode();
const tableOverviewIds = inject(focusOverviewIdsKey, null);
const focusControls = computed(() => {
  const ids: string[] = [];
  if (description.value) ids.push(FOCUS_OVERVIEW_IDS.listHeader);
  if (tableOverviewIds) ids.push(...tableOverviewIds.value);
  return ids.join(' ') || undefined;
});
</script>

<template>
  <header class="list-page-header">
    <div class="lph-left">
      <template v-if="pageKicker">
        <span v-show="!focusActive" class="lph-kicker">{{ pageKicker }}</span>
      </template>
      <h1 class="lph-title" :title="pageTitle">{{ pageTitle }}</h1>
    </div>
    <div class="lph-side">
      <div v-if="description || totalText" class="lph-right">
        <template v-if="description">
          <span v-show="!focusActive" :id="FOCUS_OVERVIEW_IDS.listHeader" class="lph-desc-group">
            <span class="lph-desc" :title="description">{{ description }}</span>
            <span v-if="totalText" class="lph-sep" aria-hidden="true">·</span>
          </span>
        </template>
        <span v-if="totalText" class="lph-total">{{ totalText }}</span>
      </div>
      <button
        type="button"
        class="lph-focus-btn"
        :class="{ 'is-focus': focusActive }"
        data-role="focus-toggle"
        :aria-expanded="!focusActive"
        :aria-controls="focusControls"
        :title="t('focus.toggleHint')"
        @click="toggleFocus"
      >
        <ElIcon :size="13" aria-hidden="true">
          <ArrowDown v-if="focusActive" />
          <ArrowUp v-else />
        </ElIcon>
        <span>{{ focusActive ? t('focus.expandOverview') : t('focus.collapseOverview') }}</span>
      </button>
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
  font-family: var(--el-font-family);
  font-size: 13px;
  font-weight: 400;
  line-height: 1.5;
}

.lph-side {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  flex: 0 1 auto;
  gap: 12px;
  min-width: 0;
  margin-left: auto;
}

.lph-desc-group {
  display: inline-flex;
  align-items: baseline;
  gap: 5px;
  min-width: 0;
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

.lph-focus-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex: none;
  gap: 4px;
  height: 30px;
  margin: 0;
  padding: 0 9px;
  border: 1px solid var(--el-border-color);
  border-radius: 8px;
  background: var(--el-fill-color-blank);
  color: var(--el-text-color-regular);
  font-family: var(--el-font-family);
  font-size: 12px;
  font-weight: 500;
  line-height: 1.2;
  white-space: nowrap;
  cursor: pointer;
  transition:
    color 0.15s,
    border-color 0.15s,
    background-color 0.15s;
}

.lph-focus-btn:hover,
.lph-focus-btn.is-focus {
  border-color: var(--el-color-primary-light-5);
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
}

.lph-focus-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 2px;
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

  .lph-desc-group {
    display: none;
  }

  .lph-title {
    font-size: 20px;
    line-height: 1.3;
  }

  .lph-right {
    font-size: 12px;
  }

  .lph-side {
    gap: 8px;
  }

  .lph-focus-btn {
    height: 28px;
    padding: 0 7px;
    font-size: 11px;
  }
}
</style>
