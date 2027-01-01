import { describe, expect, it } from 'vitest';
import {
  buildConnectionPayload,
  connectionTitle,
  countConnectionKinds,
  countTablesByDatabase,
  createConnectionForm,
  dbTypeLabel,
  dbTypeOptionsWith,
  describeConnectionTest,
  filterConnections,
  formatDbShort,
  isConnectionNameReadonly,
  sortConnections,
  tableCountOf,
  tablesPathForDatabase,
  validateConnectionForm,
} from './connections.logic';
import type { StudioDatabase, StudioTable } from '../api';

const databases: StudioDatabase[] = [
  {
    id: 1,
    name: 'prod-order',
    displayName: '生产订单库',
    dbType: 'SqlServer',
    isManual: false,
    enable: true,
    sort: 30,
    description: '订单主库',
  },
  {
    id: 2,
    name: 'crm-mysql',
    displayName: '客户中心',
    dbType: 'MySql',
    isManual: true,
    enable: true,
    sort: 20,
    description: 'CRM 客户与回访线索',
  },
  {
    id: 3,
    name: 'legacy-report',
    displayName: '',
    dbType: 'SQLite',
    isManual: true,
    enable: false,
    sort: 10,
    description: '',
  },
];

const tables: StudioTable[] = [
  { id: 1, databaseId: 1, enable: true },
  { id: 2, databaseId: 1, enable: false },
  { id: 3, databaseId: 2, enable: true },
];

