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

  // 数据工坊：标准数据页（元数据驱动，复用 CubeTable；菜单 URL 命中该参数路由时不再注册精确路由）
  {
    path: '/DataStudio/Data/:name',
    name: 'datastudio-data',
    meta: { title: '数据工坊数据', auth: true, menuDynamic: true },
    component: () => import('../views/datastudio/data/index.vue'),
  },
  // 数据工坊：查询页 / 看板页 / 自定义 HTML 页面统一运行时
  {
    path: '/DataStudio/Page/:code',
    name: 'datastudio-page',
    meta: { title: '数据工坊', auth: true, menuDynamic: true },
    component: () => import('../views/datastudio/page/index.vue'),
  },
  // 数据工坊：工作台、数据表、数据连接、查询与看板四个管理视图（菜单 URL 与实体控制器菜单保持一致）
  {
    path: '/DataStudio/Workbench',
    name: 'datastudio-workbench',
    meta: { title: '工作台', auth: true },
    component: () => import('../views/datastudio/workbench/index.vue'),
  },
  {
    path: '/DataStudio/StudioTable',
    name: 'datastudio-tables',
    meta: { title: '数据表', auth: true },
    component: () => import('../views/datastudio/tables/index.vue'),
  },
  {
    path: '/DataStudio/StudioDatabase',
    name: 'datastudio-connections',
    meta: { title: '数据连接', auth: true },
    component: () => import('../views/datastudio/connections/index.vue'),
  },
  {
    path: '/DataStudio/StudioPage',
    name: 'datastudio-queries',
    meta: { title: '查询与看板', auth: true },
    component: () => import('../views/datastudio/queries/index.vue'),
  },
  // 数据工坊 AI 工作台：AI 建议、草稿生成与页面版本发布
  {
    path: '/DataStudio/Ai',
    name: 'datastudio-ai',
    meta: { title: '数据工坊工作台', auth: true },
    component: () => import('../views/datastudio/ai/index.vue'),
  },
  // 自定义 HTML 独立沙箱宿主：不挂后台壳层
  {
    path: '/p/:code',
    name: 'datastudio-html',
    meta: { title: '数据工坊', auth: true, layout: false },
    component: () => import('../views/datastudio/html/index.vue'),
  },
];

export default routes;
