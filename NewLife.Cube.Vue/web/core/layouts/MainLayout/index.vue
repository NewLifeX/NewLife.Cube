<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue';
import { useI18n } from 'vue-i18n';
import { storeToRefs } from 'pinia';
import Navbar from './Navbar/index.vue';
import Content from './Content/index.vue';
import Sider from './Sider/index.vue';
import { useUserStore } from '@newlifex/cube-vue/core/stores/user';
import { useMenuStore, type TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import { getDefaultExpandedMenuId } from '@newlifex/cube-vue/core/utils/menuHelpers';

const { t } = useI18n();
const userStore = useUserStore();
const { treeMenus, activeMenu } = storeToRefs(useMenuStore());
const collapsed = ref(false);
/** 手机端侧栏抽屉开关 */
const mobileOpen = ref(false);
const isMobile = ref(false);
const navbarHeight = 56;

/** 断点与 CubeTable/设计规范保持一致：≤768px 进入抽屉布局 */
function updateMobile(): void {
  isMobile.value = window.innerWidth <= 768;
  if (!isMobile.value) mobileOpen.value = false;
}

const menuWidth = computed(() => collapsed.value ? 64 : 240);

/** 首页时默认展开的分组（对齐 ACE：进后台首页即展开最前面第一组菜单） */
const defaultExpandedId = computed(() =>
  getDefaultExpandedMenuId(treeMenus.value ?? [], activeMenu.value as TreeMenuItem | undefined),
);
const paddingStyle = computed(() => ({
  paddingLeft: isMobile.value ? '0px' : `${menuWidth.value}px`,
  paddingTop: `${navbarHeight}px`,
}));

onMounted(() => {
  updateMobile();
  window.addEventListener('resize', updateMobile);
});
onUnmounted(() => window.removeEventListener('resize', updateMobile));
</script>

<template>
  <div class="layout" :class="{ 'layout-mobile': isMobile }">
    <div class="layoutNavbar">
      <Navbar
        :currentUser="userStore.userInfo"
        :logout="userStore.logout"
        :collapsed="collapsed"
        :mobile="isMobile"
        @toggle-mobile="mobileOpen = !mobileOpen"
      />
    </div>
    <div class="layoutMain">
      <div
        v-if="isMobile && mobileOpen"
        class="layout-mobile-mask"
        @click="mobileOpen = false"
      ></div>
      <div
        class="layoutSidebar"
        :class="{ 'is-mobile': isMobile, 'is-open': mobileOpen }"
        :style="{ paddingTop: navbarHeight + 'px', width: menuWidth + 'px' }"
      >
        <div class="layoutSidebarHead">
          <div class="layoutSidebarTitle">
            <span class="layoutSidebarTitleIcon">
              <svg
                width="14"
                height="14"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                stroke-width="2"
                stroke-linecap="round"
                stroke-linejoin="round"
              >
                <rect x="3" y="3" width="7" height="7" rx="1.2" />
                <rect x="14" y="3" width="7" height="7" rx="1.2" />
                <rect x="3" y="14" width="7" height="7" rx="1.2" />
                <rect x="14" y="14" width="7" height="7" rx="1.2" />
              </svg>
            </span>
            <span v-if="!collapsed" class="layoutSidebarTitleText">{{ t('menu.sidebarTitle') }}</span>
          </div>
          <button
            class="layoutSidebarCollapse"
            :title="collapsed ? t('topBar.expandMenu') : t('topBar.collapseMenu')"
            @click="collapsed = !collapsed"
          >
            <svg
              :class="['layoutSidebarCollapseIcon', { 'is-collapsed': collapsed }]"
              width="16"
              height="16"
              viewBox="0 0 16 16"
              fill="none"
              stroke="currentColor"
              stroke-width="1.6"
              stroke-linecap="round"
              stroke-linejoin="round"
            >
              <path d="M10 3L5 8L10 13" />
            </svg>
          </button>
        </div>
        <Sider :default-expanded-id="defaultExpandedId" />
      </div>
      <div class="layoutContent" :style="paddingStyle" @click="mobileOpen = false">
        <div class="layoutContentWrapper">
          <Content>
            <slot></slot>
          </Content>
        </div>
      </div>
    </div>
  </div>
</template>

<style lang="scss" scoped>
$nav-size-height: 56px;

.layout {
  width: 100%;
  height: 100%;
  min-height: 100vh;
  background:
    radial-gradient(ellipse 70% 50% at 15% 5%, var(--el-color-primary-light-9) 0%, transparent 55%),
    radial-gradient(ellipse 50% 40% at 85% 95%, var(--el-fill-color-light) 0%, transparent 55%),
    linear-gradient(
      180deg,
      var(--el-bg-color-page) 0%,
      var(--el-fill-color-light) 50%,
      var(--el-bg-color-page) 100%
    );
}

.layoutNavbar {
  position: fixed;
  width: 100%;
  top: 0;
  left: 0;
  height: $nav-size-height;
  z-index: 100;
}

.layoutMain {
  .layoutSidebar {
    position: fixed;
    height: 100%;
    top: 0;
    left: 0;
    z-index: 99;
    box-sizing: border-box;
    transition: width 0.3s cubic-bezier(0.4, 0, 0.2, 1), transform 0.25s ease;
  }

  .layoutSidebar {
    display: flex;
    flex-direction: column;
    overflow: hidden;
  }

  .layoutSidebar.is-mobile {
    width: 240px !important;
    transform: translateX(-100%);
    box-shadow: 8px 0 24px var(--el-box-shadow-light);
  }

  // 侧栏头部：标题 + 折叠按钮（对齐 ACE 的 sidebar header）
  .layoutSidebarHead {
    display: flex;
    align-items: center;
    gap: 8px;
    height: 48px;
    padding: 0 12px 0 16px;
    box-sizing: border-box;
    border-bottom: 1px solid var(--el-border-color-lighter);
    flex-shrink: 0;
  }

  .layoutSidebarTitle {
    display: flex;
    align-items: center;
    gap: 8px;
    flex: 1;
    min-width: 0;
  }

  .layoutSidebarTitleIcon {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 24px;
    height: 24px;
    border-radius: 7px;
    background: linear-gradient(135deg, var(--el-color-primary-light-8) 0%, var(--el-color-primary-light-9) 100%);
    color: var(--el-color-primary);
    flex-shrink: 0;
  }

  .layoutSidebarTitleText {
    font-size: 13px;
    font-weight: 600;
    color: var(--el-text-color-primary);
    letter-spacing: 0.02em;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .layoutSidebarCollapse {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 26px;
    height: 26px;
    padding: 0;
    border: 1px solid var(--el-border-color-lighter);
    border-radius: 7px;
    background: transparent;
    color: var(--el-text-color-secondary);
    cursor: pointer;
    flex-shrink: 0;
    transition:
      background 0.16s ease,
      color 0.16s ease,
      border-color 0.16s ease;

    &:hover {
      background: var(--el-color-primary-light-9);
      border-color: var(--el-color-primary-light-7);
      color: var(--el-color-primary);
    }
  }

  .layoutSidebarCollapseIcon {
    transition: transform 0.24s cubic-bezier(0.4, 0, 0.2, 1);

    &.is-collapsed {
      transform: rotate(180deg);
    }
  }

  .layoutSidebar.is-mobile.is-open {
    transform: translateX(0);
  }

  .layout-mobile-mask {
    position: fixed;
    inset: 0;
    z-index: 98;
    background: color-mix(in srgb, var(--el-text-color-primary) 32%, transparent);
  }

  .layoutContent {
    min-height: 100vh;
    height: 100vh;
    transition: padding-left 0.3s cubic-bezier(0.4, 0, 0.2, 1);
    box-sizing: border-box;
    padding-right: 12px;
    padding-bottom: 12px;
  }

  .layoutContentWrapper {
    height: 100%;
    /* 使用 Element Plus 主题 token 替代未定义的 --mainlayout-surface，自动跟随主题切换 */
    background: var(--el-bg-color-overlay);
    backdrop-filter: blur(12px);
    -webkit-backdrop-filter: blur(12px);
    border-radius: var(--el-border-radius-base);
    padding: 24px 16px 0 24px;
    box-sizing: border-box;
    /* 使用 --el-border-color-light 替代未定义的 --mainlayout-surface-border */
    border: 1px solid var(--el-border-color-light);
    /* 使用 --el-box-shadow-light 替代未定义的 --mainlayout-shadow-soft */
    box-shadow:
      0 4px 24px var(--el-box-shadow-light),
      0 1px 3px var(--el-box-shadow-light);
  }
}

@media (max-width: 768px) {
  .layoutMain {
    .layoutContent {
      padding-right: 0;
      padding-bottom: 0;
    }

    .layoutContentWrapper {
      border-radius: 0;
      padding: 16px 12px 0;
      border-left: 0;
      border-right: 0;
    }
  }
}
</style>
