/**
 * 数据表列表的纯逻辑：连接筛选归一、关键字/状态/权限筛选、排序、分页与字段计数汇总。
 */
import type { StudioColumn, StudioDatabase, StudioTable } from '../api';
import { splitRoleNames } from './tableSettings.logic';

/** 启用状态筛选 */
export type TableStatusFilter = 'all' | 'enabled' | 'disabled';

/** 行级权限筛选 */
export type TablePermissionFilter = 'all' | 'configured' | 'none';

export interface TableFilters {
  keyword: string;
  connectionId: string;
  status: TableStatusFilter;
  permission: TablePermissionFilter;
  page: number;
  pageSize: number;
}

export interface ColumnCount {
  total: number;
  enabled: number;
}

export interface TableStatusCounts {
  total: number;
  enabled: number;
  disabled: number;
  configured: number;
}

export interface PagedResult<T> {
  rows: T[];
  total: number;
  pages: number;
  page: number;
  pageSize: number;
}

export const TABLE_PAGE_SIZE = 10;
export const ALL_CONNECTIONS = 'all';
export const UNLINKED_CONNECTION = 'none';

function toNumber(value: unknown, fallback = 0): number {
  const n = Number(value);
  return Number.isFinite(n) ? n : fallback;
}

function asText(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

/** 归一连接筛选值：只接受 all、none 或正整数编号，其余回退为 all */
export function normalizeConnectionFilter(value: unknown): string {
  if (typeof value !== 'string' && typeof value !== 'number') return ALL_CONNECTIONS;
  const text = String(value).trim();
  if (!text) return ALL_CONNECTIONS;
  if (text === ALL_CONNECTIONS || text === UNLINKED_CONNECTION) return text;
  return /^\d+$/.test(text) && Number(text) > 0 ? String(Number(text)) : ALL_CONNECTIONS;
}

/** 列表默认筛选条件；来自路由的连接编号会预先带入 */
export function createDefaultTableFilters(connectionId: unknown = ALL_CONNECTIONS): TableFilters {
  return {
    keyword: '',
    connectionId: normalizeConnectionFilter(connectionId),
    status: 'all',
    permission: 'all',
    page: 1,
    pageSize: TABLE_PAGE_SIZE,
  };
}

/** 数据表展示名：优先显示名，其次资源编码、物理表名 */
export function tableTitle(table: Pick<StudioTable, 'displayName' | 'name' | 'tableName'>): string {
  return (
    asText(table.displayName).trim() ||
    asText(table.name).trim() ||
    asText(table.tableName).trim() ||
    '未命名数据表'
  );
}

/** 是否配置了行级权限表达式 */
export function hasRowPermission(table: Pick<StudioTable, 'rowFilter'>): boolean {
  return asText(table.rowFilter).trim().length > 0;
}

/** 数据表筛选是否生效（不含分页） */
export function hasActiveTableFilters(filters: TableFilters): boolean {
  return (
    filters.keyword.trim().length > 0 ||
    filters.connectionId !== ALL_CONNECTIONS ||
    filters.status !== 'all' ||
    filters.permission !== 'all'
  );
}

/** 行级权限列悬浮说明 */
export function rowPermissionTooltip(
  table: Pick<StudioTable, 'rowFilter' | 'systemRoles'>,
): string {
  if (!hasRowPermission(table)) return '未配置行级权限：所有用户可读取全部行';
  const roles = splitRoleNames(table.systemRoles);
  return `行级权限：${asText(table.rowFilter).trim()}\n豁免角色：${roles.length ? roles.join('、') : '无'}`;
}

/** 按 Sort 升序、编号升序稳定排序数据表 */
export function sortTablesBySort(tables: readonly StudioTable[]): StudioTable[] {
  return tables
    .map((table, index) => ({ table, index }))
    .sort(
      (a, b) =>
        toNumber(a.table.sort) - toNumber(b.table.sort) ||
        toNumber(a.table.id) - toNumber(b.table.id) ||
        a.index - b.index,
    )
    .map((item) => item.table);
}

/** 筛选数据表。databaseIds 用于识别「未关联连接」的数据表 */
export function filterTables(
  tables: readonly StudioTable[],
  filters: TableFilters,
  databaseIds: ReadonlySet<number> = new Set(),
): StudioTable[] {
  const keyword = filters.keyword.trim().toLowerCase();
  return tables.filter((table) => {
    if (filters.connectionId !== ALL_CONNECTIONS) {
      if (filters.connectionId === UNLINKED_CONNECTION) {
        const id = Number(table.databaseId);
        if (Number.isFinite(id) && databaseIds.has(id)) return false;
      } else if (String(table.databaseId ?? '') !== filters.connectionId) {
        return false;
      }
    }
    if (filters.status === 'enabled' && !table.enable) return false;
    if (filters.status === 'disabled' && table.enable) return false;
    if (filters.permission === 'configured' && !hasRowPermission(table)) return false;
    if (filters.permission === 'none' && hasRowPermission(table)) return false;
    if (keyword) {
      const haystack =
        `${asText(table.displayName)} ${asText(table.name)} ${asText(table.tableName)}`.toLowerCase();
      if (!haystack.includes(keyword)) return false;
    }
    return true;
  });
}

/** 统计数据表启用、停用与已配置行级权限的数量 */
export function countTableStatus(tables: readonly StudioTable[]): TableStatusCounts {
  let enabled = 0;
  let configured = 0;
  for (const table of tables) {
    if (table.enable) enabled++;
    if (hasRowPermission(table)) configured++;
  }
  return { total: tables.length, enabled, disabled: tables.length - enabled, configured };
}

/** 客户端分页；页码越界时自动收敛到有效范围 */
export function paginateList<T>(
  items: readonly T[],
  page: number,
  pageSize: number,
): PagedResult<T> {
  const size = Math.max(1, Math.floor(toNumber(pageSize, 1)) || 1);
  const total = items.length;
  const pages = Math.max(1, Math.ceil(total / size));
  const current = Math.min(Math.max(1, Math.floor(toNumber(page, 1)) || 1), pages);
  const start = (current - 1) * size;
  return { rows: items.slice(start, start + size), total, pages, page: current, pageSize: size };
}

/** 按数据表汇总字段总数与启用字段数 */
export function countColumnsByTable(columns: readonly StudioColumn[]): Record<string, ColumnCount> {
  const result: Record<string, ColumnCount> = {};
  for (const column of columns) {
    const key = String(column.tableId ?? '');
    if (!key) continue;
    const entry = result[key] ?? { total: 0, enabled: 0 };
    entry.total += 1;
    if (column.enable) entry.enabled += 1;
    result[key] = entry;
  }
  return result;
}

/** 读取某张数据表的字段计数 */
export function columnCountOf(counts: Record<string, ColumnCount>, tableId: unknown): ColumnCount {
  return counts[String(tableId ?? '')] ?? { total: 0, enabled: 0 };
}

/** 按编号查找数据连接 */
export function findConnection(
  databases: readonly StudioDatabase[],
  databaseId: unknown,
): StudioDatabase | undefined {
  if (databaseId == null) return undefined;
  return databases.find((item) => String(item.id) === String(databaseId));
}

/** 连接展示名：优先显示名，其次连接名 */
export function connectionName(
  connection: Pick<StudioDatabase, 'name' | 'displayName'> | undefined,
): string {
  if (!connection) return '未关联';
  return asText(connection.displayName).trim() || asText(connection.name).trim() || '未命名连接';
}

/** 连接下拉选项文案：连接名 · 数据库类型 */
export function connectionOptionLabel(
  connection: Pick<StudioDatabase, 'name' | 'displayName' | 'dbType'>,
): string {
  const name = connectionName(connection);
  const type = asText(connection.dbType).trim();
  return type ? `${name} · ${type}` : name;
}

/** 当前已有数据连接的编号集合，用于「未关联连接」筛选 */
export function existingDatabaseIds(databases: readonly StudioDatabase[]): Set<number> {
  const ids = new Set<number>();
  for (const database of databases) {
    const id = Number(database.id);
    if (Number.isFinite(id)) ids.add(id);
  }
  return ids;
}
