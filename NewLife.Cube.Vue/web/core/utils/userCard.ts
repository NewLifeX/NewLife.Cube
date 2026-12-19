/**
 * 用户详情页的关联维度契约（`meta.ui.userCard`）解析。
 *
 * 后端 UserController 在 `/Admin/User/meta` 的 `ui.userCard` 中下发头像字段、标题字段与
 * 关联维度；旧后端缺省时使用内置回退，保证升级过程中用户详情和导航不消失。
 */

/** 关联维度描述。 */
export interface UserCardRelation {
  /** 稳定键：binds/tokens/sessions/logs/oauth/notices 或自定义键 */
  key: string;
  /** 后端本地化标题；标准键优先使用前端词表 */
  title?: string;
  /** 图标语义名 */
  icon?: string;
  /** 实体 API 路径，带前导斜杠 */
  entity: string;
  /** 查询参数模板，支持 `{id}` 占位 */
  query?: Record<string, string>;
  /** 排序字段 */
  sort?: string;
  /** 是否降序 */
  desc?: boolean;
  /** 展示列（供紧凑卡片型皮肤使用） */
  columns?: string[];
  /** 需要脱敏的字段（供紧凑卡片型皮肤使用） */
  mask?: string[];
}

/** 用户卡片配置。 */
export interface UserCardConfig {
  /** 头像字段名 */
  avatarField: string;
  /** 主标题字段名 */
  titleField: string;
  /** 副标题字段名 */
  subtitleField: string;
  /** 关联维度列表 */
  relations: UserCardRelation[];
}

/** 标准关联键 → 前端词表键。 */
export const USER_CARD_TITLE_KEYS: Record<string, string> = {
  binds: 'userNav.binds',
  tokens: 'userNav.tokens',
  sessions: 'userDetail.sessions',
  logs: 'userNav.logs',
  oauth: 'userNav.oauth',
  notices: 'userNav.notices',
};

/** 内置回退关联维度（与后端 `meta.ui.userCard` 默认值保持同口径）。 */
export const DEFAULT_USER_CARD_RELATIONS: UserCardRelation[] = [
  {
    key: 'binds',
    icon: 'link',
    entity: '/Admin/UserConnect',
    query: { userId: '{id}' },
    sort: 'Id',
    desc: true,
    columns: ['Provider', 'NickName', 'OpenId', 'UnionId', 'Enable', 'UpdateTime'],
    mask: ['OpenId', 'UnionId'],
  },
  {
    key: 'tokens',
    icon: 'key',
    entity: '/Admin/UserToken',
    query: { userId: '{id}' },
    sort: 'Id',
    desc: true,
    columns: ['Token', 'Url', 'Expire', 'Enable', 'LastTime', 'LastIP'],
    mask: ['Token'],
  },
  {
    key: 'sessions',
    icon: 'laptop',
    entity: '/Admin/UserOnline',
    query: { userId: '{id}' },
    sort: 'UpdateTime',
    desc: true,
    columns: ['Platform', 'OS', 'Brower', 'Device', 'Address', 'OnlineTime', 'UpdateTime'],
  },
  {
    key: 'logs',
    icon: 'file-text',
    entity: '/Admin/Log',
    query: { userId: '{id}' },
    sort: 'Id',
    desc: true,
    columns: ['Category', 'Action', 'Remark', 'CreateTime'],
  },
  {
    key: 'oauth',
    icon: 'history',
    entity: '/Admin/OAuthLog',
    query: { userId: '{id}' },
    sort: 'Id',
    desc: true,
    columns: ['Provider', 'Action', 'Success', 'CreateTime'],
  },
  {
    key: 'notices',
    icon: 'bell',
    entity: '/Admin/NotificationRecord',
    query: { userId: '{id}', channel: 'InApp' },
    sort: 'Id',
    desc: true,
    columns: ['Channel', 'Title', 'Success', 'Read', 'CreateTime'],
  },
];

