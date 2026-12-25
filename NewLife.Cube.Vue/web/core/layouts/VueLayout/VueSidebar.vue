<script setup lang="ts">
/**
 * 新壳层侧栏：232px / 折叠 76px。菜单数据、路由跳转复用框架 store，
 * 图标与激活判断复用 ConsoleLayout 的纯逻辑（不复制第二套菜单数据）。
 */
import { computed, onMounted, reactive, watch } from 'vue';
import { ArrowDown, ArrowRight, HomeFilled, MagicStick } from '@element-plus/icons-vue';
import { useSiteStore } from '../../stores/site';
import { useI18n } from 'vue-i18n';
import { useRoute, useRouter } from 'vue-router';
import LogoBrand from '../../components/LogoBrand.vue';
import TenantSwitcher from '../../components/TenantSwitcher.vue';
import { useMenuStore, type TreeMenuItem } from '../../stores/menu';
import { useAiEnabled } from '../../composables/useAiEnabled';
import { openMenuTab } from '../../utils/menuTab';
import { renderMenuTitle } from '../../utils/menuHelpers';
import {
  filterVisibleMenus,
  hasVisibleChildren,
  isMenuActive,
  isUnderGroup,
  menuTitleOf,
  resolveMenuIcon,
  visibleChildren,
} from '../ConsoleLayout/console.logic';

defineOptions({ name: 'VueSidebar' });
defineProps<{ collapsed?: boolean; isMobile?: boolean; mobileOpen?: boolean }>();
const emit = defineEmits<{ (e: 'toggle'): void; (e: 'navigate'): void }>();

const { t } = useI18n();
const route = useRoute();
const router = useRouter();
const menuStore = useMenuStore();
const siteStore = useSiteStore();
const menuGroups = computed(() => filterVisibleMenus(menuStore.treeMenus ?? []));
const versionText = computed(() => siteStore.config?.version || t('layout.version'));
const aiEnabled = useAiEnabled();

function openAi() {
  window.dispatchEvent(new Event('cube-ai-open'));
}

onMounted(() => {
  void siteStore.load();
});
const openMap = reactive<Record<string, boolean>>({});
const isHomeActive = computed(() => route.path === '/' || route.path === '/home');

function goHome() {
  router.push('/').catch(() => {});
  emit('navigate');
}

/** 默认展开分组，让常用入口在首屏可见；用户仍可手动收起。 */
function isOpen(group: TreeMenuItem): boolean {
  return openMap[String(group.id)] ?? true;
}

function toggleGroup(group: TreeMenuItem) {
  openMap[String(group.id)] = !isOpen(group);
}

function selectLeaf(menu: TreeMenuItem) {
  openMenuTab({ url: menu.path, title: renderMenuTitle(menu) });
  menuStore.setActiveMenu(menu);
  emit('navigate');
}

function activate(menu: TreeMenuItem) {
  if (hasVisibleChildren(menu)) toggleGroup(menu);
  else selectLeaf(menu);
}

watch(
  () => menuStore.activeMenu?.id,
  () => {
    const current = menuStore.activeMenu;
    if (!current) return;
    for (const group of menuGroups.value) {
      if (group.id === current.id || isUnderGroup(group, current)) openMap[String(group.id)] = true;
    }
  },
  { immediate: true },
);
</script>

