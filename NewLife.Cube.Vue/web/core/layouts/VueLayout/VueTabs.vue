<script setup lang="ts">
/**
 * 新壳层页签栏：工作台固定样式 + 可关闭的业务页签，横向滚动不挤压内容。
 * 数据与增删完全复用 useTabsStore 与 RootLayout 的既有维护逻辑。
 */
import { nextTick, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRouter } from 'vue-router';
import { Close, Document, HomeFilled } from '@element-plus/icons-vue';
import { useTabsStore, type TabItem } from '../../stores/tabs';
import TabContextMenu from '../../components/TabContextMenu.vue';

defineOptions({ name: 'VueTabs' });

const { t } = useI18n();
const router = useRouter();
const tabsStore = useTabsStore();
// 从书签直接打开业务页时也要保留工作台，并让关闭最后一个业务页签有明确落点。
tabsStore.ensureHome(t('userMenu.workbench'));
const scroller = ref<HTMLElement | null>(null);
const tabMenu = ref<InstanceType<typeof TabContextMenu> | null>(null);

function isHome(tab: TabItem): boolean {
  return tab.path === '/' || tab.path === '/home';
}

function activate(tab: TabItem) {
  tabsStore.setActive(tab.id);
  if (tab.fullPath) router.push(tab.fullPath).catch(() => {});
}

function close(tab: TabItem) {
  const nextId = tabsStore.closeTab(tab.id);
  if (!nextId) return;
  const next = tabsStore.tabs.find((item) => item.id === nextId);
  if (next?.fullPath) router.push(next.fullPath).catch(() => {});
}

function handleTabKeydown(event: KeyboardEvent, tab: TabItem) {
  if (event.target !== event.currentTarget) return;
  if (event.key === 'ContextMenu' || (event.shiftKey && event.key === 'F10')) {
    event.preventDefault();
    void tabMenu.value?.open(event, tab);
    return;
  }
  if (event.key === 'Enter' || event.key === ' ') {
    event.preventDefault();
    activate(tab);
  }
}

watch(
  () => tabsStore.activeTabId,
  async () => {
    await nextTick();
    const active = scroller.value?.querySelector<HTMLElement>('[aria-selected="true"]');
    active?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  },
);
</script>

<template>
  <nav class="vue-tabs" :aria-label="t('layout.tabs')">
    <div ref="scroller" class="vue-tabs-scroll" role="tablist">
      <div
        v-for="tab in tabsStore.tabs"
        :key="tab.id"
        class="vue-tab"
        :class="{ 'is-active': tab.id === tabsStore.activeTabId, 'is-home': isHome(tab) }"
        role="tab"
        :aria-selected="tab.id === tabsStore.activeTabId"
        aria-haspopup="menu"
        tabindex="0"
        @click="activate(tab)"
        @keydown="handleTabKeydown($event, tab)"
        @contextmenu="tabMenu?.open($event, tab)"
      >
        <el-icon class="vue-tab-icon">
          <HomeFilled v-if="isHome(tab)" />
          <Document v-else />
        </el-icon>
        <span class="vue-tab-title">{{ isHome(tab) ? t('userMenu.workbench') : tab.title || tab.path }}</span>
        <button
          v-if="tab.closable"
          type="button"
          class="vue-tab-close"
          :title="t('layout.closeTab')"
          :aria-label="`${t('layout.closeTab')} ${tab.title || tab.path}`"
          @click.stop="close(tab)"
        >
          <el-icon><Close /></el-icon>
        </button>
      </div>
    </div>
    <TabContextMenu ref="tabMenu" />
  </nav>
</template>

<style scoped lang="scss">
.vue-tabs {
  display: flex;
  align-items: center;
  height: var(--cube-layout-tabsview-height);
  flex: 0 0 var(--cube-layout-tabsview-height);
  box-sizing: border-box;
  overflow: hidden;
  background: var(--cube-layout-tabsview-bg);
}

.vue-tabs-scroll {
  display: flex;
  align-items: center;
  gap: 4px;
  flex: 1;
  min-width: 0;
  height: 100%;
  padding: 7px var(--cube-layout-content-padding) 0;
  box-sizing: border-box;
  overflow-x: auto;
  overflow-y: hidden;
  scrollbar-width: none;

  &::-webkit-scrollbar {
    display: none;
  }
}

.vue-tab {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 29px;
  max-width: 190px;
  flex: 0 0 auto;
  padding: 0 10px;
  box-sizing: border-box;
  border: 1px solid transparent;
  border-radius: var(--cube-layout-tabsview-item-border-radius);
  background: var(--cube-layout-tabsview-item-bg);
  color: var(--cube-layout-tabsview-item-color);
  font-size: 11.5px;
  line-height: 1;
  white-space: nowrap;
  cursor: pointer;
  user-select: none;
  transition:
    background-color var(--el-transition-duration-fast),
    border-color var(--el-transition-duration-fast),
    color var(--el-transition-duration-fast);

  &:hover {
    background: var(--cube-layout-tabsview-item-hover-bg);
    color: var(--el-text-color-primary);
  }

  &.is-active {
    border-color: var(--cube-layout-tabsview-item-border-color);
    background: var(--cube-layout-tabsview-item-active-bg);
    color: var(--cube-layout-tabsview-item-active-color);
    font-weight: 550;
    box-shadow: 0 1px 2px color-mix(in srgb, var(--el-text-color-primary) 4%, transparent);

    .vue-tab-icon {
      color: var(--el-color-primary);
    }
  }

  &:focus-visible {
    outline: 2px solid var(--el-color-primary);
    outline-offset: 1px;
  }
}

.vue-tab-icon {
  flex: none;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}

.vue-tab-title {
  overflow: hidden;
  text-overflow: ellipsis;
}

.vue-tab-close {
  display: grid;
  place-items: center;
  width: 16px;
  height: 16px;
  flex: none;
  margin-right: -3px;
  padding: 0;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: var(--el-text-color-placeholder);
  font-size: 10px;
  cursor: pointer;

  &:hover {
    background: var(--el-fill-color-dark);
    color: var(--el-text-color-primary);
  }
}

@media (max-width: 760px) {
  .vue-tabs-scroll {
    padding: 7px 14px 0;
  }

  .vue-tab {
    height: 28px;
    padding: 0 9px;
  }
}
</style>
