import { describe, expect, it } from 'vitest';
import {
  countColumnsByTable,
  countTableStatus,
  createDefaultTableFilters,
  columnCountOf,
  connectionName,
  connectionOptionLabel,
  existingDatabaseIds,
  filterTables,
  findConnection,
  hasActiveTableFilters,
  hasRowPermission,
  normalizeConnectionFilter,
  paginateList,
  rowPermissionTooltip,
  sortTablesBySort,
  tableTitle,
} from './tables.logic';
import type { StudioColumn, StudioDatabase, StudioTable } from '../api';

const tables: StudioTable[] = [
  {
    id: 1,
    databaseId: 10,
    name: 'order_detail',
    displayName: '订单明细',
    tableName: 'dbo.Orders',
    rowFilter: 'TenantId = {#TenantId}',
    systemRoles: '管理员',
    enable: true,
    sort: 2,
  },
  {
    id: 2,
    databaseId: 20,
    name: 'customer',
    displayName: '客户档案',
    tableName: 'crm.Customer',
    rowFilter: '',
    enable: true,
    sort: 1,
  },
  {
    id: 3,
    databaseId: 99,
    name: 'orphan',
    displayName: '',
    tableName: 'orphan_table',
    rowFilter: '   ',
    enable: false,
    sort: 2,
  },
];

const databases: StudioDatabase[] = [
  { id: 10, name: 'prod-order', displayName: '生产订单库', dbType: 'SqlServer' },
  { id: 20, name: 'crm-mysql', displayName: '', dbType: 'MySql' },
];

