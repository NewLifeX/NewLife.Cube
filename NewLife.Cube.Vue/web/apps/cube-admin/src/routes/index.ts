import { type RouteRecordRaw } from 'vue-router';
import { titleOf } from '@newlifex/cube-vue/core/routes';
import { installAuditLogMessages } from '../views/admin/log/auditLog.messages';

installAuditLogMessages();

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
    meta: titleOf('db.title'),
    component: () => import('../views/admin/db/index.vue'),
  },

  // 文件管理（上传/下载/预览）
  {
    path: '/Admin/File',
    name: 'admin-file',
    meta: titleOf('fileManager.title'),
    component: () => import('../views/admin/file/index.vue'),
  },
  // 系统首页（监控看板）
  {
    path: '/Admin/Index',
    name: 'admin-index',
    meta: titleOf('adminHome.title'),
    component: () => import('../views/admin/index/index.vue'),
  },
  // 用户中心看板：/meta 声明驱动的卡片与多渲染器图表
  {
    path: '/Admin/Dashboard',
    name: 'admin-dashboard',
    meta: titleOf('layout.dashboard'),
    component: () => import('../views/admin/dashboard/index.vue'),
  },
  // 服务器信息无法用 /meta 表达（会话、缓存、进程模块、程序集）
  {
    path: '/Admin/Index/Main',
    name: 'admin-server',
    meta: titleOf('serverInfo.title'),
    component: () => import('../views/admin/server/index.vue'),
  },


  // 通知发送（菜单默认隐藏，保留直达页用于系统管理员发送站内信/邮件/短信）
  {
    path: '/Admin/NotificationSend',
    name: 'admin-notification-send',
    meta: titleOf('notificationSend.title'),
    component: () => import('../views/admin/notification-send/index.vue'),
  },

  // 角色管理（菜单权限树）
  {
    path: '/Admin/Role',
    name: 'admin-role',
    meta: titleOf('role.title'),
    component: () => import('../views/admin/role/index.vue'),
  },

  // 审计日志（记录账本 + 结构化详情 + 原始证据，元数据动态页无法表达）
  {
    path: '/Admin/Log',
    name: 'admin-log',
    meta: titleOf('auditLog.title'),
    component: () => import('../views/admin/log/index.vue'),
  },

  // 值集管理（手工「名值定义」的明细配置入口，MVC 侧同为自定义控制器）
  {
    path: '/Admin/Lov',
    name: 'admin-lov',
    meta: titleOf('lovAdmin.title'),
    component: () => import('../views/admin/lov/index.vue'),
  },
];

export default routes;
