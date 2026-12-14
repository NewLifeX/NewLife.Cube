<template>
  <header class="console-topbar">
    <button
      v-if="isMobile"
      class="mobile-menu-btn"
      type="button"
      :title="t('topBar.expandMenu')"
      @click="$emit('toggle-mobile')"
    >
      <el-icon><Menu /></el-icon>
    </button>
    <!-- 左：面包屑 -->
    <nav class="crumbs" :aria-label="t('common.breadcrumb')">
      <template v-for="(item, index) in crumbs" :key="item.id">
        <span v-if="index" class="sep">
          <el-icon><ArrowRight /></el-icon>
        </span>
        <span :class="index === crumbs.length - 1 ? 'cur' : 'link'">
          {{ renderMenuTitle(item) }}
        </span>
      </template>
    </nav>

    <!-- 右：工具区（搜索 → 密度 → 外观/布局 → 通知 → 用户） -->
    <div class="topbar-tools">
      <div class="global-search">
        <!-- 复用框架的搜索框模式：真实菜单模糊搜索 + 结果下拉 -->
        <SearchBar mode="box" :placeholder="t('topBar.searchMenu')" />
      </div>
      <ConsoleDensitySwitcher />
      <ModeSwitcher />
      <ThemeSwitcher />
      <LayoutSwitcher />
      <NotificationBell />
      <UserProfile variant="navbar" />
    </div>
  </header>
</template>

<script setup lang="ts">
/**
 * 控制台顶栏（36px）：左侧面包屑 + 右侧搜索 / 密度 / 外观 / 布局 / 通知 / 用户。
 *
 * 入口组件全部复用框架实现，本布局只负责排布、把嵌入组件收到 26×26，
 * 并把搜索框收成 170×28（底色 bg-page、无描边、聚焦显主色）。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { ArrowRight, Menu } from '@element-plus/icons-vue';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';
import SearchBar from '@newlifex/cube-vue/core/components/SearchBar.vue';
import ModeSwitcher from '@newlifex/cube-vue/core/components/ModeSwitcher.vue';
import ThemeSwitcher from '@newlifex/cube-vue/core/components/ThemeSwitcher.vue';
import LayoutSwitcher from '@newlifex/cube-vue/core/components/LayoutSwitcher.vue';
import NotificationBell from '@newlifex/cube-vue/core/components/NotificationBell.vue';
import UserProfile from '@newlifex/cube-vue/core/components/UserProfile.vue';
import ConsoleDensitySwitcher from './components/DensitySwitcher.vue';
import { buildBreadcrumb } from './console.logic';

defineOptions({ name: 'ConsoleTopbar' });
defineProps<{ isMobile?: boolean }>();
defineEmits<{ (e: 'toggle-mobile'): void }>();

const { t } = useI18n();
const menuStore = useMenuStore();

/** 面包屑：沿 activeMenu.parentMenu 反向指针链上溯（父 → 子） */
const crumbs = computed(() => buildBreadcrumb(menuStore.activeMenu ?? undefined));
</script>

<style scoped lang="scss">
.console-topbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  height: var(--cube-layout-nav-height);
  flex: 0 0 var(--cube-layout-nav-height);
  /* 左右内边距随档位（12 / 16 / 20 = 卡片内边距 + 2） */
  padding: 0 var(--cube-layout-nav-padding-x);
  background: var(--cube-layout-nav-bg);
  /* 分隔线用内阴影画，不用 border：border-bottom 会吃掉 1px 内容高度，
     使 28px 的控件在 36px 顶栏里只能居中到 3.5px */
  box-shadow: inset 0 -1px 0 var(--cube-layout-nav-border-color);
}

.mobile-menu-btn {
  display: none;
}

/* ── 面包屑 ── */
.crumbs {
  display: flex;
  align-items: center;
  gap: 5px;
  min-width: 0;
  font-size: var(--cube-layout-breadcrumb-font-size);
  color: var(--cube-layout-breadcrumb-item-color);
  white-space: nowrap;
  overflow: hidden;
}

.sep {
  display: grid;
  place-items: center;
  color: var(--cube-layout-breadcrumb-separator-color);
  font-size: 10px;
}

.link {
  color: var(--cube-layout-breadcrumb-item-color);
  overflow: hidden;
  text-overflow: ellipsis;
}

.cur {
  color: var(--cube-layout-breadcrumb-current-color);
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
}

/* ── 全局搜索（170×28） ── */
.global-search {
  width: 170px;
  flex: 0 0 170px;

  /* 框架的 SearchBar 用 padding + 13px 文字，默认约 31px；
     收成与控件同高，并用真实 border 替代内描边后显式 border-box。 */
  :deep(.sb-box) {
    box-sizing: border-box;
    height: var(--el-component-size);
    padding: 0 8px;
    background: var(--cube-layout-nav-search-bg);
    border: 1px solid var(--cube-layout-nav-search-border-color);
    border-radius: var(--cube-layout-nav-search-border-radius);
    box-shadow: none;
  }

  :deep(.sb-input) {
    font-size: var(--el-font-size-base);
  }

  :deep(.sb-icon) {
    color: var(--el-text-color-secondary);
  }
}

/* ── 工具区 ── */
.topbar-tools {
  display: flex;
  align-items: center;
  gap: 6px;
  flex: 0 0 auto;

  /* 密度对齐：框架的 ActionButton / SwitcherDropdown / UserProfile 自带
     32 / 34 / 32px，放进 36px 顶栏会挤满一行，这里统一收到 26×26。
     属布局壳对嵌入组件的尺寸约束（不改其行为）。 */
  :deep(.action-btn) {
    min-width: calc(var(--el-component-size) - 2px);
    height: calc(var(--el-component-size) - 2px);
    padding: 0;
    border-radius: var(--el-border-radius-base);
    color: var(--el-text-color-regular);
    font-size: 14px;

    :deep(svg) {
      width: 14px;
      height: 14px;
    }
  }

  :deep(.sw-trigger) {
    min-width: calc(var(--el-component-size) - 2px);
    height: calc(var(--el-component-size) - 2px);
    padding: 0;
    border-radius: var(--el-border-radius-base);
    color: var(--el-text-color-regular);
    font-size: 14px;
  }

  :deep(.avatar-wrapper) {
    width: 22px;
    height: 22px;
    background: var(--el-color-primary);
  }

  :deep(.avatar-initial) {
    font-size: 10px;
    font-weight: 600;
  }

  /* 用户区：22px 高、左内边距 4px、间距 6px */
  :deep(.profile-trigger) {
    height: 22px;
    padding: 0 0 0 4px;
    gap: 6px;
    border-radius: var(--el-border-radius-base);
  }

  :deep(.profile-username) {
    font-size: var(--el-font-size-base);
    color: var(--el-text-color-primary);
  }

  :deep(.profile-chevron) {
    font-size: 9px;
    color: var(--el-text-color-placeholder);
  }
}

@media (max-width: 768px) {
  .console-topbar {
    gap: 6px;
  }

  .mobile-menu-btn {
    display: grid;
    place-items: center;
    width: var(--el-component-size);
    height: var(--el-component-size);
    flex: 0 0 var(--el-component-size);
    border: 0;
    border-radius: var(--el-border-radius-base);
    background: transparent;
    color: var(--el-text-color-regular);
  }

  .crumbs,
  .global-search {
    display: none;
  }

  .topbar-tools {
    margin-left: auto;
  }
}
</style>
