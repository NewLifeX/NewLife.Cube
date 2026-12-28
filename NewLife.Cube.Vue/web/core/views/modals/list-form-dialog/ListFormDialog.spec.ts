/**
 * ListFormDialog 组件渲染测试
 *
 * 覆盖场景：
 * 1. 正常渲染 FormContent，字段传递正确
 * 2. modelValue 双向绑定
 * 3. update:modelValue 事件传递
 * 4. apiPrefix 传递到 FormContent
 * 5. mode 传递到 ListFormDialog 但不传递到 FormContent
 * 6. routePath 提供时 Section 覆盖生效
 * 7. 不提供 routePath 时 Section 覆盖不生效（兼容回退）
 *
 * 运行：pnpm test:unit core/views/modals/list-form-dialog/ListFormDialog.spec.ts
 */
import { describe, it, expect, vi } from 'vitest';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import ListFormDialog from './ListFormDialog.vue';
import type { FieldMeta } from '../../../types/field';
import { testI18n } from '../../../__tests__/helpers/i18n';

// ── Mock FormContent ────────────────────────────────────────────
// 避免依赖 FormContent 内部的控件渲染，只验证 ListFormDialog 的 props 传递逻辑
vi.mock('@newlifex/cube-vue/core/views/components/FormContent.vue', () => ({
  default: {
    name: 'FormContentMock',
    props: [
      'fields',
      'modelValue',
      'apiPrefix',
      'columns',
      'disabled',
      'readonly',
      'descriptionMode',
    ],
    data: () => ({ valid: true }),
    methods: {
      validate(this: { valid: boolean }): boolean {
        return this.valid;
      },
    },
    template: '<div class="form-content-mock">{{ fields.length }}个字段</div>',
    emits: ['update:modelValue'],
  },
}));

// ── 测试数据 ────────────────────────────────────────────────────

const FIELDS: FieldMeta[] = [
  { name: 'Name', displayName: '名称', typeName: 'String', length: 50 },
  { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
];

describe('ListFormDialog', () => {
  it('渲染 FormContent 并传递 fields', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: {},
        mode: 'add',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    expect(wrapper.find('.form-content-mock').exists()).toBe(true);
    expect(wrapper.text()).toContain('2个字段');
  });

  it('传递 modelValue 到 FormContent', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: { Name: 'test', Enable: true },
        mode: 'edit',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    const formContent = wrapper.findComponent({ name: 'FormContentMock' });
    expect(formContent.props('modelValue')).toEqual({ Name: 'test', Enable: true });
  });

  it('传递 apiPrefix 到 FormContent', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: {},
        apiPrefix: '/api/test',
        mode: 'add',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    const formContent = wrapper.findComponent({ name: 'FormContentMock' });
    expect(formContent.props('apiPrefix')).toBe('/api/test');
  });

  it('不传递 apiPrefix 时 FormContent 收到 undefined', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: {},
        mode: 'add',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    const formContent = wrapper.findComponent({ name: 'FormContentMock' });
    expect(formContent.props('apiPrefix')).toBeUndefined();
  });

  it('传递 columns 到 FormContent', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: {},
        mode: 'add',
        columns: 3,
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    const formContent = wrapper.findComponent({ name: 'FormContentMock' });
    expect(formContent.props('columns')).toBe(3);
  });

  it('不传递 columns 时 FormContent 收到 undefined', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: {},
        mode: 'add',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    const formContent = wrapper.findComponent({ name: 'FormContentMock' });
    expect(formContent.props('columns')).toBeUndefined();
  });

  it('update:modelValue 事件从 FormContent 冒泡', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: { Name: 'old' },
        mode: 'add',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    // 触发 FormContent 的 update:modelValue 事件
    const newData = { Name: 'new' };
    const formContent = wrapper.findComponent({ name: 'FormContentMock' });
    formContent.vm.$emit('update:modelValue', newData);

    // 验证 ListFormDialog 冒泡了事件
    expect(wrapper.emitted('update:modelValue')).toBeTruthy();
    expect(wrapper.emitted('update:modelValue')![0][0]).toEqual(newData);
  });

  it('字段列表为空时仍正常渲染', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: [],
        modelValue: {},
        mode: 'add',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    expect(wrapper.find('.form-content-mock').exists()).toBe(true);
    expect(wrapper.text()).toContain('0个字段');
  });

  it('提供 routePath 时正常渲染（Section 覆盖静默生效）', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: {},
        mode: 'add',
        routePath: '/test/area/page',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    // Section 覆盖机制不应阻塞渲染
    expect(wrapper.find('.form-content-mock').exists()).toBe(true);
    expect(wrapper.text()).toContain('2个字段');
  });

  it('不提供 routePath 时正常渲染（兼容回退）', () => {
    const wrapper = mount(ListFormDialog, {
      props: {
        fields: FIELDS,
        modelValue: {},
        mode: 'add',
      },
      global: {
        plugins: [ElementPlus, testI18n],
      },
    });

    // 不传 routePath 不影响渲染
    expect(wrapper.find('.form-content-mock').exists()).toBe(true);
    expect(wrapper.text()).toContain('2个字段');
  });
});

