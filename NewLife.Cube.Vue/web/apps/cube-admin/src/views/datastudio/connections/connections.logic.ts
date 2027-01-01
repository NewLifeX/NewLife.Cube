/**
 * 数据连接页的纯逻辑：搜索/类型筛选、引用数据表统计、表单校验与提交载荷、测试结果说明。
 */
import type { DataStudioConnectionTestResult, StudioDatabase, StudioTable } from '../api';

/** 连接类型筛选 */
export type ConnectionFilter = 'all' | 'auto' | 'manual';

/** 新建/编辑连接表单模型 */
export interface ConnectionFormModel {
  name: string;
  displayName: string;
  isManual: boolean;
  dbType: string;
  connectionString: string;
  enable: boolean;
  sort: number;
  description: string;
}

export type ConnectionFormErrors = Record<string, string>;

export interface ConnectionKindCounts {
  all: number;
  auto: number;
  manual: number;
}

export interface TableReferenceCount {
  total: number;
  enabled: number;
}

export interface ConnectionTestView {
  success: boolean;
  text: string;
}

export interface ConnectionValidationOptions {
  editing: boolean;
  editingId?: number | string | null;
  /** 编辑前该连接是否为手工连接（为 true 时数据库里已有可保留的连接串） */
  originalIsManual?: boolean;
  existing: readonly StudioDatabase[];
}

export const DB_TYPE_OPTIONS: readonly string[] = [
  'SqlServer',
  'MySql',
  'PostgreSQL',
  'Oracle',
  'SQLite',
];

/** 连接名规则：字母或下划线开头，仅含字母、数字、下划线、连字符与点 */
export const CONNECTION_NAME_PATTERN = /^[A-Za-z_][A-Za-z0-9_.-]*$/;

