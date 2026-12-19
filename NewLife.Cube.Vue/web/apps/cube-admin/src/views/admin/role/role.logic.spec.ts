import { describe, expect, it } from 'vitest';
import {
  applyGrantToAll,
  applyGrantToBranch,
  branchRowIds,
  buildInitialChecked,
  buildPermissionMatrix,
  buildPermissionPayload,
  clonePermissionChecked,
  countGrantedFlags,
  countPermissionFlags,
  extractDataScopeOptions,
  isGrantKindDisabled,
  isPermissionCheckedDirty,
  parseDataScope,
  resolveDataScopeValue,
  roleIdOf,
  setPermissionFlag,
  toRoleSummary,
  visiblePermissionRows,
  type RolePermissionChecked,
  type RolePermissionNode,
} from './role.logic';

const tree: RolePermissionNode[] = [
  {
    id: 1,
    name: 'Dashboard',
    displayName: '工作台',
    flags: [
      { value: 1, name: '查看' },
      { value: 2, name: '新增' },
    ],
    granted: 1,
    children: [],
  },
  {
    id: 2,
    name: 'User',
    displayName: '用户管理',
    flags: [
      { value: 1, name: '查看' },
      { value: 2, name: '新增' },
      { value: 4, name: '修改' },
      { value: 8, name: '删除' },
    ],
    granted: 3,
    children: [
      {
        id: 21,
        name: 'UserList',
        displayName: '用户列表',
        flags: [{ value: 1, name: '查看' }],
        granted: 0,
      },
      {
        id: 22,
        name: 'UserExport',
        displayName: '用户导出',
        flags: [{ value: 1, name: '查看' }, { value: 16, name: '导出' }],
        granted: 16,
      },
    ],
  },
];

describe('role.logic 权限矩阵', () => {
  it('应把权限树按先序铺成带层级的矩阵行，并汇总权限位列', () => {
    const matrix = buildPermissionMatrix(tree);

    expect(matrix.rows.map((row) => [row.id, row.depth, row.parentId])).toEqual([
      [1, 0, null],
      [2, 0, null],
      [21, 1, 2],
      [22, 1, 2],
    ]);
    expect(matrix.columns.map((column) => column.value)).toEqual([1, 2, 4, 8, 16]);
    expect(matrix.columns[4]).toEqual({ value: 16, name: '导出' });
    expect(matrix.totalFlags).toBe(2 + 4 + 1 + 2);
    expect(matrix.rows[0].flagNames).toEqual({ 1: '查看', 2: '新增' });
    expect(matrix.rows[1].isBranch).toBe(true);
    expect(matrix.rows[1].subtreeIds).toEqual([2, 21, 22]);
    expect(matrix.rows[2].subtreeIds).toEqual([21]);
    expect(matrix.rows[3].flagNames[16]).toBe('导出');
  });

  it('应容忍空树与缺字段节点', () => {
    expect(buildPermissionMatrix([])).toEqual({ columns: [], rows: [], totalFlags: 0 });
    const matrix = buildPermissionMatrix([{ id: 3, name: 'NoFlags' }]);
    expect(matrix.rows).toHaveLength(1);
    expect(matrix.rows[0].flagNames).toEqual({});
    expect(matrix.columns).toEqual([]);
    expect(matrix.totalFlags).toBe(0);
  });

  it('应按 granted 位初始化勾选态，并可深拷贝隔离', () => {
    const checked = buildInitialChecked(tree);
    expect(checked[1]).toEqual({ 1: true, 2: false });
    expect(checked[2]).toEqual({ 1: true, 2: true, 4: false, 8: false });
    expect(checked[22]).toEqual({ 1: false, 16: true });

    const copy = clonePermissionChecked(checked);
    copy[1][2] = true;
    expect(checked[1][2]).toBe(false);
  });

  it('应生成稳定有序的权限串，并按是否变化判定脏状态', () => {
    const checked = buildInitialChecked(tree);
    expect(buildPermissionPayload(checked)).toBe('1#1,2#3,22#16');

    const next = setPermissionFlag(checked, 1, 2, true);
    expect(checked[1][2]).toBe(false); // 不改入参
    expect(buildPermissionPayload(next)).toBe('1#3,2#3,22#16');
    expect(isPermissionCheckedDirty(next, checked)).toBe(true);
    expect(isPermissionCheckedDirty(clonePermissionChecked(checked), checked)).toBe(false);
  });

  it('应统计已选权限位数量', () => {
    const checked = buildInitialChecked(tree);
    expect(countGrantedFlags(checked)).toBe(4); // 1#1 + 2#3 两位 + 22#16
  });

  it('整棵树批量授权应覆盖全部菜单且受限模式只改只读位', () => {
    const checked = buildInitialChecked(tree);
    const rows = buildPermissionMatrix(tree).rows;

    const all = applyGrantToAll(checked, rows, 'all', false);
    expect(countGrantedFlags(all)).toBe(buildPermissionMatrix(tree).totalFlags);

    const read = applyGrantToAll(checked, rows, 'read', false);
    expect(read[1]).toEqual({ 1: true, 2: false });
    expect(read[2]).toEqual({ 1: true, 2: false, 4: false, 8: false });
    expect(read[22]).toEqual({ 1: true, 16: false });

    const none = applyGrantToAll(checked, rows, 'none', false);
    expect(countGrantedFlags(none)).toBe(0);

    const restrictedAll = applyGrantToAll(checked, rows, 'all', true);
    // 2 号菜单的 2/4/8 在受限模式下保持原值，只有查看位被设为 true
    expect(restrictedAll[2]).toEqual({ 1: true, 2: true, 4: false, 8: false });
    expect(restrictedAll[22]).toEqual({ 1: true, 16: true });
  });

  it('父级批量授权只影响本节点与子树', () => {
    const checked = buildInitialChecked(tree);
    const rows = buildPermissionMatrix(tree).rows;
    const next = applyGrantToBranch(checked, rows, 2, 'all', false);
    expect(next[1]).toEqual({ 1: true, 2: false });
    expect(next[2]).toEqual({ 1: true, 2: true, 4: true, 8: true });
    expect(next[21]).toEqual({ 1: true });
    expect(next[22]).toEqual({ 1: true, 16: true });
  });

  it('受限模式禁用非只读的整组授权', () => {
    expect(isGrantKindDisabled(true, 'all')).toBe(true);
    expect(isGrantKindDisabled(true, 'none')).toBe(true);
    expect(isGrantKindDisabled(true, 'read')).toBe(false);
    expect(isGrantKindDisabled(false, 'all')).toBe(false);
  });

  it('折叠父级后应隐藏后代，展开后恢复', () => {
    const rows = buildPermissionMatrix(tree).rows;
    expect(visiblePermissionRows(rows, new Set()).map((row) => row.id)).toEqual([1, 2, 21, 22]);
    expect(visiblePermissionRows(rows, new Set([2])).map((row) => row.id)).toEqual([1, 2]);
    expect(branchRowIds(rows)).toEqual([2]);
  });
});

