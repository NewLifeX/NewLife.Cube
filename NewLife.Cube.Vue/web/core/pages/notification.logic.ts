/**
 * 通知中心与通知铃铛的纯逻辑。
 *
 * 筛选状态、分页参数、标签页、级别与分类映射、交互编排都在这里完成；
 * 组件只负责绑定响应式状态和调用 store / 路由 / Element Plus。
 * 本文件不依赖 Vue 或 DOM，可以直接被 Vitest 覆盖。
 */
import type { NotificationItem } from '../stores/notification';

export type NotifyReadFilter = '' | 'unread' | 'read';
export type NotifyTone = 'primary' | 'success' | 'warning' | 'danger' | 'info';
export type NotifyIconKind = 'info' | 'lock' | 'clock' | 'document' | 'promotion' | 'warning' | 'check';

/** 页面筛选状态。分类与已读状态可以组合，关键字匹配标题或内容。 */
export interface NotificationQueryState {
  category: string;
  read: NotifyReadFilter;
  keyword: string;
}

/** 传给 store.loadList 的分页查询参数。 */
export interface NotificationListQuery {
  pageIndex: number;
  category?: string;
  read?: boolean;
  key?: string;
}

export interface NotificationTab {
  key: string;
  labelKey: string;
  category: string;
  read: NotifyReadFilter;
}

export interface NotificationPreferencesItem {
  category: string;
  channels: string[];
}

export const NOTIFICATION_CATEGORIES = ['System', 'Business', 'Security', 'Task', 'Marketing'] as const;
export const NOTIFICATION_CHANNELS = ['InApp', 'Mail', 'Sms', 'AppPush'] as const;

const CATEGORY_LABEL_KEYS: Record<string, string> = {
  System: 'notify.categorySystem',
  Business: 'notify.categoryBusiness',
  Security: 'notify.categorySecurity',
  Task: 'notify.categoryTask',
  Marketing: 'notify.categoryMarketing',
};

const TABS: NotificationTab[] = [
  { key: 'all', labelKey: 'notify.all', category: '', read: '' },
  { key: 'unread', labelKey: 'notify.unread', category: '', read: 'unread' },
  { key: 'read', labelKey: 'notify.read', category: '', read: 'read' },
  ...NOTIFICATION_CATEGORIES.map((category) => ({
    key: category,
    labelKey: CATEGORY_LABEL_KEYS[category],
    category,
    read: '' as NotifyReadFilter,
  })),
];

export const NOTIFICATION_TABS: ReadonlyArray<NotificationTab> = TABS;

/** 分类的界面文案 key；未知分类返回 undefined，交给调用方回退原值。 */
export function notificationCategoryKey(category?: string | null): string | undefined {
  if (!category) return undefined;
  const matched = Object.keys(CATEGORY_LABEL_KEYS).find((key) => key.toLowerCase() === category.toLowerCase());

  return matched ? CATEGORY_LABEL_KEYS[matched] : undefined;
}

/** 新建空筛选，供首屏和「重置筛选」共用。 */
export function createNotificationQuery(): NotificationQueryState {
  return { category: '', read: '', keyword: '' };
}

/** 把 UI 筛选状态拼成 /Notify/List 的查询参数。 */
export function buildNotificationQuery(query: NotificationQueryState, pageIndex = 1): NotificationListQuery {
  const keyword = query.keyword.trim();

  return {
    pageIndex,
    category: query.category || undefined,
    read: query.read === 'read' ? true : query.read === 'unread' ? false : undefined,
    key: keyword || undefined,
  };
}

/** 当前筛选命中的快捷标签；组合筛选或有关键字时返回空串，表示没有单一激活标签。 */
export function resolveNotificationTab(query: NotificationQueryState): string {
  if (query.category) return query.category;
  if (query.keyword.trim()) return '';
  if (query.read === 'unread') return 'unread';
  if (query.read === 'read') return 'read';

  return 'all';
}

/** 点击分类 / 已读快捷标签：重置分类与已读组合，保留当前关键字。 */
export function applyNotificationTab(query: NotificationQueryState, tabKey: string): NotificationQueryState {
  const tab = NOTIFICATION_TABS.find((item) => item.key === tabKey);
  if (!tab) return { ...query };

  return { category: tab.category, read: tab.read, keyword: query.keyword };
}

/** 应用高级筛选草稿（阅读状态 + 关键字），保留已选分类。 */
export function applyNotificationDraft(
  query: NotificationQueryState,
  draft: { read: NotifyReadFilter; keyword: string },
): NotificationQueryState {
  return { category: query.category, read: draft.read, keyword: draft.keyword };
}

/** 是否存在任意筛选条件，用于空态给出「重置」。 */
export function hasNotificationFilter(query: NotificationQueryState): boolean {
  return Boolean(query.category || query.read || query.keyword.trim());
}

/** 某个标签是否显示数量：激活标签显示当前结果数，「未读」始终显示实时未读数。 */
export function resolveTabCount(
  tabKey: string,
  activeTab: string,
  total: number,
  unread: number,
): number | null {
  if (tabKey === activeTab) return total;
  if (tabKey === 'unread') return unread;

  return null;
}

/** 通知图标与标签的语义色：级别优先于分类，已处理优先于分类的待办色。 */
export function notificationTone(
  item: Pick<NotificationItem, 'category' | 'level' | 'handled'>,
): NotifyTone {
  const level = (item.level || '').toLowerCase();
  if (level === 'error' || level === 'urgent') return 'danger';
  if (level === 'warning') return 'warning';
  if (level === 'success') return 'success';
  if (item.handled) return 'success';

  switch ((item.category || '').toLowerCase()) {
    case 'security':
      return 'danger';
    case 'task':
      return 'warning';
    case 'business':
    case 'marketing':
      return 'info';
    case 'system':
      return 'primary';
    default:
      return 'info';
  }
}

