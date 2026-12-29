/**
 * 用户导航（User_Nav）的纯逻辑层。
 *
 * 对齐 MVC `_User_Nav` 的两类职责，并按新版 Vue 的路由体系收敛：
 * - 本人账户区：个人中心 / 安全中心 / 我的租户（多租户开启才显示）；
 * - 系统管理员查看指定用户：资料详情及关联数据列表。
 *
 * 这里不依赖 Vue、Pinia 或网络，便于单测覆盖权限、目标编号、激活态和链接生成。
 */
import { normalizeMenuUrl, type RouteNamingStyle } from './url';

/** 用户导航图标语义名，由视图层映射到具体 UI 图标。 */
export type UserNavIcon =
  | 'user'
  | 'lock'
  | 'building'
  | 'link'
  | 'key'
  | 'monitor'
  | 'clock'
  | 'document'
  | 'bell';

/** 单个用户导航入口。 */
export interface UserNavItem {
  /** 稳定键 */
  key: string;
  /** 词表键 */
  labelKey: string;
  /** 图标语义名 */
  icon: UserNavIcon;
  /** 路由路径（已按当前命名风格归一） */
  path: string;
  /** 保留目标用户的查询参数 */
  query: Record<string, string>;
  /** 是否为当前激活项 */
  active: boolean;
}

/** 用户导航上下文：本人账户或指定用户。 */
export interface UserNavModel {
  /** account=本人账户；user=指定用户上下文 */
  kind: 'account' | 'user';
  /** 指定用户编号；本人账户上下文为 0 */
  targetId: number;
  /** 导航项 */
  items: UserNavItem[];
}

/** 构建用户导航所需的最小输入。 */
export interface UserNavInput {
  /** 当前前端路由路径 */
  path: string;
  /** 当前路由查询参数 */
  query?: Record<string, unknown>;
  /** 当前路由参数（例如 /Detail/:id 的 id） */
  params?: Record<string, unknown>;
  /** 当前登录用户编号 */
  currentUserId?: number;
  /** 是否系统管理员（严格 true） */
  isSystemAdmin?: boolean;
  /** 是否开启多租户（严格 true） */
  enableTenant?: boolean;
  /** 路由命名风格，默认 pascal */
  routeNamingStyle?: RouteNamingStyle;
}

type AccountKey = 'profile' | 'security' | 'tenants';

const ACCOUNT_ROUTES: Record<AccountKey, { path: string; labelKey: string; icon: UserNavIcon }> = {
  profile: { path: '/profile', labelKey: 'userNav.accountProfile', icon: 'user' },
  security: { path: '/profile/security', labelKey: 'userNav.accountSecurity', icon: 'lock' },
  tenants: { path: '/profile/tenants', labelKey: 'userNav.accountTenants', icon: 'building' },
};

interface UserRouteDefinition {
  /** 路由末段（去除连字符后的小写形式） */
  segment: string;
  /** 导航项稳定键 */
  key: string;
  labelKey: string;
  icon: UserNavIcon;
  /** 目标 API 路径，按路由命名风格转换 */
  path: string;
  /** 除目标编号外的固定查询参数 */
  fixedQuery?: Record<string, string>;
}

/**
 * 目标用户上下文的路由定义。顺序对齐 MVC `_User_Nav`：
 * 资料详情 → 关联账号 → 令牌 → OAuth 日志 → 操作日志 → 通知记录。
 */
const USER_ROUTES: UserRouteDefinition[] = [
  {
    segment: 'detail',
    key: 'basic',
    labelKey: 'userNav.detail',
    icon: 'user',
    path: '/Admin/User/Detail',
  },
  {
    segment: 'userconnect',
    key: 'binds',
    labelKey: 'userNav.binds',
    icon: 'link',
    path: '/Admin/UserConnect',
  },
  {
    segment: 'usertoken',
    key: 'tokens',
    labelKey: 'userNav.tokens',
    icon: 'key',
    path: '/Admin/UserToken',
  },
  {
    segment: 'useronline',
    key: 'sessions',
    labelKey: 'userDetail.sessions',
    icon: 'monitor',
    path: '/Admin/UserOnline',
  },
  {
    segment: 'oauthlog',
    key: 'oauth',
    labelKey: 'userNav.oauth',
    icon: 'clock',
    path: '/Admin/OAuthLog',
  },
  {
    segment: 'log',
    key: 'logs',
    labelKey: 'userNav.logs',
    icon: 'document',
    path: '/Admin/Log',
  },
  {
    segment: 'notificationrecord',
    key: 'notices',
    labelKey: 'userNav.notices',
    icon: 'bell',
    path: '/Admin/NotificationRecord',
    fixedQuery: { channel: 'InApp' },
  },
];

