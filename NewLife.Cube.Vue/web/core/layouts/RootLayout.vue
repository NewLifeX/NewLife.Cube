<script setup lang="ts">
import { onBeforeMount, onMounted, watch, computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRouter, useRoute } from 'vue-router';
// import NotFound from '../pages/404.vue'
// import Loading from '../pages/loading.vue'
import { useUserStore } from '../stores/user';
import { useMenuStore } from '../stores/menu';
import { useTabsStore } from '../stores/tabs';
import { getUrlHashToken, getAccessToken } from '../utils/token';
import { toPascalCase } from '../utils/url';
import { readShareToken } from '../engine/shareList.logic';
import { useLayout } from '../composables/useLayout';
import TabsView from '../components/TabsView.vue';
import AiAssistant from '../components/ai/AiAssistant.vue';
import VueLayout from './VueLayout/index.vue'; // 兜底默认布局
import { getConfig } from '../configure';
import { classifyAiPage } from '../utils/aiPage';

const { t } = useI18n();
const router = useRouter();
const route = useRoute();
const userStore = useUserStore();
const menuStore = useMenuStore();
const tabsStore = useTabsStore();

// 通过 useLayout 获取当前注册的布局组件，无注册时回退到新统一壳层
const { currentComponent } = useLayout();
const MainLayout = computed(() => currentComponent.value ?? VueLayout);

// 使用计算属性获取响应式的 meta 对象
const meta = computed(() => route.meta);

/** 分享页：只渲染只读内容，避免壳层请求登录接口导致跳转 */
const shareOnly = computed(() => !!readShareToken(route.query.token));

const {
  auth: { reLoginParams },
} = getConfig();
const loginPageUrl = reLoginParams?.loginPageUrl || '/login';

/** AI 助手：登录后所有布局页面显示（AISwitch 由组件读取服务端配置控制），登录页与无布局页不显示 */
const showAi = computed(
  () => route.matched.length > 0 && route.path !== loginPageUrl && meta.value.layout !== false && !shareOnly.value,
);

/**
 * AI 目标页面（区域/控制器）：优先取激活菜单的后端原路径，保证 kebab 路由也能还原为正确控制器；
 * 只取前两段，动作段（Add/Edit 等）不参与全局 AI 端点解析。
 */
const aiTarget = computed(() => {
  const raw = String(menuStore.activeMenu?.path || route.path || '');
  const segs = raw
    .split('?')[0]
    .split('/')
    .filter(Boolean)
    .map((s) => toPascalCase(s));
  return segs.slice(0, 2).join('/');
});
/** 当前记录编号与列表查询条件，路由携带时透传给 AI 工具 */
const aiPage = computed(() => classifyAiPage(route.path, Number(route.query.id) > 0 || /\/edit$/i.test(route.path)));
const aiId = computed(() => Number(route.query.id) || 0);
const aiQuery = computed(() => (route.query._query as string) || '');

function checkLogin() {
  const token = getUrlHashToken();

  // 如果token存在，说明UrlHashToken存在，重新路由，确保UrlHashToken消失，否则导航完之后UrlHashToken会存在
  // 同时路由必须是匹配上了才跳转，否则初始路由默认“/”，就会跳转到“/”而丢失原本路由
  if (token && route.matched.length > 0) {
    router.push({ path: route.path, query: route.query });
  }
}

// 监听整个路由对象变化
watch(
  route,
  (newRoute) => {
    // 路由变化时自动将页面加入标签页
    // 排除登录页和无布局页面
    if (
      newRoute.path !== loginPageUrl &&
      newRoute.meta?.layout !== false &&
      !shareOnly.value &&
      newRoute.path !== '/' // 根路径由首页标签单独处理
    ) {
      tabsStore.addTab(newRoute);
    } else if (newRoute.path === '/' || newRoute.path === '/home') {
      // 首页标签
      tabsStore.addTab({
        ...newRoute,
        meta: { ...newRoute.meta, title: newRoute.meta?.title || t('menu.home') },
      });
    }
  },
  { deep: true },
);

