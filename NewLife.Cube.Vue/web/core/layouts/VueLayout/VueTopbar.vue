<script setup lang="ts">
/**
 * 新壳层顶栏：折叠 / 面包屑 / 全局菜单搜索 / 通知 / 外观 / 语言 / 账户。
 * 搜索、通知、账户继续复用框架现有组件，不另建数据源；Ctrl/⌘+K 聚焦搜索框。
 */
import { computed, onMounted, onUnmounted, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRoute } from 'vue-router';
import { Brush, Expand, Fold, Menu } from '@element-plus/icons-vue';
import { useMenuStore } from '../../stores/menu';
import { renderMenuTitle } from '../../utils/menuHelpers';
import SearchBar from '../../components/SearchBar.vue';
import NotificationBell from '../../components/NotificationBell.vue';
import LanguageSwitch from '../../components/LanguageSwitch.vue';
import UserProfile from '../../components/UserProfile.vue';
import { buildBreadcrumb } from '../ConsoleLayout/console.logic';
import { useVueShell } from './composables/useVueShell';

defineOptions({ name: 'VueTopbar' });
const props = withDefaults(defineProps<{ isMobile?: boolean; collapsed?: boolean }>(), {
  isMobile: false,
  collapsed: false,
});
const emit = defineEmits<{ (e: 'toggle-sidebar'): void; (e: 'toggle-mobile'): void }>();

const { t } = useI18n();
const route = useRoute();
const menuStore = useMenuStore();
const { openAppearance } = useVueShell();
const searchHost = ref<HTMLElement | null>(null);

const crumbTitles = computed(() => {
  if (route.path === '/' || route.path === '/home') return [t('userMenu.workbench')];
  const chain = buildBreadcrumb(menuStore.activeMenu ?? undefined).map((item) => renderMenuTitle(item));
  if (chain.length) return chain;
  const metaTitle = route.meta?.title;
  return [typeof metaTitle === 'string' && metaTitle ? metaTitle : t('menu.home')];
});

function toggleSidebar() {
  if (props.isMobile) emit('toggle-mobile');
  else emit('toggle-sidebar');
}

/** Ctrl / ⌘ + K 聚焦顶栏全局搜索；不劫持浏览器其它快捷键。 */
function onGlobalKeydown(event: KeyboardEvent) {
  if (!(event.ctrlKey || event.metaKey) || event.altKey || event.shiftKey) return;
  if (event.key.toLowerCase() !== 'k' || props.isMobile) return;
  const input = searchHost.value?.querySelector<HTMLInputElement>('input');
  if (!input) return;
  event.preventDefault();
  input.focus();
  input.select();
}

onMounted(() => window.addEventListener('keydown', onGlobalKeydown));
onUnmounted(() => window.removeEventListener('keydown', onGlobalKeydown));
</script>

<template>
  <header class="vue-topbar">
    <div class="vue-topbar-left">
      <button
        type="button"
        class="vue-icon-btn"
        :title="isMobile ? t('topBar.expandMenu') : collapsed ? t('topBar.expandMenu') : t('topBar.collapseMenu')"
        :aria-label="isMobile ? t('topBar.expandMenu') : collapsed ? t('topBar.expandMenu') : t('topBar.collapseMenu')"
        @click="toggleSidebar"
      >
        <el-icon v-if="isMobile"><Menu /></el-icon>
        <el-icon v-else><Expand v-if="collapsed" /><Fold v-else /></el-icon>
      </button>
      <nav class="vue-crumbs" :aria-label="t('common.breadcrumb')">
        <template v-for="(title, index) in crumbTitles" :key="`${index}-${title}`">
          <span v-if="index" class="vue-crumb-sep" aria-hidden="true">›</span>
          <span :class="index === crumbTitles.length - 1 ? 'vue-crumb-current' : 'vue-crumb'">{{ title }}</span>
        </template>
      </nav>
    </div>

    <div ref="searchHost" class="vue-global-search">
      <SearchBar mode="box" :placeholder="t('topBar.searchMenu')" />
    </div>

    <div class="vue-topbar-tools">
      <NotificationBell />
      <span class="vue-tool-divider" aria-hidden="true" />
      <button
        type="button"
        class="vue-appearance-btn"
        :title="t('appearance.trigger')"
        :aria-label="t('appearance.trigger')"
        data-testid="open-appearance"
        @click="openAppearance"
      >
        <el-icon><Brush /></el-icon>
        <span>{{ t('appearance.trigger') }}</span>
      </button>
      <div class="vue-language">
        <LanguageSwitch />
      </div>
      <div class="vue-account">
        <UserProfile variant="navbar" show-role />
      </div>
    </div>
  </header>