describe('tables.logic', () => {
  it('连接筛选值只接受 all、none 或正整数编号', () => {
    expect(normalizeConnectionFilter(undefined)).toBe('all');
    expect(normalizeConnectionFilter('')).toBe('all');
    expect(normalizeConnectionFilter('all')).toBe('all');
    expect(normalizeConnectionFilter('none')).toBe('none');
    expect(normalizeConnectionFilter(12)).toBe('12');
    expect(normalizeConnectionFilter(' 7 ')).toBe('7');
    expect(normalizeConnectionFilter('007')).toBe('7');
    expect(normalizeConnectionFilter('0')).toBe('all');
    expect(normalizeConnectionFilter('abc')).toBe('all');
    expect(normalizeConnectionFilter('-3')).toBe('all');
  });

  it('默认筛选条件会预填路由带入的连接编号', () => {
    const filters = createDefaultTableFilters('12');
    expect(filters).toEqual({
      keyword: '',
      connectionId: '12',
      status: 'all',
      permission: 'all',
      page: 1,
      pageSize: 10,
    });
    expect(createDefaultTableFilters('bad').connectionId).toBe('all');
    expect(hasActiveTableFilters(filters)).toBe(true);
    expect(hasActiveTableFilters(createDefaultTableFilters())).toBe(false);
  });

  it('数据表按 Sort 与编号稳定排序', () => {
    expect(sortTablesBySort(tables).map((item) => item.id)).toEqual([2, 1, 3]);
  });

  it('关键字匹配显示名、资源编码与物理表名', () => {
    expect(
      filterTables(tables, { ...createDefaultTableFilters(), keyword: '订单' }).map((t) => t.id),
    ).toEqual([1]);
    expect(
      filterTables(tables, { ...createDefaultTableFilters(), keyword: 'CUSTOMER' }).map(
        (t) => t.id,
      ),
    ).toEqual([2]);
    expect(
      filterTables(tables, { ...createDefaultTableFilters(), keyword: 'dbo.orders' }).map(
        (t) => t.id,
      ),
    ).toEqual([1]);
    expect(filterTables(tables, { ...createDefaultTableFilters(), keyword: '不存在' })).toEqual([]);
  });

  it('按所属连接筛选，并识别未关联连接的数据表', () => {
    const ids = existingDatabaseIds(databases);
    expect(
      filterTables(tables, { ...createDefaultTableFilters('10') }, ids).map((t) => t.id),
    ).toEqual([1]);
    expect(
      filterTables(tables, { ...createDefaultTableFilters('none') }, ids).map((t) => t.id),
    ).toEqual([3]);
  });

  it('按启用状态与行级权限筛选，可叠加', () => {
    const enabled = filterTables(tables, { ...createDefaultTableFilters(), status: 'enabled' });
    expect(enabled.map((t) => t.id)).toEqual([1, 2]);
    const disabled = filterTables(tables, { ...createDefaultTableFilters(), status: 'disabled' });
    expect(disabled.map((t) => t.id)).toEqual([3]);
    expect(
      filterTables(tables, { ...createDefaultTableFilters(), permission: 'configured' }).map(
        (t) => t.id,
      ),
    ).toEqual([1]);
    expect(
      filterTables(tables, { ...createDefaultTableFilters(), permission: 'none' }).map((t) => t.id),
    ).toEqual([2, 3]);
    expect(
      filterTables(tables, {
        ...createDefaultTableFilters('10'),
        status: 'enabled',
        permission: 'configured',
        keyword: 'order',
      }).map((t) => t.id),
    ).toEqual([1]);
    expect(
      filterTables(tables, { ...createDefaultTableFilters('20'), permission: 'configured' }),
    ).toEqual([]);
  });

  it('统计启用、停用与已配置行级权限数量', () => {
    expect(countTableStatus(tables)).toEqual({ total: 3, enabled: 2, disabled: 1, configured: 1 });
    expect(countTableStatus([])).toEqual({ total: 0, enabled: 0, disabled: 0, configured: 0 });
  });

  it('客户端分页会收敛越界页码', () => {
    const items = Array.from({ length: 23 }, (_, index) => index + 1);
    const first = paginateList(items, 1, 10);
    expect(first.rows).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
    expect(first).toMatchObject({ total: 23, pages: 3, page: 1, pageSize: 10 });
    const last = paginateList(items, 3, 10);
    expect(last.rows).toEqual([21, 22, 23]);
    const clamped = paginateList(items, 99, 10);
    expect(clamped.page).toBe(3);
    expect(clamped.rows).toEqual([21, 22, 23]);
    expect(paginateList(items, 0, 10).page).toBe(1);
    expect(paginateList([], 5, 10)).toMatchObject({ rows: [], total: 0, pages: 1, page: 1 });
    expect(paginateList(items, 1, 0).pageSize).toBe(1);
  });

  it('按数据表汇总字段总数与启用数', () => {
    const columns: StudioColumn[] = [
      { id: 1, tableId: 1, enable: true },
      { id: 2, tableId: 1, enable: false },
      { id: 3, tableId: 1, enable: true },
      { id: 4, tableId: 2, enable: true },
    ];
    const counts = countColumnsByTable(columns);
    expect(counts['1']).toEqual({ total: 3, enabled: 2 });
    expect(counts['2']).toEqual({ total: 1, enabled: 1 });
    expect(columnCountOf(counts, 1)).toEqual({ total: 3, enabled: 2 });
    expect(columnCountOf(counts, '2')).toEqual({ total: 1, enabled: 1 });
    expect(columnCountOf(counts, 404)).toEqual({ total: 0, enabled: 0 });
    expect(columnCountOf(counts, undefined)).toEqual({ total: 0, enabled: 0 });
  });

  it('展示名、行级权限与连接文案', () => {
    expect(tableTitle(tables[0])).toBe('订单明细');
    expect(tableTitle(tables[2])).toBe('orphan');
    expect(tableTitle({ displayName: ' ', name: '', tableName: ' t ' })).toBe('t');
    expect(tableTitle({})).toBe('未命名数据表');
    expect(hasRowPermission(tables[0])).toBe(true);
    expect(hasRowPermission(tables[2])).toBe(false);
    expect(connectionName(findConnection(databases, 10))).toBe('生产订单库');
    expect(connectionName(findConnection(databases, 20))).toBe('crm-mysql');
    expect(connectionName(findConnection(databases, 404))).toBe('未关联');
    expect(connectionOptionLabel(databases[0])).toBe('生产订单库 · SqlServer');
    expect(connectionOptionLabel({ name: 'x', displayName: '', dbType: '' })).toBe('x');
    expect(findConnection(databases, undefined)).toBeUndefined();
    expect([...existingDatabaseIds(databases)].sort()).toEqual([10, 20]);
    expect(rowPermissionTooltip(tables[0])).toBe(
      '行级权限：TenantId = {#TenantId}\n豁免角色：管理员',
    );
    expect(rowPermissionTooltip(tables[1])).toBe('未配置行级权限：所有用户可读取全部行');
    expect(rowPermissionTooltip({ rowFilter: 'UserId = {#UserId}', systemRoles: '' })).toBe(
      '行级权限：UserId = {#UserId}\n豁免角色：无',
    );
  });
});
