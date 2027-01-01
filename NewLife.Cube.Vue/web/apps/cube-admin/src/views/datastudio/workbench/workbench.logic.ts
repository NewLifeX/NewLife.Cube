/**
 * 数据工坊工作台纯逻辑：统计卡片、待办分组、最近更新与静态工作流。
 */
import type { DataStudioWorkbenchOverview } from '../api';
import { formatRelativeTime } from '../datastudio.logic';

export type WorkbenchTone = 'primary' | 'success' | 'warning' | 'info' | 'danger';

export type WorkbenchIconName =
  | 'database'
  | 'table'
  | 'page'
  | 'query'
  | 'dashboard'
  | 'custom'
  | 'suggestion'
  | 'version'
  | 'ai'
  | 'history';

export interface WorkbenchStatCard {
  key: 'databases' | 'tables' | 'pages' | 'ai';
  label: string;
  value: number;
  unit: string;
  detail: string;
  note: string;
  progress: number | null;
  tone: WorkbenchTone;
  icon: WorkbenchIconName;
  link: string;
}

export interface WorkbenchQuickEntry {
  key: string;
  title: string;
  description: string;
  icon: WorkbenchIconName;
  link: string;
}

export interface WorkbenchFlowStep {
  key: string;
  title: string;
  description: string;
  tag?: string;
}

export interface WorkbenchSafetyItem {
  key: string;
  title: string;
  description: string;
}

export interface WorkbenchTodoEntry {
  id: string;
  title: string;
  subtitle: string;
  tag: string;
  time: string;
  link: string;
}

export interface WorkbenchTodo {
  key: 'suggestions' | 'tables' | 'queries' | 'versions';
  tone: WorkbenchTone;
  icon: WorkbenchIconName;
  title: string;
  count: number;
  description: string;
  actionLabel: string;
  link: string;
  entries: WorkbenchTodoEntry[];
  moreCount: number;
}

export interface WorkbenchRecentItem {
  id: string;
  typeLabel: string;
  title: string;
  description: string;
  time: string;
  link: string;
  tone: WorkbenchTone;
  icon: WorkbenchIconName;
}

/** 待办分组每类最多展示的明细条数 */
export const WORKBENCH_TODO_LIMIT = 5;

/** 快捷入口 */
export const WORKBENCH_QUICK_ENTRIES: readonly WorkbenchQuickEntry[] = [
  { key: 'new-table', title: '新建数据表', description: '登记物理表与行级权限', icon: 'table', link: '/DataStudio/StudioTable?create=1' },
  { key: 'new-database', title: '新建数据连接', description: '自动同步或手工连接', icon: 'database', link: '/DataStudio/StudioDatabase?create=1' },
  { key: 'new-page', title: '新建页面', description: '查询页 / 看板 / HTML', icon: 'page', link: '/DataStudio/StudioPage?create=1' },
  { key: 'ai-generate', title: 'AI 生成草稿', description: '四种草稿，人工确认后生效', icon: 'ai', link: '/DataStudio/Ai?tab=generate' },
];

/** 五步工作流 */
export const WORKBENCH_FLOW_STEPS: readonly WorkbenchFlowStep[] = [
  { key: 'database', title: '数据连接', description: '登记数据库来源。自动同步只保存连接名；手工连接会加密保存连接串。' },
  { key: 'table', title: '数据表', description: '登记物理表或视图，配置行级过滤表达式与豁免角色。' },
  { key: 'column', title: '字段配置', tag: '收进数据表', description: '在数据表内按「展示 / 表单 / 校验 / 权限」分组配置，不再单独占一级菜单。' },
  { key: 'query', title: '查询', tag: '跟随页面', description: '只读 SQL 模板、参数与结果字段白名单；查询跟随所属页面授权。' },
  { key: 'page', title: '页面', description: '标准查询页、数据看板或自定义 HTML。HTML 需审批通过后才能发布。' },
];

/** 工作流说明 */
export const WORKBENCH_FLOW_NOTE =
  '菜单只保留「工作台 / 数据表 / 数据连接 / 查询与看板 / AI 建议」五项；字段从属于数据表，查询从属于页面。';