</template>

<style scoped lang="scss">
.vue-topbar {
  display: grid;
  grid-template-columns: minmax(118px, max-content) minmax(0, 1fr) auto;
  align-items: center;
  gap: 14px;
  height: var(--cube-layout-nav-height);
  flex: 0 0 var(--cube-layout-nav-height);
  box-sizing: border-box;
  padding: 0 22px;
  border-bottom: 1px solid var(--el-border-color);
  background: var(--cube-layout-nav-bg);
}

.vue-topbar-left {
  display: flex;
  align-items: center;
  gap: 7px;
  min-width: 0;
}

.vue-icon-btn {
  display: grid;
  place-items: center;
  width: 32px;
  height: 32px;
  flex: none;
  padding: 0;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-regular);
  font-size: 17px;
  cursor: pointer;

  &:hover {
    background: var(--el-fill-color-light);
    color: var(--el-color-primary);
  }
}

.vue-crumbs {
  display: flex;
  align-items: center;
  gap: 6px;
  min-width: 0;
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  white-space: nowrap;

  > span {
    overflow: hidden;
    text-overflow: ellipsis;
  }
}

.vue-crumb {
  color: var(--el-text-color-secondary);
}

.vue-crumb-sep {
  flex: none;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}

.vue-crumb-current {
  color: var(--el-text-color-primary);
  font-weight: 600;
}

.vue-global-search {
  justify-self: center;
  width: min(310px, 100%);
  min-width: 0;

  :deep(.sb-box:not(:focus-within):has(.sb-input:placeholder-shown))::after {
    content: 'Ctrl K';
    flex: none;
    padding: 1px 5px;
    border: 1px solid var(--el-border-color);
    border-radius: 5px;
    background: var(--el-bg-color);
    color: var(--el-text-color-secondary);
    font-size: 9.5px;
    line-height: 1.55;
  }

  :deep(.sb-wrap) {
    position: relative;
    width: 100%;
  }

  :deep(.sb-box) {
    display: flex;
    align-items: center;
    gap: 8px;
    width: 100%;
    height: 36px;
    box-sizing: border-box;
    padding: 0 9px 0 11px;
    border: 1px solid var(--el-border-color);
    border-radius: 9px;
    background: var(--el-fill-color-light);
    box-shadow: none;
    transition:
      border-color var(--el-transition-duration-fast),
      background-color var(--el-transition-duration-fast),
      box-shadow var(--el-transition-duration-fast);

    &.focused,
    &:focus-within {
      border-color: var(--el-color-primary-light-5);
      background: var(--el-bg-color);
      box-shadow: 0 0 0 3px var(--wb-focus-ring);
    }
  }

  :deep(.sb-icon) {
    flex: none;
    color: var(--el-text-color-secondary);
  }

  :deep(.sb-input) {
    flex: 1;
    width: 100%;
    min-width: 0;
    border: 0;
    outline: none;
    background: transparent;
    color: var(--el-text-color-primary);
    font-family: inherit;
    font-size: 12px;

    &::placeholder {
      color: var(--el-text-color-placeholder);
    }
  }
}

.vue-topbar-tools {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 7px;
  min-width: 0;

  :deep(.action-btn) {
    min-width: 34px;
    height: 34px;
    border-radius: 9px;
    color: var(--el-text-color-regular);
  }

  :deep(.action-btn:hover) {
    background: var(--el-fill-color-light);
    color: var(--el-color-primary);
  }

  :deep(.el-badge) {
    display: inline-flex;
  }

  :deep(.el-badge__content) {
    border: 2px solid var(--cube-layout-nav-bg);
    background: var(--el-color-danger);
    color: var(--el-color-white);
    font-size: 9px;
    height: 17px;
    line-height: 13px;
    padding: 0 5px;
  }
}

