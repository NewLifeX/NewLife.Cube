<template>
  <div class="loading-container">
    <div class="loading-spinner"></div>
    <div class="loading-text">{{ t('common.systemLoading') }}</div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRoute, useRouter } from 'vue-router';
import { isRoutesInitialized } from '../microAppRouter';
import { useMenuStore } from '../stores/menu';
import { registerMenuRoutes } from '../utils/menuRoutes';
import { getAccessToken } from '../utils/token';

const route = useRoute();
const router = useRouter();
const menuStore = useMenuStore();
const { t } = useI18n();
let checkInterval: number;
let initializing = false;

function redirectToOriginalTarget(redirectPath: string) {
  const target = router.resolve(redirectPath);
  const location = {
    path: target.path,
    query: target.query,
    hash: target.hash,
    force: true,
  } as any;

  router.replace(location).finally(() => {
    window.setTimeout(() => {
      if (
        router.currentRoute.value.name === 'DefaultEntity' &&
        router.currentRoute.value.path === target.path
      ) {
        router.replace(location);
      }
    }, 100);
  });
}

onMounted(() => {
  // 每500ms检查一次微应用与菜单路由是否初始化完成
  checkInterval = window.setInterval(async () => {
    if (!isRoutesInitialized() || initializing) return;

    const redirectPath = (route.query.redirect as string) || '/';
    const hasToken = !!getAccessToken();
    if (!hasToken) {
      clearInterval(checkInterval);
      redirectToOriginalTarget(redirectPath);
      return;
    }

    initializing = true;
    try {
      if (!menuStore.hasMenus) await menuStore.fetchMenuAsync();

      if (menuStore.hasMenus) {
        if (!menuStore.routesRegistered && menuStore.flatMenus?.length) {
          registerMenuRoutes(router, menuStore.flatMenus, redirectPath);
          menuStore.markRoutesRegistered();
        }

        clearInterval(checkInterval);
        redirectToOriginalTarget(redirectPath);
      }
    } finally {
      initializing = false;
    }
  }, 500);
});

onUnmounted(() => {
  if (checkInterval) {
    clearInterval(checkInterval);
  }
});
</script>

<style scoped>
.loading-container {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  height: 100vh;
  width: 100vw;
  background: var(--el-bg-color-page);
  color: var(--el-text-color-primary);
}

.loading-spinner {
  width: 50px;
  height: 50px;
  border: 5px solid var(--el-border-color-light);
  border-top: 5px solid var(--el-color-primary);
  border-radius: 50%;
  animation: spin 2s linear infinite;
  margin-bottom: 20px;
}

.loading-text {
  font-size: 16px;
  color: var(--el-text-color-regular);
}

@keyframes spin {
  0% {
    transform: rotate(0deg);
  }
  100% {
    transform: rotate(360deg);
  }
}
</style>