describe('connections.logic', () => {
  it('按数据库编号统计引用数据表总数与启用数', () => {
    const counts = countTablesByDatabase(tables);
    expect(counts['1']).toEqual({ total: 2, enabled: 1 });
    expect(counts['2']).toEqual({ total: 1, enabled: 1 });
    expect(tableCountOf(counts, 1)).toEqual({ total: 2, enabled: 1 });
    expect(tableCountOf(counts, '2')).toEqual({ total: 1, enabled: 1 });
    expect(tableCountOf(counts, 3)).toEqual({ total: 0, enabled: 0 });
    expect(tableCountOf(counts, undefined)).toEqual({ total: 0, enabled: 0 });
    expect(countTablesByDatabase([])).toEqual({});
  });

  it('统计全部、自动同步与手工连接数量', () => {
    expect(countConnectionKinds(databases)).toEqual({ all: 3, auto: 1, manual: 2 });
    expect(countConnectionKinds([])).toEqual({ all: 0, auto: 0, manual: 0 });
  });

  it('按类型与关键字筛选连接', () => {
    expect(filterConnections(databases, 'all', '').map((item) => item.id)).toEqual([1, 2, 3]);
    expect(filterConnections(databases, 'auto', '').map((item) => item.id)).toEqual([1]);
    expect(filterConnections(databases, 'manual', '').map((item) => item.id)).toEqual([2, 3]);
    expect(filterConnections(databases, 'all', 'sqlite').map((item) => item.id)).toEqual([3]);
    expect(filterConnections(databases, 'all', '客户').map((item) => item.id)).toEqual([2]);
    expect(filterConnections(databases, 'manual', '客户').map((item) => item.id)).toEqual([2]);
    expect(filterConnections(databases, 'auto', '客户')).toEqual([]);
    expect(filterConnections(databases, 'manual', '不存在')).toEqual([]);
  });

  it('按 Sort 与编号稳定排序连接', () => {
    expect(sortConnections(databases).map((item) => item.id)).toEqual([3, 2, 1]);
    const sameSort: StudioDatabase[] = [
      { id: 9, sort: 1 },
      { id: 4, sort: 1 },
    ];
    expect(sortConnections(sameSort).map((item) => item.id)).toEqual([4, 9]);
  });

  it('连接展示名、类型短标签与类型文案', () => {
    expect(connectionTitle(databases[0])).toBe('生产订单库');
    expect(connectionTitle(databases[2])).toBe('legacy-report');
    expect(connectionTitle({ name: '', displayName: '' })).toBe('未命名连接');
    expect(formatDbShort('SqlServer')).toBe('SQL');
    expect(formatDbShort('mysql')).toBe('My');
    expect(formatDbShort('PostgreSQL')).toBe('PG');
    expect(formatDbShort('Oracle')).toBe('ORA');
    expect(formatDbShort('SQLite')).toBe('Lite');
    expect(formatDbShort('Dameng')).toBe('DAM');
    expect(formatDbShort('')).toBe('DB');
    expect(formatDbShort(null)).toBe('DB');
    expect(dbTypeLabel('SQLite')).toBe('SQLite');
    expect(dbTypeLabel('')).toBe('未指定类型');
    expect(dbTypeOptionsWith('SqlServer')).toContain('SQLite');
    expect(dbTypeOptionsWith('Dameng')).toContain('Dameng');
    expect(dbTypeOptionsWith('')).not.toContain('');
  });

  it('新建连接默认手工连接并启用，编辑时不回显连接串', () => {
    expect(createConnectionForm()).toEqual({
      name: '',
      displayName: '',
      isManual: true,
      dbType: 'SqlServer',
      connectionString: '',
      enable: true,
      sort: 0,
      description: '',
    });
    const editing = createConnectionForm({ ...databases[1], connectionString: 'Server=secret' });
    expect(editing).toMatchObject({
      name: 'crm-mysql',
      displayName: '客户中心',
      isManual: true,
      dbType: 'MySql',
      connectionString: '',
      enable: true,
      sort: 20,
      description: 'CRM 客户与回访线索',
    });
    expect(createConnectionForm({ id: 9, name: 'x', dbType: '' }).dbType).toBe('SqlServer');
  });

  it('仅编辑态自动同步连接的 Name 只读', () => {
    expect(isConnectionNameReadonly(true, false)).toBe(true);
    expect(isConnectionNameReadonly(true, true)).toBe(false);
    expect(isConnectionNameReadonly(false, false)).toBe(false);
    expect(isConnectionNameReadonly(false, true)).toBe(false);
  });

  it('校验连接表单：必填、连接串规则与名称唯一性', () => {
    const base = {
      name: 'new-conn',
      displayName: '新连接',
      isManual: true,
      dbType: 'SqlServer',
      connectionString: 'Server=.;Database=Test;',
      enable: true,
      sort: 0,
      description: '',
    };
    expect(validateConnectionForm(base, { editing: false, existing: databases })).toEqual({});
    const missing = validateConnectionForm(
      { ...base, name: '', displayName: '', dbType: '', connectionString: '' },
      { editing: false, existing: databases },
    );
    expect(missing.name).toBe('请填写连接名');
    expect(missing.displayName).toBe('请填写显示名');
    expect(missing.dbType).toBeTruthy();
    expect(missing.connectionString).toBe('手工连接必须填写连接字符串，它会被加密保存');
    expect(
      validateConnectionForm({ ...base, name: 'bad name' }, { editing: false, existing: databases })
        .name,
    ).toBeTruthy();
    expect(
      validateConnectionForm(
        { ...base, name: 'CRM-MYSQL' },
        { editing: false, existing: databases },
      ).name,
    ).toContain('已存在');
    // 编辑自身时允许保留原名
    expect(
      validateConnectionForm(
        { ...base, name: 'crm-mysql', connectionString: '' },
        { editing: true, editingId: 2, originalIsManual: true, existing: databases },
      ),
    ).toEqual({});
    // 编辑手工连接留空连接串表示不修改
    expect(
      validateConnectionForm(
        { ...base, connectionString: '  ' },
        { editing: true, editingId: 2, originalIsManual: true, existing: databases },
      ).connectionString,
    ).toBeUndefined();
    // 自动同步转手工连接必须补填连接串
    expect(
      validateConnectionForm(
        { ...base, isManual: true, connectionString: '' },
        { editing: true, editingId: 1, originalIsManual: false, existing: databases },
      ).connectionString,
    ).toBe('切换为手工连接时需要填写连接字符串');
    // 自动同步连接不需要连接串
    expect(
      validateConnectionForm(
        { ...base, isManual: false, connectionString: '', name: 'prod-order' },
        { editing: true, editingId: 1, originalIsManual: false, existing: databases },
      ),
    ).toEqual({});
    // 编辑自动同步连接时 Name 只读，跳过格式与重复校验
    expect(
      validateConnectionForm(
        { ...base, isManual: false, name: 'prod order', connectionString: '' },
        { editing: true, editingId: 1, originalIsManual: false, existing: databases },
      ),
    ).toEqual({});
    expect(
      validateConnectionForm(
        { ...base, connectionString: 'x'.repeat(2001) },
        { editing: false, existing: databases },
      ).connectionString,
    ).toBeTruthy();
    expect(
      validateConnectionForm({ ...base, sort: -1 }, { editing: false, existing: databases }).sort,
    ).toBeTruthy();
    expect(
      validateConnectionForm({ ...base, sort: 1.2 }, { editing: false, existing: databases }).sort,
    ).toBeTruthy();
    expect(
      validateConnectionForm(
        { ...base, description: 'x'.repeat(501) },
        { editing: false, existing: databases },
      ).description,
    ).toBeTruthy();
  });

  it('连接载荷在连接串为空或自动连接时不包含 ConnectionString', () => {
    const manual = {
      name: ' crm-mysql ',
      displayName: ' 客户中心 ',
      isManual: true,
      dbType: ' MySql ',
      connectionString: ' Server=.;Database=crm; ',
      enable: true,
      sort: 20,
      description: ' 线索 ',
    };
    expect(buildConnectionPayload(manual)).toEqual({
      Name: 'crm-mysql',
      DisplayName: '客户中心',
      IsManual: true,
      DbType: 'MySql',
      Enable: true,
      Sort: 20,
      Description: '线索',
      ConnectionString: 'Server=.;Database=crm;',
    });
    const emptySecret = buildConnectionPayload({ ...manual, connectionString: '   ' });
    expect(emptySecret).not.toHaveProperty('ConnectionString');
    const auto = buildConnectionPayload({ ...manual, isManual: false });
    expect(auto).not.toHaveProperty('ConnectionString');
    expect(auto.IsManual).toBe(false);
    expect(buildConnectionPayload({ ...manual, sort: Number.NaN }).Sort).toBe(0);
  });

  it('测试结果文案包含成功/失败与耗时', () => {
    expect(describeConnectionTest(null)).toBeNull();
    expect(describeConnectionTest({ success: true, elapsedMs: 12 })).toEqual({
      success: true,
      text: '连接正常 · 耗时 12 ms',
    });
    expect(describeConnectionTest({ success: true })).toEqual({ success: true, text: '连接正常' });
    expect(
      describeConnectionTest({ success: false, elapsedMs: 3.6, message: '无法打开数据库' }),
    ).toEqual({
      success: false,
      text: '连接失败：无法打开数据库 · 耗时 4 ms',
    });
    expect(describeConnectionTest({ success: false })).toEqual({
      success: false,
      text: '连接失败',
    });
    expect(describeConnectionTest({ elapsedMs: 5 })).toEqual({
      success: false,
      text: '连接失败 · 耗时 5 ms',
    });
  });

  it('引用数据表入口携带 databaseId 查询参数', () => {
    expect(tablesPathForDatabase(12)).toBe('/DataStudio/StudioTable?databaseId=12');
    expect(tablesPathForDatabase('a b')).toBe('/DataStudio/StudioTable?databaseId=a%20b');
  });
});