describe('ListFormDialog 弹层页头与操作条', () => {
  const mountDialog = (props: Record<string, unknown> = {}) =>
    mount(ListFormDialog, {
      props: { fields: FIELDS, modelValue: {}, mode: 'add', title: '新增用户', ...props },
      global: { plugins: [ElementPlus, testI18n] },
    });

  it('渲染页头标题、必填图例，取消按钮发出 cancelRequest', async () => {
    const wrapper = mountDialog();

    expect(wrapper.find('.fss-title').text()).toBe('新增用户');
    expect(wrapper.find('.fsf-hint').text()).toContain('为必填字段');

    const cancel = wrapper.findAll('.fsf-actions button').find((b) => b.text() === '取消')!;
    expect(cancel).toBeTruthy();
    await cancel.trigger('click');
    expect(wrapper.emitted('cancelRequest')).toHaveLength(1);
  });

  it('点击保存先校验，通过后发出 submitRequest', async () => {
    const wrapper = mountDialog();
    const save = wrapper.findAll('.fsf-actions button').find((b) => b.text() === '保存')!;

    await save.trigger('click');
    expect(wrapper.emitted('submitRequest')).toHaveLength(1);
  });

  it('FormContent 校验失败时不发出 submitRequest', async () => {
    const wrapper = mountDialog();
    const content = wrapper.findComponent({ name: 'FormContentMock' });
    (content.vm as unknown as { valid: boolean }).valid = false;
    await wrapper.vm.$nextTick();

    const save = wrapper.findAll('.fsf-actions button').find((b) => b.text() === '保存')!;
    await save.trigger('click');
    expect(wrapper.emitted('submitRequest')).toBeFalsy();
  });

  it('只读查看模式只显示关闭按钮，点击发出 cancelRequest', async () => {
    const wrapper = mountDialog({ mode: 'view' });
    const buttons = wrapper.findAll('.fsf-actions button');
    expect(buttons).toHaveLength(1);
    expect(buttons[0].text()).toBe('关闭');
    expect(wrapper.find('.fsf-hint').exists()).toBe(false);
    const content = wrapper.findComponent({ name: 'FormContentMock' });
    expect(content.props('readonly')).toBe(true);
    expect(content.props('disabled')).toBe(true);
    expect(wrapper.find('.fss-subtitle').text()).toBe('只读资料，内容不可修改。');

    await buttons[0].trigger('click');
    expect(wrapper.emitted('cancelRequest')).toHaveLength(1);
    expect(wrapper.emitted('submitRequest')).toBeFalsy();
  });

  it('submitting 时底部按钮加载并禁用', () => {
    const wrapper = mountDialog({ submitting: true });
    const buttons = wrapper.findAll('.fsf-actions button');
    expect(buttons.length).toBe(2);
    for (const button of buttons) expect(button.attributes('disabled')).toBeDefined();
    expect(wrapper.find('.fsf-actions .is-loading').exists()).toBe(true);
  });
});
