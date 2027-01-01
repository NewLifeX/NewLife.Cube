/**
 * 查询与看板纯逻辑：页面筛选与展示、页面/查询表单校验与提交拼装、SQL 参数与字段白名单解析。
 */
import type {
  DataStudioHtmlVersion,
  DataStudioPage,
  StudioDatabase,
  StudioQuery,
  StudioTable,
} from '../api';
import { formatDateTime, formatRelativeTime, pageKindLabel, pageKindTag } from '../datastudio.logic';

export type PageKindFilter = 'all' | 'query' | 'dashboard' | 'custom';
export type PageKind = 'query' | 'dashboard' | 'custom';
export type PageKindTone = 'primary' | 'success' | 'info';

export interface PageKindFilterOption {
  value: PageKindFilter;
  label: string;
}

/** 页面类型筛选标签 */
export const PAGE_KIND_FILTERS: readonly PageKindFilterOption[] = [
  { value: 'all', label: '全部' },
  { value: 'query', label: '标准查询页' },
  { value: 'dashboard', label: '数据看板' },
  { value: 'custom', label: '自定义 HTML' },
];

export interface PageKindOption {
  value: PageKind;
  label: string;
  description: string;
}

/** 新建 / 编辑页面时的类型选项 */
export const PAGE_KIND_OPTIONS: readonly PageKindOption[] = [
  { value: 'query', label: '标准查询页', description: '表格查询，使用页面下的只读查询。' },
  { value: 'dashboard', label: '数据看板', description: '指标卡与图表组件，数据来自页面查询。' },
  { value: 'custom', label: '自定义 HTML', description: '沙箱 iframe，版本需审批后发布。' },
];

export interface FormValidationResult {
  valid: boolean;
  errors: Record<string, string>;
}

function clean(value: unknown): string {
  return typeof value === 'string' ? value.trim() : '';
}

/** 把接口里的 number | string | undefined 统一成有限数字 */
export function toFiniteNumber(value: unknown, fallback = 0): number {
  if (value === null || value === undefined || value === '') return fallback;
  const numeric = Number(value);
  return Number.isFinite(numeric) ? numeric : fallback;
}

/** 页面类型归一化，未知类型按标准查询页处理 */
export function normalizePageKind(kind: string | null | undefined): PageKind {
  switch ((kind || '').trim().toLowerCase()) {
    case 'dashboard':
      return 'dashboard';
    case 'custom':
      return 'custom';
    default:
      return 'query';
  }
}

/** 页面类型对应的图标色调 */
export function pageKindTone(kind: string | null | undefined): PageKindTone {
  switch (normalizePageKind(kind)) {
    case 'dashboard':
      return 'success';
    case 'custom':
      return 'info';
    default:
      return 'primary';
  }
}

/** 页面显示名：显示名 → 名称 → 编码 → 编号 */
export function pageTitle(page: Pick<DataStudioPage, 'displayName' | 'name' | 'code' | 'id'> | null | undefined): string {
  if (!page) return '未命名页面';
  return clean(page.displayName) || clean(page.name) || clean(page.code) || (page.id !== undefined && page.id !== null ? `页面 #${page.id}` : '未命名页面');
}

/** 页面访问路由：优先使用页面自己配置的路由，否则回退到 /DataStudio/Page/{code} */
export function resolvePageRoute(page: Pick<DataStudioPage, 'route' | 'code'> | null | undefined): string {
  if (!page) return '';
  const route = clean(page.route);
  if (route) return route;
  const code = clean(page.code);
  return code ? `/DataStudio/Page/${encodeURIComponent(code)}` : '';
}