.vue-tool-divider {
  width: 1px;
  height: 22px;
  margin: 0 4px;
  background: var(--el-border-color-lighter);
}

.vue-appearance-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 34px;
  padding: 0 9px;
  border: 0;
  border-radius: 9px;
  background: transparent;
  color: var(--el-text-color-regular);
  font-family: inherit;
  font-size: 12px;
  cursor: pointer;
  white-space: nowrap;

  &:hover {
    background: var(--el-fill-color-light);
    color: var(--el-color-primary);
  }

  .el-icon {
    font-size: 15px;
  }
}

.vue-language {
  :deep(.el-dropdown-link) {
    height: 34px;
    padding: 0 8px;
    border-radius: 9px;
    color: var(--el-text-color-regular);
    font-size: 12px;
    white-space: nowrap;
  }

  :deep(.el-dropdown-link:hover) {
    background: var(--el-fill-color-light);
    color: var(--el-color-primary);
  }

  :deep(.el-icon--right) {
    margin-left: 3px;
    font-size: 10px;
  }
}

.vue-account {
  margin-left: 2px;

  :deep(.profile-trigger) {
    gap: 7px;
    height: 38px;
    padding: 0 8px;
    border-radius: 10px;
    color: var(--el-text-color-primary);
  }

  :deep(.profile-trigger:hover),
  :deep(.profile-trigger.active) {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-primary);
  }

  :deep(.avatar-wrapper) {
    width: 30px;
    height: 30px;
    border-radius: 9px;
    background: var(--wb-avatar-admin-bg);
    color: var(--wb-avatar-admin-ink);
    box-shadow: none;
  }

  :deep(.avatar-initial) {
    font-size: 11px;
    font-weight: 600;
  }

  :deep(.profile-username) {
    max-width: 88px;
    overflow: hidden;
    color: var(--el-text-color-primary);
    font-size: 12px;
    font-weight: 600;
    text-overflow: ellipsis;
  }

  :deep(.profile-chevron) {
    color: var(--el-text-color-placeholder);
    font-size: 10px;
  }

  :deep(.profile-dropdown) {
    top: calc(100% + 7px);
    right: 0;
    border: 1px solid var(--el-border-color-lighter);
    border-radius: 14px;
    background: var(--el-bg-color-overlay);
    box-shadow: var(--wb-shadow-pop);
  }

  :deep(.dropdown-item) {
    border-radius: 8px;
    font-size: 12px;
  }
}

@media (max-width: 1280px) {
  .vue-topbar {
    gap: 12px;
    padding: 0 16px;
  }

  .vue-appearance-btn span {
    display: none;
  }

  .vue-appearance-btn {
    width: 34px;
    justify-content: center;
    padding: 0;
  }
}

@media (max-width: 900px) {
  .vue-topbar {
    grid-template-columns: minmax(120px, auto) minmax(160px, 1fr) auto;
  }

  .vue-language {
    display: none;
  }
}

@media (max-width: 760px) {
  .vue-topbar {
    grid-template-columns: auto minmax(0, 1fr) auto;
    height: 56px;
    flex-basis: 56px;
    gap: 7px;
    padding: 0 11px;
  }

  .vue-global-search,
  .vue-tool-divider {
    display: none;
  }

  .vue-topbar-left {
    min-width: 0;
    gap: 6px;
  }

  .vue-crumbs {
    font-size: 11.5px;
  }

  .vue-topbar-tools {
    gap: 2px;
  }

  .vue-account :deep(.profile-username),
  .vue-account :deep(.profile-chevron) {
    display: none;
  }

  .vue-account {
    margin-left: 0;
  }

  .vue-account :deep(.profile-trigger) {
    padding: 0 3px;
    height: 36px;
  }
}
</style>