/** 通知行左侧图标种类（由组件映射到 @element-plus/icons-vue 组件）。 */
export function notificationIcon(
  item: Pick<NotificationItem, 'category' | 'level' | 'handled'>,
): NotifyIconKind {
  const level = (item.level || '').toLowerCase();
  if (level === 'error' || level === 'urgent' || level === 'warning') return 'warning';
  if (level === 'success' || item.handled) return 'check';

  switch ((item.category || '').toLowerCase()) {
    case 'security':
      return 'lock';
    case 'task':
      return 'clock';
    case 'business':
      return 'document';
    case 'marketing':
      return 'promotion';
    default:
      return 'info';
  }
}

/** 按当前界面语言格式化时间；无法解析时保留后端原值。 */
export function formatNotificationTime(value?: string | null, locale?: string): string {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;

  return date.toLocaleString(locale || undefined, {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  });
}

/** 当前页已读占比（0–100），用于消息概况进度条。 */
export function notificationReadPercent(items: ReadonlyArray<Pick<NotificationItem, 'read'>>): number {
  if (!items.length) return 0;

  return Math.round((items.filter((item) => item.read).length / items.length) * 100);
}

/** 站外地址才交给浏览器跳转，站内地址走 vue-router。 */
export function isExternalNotificationLink(link?: string | null): boolean {
  return Boolean(link && /^https?:\/\//i.test(link));
}

/** 交互编排所需的最小依赖；组件传入 store / 提示 / 路由的真实实现，测试可注入桩。 */
export interface NotificationTextDeps {
  t: (key: string, named?: Record<string, unknown>) => string;
  notifySuccess: (message: string) => void;
}

export interface OpenNotificationDeps {
  markRead: (item: NotificationItem) => Promise<void>;
  navigate: (link: string) => void;
}

/** 点击消息：先标记已读，失败也继续跳转；没有链接时只标记已读。 */
export async function openNotification(item: NotificationItem, deps: OpenNotificationDeps): Promise<void> {
  if (!item.read) {
    try {
      await deps.markRead(item);
    } catch {
      // 请求层已提示错误，这里继续跳转
    }
  }

  if (item.link) deps.navigate(item.link);
}

export interface MarkAllNotificationsDeps extends NotificationTextDeps {
  markAllRead: () => Promise<number>;
}

/** 全部已读：成功后提示数量，失败由请求层提示。 */
export async function markAllNotifications(deps: MarkAllNotificationsDeps): Promise<void> {
  try {
    const count = await deps.markAllRead();
    deps.notifySuccess(deps.t('notify.markedAll', { count }));
  } catch {
    // 请求层已提示错误
  }
}

export interface HandleNotificationDeps extends NotificationTextDeps {
  handle: (item: NotificationItem, result: string) => Promise<void>;
  prompt: () => Promise<{ value: string }>;
}

/** 处理通知：弹窗收集处理结果，确认后才调用接口；取消或失败不提示成功。 */
export async function handleNotification(item: NotificationItem, deps: HandleNotificationDeps): Promise<void> {
  try {
    const result = await deps.prompt();
    await deps.handle(item, result.value || '');
    deps.notifySuccess(deps.t('notify.handled'));
  } catch {
    // 取消或请求失败
  }
}

export interface RemoveNotificationDeps extends NotificationTextDeps {
  remove: (item: NotificationItem) => Promise<void>;
  confirm: () => Promise<unknown>;
}

/** 删除通知：二次确认通过后才调用接口。 */
export async function removeNotification(item: NotificationItem, deps: RemoveNotificationDeps): Promise<void> {
  try {
    await deps.confirm();
    await deps.remove(item);
    deps.notifySuccess(deps.t('notify.deleted'));
  } catch {
    // 取消或请求失败
  }
}

export interface NotificationDeviceDeps {
  post: (url: string, data: Record<string, unknown>) => Promise<unknown>;
  t: (key: string, named?: Record<string, unknown>) => string;
  success: (message: string) => void;
  error: (message: string) => void;
}

/**
 * 注册移动端推送令牌；成功或失败都返回是否成功，便于调用方在失败时保留输入。
 * 空令牌不发请求（按钮本身也处于禁用态）。
 */
export async function registerNotificationDevice(
  token: string,
  platform: string,
  deps: NotificationDeviceDeps,
): Promise<boolean> {
  const value = token.trim();
  if (!value) return false;

  try {
    const res = (await deps.post('/Notify/RegisterDevice', { token: value, platform })) as {
      code?: number;
      message?: string;
    };
    if (res?.code === 0) {
      deps.success(deps.t('notify.deviceRegistered'));
      return true;
    }
    deps.error(res?.message || deps.t('notify.deviceRegisterFailed'));
  } catch {
    // 请求层已提示错误
  }

  return false;
}

/** 注销移动端推送令牌；成功返回 true，便于调用方清空输入。 */
export async function unregisterNotificationDevice(token: string, deps: NotificationDeviceDeps): Promise<boolean> {
  const value = token.trim();
  if (!value) return false;

  try {
    const res = (await deps.post('/Notify/UnregisterDevice', { token: value })) as {
      code?: number;
      message?: string;
    };
    if (res?.code === 0) {
      deps.success(deps.t('notify.deviceUnregistered'));
      return true;
    }
    deps.error(res?.message || deps.t('notify.deviceUnregisterFailed'));
  } catch {
    // 请求层已提示错误
  }

  return false;
}
