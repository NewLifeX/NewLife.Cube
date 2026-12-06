import type { ConfigRoute } from '../typings';
import i18n from '../i18n';

/** 路由标题跟随语言：用 getter，读 meta.title 时才取当前 locale 的文案 */
const titleOf = (key: string) => ({
  get title() {
    return i18n.global.t(key);
  },
});

const routes: ConfigRoute[] = [
  {
    path: '/',
    name: 'home',
    meta: titleOf('route.home'),
    component: () => import('../pages/PageHome.vue'),
  },
  // 菜单里的「工作台」指向后端聚合接口 Admin/Index/Dashboard（纯 JSON，没有实体元数据），
  // 放开给 AutoPage 会渲染成可编辑的单对象表单，这里显式接管为工作台页面
  {
    path: '/Admin/Index/Dashboard',
    name: 'admin-dashboard',
    meta: titleOf('layout.dashboard'),
    component: () => import('../pages/PageHome.vue'),
  },
  {
    path: '/login',
    name: 'login',
    meta: {
      ...titleOf('route.login'),
      auth: false,
      layout: false,
    },
    component: () => import('../pages/PageLogin'),
  },
  // OAuth 未绑定回跳注册：后端重定向 /register?oauthToken=xxx，复用登录页注册面板
  {
    path: '/register',
    name: 'register',
    meta: {
      ...titleOf('route.register'),
      auth: false,
      layout: false,
    },
    component: () => import('../pages/PageLogin'),
  },
  {
    path: '/activate',
    name: 'activate',
    meta: {
      ...titleOf('route.activate'),
      auth: false,
      layout: false,
    },
    component: () => import('../pages/ActivatePage.vue'),
  },
  {
    path: '/forgot-password',
    name: 'forgot-password',
    meta: {
      ...titleOf('forgot.title'),
      auth: false,
      layout: false,
    },
    component: () => import('../pages/ForgotPasswordPage.vue'),
  },
  {
    path: '/notifications',
    name: 'notifications',
    meta: {
      ...titleOf('route.notifications'),
      auth: true,
    },
    component: () => import('../pages/NotificationPage.vue'),
  },
  {
    path: '/profile',
    name: 'profile',
    meta: {
      ...titleOf('route.profile'),
      auth: true,
    },
    component: () => import('../pages/PageProfile.vue'),
  },
  {
    path: '/profile/security',
    name: 'profile-security',
    meta: {
      ...titleOf('route.security'),
      auth: true,
    },
    component: () => import('../pages/ProfileSecurity.vue'),
  },
  {
    path: '/profile/tenants',
    name: 'profile-tenants',
    meta: {
      ...titleOf('route.myTenants'),
      auth: true,
    },
    component: () => import('../pages/PageTenants.vue'),
  },
  {
    path: '/unauthorized',
    name: 'unauthorized',
    meta: {
      ...titleOf('route.unauthorized'),
      layout: false,
      auth: false,
    },
    component: () => import('../pages/PageUnauthorized.vue'),
  },
  {
    path: '/loading',
    name: 'Loading',
    component: () => import('../views/Loading.vue'),
    meta: {
      ...titleOf('route.loading'),
      layout: false,
      auth: false, // 不需要认证
    },
  },
  {
    path: '/:pathMatch(.*)*',
    name: 'DefaultEntity',
    component: () => import('../pages/DefaultEntity.vue'),
    meta: {
      ...titleOf('route.default'),
      auth: true,
    },
  },
];

export default routes;
