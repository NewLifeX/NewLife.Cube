import { describe, expect, it } from 'vitest';
import type { DbDiffView } from '@newlifex/cube-vue/core/utils/dbSchema';
import { diffRowKey, filterDiffTables, isAllDiffsExpanded } from './modelDiff.logic';

const rows: DbDiffView[] = [
  {
    name: 'User',
    tableName: 'User',
    displayName: '用户',
    hasEntityModel: true,
    extraColumns: ['LegacyCode'],
    xmlFragment: '<Column Name="LegacyCode" />',
  },
  {
    name: 'ModelTable',
    tableName: 'ModelTable',
    displayName: '模型表',
    hasEntityModel: false,
    extraColumns: ['Id', 'Name'],
    xmlFragment: '<Table Name="ModelTable" />',
  },
];

describe('modelDiff.logic 模型差异视图', () => {
  it('应该优先用物理表名作为行键 并回退到逻辑名', () => {
    expect(diffRowKey({ tableName: 'Sys_User', name: 'User' })).toBe('Sys_User');
    expect(diffRowKey({ tableName: '', name: 'ModelTable' })).toBe('ModelTable');
    expect(diffRowKey({ tableName: '', name: '' })).toBe('');
  });

  it('应该按表名、显示名或多出字段筛选 且忽略大小写和空白', () => {
    expect(filterDiffTables(rows, '  legacycode  ')).toEqual([rows[0]]);
    expect(filterDiffTables(rows, '模型表')).toEqual([rows[1]]);
    expect(filterDiffTables(rows, 'E')).toEqual([rows[0], rows[1]]);
    expect(filterDiffTables(rows, '')).toEqual(rows);
    expect(filterDiffTables(rows, 'missing')).toEqual([]);
  });

  it('应该只在有可见项且全部展开时判定为已全部展开', () => {
    const keys = rows.map(diffRowKey);
    expect(isAllDiffsExpanded([], [])).toBe(false);
    expect(isAllDiffsExpanded(rows, [])).toBe(false);
    expect(isAllDiffsExpanded(rows, [keys[0]])).toBe(false);
    expect(isAllDiffsExpanded(rows, [...keys, 'Other'])).toBe(true);
  });
});