<template>
  <aside
    class="vue-sidebar"
    :class="{ 'is-collapsed': collapsed && !isMobile, 'is-mobile': isMobile, 'is-mobile-open': mobileOpen }"
    :aria-label="t('menu.navigation')"
  >
    <div class="vue-brand">
      <LogoBrand
        :collapsed="collapsed && !isMobile"
        :logo-height="30"
        :subtitle="collapsed && !isMobile ? '' : t('layout.brandSubtitle')"
      />
    </div>

    <div v-show="!collapsed && !isMobile" class="vue-tenant">
      <TenantSwitcher />
    </div>

    <nav class="vue-nav" :aria-label="t('menu.sidebarTitle')">
      <button
        type="button"
        class="vue-nav-item vue-home-item"
        :class="{ 'is-active': isHomeActive }"
        :title="collapsed && !isMobile ? t('menu.home') : ''"
        @click="goHome"
      >
        <span class="vue-nav-icon"><el-icon><HomeFilled /></el-icon></span>
        <span class="vue-nav-text">{{ t('menu.home') }}</span>
      </button>

      <div v-for="group in menuGroups" :key="group.id" class="vue-nav-group">
        <template v-if="hasVisibleChildren(group)">
          <button
            type="button"
            class="vue-group-head"
            :class="{ 'is-open': isOpen(group), 'is-active': isUnderGroup(group, menuStore.activeMenu ?? undefined) }"
            :title="collapsed && !isMobile ? menuTitleOf(group) : ''"
            :aria-expanded="isOpen(group)"
            @click="toggleGroup(group)"
          >
            <span class="vue-nav-icon">
              <el-icon><component :is="resolveMenuIcon(group.icon, 'Folder')" /></el-icon>
            </span>
            <span class="vue-nav-text">{{ menuTitleOf(group) }}</span>
            <el-icon class="vue-nav-arrow"><ArrowDown /></el-icon>
          </button>

          <div v-show="isOpen(group)" class="vue-subnav">
            <template v-for="child in visibleChildren(group)" :key="child.id">
              <template v-if="visibleChildren(child).length">
                <div class="vue-subgroup-title">{{ menuTitleOf(child) }}</div>
                <button
                  v-for="leaf in visibleChildren(child)"
                  :key="leaf.id"
                  type="button"
                  class="vue-nav-item vue-nav-leaf"
                  :class="{ 'is-active': isMenuActive(leaf, menuStore.activeMenu ?? undefined) }"
                  :title="collapsed && !isMobile ? menuTitleOf(leaf) : ''"
                  @click="selectLeaf(leaf)"
                >
                  <span class="vue-nav-icon">
                    <el-icon><component :is="resolveMenuIcon(leaf.icon, 'Document')" /></el-icon>
                  </span>
                  <span class="vue-nav-text">{{ menuTitleOf(leaf) }}</span>
                </button>
              </template>
              <button
                v-else
                type="button"
                class="vue-nav-item"
                :class="{ 'is-active': isMenuActive(child, menuStore.activeMenu ?? undefined) }"
                :title="collapsed && !isMobile ? menuTitleOf(child) : ''"
                @click="selectLeaf(child)"
              >
                <span class="vue-nav-icon">
                  <el-icon><component :is="resolveMenuIcon(child.icon, 'Document')" /></el-icon>
                </span>
                <span class="vue-nav-text">{{ menuTitleOf(child) }}</span>
              </button>
            </template>
          </div>
        </template>

        <button
          v-else
          type="button"
          class="vue-nav-item"
          :class="{ 'is-active': isMenuActive(group, menuStore.activeMenu ?? undefined) }"
          :title="collapsed && !isMobile ? menuTitleOf(group) : ''"
          @click="selectLeaf(group)"
        >
          <span class="vue-nav-icon">
            <el-icon><component :is="resolveMenuIcon(group.icon, 'Folder')" /></el-icon>
          </span>
          <span class="vue-nav-text">{{ menuTitleOf(group) }}</span>
        </button>
      </div>

      <div v-if="!menuGroups.length" class="vue-nav-empty">{{ t('layout.menuEmpty') }}</div>
    </nav>

    <div class="vue-sidebar-foot">
      <button
        v-if="aiEnabled"
        type="button"
        class="vue-ai-entry"
        :title="t('layout.aiAssistant')"
        @click="openAi"
      >
        <span class="vue-ai-mark"><el-icon><MagicStick /></el-icon></span>
        <span v-if="!(collapsed && !isMobile)" class="vue-ai-copy">
          <strong>{{ t('layout.aiAssistant') }}</strong>
          <span>{{ t('layout.aiAssistantHint') }}</span>
        </span>
        <el-icon v-if="!(collapsed && !isMobile)" class="vue-ai-arrow"><ArrowRight /></el-icon>
      </button>
      <div v-if="!(collapsed && !isMobile)" class="vue-sidebar-meta">{{ versionText }}</div>
    </div>

    <button
      v-if="isMobile"
      type="button"
      class="vue-mobile-close"
      :aria-label="t('layout.collapseMenu')"
      @click="emit('navigate')"
    >
      ×
    </button>
  </aside>
</template>