/** 按页面类型与关键字筛选；关键字匹配显示名、名称与编码 */
export function filterPageList(
  pages: readonly DataStudioPage[],
  kind: PageKindFilter,
  keyword: string,
): DataStudioPage[] {
  const normalizedKeyword = keyword.trim().toLowerCase();
  return pages.filter((page) => {
    if (kind !== 'all' && normalizePageKind(page.kind) !== kind) return false;
    if (!normalizedKeyword) return true;
    const haystack = [clean(page.displayName), clean(page.name), clean(page.code)].filter(Boolean).join('\n').toLowerCase();
    return haystack.includes(normalizedKeyword);
  });
}

/** 页面类型筛选计数 */
export function pageKindCounts(pages: readonly DataStudioPage[]): Record<PageKindFilter, number> {
  const counts: Record<PageKindFilter, number> = { all: pages.length, query: 0, dashboard: 0, custom: 0 };
  for (const page of pages) counts[normalizePageKind(page.kind)] += 1;
  return counts;
}

/** 每个页面下的查询数量 */
export function countQueriesByPage(queries: readonly StudioQuery[]): Record<string, number> {
  const counts: Record<string, number> = {};
  for (const query of queries) {
    const key = String(query.pageId ?? '');
    if (!key) continue;
    counts[key] = (counts[key] ?? 0) + 1;
  }
  return counts;
}

/** 取某个页面下的查询，按排序号与编号升序 */
export function queriesForPage(queries: readonly StudioQuery[], pageId: unknown): StudioQuery[] {
  if (pageId === null || pageId === undefined || pageId === '') return [];
  const target = String(pageId);
  return queries
    .filter((query) => String(query.pageId ?? '') === target)
    .slice()
    .sort((a, b) => toFiniteNumber(a.sort) - toFiniteNumber(b.sort) || toFiniteNumber(a.id) - toFiniteNumber(b.id));
}

/** 查询显示名：显示名 → 编码 → 编号 */
export function queryTitle(query: Pick<StudioQuery, 'displayName' | 'name' | 'id'> | null | undefined): string {
  if (!query) return '未命名查询';
  return clean(query.displayName) || clean(query.name) || (query.id !== undefined && query.id !== null ? `查询 #${query.id}` : '未命名查询');
}

export interface PageListItem {
  id: string;
  title: string;
  code: string;
  kind: PageKind;
  kindLabel: string;
  kindTag: 'primary' | 'success' | 'warning' | 'info';
  kindTone: PageKindTone;
  enabled: boolean;
  queryCount: number;
  updatedText: string;
  updatedFull: string;
  publishedVersion: number;
}

/** 左侧页面列表项 */
export function buildPageListItems(
  pages: readonly DataStudioPage[],
  queries: readonly StudioQuery[],
  now: Date = new Date(),
): PageListItem[] {
  const counts = countQueriesByPage(queries);
  return pages.map((page) => {
    const id = String(page.id ?? '');
    const kind = normalizePageKind(page.kind);
    return {
      id,
      title: pageTitle(page),
      code: clean(page.code),
      kind,
      kindLabel: pageKindLabel(kind),
      kindTag: pageKindTag(kind),
      kindTone: pageKindTone(kind),
      enabled: page.enable === true,
      queryCount: counts[id] ?? 0,
      updatedText: formatRelativeTime(page.updateTime ?? null, now),
      updatedFull: formatDateTime(page.updateTime ?? null),
      publishedVersion: toFiniteNumber(page.publishedVersion),
    };
  });
}

/** 从路由 focus 参数定位页面编号；支持页面编号与页面编码 */
export function findPageIdByFocus(pages: readonly DataStudioPage[], focus: unknown): string {
  const raw = Array.isArray(focus) ? focus[0] : focus;
  const value = typeof raw === 'string' ? raw.trim() : typeof raw === 'number' ? String(raw) : '';
  if (!value) return '';
  const matched = pages.find(
    (page) =>
      String(page.id ?? '') === value ||
      (clean(page.code).length > 0 && clean(page.code).toLowerCase() === value.toLowerCase()),
  );
  return matched && matched.id !== undefined && matched.id !== null ? String(matched.id) : '';
}

