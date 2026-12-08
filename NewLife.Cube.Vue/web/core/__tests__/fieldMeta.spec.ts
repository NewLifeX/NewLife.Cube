/**
 * meta 归一测试：服务端原始 form/add 与 api-core 展开后的 editForm/addForm 两种结构
 */
import { describe, expect, it } from 'vitest';
import { normalizePageMeta } from '../utils/fieldMeta';
import type { BackendField } from '../engine/types';

const field = (name: string, extra: Partial<BackendField> = {}): BackendField => ({
  name,
  displayName: name,
  typeName: 'String',
  ...extra,
});

describe('normalizePageMeta', () => {
  it('应兼容服务端原始 form/add/detail 结构', () => {
    const meta = normalizePageMeta({
      form: [field('Name'), field('Remark')],
      add: [field('Name')],
      detail: [field('Name'), field('Remark')],
      search: [{ ...field('q'), kind: 'keyword' }],
      ui: { density: 'compact' },
    });

    expect(meta.editFields.map((item) => item.name)).toEqual(['Name', 'Remark']);
    expect(meta.addFields.map((item) => item.name)).toEqual(['Name']);
    expect(meta.detailFields.map((item) => item.name)).toEqual(['Name', 'Remark']);
    expect(meta.keyword?.name).toBe('q');
    expect(meta.ui.density).toBe('compact');
  });

  it('add/detail 省略时回退 form', () => {
    const meta = normalizePageMeta({ form: [field('Name')] });
    expect(meta.addFields.map((item) => item.name)).toEqual(['Name']);
    expect(meta.detailFields.map((item) => item.name)).toEqual(['Name']);
  });

  it('新增表单剔除服务器自动填充的审计字段', () => {
    const meta = normalizePageMeta({
      form: [field('Name'), field('CreateUserId'), field('UpdateTime')],
      add: [field('Name'), field('CreateUserId'), field('CreateTime'), field('CreateIP'), field('UpdateUserId')],
      detail: [field('Name'), field('CreateUserId')],
    });

    expect(meta.addFields.map((item) => item.name)).toEqual(['Name']);
    // 详情仍展示审计字段
    expect(meta.detailFields.map((item) => item.name)).toEqual(['Name', 'CreateUserId']);
  });

  it('应兼容 api-core 展开后的 addForm/editForm 结构', () => {
    const meta = normalizePageMeta({
      addForm: [field('Name')],
      editForm: [field('Name'), field('Enable', { typeName: 'Boolean' })],
    });

    expect(meta.addFields.map((item) => item.name)).toEqual(['Name']);
    expect(meta.editFields.map((item) => item.name)).toEqual(['Name', 'Enable']);
  });
});

describe('字段元数据透传', () => {
  // 列宽区间与查询参数名此前被 toFieldMeta 丢弃：前者让后端声明的 MinWidth/ColumnMaxWidth 失效，
  // 后者让地址栏只能传 PascalCase 参数。这里锁住，避免再次漏传。
  it('保留列宽区间 minWidth / columnMaxWidth', () => {
    const meta = normalizePageMeta({
      list: [field('Remark', { minWidth: 320, columnMaxWidth: 640 })],
    });

    expect(meta.listFields[0].minWidth).toBe(320);
    expect(meta.listFields[0].columnMaxWidth).toBe(640);
  });

  it('保留查询参数名 queryName', () => {
    const meta = normalizePageMeta({
      search: [field('ParentId', { queryName: 'parentId' })],
    });

    expect(meta.searchFields[0].queryName).toBe('parentId');
  });

  // mapProvider 此前同样被丢弃：搜索控件的 map 分支依赖它，漏传后大基数关联（租户/部门）
  // 会退化成数字区间或被隐藏，几百上千的租户无法模糊搜索。
  it('保留关联表信息 mapProvider', () => {
    const provider = { entity: 'Tenant', key: 'Id', display: 'Name', table: 'Tenant', area: 'Admin' };
    const meta = normalizePageMeta({
      search: [field('TenantId', { mapField: 'TenantId', mapProvider: provider })],
    });

    expect(meta.searchFields[0].mapField).toBe('TenantId');
    expect(meta.searchFields[0].mapProvider).toEqual(provider);
  });
});
