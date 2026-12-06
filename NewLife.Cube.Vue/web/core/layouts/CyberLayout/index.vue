<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute } from 'vue-router';
import { useMenuStore, type TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import { useNarrowScreen } from '@newlifex/cube-vue/core/composables/useNarrowScreen';
import Sidebar from './Sidebar/index.vue';

const route = useRoute();
const menuStore = useMenuStore();
const narrow = useNarrowScreen();
const drawerOpen = ref(false);

const breadcrumbPath = computed(() => {
  const path: Array<{ name: string; title?: string }> = [];
  let current = menuStore.activeMenu as TreeMenuItem | undefined;
  while (current) {
    path.unshift({ name: current.name, title: current.title });
    current = current.parentMenu;
  }
  return path;
});

watch(() => route.path, () => {
  drawerOpen.value = false;
});
</script>

<template>
  <div class="cyber-layout" :class="{ 'is-narrow': narrow, 'is-open': drawerOpen }">
    <div v-if="narrow && drawerOpen" class="cyber-mask" @click="drawerOpen = false" />
    <Sidebar />

    <main class="cyber-content">
      <div class="cyber-bar">
        <button v-if="narrow" type="button" class="cyber-menu" @click="drawerOpen = !drawerOpen">
          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
            <path d="M4 6h16M4 12h16M4 18h16" />
          </svg>
        </button>
        <nav v-if="breadcrumbPath.length" class="cyber-bc">
          <template v-for="(item, idx) in breadcrumbPath" :key="idx">
            <span v-if="idx < breadcrumbPath.length - 1">{{ item.title || item.name }}</span>
            <span v-if="idx < breadcrumbPath.length - 1" class="cyber-sep">/</span>
            <span v-else class="cyber-cur">{{ item.title || item.name }}</span>
          </template>
        </nav>
      </div>
      <slot></slot>
    </main>
  </div>
</template>

<style lang="scss" scoped>
.cyber-layout {
  display: flex;
  height: 100vh;
  overflow: hidden;
  background: var(--el-bg-color);
  color: var(--el-text-color-primary);
  font-family: 'DM Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;
}

.cyber-content {
  flex: 1;
  min-width: 0;
  overflow: auto;
  padding: 16px 20px;
  padding-left: max(20px, env(safe-area-inset-left));
  padding-right: max(20px, env(safe-area-inset-right));
  background:
    radial-gradient(ellipse at 10% 10%, var(--el-color-primary-light-9) 0%, transparent 40%),
    radial-gradient(ellipse at 90% 90%, var(--el-color-info-light-9) 0%, transparent 40%),
    var(--el-bg-color);
  scrollbar-width: thin;
  scrollbar-color: var(--el-border-color) transparent;

  &::-webkit-scrollbar {
    width: 8px;
    height: 8px;
  }
  &::-webkit-scrollbar-track {
    background: transparent;
  }
  &::-webkit-scrollbar-thumb {
    background: var(--el-border-color);
    border-radius: 4px;
  }
}
.cyber-bar {
  display: flex;
  align-items: center;
  gap: 8px;
  min-height: 28px;
  margin-bottom: 8px;
}
.cyber-menu {
  width: 44px;
  height: 44px;
  border: none;
  border-radius: var(--el-border-radius-base);
  background: var(--el-fill-color-light);
  color: var(--el-text-color-primary);
  cursor: pointer;
}
.cyber-bc {
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
.cyber-cur {
  color: var(--el-text-color-primary);
}
.cyber-sep {
  margin: 0 6px;
}
.cyber-mask {
  position: fixed;
  inset: 0;
  z-index: 20;
  background: color-mix(in srgb, var(--el-text-color-primary) 35%, transparent);
}
.cyber-layout.is-narrow :deep(.cyber-sidebar) {
  position: fixed;
  z-index: 30;
  height: 100vh;
  transform: translateX(-105%);
}
.cyber-layout.is-narrow.is-open :deep(.cyber-sidebar) {
  transform: none;
}
</style>