/** 判断路由查询参数是否命中开关值（如 create=1） */
export function hasQueryFlag(value: unknown, expected = '1'): boolean {
  if (Array.isArray(value)) return value.some((item) => hasQueryFlag(item, expected));
  return typeof value === 'string' && value === expected;
}

/** 自定义 HTML 页面的待审批草稿版本数 */
export function countPendingHtmlVersions(versions: readonly DataStudioHtmlVersion[]): number {
  return versions.filter((version) => (version.status || '').toLowerCase() === 'draft').length;
}

export interface ParsedQueryParameter {
  name: string;
  label: string;
  type: string;
  required: boolean;
  defaultText: string;
  description: string;
}

export interface ParsedQueryField {
  name: string;
  label: string;
  type: string;
}

export interface JsonListResult<T> {
  ok: boolean;
  items: T[];
  error: string;
  raw: string;
}

function firstString(...values: unknown[]): string {
  for (const value of values) {
    const text = clean(value);
    if (text) return text;
  }
  return '';
}

function formatDefaultValue(value: unknown): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'string') return value;
  if (typeof value === 'number' || typeof value === 'boolean') return String(value);
  try {
    return JSON.stringify(value) ?? '';
  } catch {
    return String(value);
  }
}

/** 解析参数定义 JSON；非法或非数组时保留原文供界面友好展示 */
export function parseQueryParameters(jsonText: string | null | undefined): JsonListResult<ParsedQueryParameter> {
  const raw = typeof jsonText === 'string' ? jsonText : '';
  const trimmed = raw.trim();
  if (!trimmed) return { ok: true, items: [], error: '', raw: '' };
  let value: unknown;
  try {
    value = JSON.parse(trimmed);
  } catch {
    return { ok: false, items: [], error: '参数定义不是合法的 JSON，请检查括号与引号。', raw };
  }
  if (!Array.isArray(value)) {
    return { ok: false, items: [], error: '参数定义必须是 JSON 数组，元素为参数对象。', raw };
  }
  const items: ParsedQueryParameter[] = [];
  for (const entry of value) {
    if (!entry || typeof entry !== 'object' || Array.isArray(entry)) continue;
    const record = entry as Record<string, unknown>;
    const name = clean(record.name);
    if (!name) continue;
    items.push({
      name,
      label: firstString(record.label, record.displayName) || name,
      type: firstString(record.type) || 'String',
      required: record.required === true,
      defaultText: formatDefaultValue(record.default),
      description: clean(record.description),
    });
  }
  return { ok: true, items, error: '', raw };
}

/** 解析结果字段白名单 JSON；非法或非数组时保留原文供界面友好展示 */
export function parseQueryFields(jsonText: string | null | undefined): JsonListResult<ParsedQueryField> {
  const raw = typeof jsonText === 'string' ? jsonText : '';
  const trimmed = raw.trim();
  if (!trimmed) return { ok: true, items: [], error: '', raw: '' };
  let value: unknown;
  try {
    value = JSON.parse(trimmed);
  } catch {
    return { ok: false, items: [], error: '结果字段定义不是合法的 JSON，请检查括号与引号。', raw };
  }
  if (!Array.isArray(value)) {
    return { ok: false, items: [], error: '结果字段定义必须是 JSON 数组，元素可以是字段名或字段对象。', raw };
  }
  const items: ParsedQueryField[] = [];
  for (const entry of value) {
    if (typeof entry === 'string') {
      const name = entry.trim();
      if (name) items.push({ name, label: name, type: '' });
      continue;
    }
    if (!entry || typeof entry !== 'object' || Array.isArray(entry)) continue;
    const record = entry as Record<string, unknown>;
    const name = clean(record.name);
    if (!name) continue;
    items.push({
      name,
      label: firstString(record.label, record.displayName) || name,
      type: firstString(record.type, record.typeName),
    });
  }
  return { ok: true, items, error: '', raw };
}

