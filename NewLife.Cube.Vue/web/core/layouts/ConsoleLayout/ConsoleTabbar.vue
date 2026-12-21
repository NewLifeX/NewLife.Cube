<template>
  <nav class="console-tabbar" :aria-label="t('layout.tabs')">
    <!-- 左滚动 -->
    <button
      class="tab-arrow"
      type="button"
      :title="t('layout.scrollPrev')"
      :disabled="!canLeft"
      @click="scrollBy(-1)"
    >
      <el-icon><ArrowLeft /></el-icon>
    </button>

    <div ref="scroller" class="tab-scroll" @scroll.passive="sync">
      <div
        v-for="tab in tabsStore.tabs"
        :key="tab.id"
        class="tab"
        :class="{ 'is-active': tab.id === tabsStore.activeTabId }"
        @click="activate(tab)"
        @contextmenu="tabMenu?.open($event, tab)"
      >
        <span class="tab-title">{{ tab.title || tab.path }}</span>
        <span
          v-if="tab.closable"
          class="tab-close"
          :title="t('layout.closeTab')"
          @click.stop="close(tab)"
        >
          <el-icon><Close /></el-icon>
        </span>
      </div>
    </div>

    <!-- 右滚动 -->
    <button
      class="tab-arrow"
      type="button"
      :title="t('layout.scrollNext')"
      :disabled="!canRight"
      @click="scrollBy(1)"
    >
      <el-icon><ArrowRight /></el-icon>
    </button>
    <TabContextMenu ref="tabMenu" />
  </nav>
</template>

<script setup lang="ts">
/**
 * 控制台页签栏（32px）
 *
 * 扁平页签（无圆角 / 无立体感）、内边距 0 9px、右侧 1px 分隔线、
 * 激活态底部 2px 主色条、两侧 22px 滚动箭头（不可滚动时置灰）。
 *
 * 数据来自框架的 useTabsStore（tab 的增删由 RootLayout 按路由自动维护），
 * 滚动与边界计算在 composables/useTabbarScroll.ts，本组件只做渲染与交互。
 */
import { useI18n } from 'vue-i18n';
import { ref } from 'vue';
import { useRouter } from 'vue-router';
import { ArrowLeft, ArrowRight, Close } from '@element-plus/icons-vue';
import { useTabsStore, type TabItem } from '@newlifex/cube-vue/core/stores/tabs';
import { useTabbarScroll } from './composables/useTabbarScroll';
import TabContextMenu from '../../components/TabContextMenu.vue';

defineOptions({ name: 'ConsoleTabbar' });

const { t } = useI18n();
const router = useRouter();
const tabsStore = useTabsStore();
const { scroller, canLeft, canRight, sync, scrollBy } = useTabbarScroll();
const tabMenu = ref<InstanceType<typeof TabContextMenu> | null>(null);

/** 激活页签：切 store 状态并跳路由 */
function activate(tab: TabItem) {
  tabsStore.setActive(tab.id);
  router.push(tab.fullPath);
}

/** 关闭页签：优先激活右邻，其次左邻（closeTab 内部已算出下一个 id） */
function close(tab: TabItem) {
  const nextId = tabsStore.closeTab(tab.id);
  if (!nextId) return;
  const next = tabsStore.tabs.find((item) => item.id === nextId);
  if (next) router.push(next.fullPath);
}
</script>

<style scoped lang="scss">
.console-tabbar {
  display: flex;
  align-items: stretch;
  height: calc(var(--el-component-size) + 4px);
  flex: 0 0 calc(var(--el-component-size) + 4px);
  background: var(--cube-layout-tabsview-bg);
  border-bottom: 1px solid var(--cube-layout-tabsview-border-color);
  overflow: hidden;
}

/* ── 滚动箭头 ── */
.tab-arrow {
  display: grid;
  place-items: center;
  width: 22px;
  flex: 0 0 22px;
  padding: 0;
  border: 0;
  background: transparent;
  cursor: pointer;
  color: var(--el-text-color-secondary);
  font-size: 10px;
  transition:
    color var(--el-transition-duration-fast),
    background var(--el-transition-duration-fast);

  &:hover:not(:disabled) {
    color: var(--el-color-primary);
    background: var(--el-fill-color-light);
  }

  &:disabled {
    color: var(--el-border-color-darker);
    cursor: not-allowed;
  }
}

/* ── 滚动区 ── */
.tab-scroll {
  display: flex;
  align-items: stretch;
  flex: 1 1 auto;
  min-width: 0;
  overflow-x: auto;
  overflow-y: hidden;
  scrollbar-width: none;

  &::-webkit-scrollbar {
    display: none;
  }
}

/* ── 页签 ── */
.tab {
  position: relative;
  display: flex;
  align-items: center;
  gap: 5px;
  padding: 0 9px;
  font-size: var(--el-font-size-base);
  color: var(--el-text-color-secondary);
  white-space: nowrap;
  cursor: pointer;
  border-right: 1px solid var(--el-border-color-light);
  background: transparent;
  transition:
    color var(--el-transition-duration-fast),
    background var(--el-transition-duration-fast);

  &:hover {
    color: var(--el-text-color-primary);
    background: var(--el-fill-color-lighter);
  }

  &.is-active {
    color: var(--el-color-primary);
    font-weight: 500;
    background: var(--el-bg-color);

    /* 激活态底部 2px 主色条 */
    &::after {
      content: '';
      position: absolute;
      left: 0;
      right: 0;
      bottom: 0;
      height: 2px;
      background: var(--el-color-primary);
    }

    .tab-close {
      opacity: 1;
    }
  }

  &:hover .tab-close {
    opacity: 1;
  }
}

.tab-title {
  max-width: 140px;
  overflow: hidden;
  text-overflow: ellipsis;
}

.tab-close {
  display: grid;
  place-items: center;
  width: 13px;
  height: 13px;
  border-radius: 2px;
  color: var(--el-text-color-placeholder);
  font-size: 9px;
  opacity: 0;
  transition:
    opacity var(--el-transition-duration-fast),
    background var(--el-transition-duration-fast);

  &:hover {
    background: var(--el-border-color);
    color: var(--el-text-color-regular);
  }
}
</style>
