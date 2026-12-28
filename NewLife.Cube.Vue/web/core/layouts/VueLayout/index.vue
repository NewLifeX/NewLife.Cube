<template>
  <!--
    新统一壳层：主题只换令牌，壳层结构与尺寸固定。
    尺寸由 html[data-skin-density] 的 --el-* / --cube-* 契约驱动；
    ConfigProvider 只负责把舒适 / 紧凑映射为 EP 官方 size。
  -->
  <el-config-provider :size="elSize">
    <div class="vue-layout" :class="{ 'is-collapsed': collapsed && !isMobile }">
      <div v-if="isMobile && mobileOpen" class="vue-mobile-mask" @click="closeMobile"></div>
      <VueSidebar
        :collapsed="collapsed"
        :is-mobile="isMobile"
        :mobile-open="mobileOpen"
        @toggle="toggleCollapsed"
        @navigate="closeMobile"
      />

      <main class="vue-main">
        <VueTopbar
          :is-mobile="isMobile"
          :collapsed="collapsed"
          @toggle-sidebar="toggleCollapsed"
          @toggle-mobile="toggleMobile"
        />
        <VueTabs />
        <div id="tab-content-host" class="vue-content">
          <div class="vue-content-scroll">
            <UserNav />
            <slot></slot>
          </div>
        </div>
      </main>

      <AppearanceDrawer />
    </div>
  </el-config-provider>
</template>

<script setup lang="ts">
/**
 * VueLayout — 新皮肤的唯一壳层。
 *
 * 由旧高密度 ConsoleLayout 的交互经验重做，但按已确认的新设计固定尺寸与视觉：
 * 左侧 232 / 折叠 76，顶栏 64，页签 42，内容留白 24。
 * 菜单、页签、通知、账户、搜索全部复用现有框架数据与组件。
 */
import AppearanceDrawer from './AppearanceDrawer.vue';
import VueSidebar from './VueSidebar.vue';
import VueTopbar from './VueTopbar.vue';
import VueTabs from './VueTabs.vue';
import UserNav from '../../components/UserNav.vue';
import { useVueShell } from './composables/useVueShell';

defineOptions({ name: 'VueLayout' });

const { elSize, collapsed, isMobile, mobileOpen, toggleCollapsed, toggleMobile, closeMobile } = useVueShell();
</script>

<style scoped lang="scss">
.vue-layout {
  display: flex;
  height: 100vh;
  height: 100dvh;
  min-width: 0;
  overflow: hidden;
  background: var(--el-bg-color-page);
  color: var(--el-text-color-primary);
  font-family: var(--el-font-family);
  font-size: var(--el-font-size-base);
}

.vue-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  min-width: 0;
  min-height: 0;
  overflow: hidden;
}

.vue-content {
  position: relative;
  display: flex;
  flex: 1;
  flex-direction: column;
  min-height: 0;
  overflow: hidden;
  background: var(--el-bg-color-page);
}

.vue-content-scroll {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  box-sizing: border-box;
  padding: var(--cube-layout-content-padding);
  overflow: auto;
  scroll-behavior: auto;
}

.vue-mobile-mask {
  position: fixed;
  inset: 0;
  z-index: 1000;
  background: var(--el-overlay-color-lighter);
}

@media (max-width: 760px) {
  .vue-content-scroll {
    gap: 12px;
    padding: 16px 14px 22px;
  }
}
</style>