// 菜单加载、动态路由注册完成后，统一刷新已打开页签的标题：页签会从 sessionStorage 恢复，
// 旧版本保存的内部路由名（如 admin-role）以及切换语言前的旧文案都要在这里纠正。
watch(
  [() => menuStore.flatMenus, () => menuStore.routesRegistered],
  () => tabsStore.refreshTitles(router),
  { immediate: true },
);

onBeforeMount(() => {
  // 当刷新页面时，导航守卫before还没执行，这里先执行了，因此这里先检查登录情况
  checkLogin();
});

onMounted(async () => {
  // 登录页、loading 页、分享页等不需要认证的页面，无需获取用户信息和菜单。
  // 首屏路由尚未解析完成时 route.query 可能为空，分享凭据直接读地址栏，避免先发 /Auth/Info。
  const initialShare = typeof window !== 'undefined' && !!readShareToken(new URLSearchParams(window.location.search).get('token'));
  if (route.path === loginPageUrl || route.meta?.auth === false || shareOnly.value || initialShare) {
    return;
  }
  // 未登录时（无 token）不请求用户信息和菜单，避免 401 未授权报错弹窗
  if (!getAccessToken()) {
    return;
  }
  try {
    await userStore.fetchUserInfoAsync();
    await menuStore.fetchMenuAsync();
  } catch (e) {
    console.error(e);
  }
});
</script>

<template>
  <!-- 初始路由未匹配前不渲染布局（START_LOCATION 的 matched 为空数组），避免刷新时短暂显示布局组件 -->
  <template v-if="route.matched.length === 0">
    <slot />
  </template>

  <!-- 如果是登录页面，直接返回 -->
  <template v-else-if="route.path === loginPageUrl">
    <slot />
  </template>

  <!-- 无布局 -->
  <template v-else-if="meta.layout === false">
    <slot />
  </template>

  <!-- 匿名分享页：只读列表独立呈现，不挂需要登录态的侧栏、顶栏与通知 -->
  <template v-else-if="shareOnly">
    <div class="share-only">
      <div class="share-only-content">
        <slot />
      </div>
    </div>
  </template>

  <!-- 布局 -->
  <template v-else>
    <!-- 布局组件，有内置的，也有外部传入的 -->
    <component :is="MainLayout">
      <!-- 组件内预先实现自定义插槽，默认值，都在这里 -->
      <!-- 比如标签组件，默认实现使用内置的TabsView
       如果要用，那么布局实现就加上<slot name="tabs" />声明这个插槽，否则不会显示TabsView -->
      <template #tabs>
        <!-- 多标签页栏 -->
        <TabsView />
      </template>

      <template #default>
        <!-- 组件缓存 -->
        <KeepAlive v-if="meta.keepAlive">
          <Transition
            v-if="meta.transition"
            v-bind="typeof meta.transition === 'object' ? meta.transition : {}"
          >
            <slot />
          </Transition>
          <slot v-else />
        </KeepAlive>

        <!-- 无缓存但有过渡 -->
        <Transition
          v-else-if="meta.transition"
          v-bind="typeof meta.transition === 'object' ? meta.transition : {}"
        >
          <slot />
        </Transition>

        <!-- 无缓存无过渡 -->
        <slot v-else />
      </template>
    </component>
  </template>

  <!-- AI 助手悬浮球：全局单实例，路由切换时由组件内部按页面隔离会话 -->
  <AiAssistant v-if="showAi" :page="aiPage.page" :mode="aiPage.mode" :id="aiId" :query="aiQuery" :url="aiTarget" />
</template>

<style scoped>
.share-only {
  display: flex;
  flex-direction: column;
  height: 100vh;
  height: 100dvh;
  overflow: hidden;
  background: var(--el-bg-color-page);
  color: var(--el-text-color-primary);
  font-family: var(--el-font-family);
  font-size: var(--el-font-size-base);
}

.share-only-content {
  display: flex;
  flex: 1;
  flex-direction: column;
  min-width: 0;
  min-height: 0;
  box-sizing: border-box;
  padding: var(--cube-layout-content-padding);
  overflow: auto;
  background: var(--el-bg-color-page);
}

@media (max-width: 760px) {
  .share-only-content {
    padding: 16px 14px 22px;
  }
}
</style>