describe('role.logic 角色摘要与数据范围', () => {
  it('应从列表行读取角色摘要，并兼容大小写字段名', () => {
    const summary = toRoleSummary({
      id: 7,
      name: '审计员',
      remark: '只读审计',
      isSystem: false,
      enable: false,
      type: 2,
      dataScope: 3,
      permission: '1#3,2#8',
    });

    expect(summary).toEqual({
      id: 7,
      name: '审计员',
      remark: '只读审计',
      isSystem: false,
      enabled: false,
      type: 2,
      dataScope: 3,
      permissionCount: 3,
    });

    const empty = toRoleSummary(null);
    expect(empty.id).toBe(0);
    expect(empty.enabled).toBe(true);
    expect(empty.permissionCount).toBeNull();
  });

  it('应解析权限串的置位数量，非字符串返回 null', () => {
    expect(countPermissionFlags('1#3,2#8')).toBe(3);
    expect(countPermissionFlags('1#1')).toBe(1);
    expect(countPermissionFlags('')).toBe(0);
    expect(countPermissionFlags('bad')).toBe(0);
    expect(countPermissionFlags(undefined)).toBeNull();
  });

  it('应读取 DataScope 数值、选项和本地化文案', () => {
    expect(parseDataScope(0)).toBe(0);
    expect(parseDataScope('4')).toBe(4);
    expect(parseDataScope(9)).toBeNull();
    expect(parseDataScope('全部')).toBeNull();

    const options = extractDataScopeOptions([
      {
        name: 'DataScope',
        dataSource: { '-1': '默认', '0': '全部', '1': '本部门及以下', '2': '本部门', '3': '仅本人', '4': '自定义' },
      },
    ]);
    expect(options).toEqual([
      { value: 0, label: '全部' },
      { value: 1, label: '本部门及以下' },
      { value: 2, label: '本部门' },
      { value: 3, label: '仅本人' },
      { value: 4, label: '自定义' },
    ]);
    expect(resolveDataScopeValue('本部门及以下', options)).toBe(1);
    expect(resolveDataScopeValue('3', options)).toBe(3);
    expect(resolveDataScopeValue('未知', options)).toBeNull();
    expect(extractDataScopeOptions(undefined)).toEqual([]);
  });

  it('roleIdOf 读取不到时回退 0', () => {
    expect(roleIdOf({ Id: 5 })).toBe(5);
    expect(roleIdOf({ id: 6 })).toBe(6);
    expect(roleIdOf({})).toBe(0);
    expect(roleIdOf(null)).toBe(0);
  });
});
