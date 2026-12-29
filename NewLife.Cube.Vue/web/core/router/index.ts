import { createRouter, createWebHashHistory, createWebHistory, type Router } from 'vue-router';
import routes from '../routes';
import { initAppRoutes, isRoutesInitialized } from '../microAppRouter';
import { useUserStore } from '../stores/user';
import { useMenuStore } from '../stores/menu';
import { getAccessToken } from '../utils/token';
import { getUrlHashToken } from '../utils/token';
import { registerMenuRoutes } from '../utils/menuRoutes';
import { getConfig } from '../configure';
import { addFrameworkRoute, bindRoutePriority } from './routeOverride';
import { readShareToken } from '../engine/shareList.logic';

// 创建路由实例：支持通过配置显式指定 hash / history 模式；未配置时默认 history（createWebHistory）
const routerConfig = getConfig();
const historyMode = routerConfig.router?.history;
// 路由表改为空表 + 下方逐条走「框架侧收口」注册：
// createRouter 一次性收下静态表的话，这些框架路由会永远压过业务应用声明的同形态路由
// （vue-router 同形态 path 先注册者胜），外部注入也就无法生效。
const router: Router = createRouter({
  history: historyMode === 'hash' ? createWebHashHistory() : createWebHistory(),
  routes: [],
});

// 绑定 router 到路由优先级中心，并使能「外部路由优先」机制
bindRoutePriority(router);

// 框架静态路由注册：命中外部声明（业务应用 externalRoutes）的让位，其余正常注册
routes.forEach((route) => {
  addFrameworkRoute(route, router);
});

const {
  auth: {
    reLoginParams,
  },
} = getConfig();

const loginPageUrl = reLoginParams?.loginPageUrl || '/login';

// 先初始化微前端应用路由（异步操作）
// 我们不会等待其完成再导出router，但会在导航守卫中检查初始化状态
initAppRoutes(router).catch((error) => {
  console.error('Failed to initialize micro-app routes:', error);
});

// 全局导航守卫
router.beforeEach(async (to, _from, next) => {
  // 为了调试，在全局对象上暴露状态检查函数
  if (typeof window !== 'undefined') {
    (window as unknown as Record<string, unknown>).microAppRouter = {
      isRoutesInitialized,
      router,
    };
  }

  // 先检查URL中是否有token并处理
  const hashToken = getUrlHashToken();

  // 如果URL中有hash token，重新路由到相同页面，保持原查询参数
  if (hashToken) {
    // 保留原查询参数，确保导航结束后hash消失
    window.location.hash = '';
    return next({ path: to.path, query: to.query });
  }

  // 分享链接的凭据在 /shared 接口校验，直接进入只读页，不依赖本机登录态，
  // 也不必等待微应用路由和菜单加载；本机遗留的过期令牌不能把接收者送回登录页。
  if (readShareToken(to.query.token)) return next();

  if (!isRoutesInitialized() && to.path === '/loading') {
    // 如果是加载页面，直接放行
    return next();
  }

  // 检查微应用路由是否已初始化完成
  if (!isRoutesInitialized()) {
    // 可以选择显示加载页面或重定向到特定页面
    // 可以添加一个加载中的页面
    return next({ path: '/loading', query: { redirect: to.fullPath } });
  }

  // 获取localStorage中的token
  const hasToken = !!getAccessToken();

  // 获取store
  const userStore = useUserStore();
  const menuStore = useMenuStore();

  // 判断路由是否需要认证（根据路由元信息）
  // 使用可选链和空值合并运算符，如果meta或auth未定义，默认需要认证
  const requireAuth = to.meta?.auth !== false;

  // 如果已经在登录页且要去的也是登录页，直接放行
  if (to.path === loginPageUrl) {
    return next();
  }

  // 如果有token
  // 注意：走到这里 to.path 必不等于 loginPageUrl（上方已放行），
  // 原先嵌套的「去登录页则转首页」分支属不可达死分支，已删除。
  if (hasToken) {
    // 如果没有用户信息，获取用户信息
    if (!userStore.hasUserInfo) {
      try {
        await userStore.fetchUserInfoAsync();
      } catch (error) {
        // 获取用户信息失败，可能是token无效，跳转到登录页
        console.error('Failed to get user info:', error);
        next({ path: loginPageUrl, query: { redirect: to.fullPath || '/' } });
        return;
      }
    }

    // 如果没有菜单信息，获取菜单信息
    if (!menuStore.hasMenus) {
      try {
        await menuStore.fetchMenuAsync();
      } catch (error) {
        console.error('Failed to get menu info:', error);
        // 获取菜单失败但不影响导航，继续放行
      }
    }

    // 如果有菜单但路由未注册，自动注册路由（仅首次），随后以全新 location 重定向触发重新解析
    if (
      menuStore.hasMenus &&
      !menuStore.routesRegistered &&
      menuStore.flatMenus?.length
    ) {
      registerMenuRoutes(router, menuStore.flatMenus, to.path);
      menuStore.markRoutesRegistered();
      // 动态路由刚刚注册完毕，重试本次导航。不能依赖 afterEach 重导航——
      // 被取消的导航不触发 afterEach，会停在旧路由。
      // 也不能 next(to)：Vue Router 4 视为「冗余导航」而中止（URL 变但组件不渲染）；
      // 必须用全新 location 对象强制重导航，加 force 避免同 path 被优化。
      next({ path: to.path, query: to.query, hash: to.hash, replace: true, force: true } as any);
      return;
    }

    // 更新当前活动菜单
    if (menuStore.hasMenus) {
      menuStore.setActiveMenuByPath(to.path);
    }

    // 继续导航
    next();
  } else {
    // 无token的情况

    // 如果路由不需要认证，直接放行
    if (!requireAuth) {
      next();
    } else {
      // 需要认证的路由，重定向到登录页
      next({ path: loginPageUrl, query: { redirect: to.fullPath } });
    }
  }
});

export default router;