/** 安全边界 */
export const WORKBENCH_SAFETY_ITEMS: readonly WorkbenchSafetyItem[] = [
  { key: 'ai-draft', title: 'AI 只生成草稿', description: '接受前不会修改元数据、发布页面或执行 DDL。' },
  { key: 'sql-readonly', title: 'SQL 只读', description: '仅允许单条 SELECT；超时、最大行数与缓存由服务端强制。' },
  { key: 'html-review', title: 'HTML 先审后发', description: '已发布版本不可修改，回滚只能指向已审批版本。' },
  { key: 'row-level', title: '行级权限在服务端拼接', description: '变量由服务端注入，不信任前端传参。' },
];

interface RecentMeta {
  label: string;
  icon: WorkbenchIconName;
  tone: WorkbenchTone;
  link: string;
}

const RECENT_META: Record<string, RecentMeta> = {
  database: { label: '数据连接', icon: 'database', tone: 'primary', link: '/DataStudio/StudioDatabase' },
  table: { label: '数据表', icon: 'table', tone: 'success', link: '/DataStudio/StudioTable' },
  page: { label: '页面', icon: 'page', tone: 'info', link: '/DataStudio/StudioPage' },
  suggestion: { label: 'AI 建议', icon: 'suggestion', tone: 'warning', link: '/DataStudio/Ai' },
  version: { label: 'HTML 版本', icon: 'version', tone: 'warning', link: '/DataStudio/Ai?tab=versions' },
};

const RECENT_FALLBACK: RecentMeta = {
  label: '更新',
  icon: 'history',
  tone: 'info',
  link: '/DataStudio/Workbench',
};

function clean(value: unknown): string {
  return typeof value === 'string' ? value.trim() : '';
}

function toNumber(value: unknown): number {
  const numeric = Number(value);
  return Number.isFinite(numeric) ? numeric : 0;
}

function countOr(value: unknown, fallback: number): number {
  if (value === null || value === undefined || value === '') return fallback;
  const numeric = Number(value);
  return Number.isFinite(numeric) ? numeric : fallback;
}

function percent(part: number, total: number): number | null {
  if (total <= 0) return null;
  const value = Math.round((part / total) * 100);
  return Math.max(0, Math.min(100, value));
}

function truncate(text: string, max: number): string {
  const value = text.trim();
  return value.length > max ? `${value.slice(0, max)}…` : value;
}

function suggestionKindShort(kind: string | null | undefined): string {
  switch ((kind || '').toLowerCase()) {
    case 'metadata':
      return '元数据';
    case 'sql':
      return 'SQL 草稿';
    case 'html':
      return 'HTML 草稿';
    case 'ddl':
      return 'DDL 草稿';
    default:
      return clean(kind) || '建议';
  }
}

function joinNames(names: readonly string[], limit = 3): string {
  const visible = names.map((name) => clean(name)).filter(Boolean);
  if (visible.length === 0) return '';
  return `${visible.slice(0, limit).join('、')}${visible.length > limit ? ' 等' : ''}`;
}

function tableTitle(table: { id?: number; displayName?: string; name?: string; tableName?: string }): string {
  return clean(table.displayName) || clean(table.name) || clean(table.tableName) || `数据表 #${table.id ?? ''}`;
}

function suggestionBreakdown(overview: DataStudioWorkbenchOverview): string {
  const suggestions = overview.pendingSuggestions ?? [];
  const countOfKind = (kind: string, field: unknown): number =>
    countOr(field, suggestions.filter((item) => (item.kind || '').toLowerCase() === kind).length);
  const parts: Array<[string, number]> = [
    ['元数据', countOfKind('metadata', overview.pendingMetadataCount)],
    ['SQL', countOfKind('sql', overview.pendingSqlCount)],
    ['HTML', countOfKind('html', overview.pendingHtmlCount)],
    ['DDL', countOfKind('ddl', overview.pendingDdlCount)],
  ];
  return parts
    .filter(([, count]) => count > 0)
    .map(([label, count]) => `${label} ${count}`)
    .join(' · ');
}

