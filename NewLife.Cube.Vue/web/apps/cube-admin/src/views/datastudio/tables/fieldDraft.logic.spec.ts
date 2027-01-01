import { describe, expect, it } from 'vitest';
import {
  buildFieldCreatePayload,
  buildFieldDrafts,
  cloneFieldDrafts,
  countDirtyFields,
  createFieldDraft,
  createNewFieldDraft,
  dataTypeOptionsWith,
  diffFieldDraft,
  dirtyFieldKeys,
  fieldTypeLabel,
  filterFieldDrafts,
  isFieldDraftDirty,
  itemTypeOptionsWith,
  sortFieldDrafts,
  validateAllFieldDrafts,
  validateFieldDraft,
} from './fieldDraft.logic';
import type { StudioColumn } from '../api';

const columns: StudioColumn[] = [
  {
    id: 11,
    tableId: 1,
    name: 'Amount',
    displayName: '订单金额',
    dataType: 'Decimal',
    itemType: 'number',
    length: 18,
    nullable: false,
    primaryKey: false,
    isRequired: true,
    isReadOnly: false,
    sensitive: false,
    showInList: true,
    showInSearch: true,
    showInAddForm: true,
    showInEditForm: true,
    showInDetailForm: true,
    enable: true,
    sort: 5,
    width: '120',
  },
  {
    id: 12,
    tableId: 1,
    name: 'Id',
    displayName: '编号',
    dataType: 'Int32',
    primaryKey: true,
    enable: true,
    sort: 1,
  },
  {
    id: 13,
    tableId: 2,
    name: 'Other',
    displayName: '其他表字段',
    dataType: 'String',
    enable: false,
    sort: 0,
  },
];