function asText(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

function asNumber(value: unknown, fallback = 0): number {
  const n = Number(value);
  return Number.isFinite(n) ? n : fallback;
}

/** 按数据连接汇总引用数据表总数与启用数量 */
export function countTablesByDatabase(
  tables: readonly StudioTable[],
): Record<string, TableReferenceCount> {
  const result: Record<string, TableReferenceCount> = {};
  for (const table of tables) {
    const key = String(table.databaseId ?? '');
    if (!key) continue;
    const entry = result[key] ?? { total: 0, enabled: 0 };
    entry.total += 1;
    if (table.enable) entry.enabled += 1;
    result[key] = entry;
  }
  return result;
}

/** 读取某个连接引用的数据表数量 */
export function tableCountOf(
  counts: Record<string, TableReferenceCount>,
  databaseId: unknown,
): TableReferenceCount {
  return counts[String(databaseId ?? '')] ?? { total: 0, enabled: 0 };
}

/** 统计全部、自动同步与手工连接数量 */
export function countConnectionKinds(list: readonly StudioDatabase[]): ConnectionKindCounts {
  let manual = 0;
  for (const item of list) {
    if (item.isManual) manual++;
  }
  return { all: list.length, auto: list.length - manual, manual };
}

/** 按类型与关键字筛选连接 */
export function filterConnections(
  list: readonly StudioDatabase[],
  filter: ConnectionFilter,
  keyword: string,
): StudioDatabase[] {
  const kw = keyword.trim().toLowerCase();
  return list.filter((item) => {
    if (filter === 'auto' && item.isManual) return false;
    if (filter === 'manual' && !item.isManual) return false;
    if (kw) {
      const haystack =
        `${asText(item.displayName)} ${asText(item.name)} ${asText(item.dbType)} ${asText(item.description)}`.toLowerCase();
      if (!haystack.includes(kw)) return false;
    }
    return true;
  });
}

/** 按 Sort、编号升序稳定排序连接 */
export function sortConnections(list: readonly StudioDatabase[]): StudioDatabase[] {
  return list
    .map((connection, index) => ({ connection, index }))
    .sort(
      (a, b) =>
        asNumber(a.connection.sort) - asNumber(b.connection.sort) ||
        asNumber(a.connection.id) - asNumber(b.connection.id) ||
        a.index - b.index,
    )
    .map((item) => item.connection);
}

/** 连接展示名 */
export function connectionTitle(connection: Pick<StudioDatabase, 'name' | 'displayName'>): string {
  return asText(connection.displayName).trim() || asText(connection.name).trim() || '未命名连接';
}

/** 数据库类型短标签，用于卡片图标 */
export function formatDbShort(dbType: string | null | undefined): string {
  const raw = asText(dbType).trim();
  switch (raw.toLowerCase()) {
    case 'sqlserver':
      return 'SQL';
    case 'mysql':
      return 'My';
    case 'postgresql':
    case 'postgres':
      return 'PG';
    case 'oracle':
      return 'ORA';
    case 'sqlite':
      return 'Lite';
    default:
      return raw ? raw.slice(0, 3).toUpperCase() : 'DB';
  }
}

/** 数据库类型展示文案 */
export function dbTypeLabel(dbType: string | null | undefined): string {
  return asText(dbType).trim() || '未指定类型';
}

/** 数据库类型下拉选项；当前值不在预设内时追加，允许保留自定义类型 */
export function dbTypeOptionsWith(value: string): string[] {
  const current = asText(value).trim();
  if (!current || DB_TYPE_OPTIONS.includes(current)) return [...DB_TYPE_OPTIONS];
  return [...DB_TYPE_OPTIONS, current];
}

/** 新建连接默认表单（默认手工连接） */
export function createConnectionForm(connection?: StudioDatabase | null): ConnectionFormModel {
  if (!connection) {
    return {
      name: '',
      displayName: '',
      isManual: true,
      dbType: 'SqlServer',
      connectionString: '',
      enable: true,
      sort: 0,
      description: '',
    };
  }
  return {
    name: asText(connection.name),
    displayName: asText(connection.displayName),
    isManual: Boolean(connection.isManual),
    dbType: asText(connection.dbType) || 'SqlServer',
    connectionString: '',
    enable: Boolean(connection.enable),
    sort: asNumber(connection.sort),
    description: asText(connection.description),
  };
}

/** 自动同步连接（编辑态）的 Name 只读，由配置中心维护 */
export function isConnectionNameReadonly(editing: boolean, isManual: boolean): boolean {
  return editing && !isManual;
}

/** 校验连接表单 */
export function validateConnectionForm(
  form: ConnectionFormModel,
  options: ConnectionValidationOptions,
): ConnectionFormErrors {
  const errors: ConnectionFormErrors = {};
  const nameReadonly = isConnectionNameReadonly(options.editing, form.isManual);
  const name = form.name.trim();
  if (!name) errors.name = '请填写连接名';
  else if (name.length > 50) errors.name = '连接名不能超过 50 个字符';
  else if (!nameReadonly && !CONNECTION_NAME_PATTERN.test(name)) {
    errors.name = '连接名需以字母或下划线开头，仅含字母、数字、下划线、连字符与点';
  } else if (
    !nameReadonly &&
    options.existing.some(
      (item) =>
        String(item.id ?? '') !== String(options.editingId ?? '') &&
        asText(item.name).trim().toLowerCase() === name.toLowerCase(),
    )
  ) {
    errors.name = `连接名「${name}」已存在，请更换`;
  }

  const displayName = form.displayName.trim();
  if (!displayName) errors.displayName = '请填写显示名';
  else if (displayName.length > 100) errors.displayName = '显示名不能超过 100 个字符';

  const dbType = form.dbType.trim();
  if (!dbType) errors.dbType = '请选择或填写数据库类型';
  else if (dbType.length > 50) errors.dbType = '数据库类型不能超过 50 个字符';

  const hasStoredSecret = Boolean(options.editing && options.originalIsManual);
  const secret = form.connectionString.trim();
  if (form.isManual) {
    if (!hasStoredSecret && !secret) {
      errors.connectionString = options.editing
        ? '切换为手工连接时需要填写连接字符串'
        : '手工连接必须填写连接字符串，它会被加密保存';
    } else if (secret.length > 2000) {
      errors.connectionString = '连接字符串不能超过 2000 个字符';
    }
  }

  if (!Number.isInteger(form.sort) || form.sort < 0) errors.sort = '排序需为不小于 0 的整数';
  if (form.description.trim().length > 500) errors.description = '说明不能超过 500 个字符';
  return errors;
}

/**
 * 连接提交载荷。连接串留空时不包含 ConnectionString，部分更新会保留原值；
 * 自动同步连接始终不提交连接串。
 */
export function buildConnectionPayload(form: ConnectionFormModel): Record<string, unknown> {
  const payload: Record<string, unknown> = {
    Name: form.name.trim(),
    DisplayName: form.displayName.trim(),
    IsManual: Boolean(form.isManual),
    DbType: form.dbType.trim(),
    Enable: Boolean(form.enable),
    Sort: Number.isInteger(form.sort) ? form.sort : 0,
    Description: form.description.trim(),
  };
  const secret = form.connectionString.trim();
  if (form.isManual && secret) payload.ConnectionString = secret;
  return payload;
}

/** 测试连接结果的内联文案（含耗时） */
export function describeConnectionTest(
  result: DataStudioConnectionTestResult | null | undefined,
): ConnectionTestView | null {
  if (!result) return null;
  const success = Boolean(result.success);
  const elapsed =
    typeof result.elapsedMs === 'number' && Number.isFinite(result.elapsedMs)
      ? ` · 耗时 ${Math.max(0, Math.round(result.elapsedMs))} ms`
      : '';
  if (success) return { success: true, text: `连接正常${elapsed}` };
  const message = asText(result.message).trim();
  return { success: false, text: `连接失败${message ? `：${message}` : ''}${elapsed}` };
}

/** 从数据连接跳转到数据表列表并带上连接筛选的地址 */
export function tablesPathForDatabase(databaseId: number | string): string {
  return `/DataStudio/StudioTable?databaseId=${encodeURIComponent(String(databaseId))}`;
}