/** 四张统计卡：连接、数据表、页面、待审 AI 建议 */
export function buildWorkbenchStats(overview: DataStudioWorkbenchOverview): WorkbenchStatCard[] {
  const databases = overview.databases ?? [];
  const tables = overview.tables ?? [];
  const pages = overview.pages ?? [];
  const pendingSuggestions = overview.pendingSuggestions ?? [];

  const databaseCount = countOr(overview.databaseCount, databases.length);
  const manualDatabaseCount = Math.min(
    databaseCount,
    countOr(overview.manualDatabaseCount, databases.filter((item) => item.isManual === true).length),
  );
  const autoDatabaseCount = Math.max(0, databaseCount - manualDatabaseCount);
  const enabledDatabases = databases.filter((item) => item.enable === true).length;
  const databaseProgress = percent(enabledDatabases, databases.length);

  const tableCount = countOr(overview.tableCount, tables.length);
  const enabledTableCount = countOr(overview.enabledTableCount, tables.filter((item) => item.enable === true).length);
  const disabledTableCount = Math.max(0, tableCount - enabledTableCount);
  const totalColumns = tables.reduce((sum, item) => sum + Math.max(0, toNumber(item.columnCount)), 0);
  const enabledColumns = tables.reduce((sum, item) => sum + Math.max(0, toNumber(item.enabledColumnCount)), 0);
  const tableNote = totalColumns > 0 ? `字段覆盖 ${enabledColumns} / ${totalColumns}` : tableCount > 0 ? '尚未配置字段' : '';
  const tableProgress = totalColumns > 0 ? percent(enabledColumns, totalColumns) : percent(enabledTableCount, tableCount);

  const pageCount = countOr(overview.pageCount, pages.length);
  const pageKindCount = (kind: string): number =>
    pages.filter((item) => (item.kind || 'query').toLowerCase() === kind).length;
  const queryPageCount = countOr(overview.queryPageCount, pageKindCount('query'));
  const dashboardPageCount = countOr(overview.dashboardPageCount, pageKindCount('dashboard'));
  const customPageCount = countOr(overview.customPageCount, pageKindCount('custom'));
  const enabledPages = pages.filter((item) => item.enable === true).length;
  const pageProgress = percent(enabledPages, pages.length);

  const pendingCount = countOr(overview.pendingSuggestionCount, pendingSuggestions.length);
  const breakdown = suggestionBreakdown(overview);
  const aiDetail =
    pendingCount > 0 ? `${breakdown ? `${breakdown}；` : ''}接受前不会改动数据` : '全部处理完毕，暂无待审草稿';

  return [
    {
      key: 'databases',
      label: '数据连接',
      value: databaseCount,
      unit: '个',
      detail: `自动同步 ${autoDatabaseCount} · 手工连接 ${manualDatabaseCount}`,
      note: '',
      progress: databaseProgress,
      tone: 'primary',
      icon: 'database',
      link: '/DataStudio/StudioDatabase',
    },
    {
      key: 'tables',
      label: '数据表',
      value: tableCount,
      unit: '张',
      detail: `${enabledTableCount} 已启用 · ${disabledTableCount} 已停用`,
      note: tableNote,
      progress: tableProgress,
      tone: 'success',
      icon: 'table',
      link: '/DataStudio/StudioTable',
    },
    {
      key: 'pages',
      label: '页面',
      value: pageCount,
      unit: '个',
      detail: `${queryPageCount} 查询页 · ${dashboardPageCount} 看板 · ${customPageCount} 自定义 HTML`,
      note: '',
      progress: pageProgress,
      tone: 'info',
      icon: 'page',
      link: '/DataStudio/StudioPage',
    },
    {
      key: 'ai',
      label: '待审 AI 建议',
      value: pendingCount,
      unit: '条',
      detail: aiDetail,
      note: '',
      progress: null,
      tone: 'warning',
      icon: 'ai',
      link: '/DataStudio/Ai',
    },
  ];
}

