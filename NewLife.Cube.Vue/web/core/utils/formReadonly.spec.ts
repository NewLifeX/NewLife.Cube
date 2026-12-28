/**
 * 查看模式字段格式化：字典 / 多选 / 布尔 / 日期 / 附件与敏感字段。
 */
import { describe, expect, it } from 'vitest';
import type { FieldMeta } from '../types/field';
import { formatReadonlyField } from './formReadonly';

const sex: FieldMeta = {
  name: 'Sex',
  displayName: '性别',
  typeName: 'String',
  dataSource: { 0: '未知', 1: '男', 2: '女' },
};

describe('formatReadonlyField', () => {
  it('字典值显示文案，并保留后端“未知”而不是列表层的空值口径', () => {
    expect(formatReadonlyField(sex, 2)).toEqual({ kind: 'text', text: '女' });
    expect(formatReadonlyField(sex, '2')).toEqual({ kind: 'text', text: '女' });
    expect(formatReadonlyField(sex, 0)).toEqual({ kind: 'text', text: '未知' });
  });

  it('空值、空数组与全空多选统一为 empty', () => {
    expect(formatReadonlyField(sex, null)).toEqual({ kind: 'empty' });
    expect(formatReadonlyField(sex, '')).toEqual({ kind: 'empty' });
    expect(formatReadonlyField(sex, '   ')).toEqual({ kind: 'empty' });
    expect(formatReadonlyField(sex, [])).toEqual({ kind: 'empty' });
  });

  it('多选兼容数组、逗号串与 JSON 数组，并逐项翻译标签', () => {
    const roles: FieldMeta = {
      name: 'Roles',
      typeName: 'String',
      itemType: 'multipleSelect',
      dataSource: { 1: '管理员', 2: '普通用户' },
    };
    expect(formatReadonlyField(roles, [1, 2])).toEqual({
      kind: 'tags',
      items: ['管理员', '普通用户'],
    });
    expect(formatReadonlyField(roles, '1,2')).toEqual({
      kind: 'tags',
      items: ['管理员', '普通用户'],
    });
    expect(formatReadonlyField(roles, '["1","2"]')).toEqual({
      kind: 'tags',
      items: ['管理员', '普通用户'],
    });
    expect(formatReadonlyField(roles, [1, 99])).toEqual({ kind: 'tags', items: ['管理员', '99'] });
  });

  it('布尔值回传 true / false，由视图选用本地化的是 / 否', () => {
    const enabled: FieldMeta = { name: 'Enable', typeName: 'Boolean' };
    expect(formatReadonlyField(enabled, true)).toEqual({ kind: 'boolean', bool: true });
    expect(formatReadonlyField(enabled, 'true')).toEqual({ kind: 'boolean', bool: true });
    expect(formatReadonlyField(enabled, 0)).toEqual({ kind: 'boolean', bool: false });
    expect(formatReadonlyField(enabled, 'false')).toEqual({ kind: 'boolean', bool: false });
  });

  it('地区与映射名称的 0 哨兵值显示为空，不把编号当成地名', () => {
    const area: FieldMeta = { name: 'AreaId', typeName: 'Int32', itemType: 'area' };
    const areaName: FieldMeta = {
      name: 'AreaName',
      typeName: 'String',
      mapField: 'AreaId',
      readOnly: true,
    };
    expect(formatReadonlyField(area, 0)).toEqual({ kind: 'empty' });
    expect(formatReadonlyField(areaName, '0')).toEqual({ kind: 'empty' });
    expect(formatReadonlyField(areaName, '浙江')).toEqual({ kind: 'text', text: '浙江' });
  });

  it('日期按字段精度格式化，未填写的 .NET 最小日期显示为空', () => {
    const birthday: FieldMeta = { name: 'Birthday', typeName: 'DateTime', itemType: 'date' };
    const login: FieldMeta = { name: 'LoginTime', typeName: 'DateTime' };
    expect(formatReadonlyField(birthday, '1996-08-18T00:00:00')).toEqual({
      kind: 'text',
      text: '1996-08-18',
    });
    expect(formatReadonlyField(login, '2026-10-19T08:30:00')).toEqual({
      kind: 'text',
      text: '2026-10-19 08:30:00',
    });
    expect(formatReadonlyField(birthday, '0001-01-01T00:00:00')).toEqual({ kind: 'empty' });
  });

  it('远程值集显示已解析标签，未命中时回退原始值', () => {
    const role: FieldMeta = { name: 'RoleName', typeName: 'String', lovCode: 'roles' };
    expect(formatReadonlyField(role, '管理员', { lovLabel: () => '系统管理员' })).toEqual({
      kind: 'text',
      text: '系统管理员',
    });
    expect(formatReadonlyField(role, 'admin')).toEqual({ kind: 'text', text: 'admin' });
  });

  it('附件、图片、颜色与密码保留只读展示所需信息', () => {
    expect(
      formatReadonlyField({ name: 'Avatar', typeName: 'String', itemType: 'image' }, '/a.png'),
    ).toEqual({
      kind: 'image',
      url: '/a.png',
      text: '/a.png',
    });
    expect(
      formatReadonlyField(
        { name: 'File', typeName: 'String', itemType: 'file' },
        '/docs/%E6%8A%A5%E5%91%8A.pdf?t=1',
      ),
    ).toEqual({
      kind: 'file',
      url: '/docs/%E6%8A%A5%E5%91%8A.pdf?t=1',
      text: '报告.pdf',
    });
    expect(
      formatReadonlyField({ name: 'Color', typeName: 'String', itemType: 'color' }, '#3366FF'),
    ).toEqual({
      kind: 'color',
      text: '#3366FF',
      color: '#3366FF',
    });
    expect(
      formatReadonlyField({ name: 'Color', typeName: 'String', itemType: 'color' }, 'not-a-color'),
    ).toEqual({
      kind: 'text',
      text: 'not-a-color',
    });
    expect(
      formatReadonlyField({ name: 'Password', typeName: 'String', itemType: 'password' }, 'secret'),
    ).toEqual({
      kind: 'text',
      text: '••••••••',
    });
  });
});
