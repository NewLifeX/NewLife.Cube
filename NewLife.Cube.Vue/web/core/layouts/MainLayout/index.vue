<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue';
import Navbar from './Navbar/index.vue';
import Content from './Content/index.vue';
import Sider from './Sider/index.vue';
import { useUserStore } from '@newlifex/cube-vue/core/stores/user';

const userStore = useUserStore();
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
        <Sider />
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

  .layoutSidebar.is-mobile {
    width: 240px !important;
    transform: translateX(-100%);
    box-shadow: 8px 0 24px var(--el-box-shadow-light);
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