/** 参数定义 JSON 校验：返回空串表示通过 */
export function queryParametersError(jsonText: string | null | undefined): string {
  const result = parseQueryParameters(jsonText);
  return result.ok ? '' : result.error;
}

/** 结果字段 JSON 校验：返回空串表示通过 */
export function queryFieldsError(jsonText: string | null | undefined): string {
  const result = parseQueryFields(jsonText);
  return result.ok ? '' : result.error;
}

export interface QueryLimitViews {
  timeout: string;
  maxRows: string;
  cacheSeconds: string;
}

/** 查询的超时 / 最大行数 / 缓存展示，0 表示使用服务端默认或不缓存 */
export function queryLimitViews(
  query: Pick<StudioQuery, 'timeout' | 'maxRows' | 'cacheSeconds'> | null | undefined,
): QueryLimitViews {
  const timeout = toFiniteNumber(query?.timeout);
  const maxRows = toFiniteNumber(query?.maxRows);
  const cacheSeconds = toFiniteNumber(query?.cacheSeconds);
  return {
    timeout: timeout > 0 ? `${timeout} 秒` : '服务端默认',
    maxRows: maxRows > 0 ? `${maxRows} 行` : '服务端默认',
    cacheSeconds: cacheSeconds > 0 ? `${cacheSeconds} 秒` : '未开启',
  };
}

export interface PageFormState {
  code: string;
  name: string;
  displayName: string;
  kind: PageKind;
  route: string;
  layout: string;
  enable: boolean;
  sort: number;
  description: string;
}

export function createPageFormState(): PageFormState {
  return {
    code: '',
    name: '',
    displayName: '',
    kind: 'query',
    route: '',
    layout: '',
    enable: true,
    sort: 0,
    description: '',
  };
}

/** 把已有页面转换为编辑表单 */
export function pageToForm(page: DataStudioPage | null | undefined): PageFormState {
  if (!page) return createPageFormState();
  return {
    code: clean(page.code),
    name: clean(page.name),
    displayName: clean(page.displayName),
    kind: normalizePageKind(page.kind),
    route: clean(page.route),
    layout: typeof page.layout === 'string' ? page.layout : '',
    enable: page.enable !== false,
    sort: Math.trunc(toFiniteNumber(page.sort)),
    description: clean(page.description),
  };
}

const PAGE_CODE_PATTERN = /^[A-Za-z][A-Za-z0-9_-]{0,49}$/;

/** 页面编码校验，规则与后端 StudioPage 一致 */
export function pageCodeError(code: string): string {
  const value = code.trim();
  if (!value) return '请填写页面编码';
  if (!PAGE_CODE_PATTERN.test(value)) return '页面编码需以字母开头，只能包含字母、数字、下划线和连字符，最长 50 个字符';
  return '';
}

/** 页面名称校验 */
export function pageNameError(name: string): string {
  const value = name.trim();
  if (!value) return '请填写页面名称';
  if (value.length > 100) return '页面名称不能超过 100 个字符';
  return '';
}

export function pageDisplayNameError(displayName: string): string {
  return displayName.trim().length > 100 ? '显示名不能超过 100 个字符' : '';
}

export function pageRouteError(route: string): string {
  return route.trim().length > 200 ? '路由不能超过 200 个字符' : '';
}

export function pageDescriptionError(description: string): string {
  return description.trim().length > 500 ? '说明不能超过 500 个字符' : '';
}

/** 布局 JSON 校验：仅数据看板生效，允许为空，必须是 JSON 对象 */
export function pageLayoutError(kind: string, layout: string): string {
  if (normalizePageKind(kind) !== 'dashboard') return '';
  const value = layout.trim();
  if (!value) return '';
  try {
    const parsed: unknown = JSON.parse(value);
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) {
      return '布局 JSON 必须是一个对象，例如 {"widgets":[]}';
    }
    return '';
  } catch {
    return '布局 JSON 不是合法的 JSON，请检查括号与引号';
  }
}

