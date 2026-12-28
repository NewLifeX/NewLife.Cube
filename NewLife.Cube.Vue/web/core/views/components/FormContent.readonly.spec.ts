/**
 * 查看（只读资料）与编辑表单的边界回归。
 *
 * 查看态必须完全不出现编辑控件；编辑态的单个下拉禁用仍然有效，头像卡不再重复预览和说明。
 */
import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import FormContent from './FormContent.vue';
import type { FieldMeta } from '../../types/field';
import { testI18n } from '../../__tests__/helpers/i18n';

const PROFILE_FIELDS: FieldMeta[] = [
  { name: 'Name', displayName: '名称', typeName: 'String', required: true },
  {
    name: 'Sex',
    displayName: '性别',
    typeName: 'String',
    dataSource: { 0: '未知', 1: '男', 2: '女' },
  },
  { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
  { name: 'Birthday', displayName: '生日', typeName: 'DateTime', itemType: 'date' },
  {
    name: 'Roles',
    displayName: '角色',
    typeName: 'String',
    itemType: 'multipleSelect',
    dataSource: { 1: '管理员', 2: '普通用户' },
  },
  { name: 'Remark', displayName: '备注', typeName: 'String' },
  {
    name: 'Avatar',
    displayName: '头像',
    typeName: 'String',
    itemType: 'image',
    description: '头像',
  },
];

const PROFILE_VALUE = {
  name: '小牧',
  sex: 2,
  enable: false,
  birthday: '0001-01-01T00:00:00',
  roles: [1, 2],
  remark: '',
  avatar: '/avatars/xiaomu.png',
};

function mountProfile(extra: Record<string, unknown> = {}) {
  return mount(FormContent, {
    props: { fields: PROFILE_FIELDS, modelValue: PROFILE_VALUE, ...extra },
    global: { plugins: [ElementPlus, testI18n] },
  });
}

function valueOf(wrapper: ReturnType<typeof mount>, label: string): string {
  const field = wrapper
    .findAll('.fmc-readonly-field')
    .find((item) => item.find('.fmc-readonly-label').text() === label);
  expect(field, `未找到只读字段：${label}`).toBeTruthy();
  return field!.find('.fmc-readonly-value').text();
}

describe('FormContent 查看模式（只读资料）', () => {
  it('不生成任何编辑控件，性别等字典只显示文案', () => {
    const wrapper = mountProfile({ readonly: true });

    // 关键回归：以前单选框漏传 disabled，查看页仍能展开性别下拉。
    expect(wrapper.findAll('input, select, textarea, button')).toHaveLength(0);
    expect(wrapper.find('.el-select').exists()).toBe(false);
    expect(wrapper.find('.el-switch').exists()).toBe(false);
    expect(wrapper.find('.el-date-editor').exists()).toBe(false);
    expect(wrapper.find('.fmc-field').exists()).toBe(false);
    expect(wrapper.find('.fmc-required').exists()).toBe(false);
    expect(wrapper.find('.fmc-help').exists()).toBe(false);
    expect(wrapper.find('.fmc-field-help').exists()).toBe(false);

    expect(wrapper.find('.fmc-readonly-grid').exists()).toBe(true);
    expect(valueOf(wrapper, '性别')).toBe('女');
    expect(valueOf(wrapper, '名称')).toBe('小牧');
  });

  it('布尔、空值、字典多选与默认日期都以只读语义展示', () => {
    const wrapper = mountProfile({ readonly: true });

    expect(valueOf(wrapper, '启用')).toBe('否');
    expect(valueOf(wrapper, '生日')).toBe('—');
    expect(valueOf(wrapper, '备注')).toBe('—');
    expect(wrapper.findAll('.fmc-readonly-tag').map((tag) => tag.text())).toEqual([
      '管理员',
      '普通用户',
    ]);
  });

  it('头像只留一份预览与一个字段名，没有上传 / 移除操作', () => {
    const wrapper = mountProfile({ readonly: true });
    const avatarCard = wrapper.find('.fmc-avatar-card--readonly');
    expect(avatarCard.exists()).toBe(true);
    expect(avatarCard.findAll('.fmc-avatar-preview')).toHaveLength(1);
    expect(avatarCard.findAll('img')).toHaveLength(1);
    expect(avatarCard.findAll('button, input, .uploader')).toHaveLength(0);
    expect(avatarCard.findAll('.fmc-avatar-copy strong')).toHaveLength(1);
    expect(avatarCard.find('.fmc-avatar-copy > p').exists()).toBe(false);
  });

  it('只读模式不参与必填校验，也没有提交入口', () => {
    const wrapper = mountProfile({ readonly: true, modelValue: { name: '', sex: null } });
    const vm = wrapper.vm as unknown as { validate: () => boolean };

    expect(vm.validate()).toBe(true);
    expect(wrapper.findAll('.fmc-error')).toHaveLength(0);
    expect(wrapper.emitted('update:modelValue')).toBeFalsy();
  });
});

describe('FormContent 编辑模式', () => {
  it('单选下拉仍正确接收整体禁用状态', () => {
    const wrapper = mount(FormContent, {
      props: { fields: PROFILE_FIELDS, modelValue: PROFILE_VALUE, disabled: true },
      global: { plugins: [ElementPlus, testI18n] },
    });
    const select = wrapper.findComponent({ name: 'ElSelect' });
    expect(select.exists()).toBe(true);
    expect(select.props('disabled')).toBe(true);
    expect(wrapper.find('.fmc-readonly-grid').exists()).toBe(false);
  });

  it('头像卡只有一份预览，字段名与说明相同时只显示一次', () => {
    const wrapper = mountProfile();
    const avatarCard = wrapper.find('.fmc-avatar-card');
    expect(avatarCard.findAll('.fmc-avatar-preview')).toHaveLength(1);
    expect(avatarCard.findAll('img')).toHaveLength(1);
    expect(avatarCard.find('.uploader__preview').exists()).toBe(false);
    expect(avatarCard.findAll('.uploader__img')).toHaveLength(0);
    expect(avatarCard.find('.fmc-avatar-copy > p').exists()).toBe(false);
    expect(avatarCard.find('.uploader__hint').text()).toContain('支持常见文件');
    expect(avatarCard.findAll('.uploader__remove')).toHaveLength(1);
  });
});