function buildSuggestionTodo(overview: DataStudioWorkbenchOverview, now: Date): WorkbenchTodo | null {
  const suggestions = overview.pendingSuggestions ?? [];
  const count = countOr(overview.pendingSuggestionCount, suggestions.length);
  if (count <= 0) return null;

  const entries = suggestions.slice(0, WORKBENCH_TODO_LIMIT).map<WorkbenchTodoEntry>((item) => {
    const prompt = clean(item.prompt);
    const createUser = clean(item.createUser);
    return {
      id: `suggestion-${item.id}`,
      title: clean(item.targetName) || clean(item.model) || `建议 #${item.id}`,
      subtitle: prompt ? truncate(prompt, 48) : createUser ? `提交人 ${createUser}` : '等待人工接受',
      tag: suggestionKindShort(item.kind),
      time: formatRelativeTime(item.createTime ?? null, now),
      link: `/DataStudio/Ai?focus=${item.id}`,
    };
  });
  const breakdown = suggestionBreakdown(overview);
  return {
    key: 'suggestions',
    tone: 'warning',
    icon: 'ai',
    title: `${count} 条 AI 草稿等待人工接受`,
    count,
    description: `${breakdown ? `${breakdown}；` : ''}AI 只生成草稿，接受前不会改动任何数据。`,
    actionLabel: '去处理',
    link: entries[0]?.link ?? '/DataStudio/Ai',
    entries,
    moreCount: Math.max(0, count - entries.length),
  };
}

function buildDisabledTableTodo(overview: DataStudioWorkbenchOverview, now: Date): WorkbenchTodo | null {
  const tables = overview.tables ?? [];
  const disabledTables = tables.filter((item) => item.enable === false);
  const tableCount = countOr(overview.tableCount, tables.length);
  const enabledTableCount = countOr(overview.enabledTableCount, tables.filter((item) => item.enable === true).length);
  const count = Math.max(disabledTables.length, tableCount - enabledTableCount);
  if (count <= 0) return null;

  const entries = disabledTables.slice(0, WORKBENCH_TODO_LIMIT).map<WorkbenchTodoEntry>((item) => {
    const columns = toNumber(item.columnCount);
    const enabledColumns = toNumber(item.enabledColumnCount);
    const subtitleParts = [clean(item.databaseName), columns > 0 ? `字段 ${enabledColumns}/${columns}` : ''].filter(Boolean);
    return {
      id: `table-${item.id}`,
      title: tableTitle(item),
      subtitle: subtitleParts.length > 0 ? subtitleParts.join(' · ') : '停用后前台查询与页面不能再引用',
      tag: '已停用',
      time: formatRelativeTime(item.updateTime ?? null, now),
      link: `/DataStudio/StudioTable?focus=${item.id}`,
    };
  });
  const names = joinNames(disabledTables.map(tableTitle));
  return {
    key: 'tables',
    tone: 'info',
    icon: 'table',
    title: `${count} 张数据表已停用`,
    count,
    description: `${names ? `${names}。` : ''}停用后前台查询与页面不能再引用这些表。`,
    actionLabel: '查看数据表',
    link: entries[0]?.link ?? '/DataStudio/StudioTable',
    entries,
    moreCount: Math.max(0, count - entries.length),
  };
}

