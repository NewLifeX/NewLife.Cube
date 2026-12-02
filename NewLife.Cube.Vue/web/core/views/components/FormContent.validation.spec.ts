/**
 * FormContent 必填校验测试
 *
 * 覆盖：
 * 1. 必填字段为空时 validate() 返回 false 并渲染错误提示
 * 2. 必填字段有值时通过
 * 3. required=false 的数值字段选填
 * 4. 禁用（详情）模式直接通过
 * 5. 用户修改字段后错误提示立即清除
 * 6. requiredWhen 动态必填生效
 * 7. Tab 分组下错误落在非当前页签时自动切换并展示提示
 *
 * 运行：pnpm test:unit core/views/components/FormContent.validation.spec.ts
 */
import { describe, it, expect } from 'vitest';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import FormContent from './FormContent.vue';
import type { FieldMeta } from '../../types/field';
import { testI18n } from '../../__tests__/helpers/i18n';
import { backendFieldsToFormFields } from '../../utils/fieldMeta';

const FIELDS = backendFieldsToFormFields([
  { name: 'Name', displayName: '方案名称', typeName: 'String', length: 100, nullable: true, required: true },
  { name: 'Age', displayName: '年龄', typeName: 'Int32', nullable: false, required: false },
  { name: 'Enable', displayName: '是否启用', typeName: 'Boolean', required: false },
]);

function mountForm(modelValue: Record<string, unknown>, extra: Record<string, unknown> = {}) {
  return mount(FormContent, {
    props: { fields: FIELDS, modelValue, ...extra },
    global: { plugins: [ElementPlus, testI18n] },
  });
}

describe('FormContent 必填校验', () => {
  it('必填字段为空时校验失败并显示提示', async () => {
    const wrapper = mountForm({});

    const valid = (wrapper.vm as unknown as { validate: () => boolean }).validate();
    expect(valid).toBe(false);
    await wrapper.vm.$nextTick();

    const errors = wrapper.findAll('.fmc-error');
    expect(errors.length).toBe(1);
    expect(errors[0].text()).toContain('方案名称');
    expect(errors[0].attributes('role')).toBe('alert');
  });

  it('必填字段有值时校验通过', () => {
    const wrapper = mountForm({ name: '季度保养' });

    expect((wrapper.vm as unknown as { validate: () => boolean }).validate()).toBe(true);
    expect(wrapper.findAll('.fmc-error').length).toBe(0);
  });

  it('元数据标为选填的不可空字段留空可提交', () => {
    const wrapper = mountForm({ name: 'x' });

    // Age 为空、Enable 未设置，但元数据明确将二者标为选填。
    expect((wrapper.vm as unknown as { validate: () => boolean }).validate()).toBe(true);
    expect(wrapper.findAll('.fmc-required')).toHaveLength(1);
  });

  it('禁用（详情）模式直接通过', () => {
    const wrapper = mountForm({}, { disabled: true });

    expect((wrapper.vm as unknown as { validate: () => boolean }).validate()).toBe(true);
  });

  it('修改字段后错误提示立即清除', async () => {
    const wrapper = mountForm({});
    (wrapper.vm as unknown as { validate: () => boolean }).validate();
    await wrapper.vm.$nextTick();
    expect(wrapper.findAll('.fmc-error').length).toBe(1);

    await wrapper.find('input.el-input__inner').setValue('新名称');
    expect(wrapper.findAll('.fmc-error').length).toBe(0);

    const emitted = wrapper.emitted('update:modelValue');
    expect(emitted?.at(-1)?.[0]).toMatchObject({ Name: '新名称' });
  });

  it('requiredWhen 动态必填生效', () => {
    const fields: FieldMeta[] = [
      {
        name: 'Reason',
        displayName: '原因',
        typeName: 'String',
        nullable: true,
        requiredWhen: (model) => model.enabled === true,
      },
    ];

    const off = mount(FormContent, {
      props: { fields, modelValue: { enabled: false } },
      global: { plugins: [ElementPlus, testI18n] },
    });
    expect((off.vm as unknown as { validate: () => boolean }).validate()).toBe(true);

    const on = mount(FormContent, {
      props: { fields, modelValue: { enabled: true } },
      global: { plugins: [ElementPlus, testI18n] },
    });
    expect((on.vm as unknown as { validate: () => boolean }).validate()).toBe(false);
  });

  it('Tab 分组下必填错误落在其他页签时自动切换并展示提示', async () => {
    const fields: FieldMeta[] = [
      { name: 'Name', displayName: '名称', typeName: 'String', category: '基本信息', required: true },
      { name: 'Level', displayName: '级别', typeName: 'String', category: '高级设置', required: true },
    ];
    const wrapper = mount(FormContent, {
      props: { fields, modelValue: { Name: '已填' } },
      global: { plugins: [ElementPlus, testI18n] },
    });

    // 初始停在第一个页签，高级设置的错误本来不可见
    expect(wrapper.find('.el-tabs__item.is-active').text()).toBe('基本信息');
    expect((wrapper.vm as unknown as { validate: () => boolean }).validate()).toBe(false);
    await wrapper.vm.$nextTick();

    // 自动切到首个错误字段所在页签，且提示可见
    expect(wrapper.find('.el-tabs__item.is-active').text()).toBe('高级设置');
    const errors = wrapper.findAll('.fmc-error');
    expect(errors.length).toBe(1);
    expect(errors[0].text()).toContain('级别');
  });
});