<style scoped lang="scss">
.vue-sidebar {
  position: relative;
  z-index: 4;
  display: flex;
  flex-direction: column;
  width: var(--cube-layout-sidebar-width);
  flex: 0 0 var(--cube-layout-sidebar-width);
  height: 100%;
  min-height: 0;
  box-sizing: border-box;
  border-right: 1px solid var(--cube-layout-sidebar-border-color);
  background: var(--cube-layout-sidebar-bg);
  transition:
    width var(--cube-layout-transition-duration) var(--cube-layout-transition-timing),
    flex-basis var(--cube-layout-transition-duration) var(--cube-layout-transition-timing);

  &.is-collapsed {
    width: var(--cube-layout-sidebar-collapsed-width);
    flex-basis: var(--cube-layout-sidebar-collapsed-width);
  }
}

.vue-brand {
  display: flex;
  align-items: center;
  height: var(--cube-layout-sidebar-logo-height);
  flex: none;
  padding: 0 17px;
  overflow: hidden;

  :deep(.logo-img-wrap) {
    border-radius: 10px;
    background: var(--el-color-primary-light-9);
  }

  :deep(.logo-title) {
    color: var(--el-text-color-primary);
    font-size: 16px;
    font-weight: 700;
    letter-spacing: -0.01em;
  }
}

.is-collapsed .vue-brand {
  justify-content: center;
  padding: 0;

  :deep(.logo-title) {
    display: none;
  }
}

.vue-tenant {
  flex: none;
  padding: 0 13px 10px;

  :deep(.tenant-switcher) {
    display: block;
    width: 100%;
  }

  :deep(.tenant-trigger) {
    display: flex;
    width: 100%;
    max-width: none;
    height: 34px;
    box-sizing: border-box;
    justify-content: flex-start;
    gap: 7px;
    padding: 0 11px;
    border: 1px solid var(--el-border-color-lighter);
    border-radius: 9px;
    background: var(--el-fill-color-light);
    color: var(--el-text-color-regular);
    font-size: 12px;
    font-weight: 500;
  }

  :deep(.tenant-trigger svg:first-child) {
    width: 13px;
    height: 13px;
    color: var(--el-text-color-secondary);
  }

  :deep(.tenant-label) {
    flex: 1;
    max-width: none;
    text-align: left;
    font-size: 11.5px;
  }

  :deep(.tenant-chevron) {
    color: var(--el-text-color-secondary);
  }

  :deep(.tenant-dropdown) {
    left: 0;
    right: auto;
    min-width: 100%;
    border-radius: 12px;
    box-shadow: var(--wb-shadow-pop);
  }
}

.vue-nav {
  flex: 1;
  min-height: 0;
  padding: 6px 10px 14px;
  overflow-x: hidden;
  overflow-y: auto;

  &::-webkit-scrollbar {
    width: 4px;
  }
}

.vue-nav-group + .vue-nav-group {
  margin-top: 2px;
}

.vue-home-item {
  margin: 1px 0 5px;
  min-height: 38px;
  color: var(--el-text-color-regular);
  font-size: 12.5px;
}

.vue-group-head,
.vue-nav-item {
  position: relative;
  display: flex;
  align-items: center;
  gap: 9px;
  width: 100%;
  min-height: 38px;
  box-sizing: border-box;
  padding: 0 11px;
  border: 0;
  border-radius: var(--cube-layout-menu-item-border-radius);
  background: transparent;
  color: var(--el-text-color-regular);
  font: inherit;
  font-size: 12.5px;
  font-weight: 400;
  line-height: 1.35;
  text-align: left;
  cursor: pointer;
  transition:
    background-color var(--el-transition-duration-fast),
    color var(--el-transition-duration-fast);

  &:hover {
    background: var(--cube-layout-menu-item-hover-bg);
    color: var(--el-text-color-primary);
  }

  &.is-active {
    background: var(--cube-layout-menu-item-active-bg);
    color: var(--cube-layout-menu-item-active-color);
    font-weight: 600;

    &::before {
      content: '';
      position: absolute;
      left: 0;
      top: 9px;
      bottom: 9px;
      width: 3px;
      border-radius: 0 3px 3px 0;
      background: var(--el-color-primary);
    }

    .vue-nav-icon {
      color: var(--cube-layout-menu-icon-active-color);
    }
  }
}

.vue-group-head {
  min-height: 34px;
  margin-top: 5px;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 0.02em;

  .vue-nav-icon {
    width: 19px;
    font-size: 13px;
  }

  &.is-open {
    color: var(--el-text-color-regular);
  }

  &.is-active {
    background: transparent;
    color: var(--el-text-color-regular);

    &::before {
      display: none;
    }

    .vue-nav-icon {
      color: var(--cube-layout-menu-icon-active-color);
    }
  }
}