describe('fieldDraft.logic', () => {
  it('由服务端字段生成草稿并归一数字与布尔值', () => {
    const draft = createFieldDraft(columns[0], 0);
    expect(draft).toMatchObject({
      key: 'column-11',
      id: 11,
      name: 'Amount',
      displayName: '订单金额',
      dataType: 'Decimal',
      itemType: 'number',
      length: 18,
      nullable: false,
      isRequired: true,
      showInList: true,
      showInSearch: true,
      showInAddForm: true,
      showInEditForm: true,
      showInDetailForm: true,
      enable: true,
      sort: 5,
      width: '120',
    });
    expect(createFieldDraft({ name: 'x' }, 3)).toMatchObject({
      id: null,
      length: 0,
      sort: 0,
      nullable: false,
      enable: false,
    });
  });

  it('按表过滤字段草稿并按 Sort 排序；缺少 tableId 的字段不会被误删', () => {
    const drafts = buildFieldDrafts(columns, 1);
    expect(drafts.map((draft) => draft.name)).toEqual(['Id', 'Amount']);
    expect(paginateNames(buildFieldDrafts(columns))).toEqual(['Other', 'Id', 'Amount']);
    expect(buildFieldDrafts([{ name: 'NoTable', sort: 2 }], 1).map((d) => d.name)).toEqual([
      'NoTable',
    ]);
    expect(buildFieldDrafts(columns, 404)).toEqual([]);
    expect(sortFieldDrafts([...drafts].reverse()).map((d) => d.name)).toEqual(['Id', 'Amount']);
  });

  it('新建字段草稿默认值：启用、列表与三个表单显示，排序排末尾', () => {
    const existing = buildFieldDrafts(columns, 1);
    const draft = createNewFieldDraft(existing, 'new-1');
    expect(draft).toMatchObject({
      key: 'new-1',
      id: null,
      name: '',
      displayName: '',
      dataType: 'String',
      itemType: 'text',
      length: 0,
      nullable: true,
      primaryKey: false,
      isRequired: false,
      isReadOnly: false,
      sensitive: false,
      showInList: true,
      showInSearch: false,
      showInAddForm: true,
      showInEditForm: true,
      showInDetailForm: true,
      enable: true,
      sort: 6,
      width: '',
    });
    expect(createNewFieldDraft([], 'new-2').sort).toBe(1);
  });

  it('草稿比较识别字段变化，新字段始终视为未保存', () => {
    const draft = createFieldDraft(columns[0], 0);
    const original = createFieldDraft(columns[0], 0);
    expect(isFieldDraftDirty(draft, original)).toBe(false);
    expect(countDirtyFields([draft], [original])).toBe(0);
    expect(isFieldDraftDirty({ ...draft, displayName: '金额' }, original)).toBe(true);
    expect(isFieldDraftDirty({ ...draft, showInList: false }, original)).toBe(true);
    expect(isFieldDraftDirty({ ...draft, primaryKey: true }, original)).toBe(false);
    expect(isFieldDraftDirty(draft, undefined)).toBe(true);
    const fresh = createNewFieldDraft([draft], 'new-1');
    expect([...dirtyFieldKeys([draft, fresh], [original])]).toEqual(['new-1']);
    expect(countDirtyFields([draft, fresh], [original])).toBe(1);
    // 放弃更改时复制草稿不共享引用
    const copy = cloneFieldDrafts([draft]);
    copy[0].displayName = '改了';
    expect(draft.displayName).toBe('订单金额');
  });

  it('更新载荷只包含变化的字段并映射为服务端字段名', () => {
    const draft = createFieldDraft(columns[0], 0);
    const original = createFieldDraft(columns[0], 0);
    expect(diffFieldDraft(draft, original)).toEqual({});
    const changed = {
      ...draft,
      displayName: ' 金额 ',
      width: ' 160 ',
      sort: 2,
      length: 20,
      nullable: true,
      isRequired: false,
      isReadOnly: true,
      sensitive: true,
      showInList: false,
      showInSearch: false,
      showInAddForm: false,
      showInEditForm: false,
      showInDetailForm: false,
      enable: false,
    };
    expect(diffFieldDraft(changed, original)).toEqual({
      DisplayName: '金额',
      Width: '160',
      Sort: 2,
      Length: 20,
      Nullable: true,
      IsRequired: false,
      IsReadOnly: true,
      Sensitive: true,
      ShowInList: false,
      ShowInSearch: false,
      ShowInAddForm: false,
      ShowInEditForm: false,
      ShowInDetailForm: false,
      Enable: false,
    });
    expect(diffFieldDraft({ ...draft, name: ' Amount2 ' }, original)).toEqual({ Name: 'Amount2' });
    expect(diffFieldDraft({ ...draft, itemType: 'money' }, original)).toEqual({
      ItemType: 'money',
    });
    expect(diffFieldDraft({ ...draft, dataType: 'Double' }, original)).toEqual({
      DataType: 'Double',
    });
    const update = diffFieldDraft(changed, original);
    expect(update).not.toHaveProperty('PrimaryKey');
    expect(update).not.toHaveProperty('TableId');
    expect(update).not.toHaveProperty('Id');
  });

  it('新建字段载荷包含表编号与全部可编辑配置', () => {
    const draft = createNewFieldDraft([], 'new-1');
    expect(
      buildFieldCreatePayload(
        {
          ...draft,
          name: ' NewField ',
          displayName: ' 新字段 ',
          dataType: ' String ',
          itemType: ' text ',
          length: 100,
          sort: 3,
          width: ' 150 ',
        },
        9,
      ),
    ).toEqual({
      TableId: 9,
      Name: 'NewField',
      DisplayName: '新字段',
      DataType: 'String',
      ItemType: 'text',
      Length: 100,
      Nullable: true,
      PrimaryKey: false,
      IsRequired: false,
      IsReadOnly: false,
      Sensitive: false,
      ShowInList: true,
      ShowInSearch: false,
      ShowInAddForm: true,
      ShowInEditForm: true,
      ShowInDetailForm: true,
      Enable: true,
      Sort: 3,
      Width: '150',
    });
  });

  it('单字段校验：显示名必填，新建字段校验名称与类型，数字字段校验范围', () => {
    const existing = createFieldDraft(columns[0], 0);
    expect(validateFieldDraft(existing, [existing])).toEqual({});
    const noDisplay = validateFieldDraft({ ...existing, displayName: '   ' }, [
      { ...existing, displayName: '   ' },
    ]);
    expect(noDisplay.displayName).toBe('显示名不能为空');
    expect(
      validateFieldDraft({ ...existing, displayName: 'x'.repeat(101) }, [existing]).displayName,
    ).toBeTruthy();
    expect(validateFieldDraft({ ...existing, sort: -1 }, [existing]).sort).toBeTruthy();
    expect(validateFieldDraft({ ...existing, sort: 1.5 }, [existing]).sort).toBeTruthy();
    expect(validateFieldDraft({ ...existing, length: -2 }, [existing]).length).toBeTruthy();
    expect(
      validateFieldDraft({ ...existing, width: 'x'.repeat(51) }, [existing]).width,
    ).toBeTruthy();
    expect(
      validateFieldDraft({ ...existing, itemType: 'x'.repeat(51) }, [existing]).itemType,
    ).toBeTruthy();

    const fresh = createNewFieldDraft([existing], 'new-1');
    const freshErrors = validateFieldDraft(fresh, [existing, fresh]);
    expect(freshErrors.name).toBe('字段名不能为空');
    expect(freshErrors.displayName).toBe('显示名不能为空');
    expect(freshErrors.dataType).toBeUndefined();
    const badName = validateFieldDraft({ ...fresh, name: 'bad-name', displayName: '新字段' }, [
      existing,
      fresh,
    ]);
    expect(badName.name).toContain('字母或下划线开头');
    expect(badName.displayName).toBeUndefined();
    const emptyType = validateFieldDraft(
      { ...fresh, name: 'NewField', displayName: '新字段', dataType: ' ' },
      [existing, fresh],
    );
    expect(emptyType.dataType).toBeTruthy();
    // 新建字段与已有字段重名会被拦截；已有字段本身不报重名
    const duplicate = { ...fresh, name: 'amount', displayName: '新字段' };
    expect(validateFieldDraft(duplicate, [existing, duplicate]).name).toContain('重复');
    expect(validateFieldDraft(existing, [existing, duplicate]).name).toBeUndefined();
    // 已有字段名不因历史命名不合规则而阻断保存
    const legacy = { ...existing, name: 'legacy-name' };
    expect(validateFieldDraft(legacy, [legacy]).name).toBeUndefined();
  });

  it('汇总校验错误并定位第一个出错字段', () => {
    const good = { ...createFieldDraft(columns[0], 0), displayName: '订单金额' };
    const badA = { ...createFieldDraft(columns[1], 1), displayName: '' };
    const badB = {
      ...createNewFieldDraft([good], 'new-1'),
      name: 'Bad-Name',
      displayName: '新字段',
    };
    const result = validateAllFieldDrafts([good, badA, badB]);
    expect(result.valid).toBe(false);
    expect(result.firstInvalidKey).toBe('column-12');
    expect(Object.keys(result.errors)).toEqual(['column-12', 'new-1']);
    expect(result.errors['new-1'].name).toBeTruthy();
    expect(validateAllFieldDrafts([good])).toEqual({
      valid: true,
      errors: {},
      firstInvalidKey: null,
    });
  });

  it('字段搜索匹配字段名、显示名与数据类型', () => {
    const drafts = buildFieldDrafts(columns, 1);
    expect(filterFieldDrafts(drafts, 'amount').map((d) => d.name)).toEqual(['Amount']);
    expect(filterFieldDrafts(drafts, '订单').map((d) => d.name)).toEqual(['Amount']);
    expect(filterFieldDrafts(drafts, 'int').map((d) => d.name)).toEqual(['Id']);
    expect(filterFieldDrafts(drafts, '  ').map((d) => d.name)).toEqual(['Id', 'Amount']);
    expect(filterFieldDrafts(drafts, '不存在')).toEqual([]);
  });

  it('类型文案与下拉选项会保留自定义值', () => {
    expect(fieldTypeLabel({ dataType: 'String', length: 0 })).toBe('String(max)');
    expect(fieldTypeLabel({ dataType: 'String', length: 120 })).toBe('String(120)');
    expect(fieldTypeLabel({ dataType: 'Decimal', length: 18 })).toBe('Decimal(18)');
    expect(fieldTypeLabel({ dataType: 'Decimal', length: 0 })).toBe('Decimal');
    expect(fieldTypeLabel({ dataType: ' Int32 ', length: 0 })).toBe('Int32');
    expect(fieldTypeLabel({ dataType: '', length: 0 })).toBe('未指定类型');

    const options = itemTypeOptionsWith('text');
    expect(options.some((option) => option.value === 'text')).toBe(true);
    expect(itemTypeOptionsWith('').every((option, index) => option === [...options][index])).toBe(
      true,
    );
    const custom = itemTypeOptionsWith('CustomWidget');
    expect(custom[custom.length - 1]).toEqual({
      value: 'CustomWidget',
      label: '自定义：CustomWidget',
    });
    expect(itemTypeOptionsWith('text')).toHaveLength(26);
    expect(dataTypeOptionsWith('String')).toContain('Int32');
    expect(dataTypeOptionsWith('CustomType')).toContain('CustomType');
    expect(dataTypeOptionsWith('')).not.toContain('');
  });
});

function paginateNames(drafts: Array<{ name: string }>): string[] {
  return drafts.map((draft) => draft.name);
}