function buildDisabledQueryTodo(overview: DataStudioWorkbenchOverview, now: Date): WorkbenchTodo | null {
  const disabledQueries = overview.disabledQueries ?? [];
  if (disabledQueries.length === 0) return null;

  const pageLabelOf = (item: (typeof disabledQueries)[number]): string =>
    clean(item.pageDisplayName) || clean(item.pageCode) || '未指定页面';
  const queryLabelOf = (item: (typeof disabledQueries)[number]): string =>
    clean(item.displayName) || clean(item.name) || `查询 #${item.id}`;
  const entries = disabledQueries.slice(0, WORKBENCH_TODO_LIMIT).map<WorkbenchTodoEntry>((item) => {
    const code = clean(item.name);
    const pageId = toNumber(item.pageId);
    return {
      id: `query-${item.id}`,
      title: `${pageLabelOf(item)} / ${queryLabelOf(item)}`,
      subtitle: code ? `查询编码 ${code} · 停用草稿，复核只读 SQL 后再启用` : '停用草稿，复核只读 SQL 后再启用',
      tag: '停用',
      time: formatRelativeTime(item.updateTime ?? null, now),
      link: pageId > 0 ? `/DataStudio/StudioPage?focus=${pageId}` : '/DataStudio/StudioPage',
    };
  });
  const names = joinNames(disabledQueries.map((item) => `${pageLabelOf(item)} / ${queryLabelOf(item)}`));
  return {
    key: 'queries',
    tone: 'primary',
    icon: 'query',
    title: `${disabledQueries.length} 条停用的查询草稿等待复核`,
    count: disabledQueries.length,
    description: `${names ? `${names}；` : ''}确认只读 SQL 后再启用。`,
    actionLabel: '去复核',
    link: entries[0]?.link ?? '/DataStudio/StudioPage',
    entries,
    moreCount: Math.max(0, disabledQueries.length - entries.length),
  };
}

function buildPendingVersionTodo(overview: DataStudioWorkbenchOverview, now: Date): WorkbenchTodo | null {
  const pendingVersions = overview.pendingVersions ?? [];
  if (pendingVersions.length === 0) return null;

  const pageLabelOf = (item: (typeof pendingVersions)[number]): string =>
    clean(item.pageDisplayName) || clean(item.pageCode) || '未指定页面';
  const entries = pendingVersions.slice(0, WORKBENCH_TODO_LIMIT).map<WorkbenchTodoEntry>((item) => {
    const createUser = clean(item.createUser);
    const remark = clean(item.remark);
    const subtitleParts = [createUser ? `${createUser} 提交` : '', remark ? truncate(remark, 40) : '等待审批'].filter(Boolean);
    return {
      id: `version-${item.id}`,
      title: `${pageLabelOf(item)} v${item.version ?? '?'}`,
      subtitle: subtitleParts.join(' · '),
      tag: '待审批',
      time: formatRelativeTime(item.createTime ?? null, now),
      link: `/DataStudio/Ai?focus=${item.id}`,
    };
  });
  const names = joinNames(pendingVersions.map((item) => `${pageLabelOf(item)} v${item.version ?? '?'}`));
  return {
    key: 'versions',
    tone: 'warning',
    icon: 'version',
    title: `${pendingVersions.length} 个 HTML 草稿版本等待审批`,
    count: pendingVersions.length,
    description: `${names ? `${names}；` : ''}发布前必须人工审批。`,
    actionLabel: '去审批',
    link: '/DataStudio/Ai?tab=versions',
    entries,
    moreCount: Math.max(0, pendingVersions.length - entries.length),
  };
}

/** 待办与提醒：按 AI 建议、停用数据表、停用查询草稿、待审批 HTML 版本的优先级排列 */
export function buildWorkbenchTodos(overview: DataStudioWorkbenchOverview, now: Date = new Date()): WorkbenchTodo[] {
  const todos = [
    buildSuggestionTodo(overview, now),
    buildDisabledTableTodo(overview, now),
    buildDisabledQueryTodo(overview, now),
    buildPendingVersionTodo(overview, now),
  ].filter((item): item is WorkbenchTodo => item !== null);
  return todos;
}

/** 最近更新：按类型补充图标与兜底跳转，时间用相对时间展示 */
export function buildWorkbenchRecents(overview: DataStudioWorkbenchOverview, now: Date = new Date()): WorkbenchRecentItem[] {
  return (overview.recents ?? []).map<WorkbenchRecentItem>((item, index) => {
    const type = (item.type || '').toLowerCase();
    const meta = RECENT_META[type] ?? RECENT_FALLBACK;
    return {
      id: `recent-${type || 'unknown'}-${index}`,
      typeLabel: meta.label,
      title: clean(item.title) || meta.label,
      description: clean(item.description),
      time: formatRelativeTime(item.time ?? null, now),
      link: clean(item.link) || meta.link,
      tone: meta.tone,
      icon: meta.icon,
    };
  });
}
