<script setup lang="ts">
import ModeSwitcher from '@newlifex/cube-vue/core/components/ModeSwitcher.vue';
import ThemeSwitcher from '@newlifex/cube-vue/core/components/ThemeSwitcher.vue';
import LayoutSwitcher from '@newlifex/cube-vue/core/components/LayoutSwitcher.vue';
import LanguageSwitch from '@newlifex/cube-vue/core/components/LanguageSwitch.vue';
import LogoBrand from '@newlifex/cube-vue/core/components/LogoBrand.vue';
import UserProfile from '@newlifex/cube-vue/core/components/UserProfile.vue';
import TenantSwitcher from '@newlifex/cube-vue/core/components/TenantSwitcher.vue';

defineProps<{
  /** 手机端显示菜单按钮 */
  mobile?: boolean;
}>();

defineEmits<{
  /** 切换手机端抽屉菜单 */
  (e: 'toggle-mobile'): void;
}>();
</script>

<template>
  <header class="navbar">
    <!-- 左侧品牌 -->
    <div class="navbar-left">
      <button
        v-if="mobile"
        type="button"
        class="navbar-menu-btn"
        aria-label="menu"
        data-cy="mobile-menu"
        @click="$emit('toggle-mobile')"
      >
        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
          <line x1="3" y1="6" x2="21" y2="6" />
          <line x1="3" y1="12" x2="21" y2="12" />
          <line x1="3" y1="18" x2="21" y2="18" />
        </svg>
      </button>
      <LogoBrand />
    </div>

    <!-- 中间菜单 -->
    <div class="navbar-center"></div>

    <!-- 右侧用户 -->
    <div class="navbar-right">
      <!-- 模式切换（太阳/月亮） -->
      <ModeSwitcher />

      <!-- 主题选择器（调色盘） -->
      <ThemeSwitcher />

      <!-- 布局切换 -->
      <LayoutSwitcher />
      <LanguageSwitch />

      <!-- 租户切换（对齐 ACE 右上角租户菜单）：多租户未开启时不渲染 -->
      <TenantSwitcher />

      <UserProfile variant="navbar" />
    </div>
  </header>
</template>

<style lang="scss" scoped>
$brand-width: 220px;

.navbar {
  --navbar-bg: color-mix(in srgb, var(--el-bg-color-overlay) 82%, transparent);
  --navbar-border: var(--el-border-color-lighter);
  --navbar-text: var(--el-text-color-regular);
  --navbar-text-hover: var(--el-text-color-primary);
  --navbar-text-muted: var(--el-text-color-secondary);
  --navbar-hover-bg: var(--el-color-primary-light-9);

  display: flex;
  align-items: center;
  height: 56px;
  background: var(--navbar-bg);
  backdrop-filter: blur(14px);
  -webkit-backdrop-filter: blur(14px);
  border-bottom: 1px solid var(--navbar-border);
  box-shadow: 0 1px 6px var(--el-box-shadow-lighter);
}

.navbar-left {
  width: $brand-width;
  height: 56px;
  flex-shrink: 0;
  display: flex;
  align-items: center;
}

.navbar-menu-btn {
  display: none;
  align-items: center;
  justify-content: center;
  width: 40px;
  height: 40px;
  margin-left: 8px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-regular);
  cursor: pointer;
}

.navbar-menu-btn:hover {
  background: var(--el-fill-color-light);
}

@media (max-width: 768px) {
  .navbar-left {
    width: auto;
  }

  .navbar-menu-btn {
    display: inline-flex;
  }

  /* 窄屏只保留租户图标：名称与下拉箭头隐藏，避免挤占头像与通知 */
  .navbar-right :deep(.tenant-label),
  .navbar-right :deep(.tenant-chevron) {
    display: none;
  }

  .navbar-right :deep(.tenant-trigger) {
    padding: 0 8px;
  }

  .navbar-right {
    gap: 6px;
    padding-right: 10px;
  }
}

.navbar-center {
  flex: 1;
  height: 56px;
  overflow: hidden;
  min-width: 0;
}

.navbar-right {
  display: flex;
  align-items: center;
  gap: 12px;
  padding-right: 20px;
  flex-shrink: 0;
  height: 56px;
}
</style>