.vue-nav-arrow {
  margin-left: auto;
  color: var(--el-text-color-placeholder);
  font-size: 10px;
  transition: transform var(--el-transition-duration-fast);

  .is-open > & {
    transform: rotate(180deg);
  }
}

.vue-nav-icon {
  display: grid;
  place-items: center;
  width: 18px;
  height: 18px;
  flex: none;
  color: var(--el-text-color-secondary);
  font-size: 15px;
}

.vue-nav-text {
  flex: 1;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.vue-subnav {
  display: flex;
  flex-direction: column;
  gap: 1px;
  padding: 1px 0 4px;
}

.vue-nav-item {
  min-height: 38px;
  padding-left: 12px;
  color: var(--cube-layout-menu-item-color);
  font-size: 12.5px;
}

.vue-nav-leaf {
  padding-left: 29px;

  .vue-nav-icon {
    width: 16px;
    font-size: 13px;
  }
}

.vue-subgroup-title {
  padding: 9px 12px 3px 29px;
  color: var(--el-text-color-placeholder);
  font-size: 10.5px;
  letter-spacing: 0.02em;
}

.vue-nav-empty {
  padding: 24px 8px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  text-align: center;
}

.is-collapsed {
  .vue-nav {
    padding-left: 9px;
    padding-right: 9px;
  }

  .vue-group-head,
  .vue-nav-item {
    justify-content: center;
    padding-left: 0;
    padding-right: 0;
    gap: 0;
  }

  .vue-nav-text,
  .vue-nav-arrow,
  .vue-subgroup-title {
    display: none;
  }

  .vue-nav-leaf {
    padding-left: 0;
  }

  .vue-nav-icon {
    width: 20px;
    font-size: 16px;
  }

  .vue-group-head {
    min-height: 28px;
    margin-top: 6px;
    opacity: 0.72;

    .vue-nav-icon {
      width: 16px;
      font-size: 12px;
    }
  }

  .vue-group-head.is-active {
    opacity: 1;

    &::after {
      content: '';
      position: absolute;
      right: 6px;
      top: 50%;
      width: 4px;
      height: 4px;
      border-radius: 50%;
      background: var(--el-color-primary);
      transform: translateY(-50%);
    }
  }
}

.vue-sidebar-foot {
  flex: none;
  padding: 10px 12px 13px;
}

.vue-ai-entry {
  display: flex;
  align-items: center;
  gap: 8px;
  width: 100%;
  padding: 8px 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-primary);
  font: inherit;
  text-align: left;
  cursor: pointer;
}

.vue-ai-entry:hover {
  border-color: var(--el-color-primary-light-5);
  background: var(--el-color-primary-light-9);
}

.vue-ai-mark {
  display: grid;
  place-items: center;
  width: 28px;
  height: 28px;
  border-radius: 8px;
  background: var(--el-color-primary-light-8);
  color: var(--el-color-primary);
}

.vue-ai-copy {
  display: flex;
  flex: 1;
  flex-direction: column;
  min-width: 0;
}

.vue-ai-copy strong {
  font-size: 12px;
}

.vue-ai-copy span {
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
}

.vue-ai-arrow {
  color: var(--el-text-color-secondary);
}

.vue-sidebar-meta {
  padding-top: 10px;
  color: var(--el-text-color-placeholder);
  font-size: 10px;
  text-align: center;
}

.is-collapsed .vue-ai-entry {
  justify-content: center;
  padding: 8px 0;
}

.vue-mobile-close {
  display: none;
}

@media (max-width: 992px) {
  .vue-sidebar {
    position: fixed;
    inset: 0 auto 0 0;
    z-index: 1001;
    width: 264px;
    max-width: 84vw;
    flex-basis: 264px;
    transform: translateX(-100%);
    box-shadow: var(--wb-shadow-pop);
    transition: transform var(--cube-layout-transition-duration) var(--cube-layout-transition-timing);

    &.is-mobile-open {
      transform: translateX(0);
    }
  }

  .vue-brand {
    padding-left: 18px;
  }

  .vue-mobile-close {
    position: absolute;
    top: 14px;
    right: 9px;
    display: grid;
    place-items: center;
    width: 28px;
    height: 28px;
    border: 0;
    border-radius: 8px;
    background: transparent;
    color: var(--el-text-color-secondary);
    font-size: 18px;
    cursor: pointer;
  }
}
</style>