/** 页面表单校验 */
export function validatePageForm(form: PageFormState): FormValidationResult {
  const errors: Record<string, string> = {};
  const checks: Array<[string, string]> = [
    ['code', pageCodeError(form.code)],
    ['name', pageNameError(form.name)],
    ['displayName', pageDisplayNameError(form.displayName)],
    ['route', pageRouteError(form.route)],
    ['layout', pageLayoutError(form.kind, form.layout)],
    ['description', pageDescriptionError(form.description)],
  ];
  for (const [key, message] of checks) {
    if (message) errors[key] = message;
  }
  return { valid: Object.keys(errors).length === 0, errors };
}

/** 组装保存页面的请求体 */
export function buildPagePayload(form: PageFormState): Record<string, unknown> {
  const kind = normalizePageKind(form.kind);
  return {
    code: form.code.trim(),
    name: form.name.trim(),
    displayName: form.displayName.trim(),
    kind,
    route: form.route.trim(),
    layout: kind === 'dashboard' ? form.layout.trim() : '',
    enable: form.enable === true,
    sort: Math.trunc(toFiniteNumber(form.sort)),
    description: form.description.trim(),
  };
}

export interface QueryFormState {
  pageId: number;
  databaseId: number;
  tableId: number;
  name: string;
  displayName: string;
  sql: string;
  parameters: string;
  fields: string;
  timeout: number;
  maxRows: number;
  cacheSeconds: number;
  enable: boolean;
  sort: number;
  description: string;
}

/** 新建查询的默认值：默认停用，超时 30 秒、最多 1000 行、不缓存 */
export const QUERY_DEFAULTS = {
  timeout: 30,
  maxRows: 1000,
  cacheSeconds: 0,
} as const;

export function createQueryFormState(pageId?: unknown): QueryFormState {
  return {
    pageId: Math.trunc(toFiniteNumber(pageId)),
    databaseId: 0,
    tableId: 0,
    name: '',
    displayName: '',
    sql: '',
    parameters: '',
    fields: '',
    timeout: QUERY_DEFAULTS.timeout,
    maxRows: QUERY_DEFAULTS.maxRows,
    cacheSeconds: QUERY_DEFAULTS.cacheSeconds,
    enable: false,
    sort: 0,
    description: '',
  };
}

/** 把已有查询转换为编辑表单；新建时沿用当前页面编号 */
export function queryToForm(query: StudioQuery | null | undefined, pageIdFallback?: unknown): QueryFormState {
  if (!query) return createQueryFormState(pageIdFallback);
  return {
    pageId: Math.trunc(toFiniteNumber(query.pageId, Math.trunc(toFiniteNumber(pageIdFallback)))),
    databaseId: Math.trunc(toFiniteNumber(query.databaseId)),
    tableId: Math.trunc(toFiniteNumber(query.tableId)),
    name: clean(query.name),
    displayName: clean(query.displayName),
    sql: typeof query.sql === 'string' ? query.sql : '',
    parameters: typeof query.parameters === 'string' ? query.parameters : '',
    fields: typeof query.fields === 'string' ? query.fields : '',
    timeout: toFiniteNumber(query.timeout, QUERY_DEFAULTS.timeout),
    maxRows: toFiniteNumber(query.maxRows, QUERY_DEFAULTS.maxRows),
    cacheSeconds: toFiniteNumber(query.cacheSeconds, QUERY_DEFAULTS.cacheSeconds),
    enable: query.enable === true,
    sort: Math.trunc(toFiniteNumber(query.sort)),
    description: clean(query.description),
  };
}