/** 内置回退用户卡片配置。 */
export const DEFAULT_USER_CARD: UserCardConfig = {
  avatarField: 'Avatar',
  titleField: 'DisplayName',
  subtitleField: 'Name',
  relations: DEFAULT_USER_CARD_RELATIONS,
};

/** 归一实体路径：去空白、去重前导斜杠、保留单前导斜杠。 */
export function normalizeUserCardEntity(entity: unknown): string {
  const text = String(entity ?? '').trim().replace(/^\/+/, '').replace(/\/+$/, '');
  return text ? `/${text}` : '';
}

/** 归一字符串数组；空数组返回 undefined。 */
function stringList(value: unknown): string[] | undefined {
  if (!Array.isArray(value)) return undefined;
  const list = value.map((item) => String(item ?? '').trim()).filter(Boolean);
  return list.length ? list : undefined;
}

/** 归一查询参数模板；只保留键非空的字符串项。 */
function queryTemplate(value: unknown): Record<string, string> | undefined {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return undefined;
  const entries = Object.entries(value as Record<string, unknown>)
    .map(([key, item]) => [key.trim(), String(item ?? '')] as const)
    .filter(([key]) => !!key);
  return entries.length ? Object.fromEntries(entries) : undefined;
}

/**
 * 解析 `meta.ui.userCard`。
 *
 * 后端下发部分关系时，对缺失的关系补齐内置项；自定义关系排在标准关系之后。
 * 解析失败或无契约时返回内置配置。
 */
export function resolveUserCard(ui?: Record<string, unknown> | null): UserCardConfig {
  const raw = ui?.userCard;
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) {
    return {
      ...DEFAULT_USER_CARD,
      relations: DEFAULT_USER_CARD_RELATIONS.map((item) => ({ ...item, query: { ...item.query } })),
    };
  }

  const source = raw as Partial<UserCardConfig>;
  const fallbackByKey = new Map(DEFAULT_USER_CARD_RELATIONS.map((item) => [item.key, item]));
  const relations: UserCardRelation[] = [];
  const seen = new Set<string>();

  if (Array.isArray(source.relations)) {
    for (const item of source.relations) {
      if (!item || typeof item !== 'object') continue;
      const rel = item as Partial<UserCardRelation>;
      const key = String(rel.key ?? '').trim().toLowerCase();
      const entity = normalizeUserCardEntity(rel.entity);
      if (!key || !entity || seen.has(key)) continue;

      const base = fallbackByKey.get(key);
      relations.push({
        key,
        title: rel.title ? String(rel.title) : base?.title,
        icon: rel.icon ? String(rel.icon) : base?.icon,
        entity,
        query: { ...(base?.query ?? {}), ...(queryTemplate(rel.query) ?? {}) },
        sort: rel.sort ? String(rel.sort) : base?.sort,
        desc: typeof rel.desc === 'boolean' ? rel.desc : base?.desc,
        columns: stringList(rel.columns) ?? base?.columns,
        mask: stringList(rel.mask) ?? base?.mask,
      });
      seen.add(key);
    }
  }

  // 后端只下发部分关系时补齐内置维度，避免升级期间入口消失。
  for (const item of DEFAULT_USER_CARD_RELATIONS) {
    if (!seen.has(item.key)) relations.push({ ...item, query: { ...item.query } });
  }

  return {
    avatarField: source.avatarField ? String(source.avatarField) : DEFAULT_USER_CARD.avatarField,
    titleField: source.titleField ? String(source.titleField) : DEFAULT_USER_CARD.titleField,
    subtitleField: source.subtitleField ? String(source.subtitleField) : DEFAULT_USER_CARD.subtitleField,
    relations,
  };
}

/**
 * 替换关联查询模板中的 `{id}` 占位符。
 *
 * @param relation 关联维度
 * @param id 用户编号
 * @returns 可直接作为列表查询条件的键值对
 */
export function buildRelationQuery(relation: UserCardRelation, id: string | number): Record<string, string> {
  const result: Record<string, string> = {};
  for (const [key, value] of Object.entries(relation.query ?? {})) {
    result[key] = String(value).replace(/\{id\}/g, String(id));
  }
  return result;
}
