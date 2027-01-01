import { describe, expect, it } from 'vitest';
import {
  buildTableCreatePayload,
  buildTableSettingsPayload,
  cloneTableSettingsDraft,
  createDefaultTableForm,
  createTableSettingsDraft,
  describeRowPermission,
  isTableSettingsDirty,
  splitRoleNames,
  validateTableCreateForm,
  validateTableSettings,
} from './tableSettings.logic';
import type { StudioDatabase, StudioTable } from '../api';

const table: StudioTable = {
  id: 1,
  databaseId: 10,
  name: 'order_detail',
  displayName: '订单明细',
  tableName: 'dbo.Orders',
  sort: 5,
  enable: true,
  description: '订单主表',
  rowFilter: 'TenantId = {#TenantId}',
  systemRoles: '管理员, 财务审计',
};

const databases: StudioDatabase[] = [
  { id: 10, name: 'prod-order', displayName: '生产订单库', dbType: 'SqlServer' },
  { id: 20, name: 'crm-mysql', displayName: '客户中心', dbType: 'MySql' },
];

describe('tableSettings.logic', () => {
  it('由服务端数据生成草稿，保留可编辑字段', () => {
    const draft = createTableSettingsDraft(table);
    expect(draft).toEqual({
      displayName: '订单明细',
      name: 'order_detail',
      tableName: 'dbo.Orders',
      databaseId: 10,
      sort: 5,
      enable: true,
      description: '订单主表',
      rowFilter: 'TenantId = {#TenantId}',
      systemRoles: '管理员, 财务审计',
    });
    expect(cloneTableSettingsDraft(draft)).not.toBe(draft);
    expect(cloneTableSettingsDraft(draft)).toEqual(draft);
  });

  it('草稿比较只关注可编辑字段变化', () => {
    const original = createTableSettingsDraft(table);
    expect(isTableSettingsDirty({ ...original }, original)).toBe(false);
    expect(isTableSettingsDirty({ ...original, displayName: '订单' }, original)).toBe(true);
    expect(isTableSettingsDirty({ ...original, tableName: 'dbo.Orders2' }, original)).toBe(true);
    expect(isTableSettingsDirty({ ...original, sort: 1 }, original)).toBe(true);
    expect(isTableSettingsDirty({ ...original, enable: false }, original)).toBe(true);
    expect(isTableSettingsDirty({ ...original, description: '改了' }, original)).toBe(true);
    expect(isTableSettingsDirty({ ...original, rowFilter: 'UserId = {#UserId}' }, original)).toBe(
      true,
    );
    expect(isTableSettingsDirty({ ...original, systemRoles: '管理员' }, original)).toBe(true);
    // 只读字段不参与比较
    expect(isTableSettingsDirty({ ...original, name: 'renamed', databaseId: 99 }, original)).toBe(
      false,
    );
  });

  it('校验表设置必填项、长度与排序', () => {
    const original = createTableSettingsDraft(table);
    expect(validateTableSettings(original)).toEqual({});
    const empty = validateTableSettings({ ...original, displayName: '  ', tableName: '' });
    expect(empty.displayName).toBe('显示名不能为空');
    expect(empty.tableName).toBe('物理表或视图名不能为空');
    const invalid = validateTableSettings({
      ...original,
      sort: -1,
      description: 'x'.repeat(501),
      rowFilter: 'x'.repeat(1001),
      systemRoles: 'x'.repeat(501),
    });
    expect(invalid.sort).toContain('不小于 0');
    expect(invalid.description).toBeTruthy();
    expect(invalid.rowFilter).toBeTruthy();
    expect(invalid.systemRoles).toBeTruthy();
    expect(validateTableSettings({ ...original, sort: 1.5 }).sort).toBeTruthy();
    expect(
      validateTableSettings({ ...original, displayName: 'x'.repeat(101) }).displayName,
    ).toBeTruthy();
    expect(
      validateTableSettings({ ...original, tableName: 'x'.repeat(201) }).tableName,
    ).toBeTruthy();
  });

  it('表设置载荷不包含只读的资源编码与所属连接，清空表达式也会提交', () => {
    const draft = {
      ...createTableSettingsDraft(table),
      displayName: ' 订单明细 ',
      tableName: ' dbo.Orders ',
      rowFilter: '',
      systemRoles: '',
      description: '',
    };
    expect(buildTableSettingsPayload(draft)).toEqual({
      DisplayName: '订单明细',
      TableName: 'dbo.Orders',
      Sort: 5,
      Enable: true,
      Description: '',
      RowFilter: '',
      SystemRoles: '',
    });
    const payload = buildTableSettingsPayload(draft);
    expect(payload).not.toHaveProperty('Name');
    expect(payload).not.toHaveProperty('DatabaseId');
  });

  it('新建表单默认带入连接与启用状态', () => {
    expect(createDefaultTableForm(databases)).toMatchObject({
      databaseId: 10,
      enable: true,
      name: '',
      displayName: '',
    });
    expect(createDefaultTableForm(databases, '20').databaseId).toBe(20);
    expect(createDefaultTableForm(databases, '404').databaseId).toBe(10);
    expect(createDefaultTableForm([], '20').databaseId).toBeUndefined();
  });

  it('新建表单校验必填、编码规则与同连接唯一性', () => {
    const existing: StudioTable[] = [
      { id: 1, databaseId: 10, name: 'order_detail' },
      { id: 2, databaseId: 20, name: 'other_name' },
    ];
    const base = {
      databaseId: 10,
      name: 'order_archive',
      displayName: '订单归档',
      tableName: 'dbo.OrdersArchive',
      description: '',
      enable: true,
    };
    expect(validateTableCreateForm(base, databases, existing)).toEqual({});
    const missing = validateTableCreateForm(
      {
        databaseId: undefined,
        name: '',
        displayName: '',
        tableName: '',
        description: '',
        enable: true,
      },
      databases,
      existing,
    );
    expect(missing.databaseId).toBeTruthy();
    expect(missing.name).toBeTruthy();
    expect(missing.displayName).toBeTruthy();
    expect(missing.tableName).toBeTruthy();
    expect(validateTableCreateForm({ ...base, databaseId: undefined }, [], []).databaseId).toBe(
      '请先创建数据连接',
    );
    expect(
      validateTableCreateForm({ ...base, databaseId: 99 }, databases, existing).databaseId,
    ).toBeTruthy();
    expect(
      validateTableCreateForm({ ...base, name: 'bad-name' }, databases, existing).name,
    ).toContain('字母开头');
    expect(validateTableCreateForm({ ...base, name: '1abc' }, databases, existing).name).toContain(
      '字母开头',
    );
    expect(
      validateTableCreateForm({ ...base, name: 'ORDER_DETAIL' }, databases, existing).name,
    ).toContain('已被占用');
    // 不同连接下允许同名资源编码
    expect(
      validateTableCreateForm(
        { ...base, databaseId: 20, name: 'order_detail' },
        databases,
        existing,
      ),
    ).toEqual({});
    expect(
      validateTableCreateForm({ ...base, name: 'a' }, databases, existing).name,
    ).toBeUndefined();
    expect(
      validateTableCreateForm({ ...base, description: 'x'.repeat(501) }, databases, existing)
        .description,
    ).toBeTruthy();
  });

  it('新建数据表载荷包含连接、编码、显示名、物理表、说明与启用', () => {
    expect(
      buildTableCreatePayload({
        databaseId: 10,
        name: ' order_archive ',
        displayName: ' 订单归档 ',
        tableName: ' dbo.OrdersArchive ',
        description: ' 归档 ',
        enable: false,
      }),
    ).toEqual({
      DatabaseId: 10,
      Name: 'order_archive',
      DisplayName: '订单归档',
      TableName: 'dbo.OrdersArchive',
      Description: '归档',
      Enable: false,
    });
  });

  it('豁免角色支持中英文分隔符，并生成行级权限摘要', () => {
    expect(splitRoleNames('管理员, 财务审计')).toEqual(['管理员', '财务审计']);
    expect(splitRoleNames('管理员，财务审计、审计; 管理员\n其他')).toEqual([
      '管理员',
      '财务审计',
      '审计',
      '管理员',
      '其他',
    ]);
    expect(splitRoleNames('')).toEqual([]);
    expect(splitRoleNames(null)).toEqual([]);
    expect(describeRowPermission('TenantId = {#TenantId}', '管理员, 财务审计')).toBe(
      '当前表达式：TenantId = {#TenantId}；豁免角色：管理员、财务审计。',
    );
    expect(describeRowPermission('', '管理员')).toContain('未配置过滤表达式（返回全部行）');
    expect(describeRowPermission('', '管理员')).toContain('仅表示配置预留');
    expect(describeRowPermission('', '')).toBe('未配置过滤表达式（返回全部行）；无豁免角色。');
  });
});