/** 归一化路径键：去首尾斜杠、逐段小写并去掉连字符/下划线。 */
function pathKey(path: string): string {
  return String(path ?? '')
    .split(/[?#]/)[0]
    .split('/')
    .filter(Boolean)
    .map((segment) => segment.toLowerCase().replace(/[-_]/g, ''))
    .join('/');
}

/** 将 query/params 中的标量取出，数组只取第一个值。 */
function scalar(value: unknown): unknown {
  if (Array.isArray(value)) return value[0];
  return value;
}

/**
 * 解析正整数用户编号。
 *
 * 只接受十进制正整数字符串或安全范围内的正整数，拒绝 0、负数、小数、科学计数法、
 * 十六进制与夹带其他字符的值，避免把异常查询串带入请求或链接。
 */
export function parseUserId(value: unknown): number {
  const raw = scalar(value);
  if (typeof raw === 'number') {
    return Number.isSafeInteger(raw) && raw > 0 ? raw : 0;
  }
  if (typeof raw !== 'string') return 0;
  const text = raw.trim();
  if (!/^\d+$/.test(text)) return 0;
  const parsed = Number(text);
  return Number.isSafeInteger(parsed) && parsed > 0 ? parsed : 0;
}

/** 识别本人账户路径。 */
export function resolveAccountKey(path: string): AccountKey | null {
  const key = pathKey(path);
  if (key === 'profile') return 'profile';
  if (key === 'profile/security') return 'security';
  if (key === 'profile/tenants') return 'tenants';
  return null;
}

/**
 * 识别指定用户上下文路径。
 *
 * 支持 `/Admin/User/Detail`、`/Admin/User/Detail/:id`、`/Admin/User/Edit` 及五类关联列表；
 * 也兼容 kebab 命名风格（例如 `/admin/user-token`）。
 */
export function resolveUserRouteKey(path: string): string | null {
  const key = pathKey(path);
  if (!key) return null;
  if (key === 'admin/user/detail' || key.startsWith('admin/user/detail/')) return 'basic';
  if (key === 'admin/user/edit' || key.startsWith('admin/user/edit/')) return 'basic';
  for (const route of USER_ROUTES) {
    if (route.key === 'basic') continue;
    if (key === `admin/${route.segment}`) return route.key;
  }
  return null;
}

/**
 * 构建单个目标用户的导航目标。
 *
 * 用于顶部导航生成与旧版详情页 `?tab=` 深链跳转；未知键或非法用户编号返回 null。
 */
export function buildUserNavTarget(
  key: string,
  targetId: number,
  routeNamingStyle?: RouteNamingStyle,
): Omit<UserNavItem, 'active'> | null {
  const route = USER_ROUTES.find((item) => item.key === key);
  const id = parseUserId(targetId);
  if (!route || !id) return null;

  const style: RouteNamingStyle = routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';
  return {
    key: route.key,
    labelKey: route.labelKey,
    icon: route.icon,
    path: normalizeMenuUrl(route.path, style),
    query: { ...route.fixedQuery, [route.key === 'basic' ? 'Id' : 'userId']: String(id) },
  };
}

/**
 * 从当前路由信息解析目标用户编号。
 *
 * 优先级：路径参数 `id` → 查询参数 `userId` → 查询参数 `Id`/`id`（仅资料详情、编辑等
 * 用户主对象页面）。关联列表页上出现的普通记录 `id` 不会被当成用户编号。
 */
export function resolveTargetUserId(input: Pick<UserNavInput, 'path' | 'query' | 'params'>): number {
  const fromParam = parseUserId(input.params?.id);
  if (fromParam) return fromParam;

  const fromUserId = parseUserId(input.query?.userId);
  if (fromUserId) return fromUserId;

  const key = pathKey(input.path);
  const detailPrefix = 'admin/user/detail/';
  if (key.startsWith(detailPrefix)) {
    const fromPath = parseUserId(key.slice(detailPrefix.length).split('/')[0]);
    if (fromPath) return fromPath;
  }
  const isUserObjectPath =
    key === 'admin/user/detail' ||
    key.startsWith('admin/user/detail/') ||
    key === 'admin/user/edit' ||
    key.startsWith('admin/user/edit/');
  if (isUserObjectPath) {
    return parseUserId(input.query?.Id) || parseUserId(input.query?.id);
  }
  return 0;
}

/**
 * 构建用户导航模型。
 *
 * 返回 null 表示当前页面不属于用户上下文。安全边界：
 * - 查询参数中的他人编号对非系统管理员无效；
 * - 系统管理员身份、当前用户编号缺失或非正整数时不生成他人用户导航。
 */
export function buildUserNavModel(input: UserNavInput): UserNavModel | null {
  const accountKey = resolveAccountKey(input.path);
  if (accountKey) {
    const showTenants = input.enableTenant === true || accountKey === 'tenants';
    const items: UserNavItem[] = (['profile', 'security'] as AccountKey[])
      .concat(showTenants ? ['tenants'] : [])
      .map((key) => {
        const route = ACCOUNT_ROUTES[key];
        return {
          key,
          labelKey: route.labelKey,
          icon: route.icon,
          path: route.path,
          query: {},
          active: key === accountKey,
        };
      });
    return { kind: 'account', targetId: 0, items };
  }

  const activeKey = resolveUserRouteKey(input.path);
  if (!activeKey) return null;

  const targetId = resolveTargetUserId(input);
  if (!targetId) return null;

  const currentId = parseUserId(input.currentUserId);
  const allowed = input.isSystemAdmin === true || (currentId > 0 && targetId === currentId);
  if (!allowed) return null;

  const style: RouteNamingStyle = input.routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';
  const items: UserNavItem[] = USER_ROUTES.map((route) => {
    const item = buildUserNavTarget(route.key, targetId, style)!;
    return { ...item, active: route.key === activeKey };
  });
  return { kind: 'user', targetId, items };
}