const QUERY_NAME_PATTERN = /^[\p{L}_#][\p{L}\p{N}_$#]*$/u;

/** 查询编码校验，规则与后端 StudioQuery 的有效标识符校验一致 */
export function queryNameError(name: string): string {
  const value = name.trim();
  if (!value) return '请填写查询编码';
  if (value.length > 100) return '查询编码不能超过 100 个字符';
  if (!QUERY_NAME_PATTERN.test(value)) {
    return '查询编码需以字母、下划线或 # 开头，只能包含字母、数字、下划线、$ 和 #';
  }
  return '';
}

/** 查询表单校验：只做格式与必填校验，SQL 只读规则交由后端校验并回显错误 */
export function validateQueryForm(form: QueryFormState): FormValidationResult {
  const errors: Record<string, string> = {};
  const checks: Array<[string, string]> = [
    ['name', queryNameError(form.name)],
    ['displayName', form.displayName.trim().length > 100 ? '显示名不能超过 100 个字符' : ''],
    ['databaseId', toFiniteNumber(form.databaseId) > 0 ? '' : '请选择所属数据连接'],
    ['pageId', toFiniteNumber(form.pageId) > 0 ? '' : '缺少所属页面'],
    ['sql', form.enable === true && !form.sql.trim() ? '启用查询前请先填写 SQL 模板' : ''],
    ['parameters', queryParametersError(form.parameters)],
    ['fields', queryFieldsError(form.fields)],
    ['timeout', toFiniteNumber(form.timeout) < 0 ? '超时秒数不能小于 0' : ''],
    ['maxRows', toFiniteNumber(form.maxRows) < 0 ? '最大行数不能小于 0' : ''],
    ['cacheSeconds', toFiniteNumber(form.cacheSeconds) < 0 ? '缓存秒数不能小于 0' : ''],
    ['description', form.description.trim().length > 500 ? '说明不能超过 500 个字符' : ''],
  ];
  for (const [key, message] of checks) {
    if (message) errors[key] = message;
  }
  return { valid: Object.keys(errors).length === 0, errors };
}

/** 组装保存查询的请求体 */
export function buildQueryPayload(form: QueryFormState): Record<string, unknown> {
  const tableId = Math.trunc(toFiniteNumber(form.tableId));
  return {
    pageId: Math.trunc(toFiniteNumber(form.pageId)),
    databaseId: Math.trunc(toFiniteNumber(form.databaseId)),
    tableId: tableId > 0 ? tableId : 0,
    name: form.name.trim(),
    displayName: form.displayName.trim(),
    sql: form.sql.trim(),
    parameters: form.parameters.trim(),
    fields: form.fields.trim(),
    timeout: Math.trunc(toFiniteNumber(form.timeout)),
    maxRows: Math.trunc(toFiniteNumber(form.maxRows)),
    cacheSeconds: Math.trunc(toFiniteNumber(form.cacheSeconds)),
    enable: form.enable === true,
    sort: Math.trunc(toFiniteNumber(form.sort)),
    description: form.description.trim(),
  };
}

export interface DatabaseOption {
  id: number;
  label: string;
}

/** 查询表单的数据连接选项 */
export function buildDatabaseOptions(databases: readonly StudioDatabase[]): DatabaseOption[] {
  return databases
    .filter((database) => toFiniteNumber(database.id) > 0)
    .map((database) => ({
      id: Math.trunc(toFiniteNumber(database.id)),
      label: clean(database.displayName) || clean(database.name) || clean(database.dbType) || `连接 #${database.id}`,
    }));
}

export interface TableOption {
  id: number;
  label: string;
}

/** 查询表单的数据表选项，按所属连接过滤 */
export function buildTableOptions(tables: readonly StudioTable[], databaseId: unknown): TableOption[] {
  const target = toFiniteNumber(databaseId);
  if (target <= 0) return [];
  return tables
    .filter((table) => toFiniteNumber(table.id) > 0 && toFiniteNumber(table.databaseId) === target)
    .map((table) => ({
      id: Math.trunc(toFiniteNumber(table.id)),
      label: clean(table.displayName) || clean(table.name) || clean(table.tableName) || `数据表 #${table.id}`,
    }));
}
