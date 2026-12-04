import { type RouteRecordRaw } from 'vue-router';

/**
 * cube-admin 的静态路由表只承载「需要显式接管」的页面。
 *
 * 其余业务页不写在这里：后端菜单会驱动 `menuRoutes.registerMenuRoutes` 注册路由，
 * `resolvePageComponent` 命中 views 目录下的 index.vue 就用自定义页，否则回落 `AutoPage`（/meta 动态页）。
 * 因此新增/删除一个页面，通常只需增删视图文件，不需要动这张表。
 */
const routes: RouteRecordRaw[] = [
  // 数据库管理（四视图诊断，元数据表达不了）
  {
    path: '/Admin/Db',
    name: 'admin-db',
    component: () => import('../views/admin/db/index.vue'),
  },

  // 文件管理（上传/下载/预览）
  {
    path: '/Admin/File',
    name: 'admin-file',
    component: () => import('../views/admin/file/index.vue'),
  },
  // 系统首页（监控看板）
  {
    path: '/Admin/Index',
    name: 'admin-index',
    component: () => import('../views/admin/index/index.vue'),
  },
  // 服务器信息（IndexController.Main）是纯 JSON 接口、没有页面元数据，
  // 直接进 AutoPage 会落到空白的单对象表单；其数据已由监控看板展示，这里直接重定向
  { path: '/Admin/Index/Main', redirect: '/Admin/Index' },


  // 通知发送（菜单默认隐藏，保留直达页用于系统管理员发送站内信/邮件/短信）
  {
    path: '/Admin/NotificationSend',
    name: 'admin-notification-send',
    component: () => import('../views/admin/notification-send/index.vue'),
  },

  // 角色管理（菜单权限树）
  {
    path: '/Admin/Role',
    name: 'admin-role',
    component: () => import('../views/admin/role/index.vue'),
  },

  // 值集管理（手工「名值定义」的明细配置入口，MVC 侧同为自定义控制器）
  {
    path: '/Admin/Lov',
    name: 'admin-lov',
    component: () => import('../views/admin/lov/index.vue'),
  },
];

export default routes;
