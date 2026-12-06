/**
 * JsonEditor 组件测试
 *
 * 覆盖 JSON 字段的核心行为：非法旧值原样保留、合法值使用作色编辑器、
 * 格式化/压缩输出、禁用态只读展示。
 */
import { afterEach, describe, expect, it, vi } from 'vitest';
import { mount } from '@vue/test-utils';

vi.mock('vue-json-editor', async () => {
  const { defineComponent: define } = await import('vue');
  return {
    default: define({
      name: 'VueJsonEditorMock',
      props: ['value', 'mode', 'showBtns', 'expandedOnStart', 'lang'],
      emits: ['input', 'has-error'],
      template: '<div class="json-editor-mock" />',
    }),
  };
});

import JsonEditor from '../components/JsonEditor.vue';
import { testI18n } from './helpers/i18n';

function mountEditor(modelValue: string, disabled = false) {
  return mount(JsonEditor, {
    props: { modelValue, disabled },
    global: { plugins: [testI18n] },
  });
}

afterEach(() => {
  vi.clearAllMocks();
});

describe('JsonEditor JSON 字段行为', () => {
  it('合法 JSON 使用作色编辑器', () => {
    const w = mountEditor('{"a":1}');

    expect(w.find('.json-editor-mock').exists()).toBe(true);
    expect(w.find('textarea').exists()).toBe(false);
  });

  it('非法旧值原样保留并使用文本框兜底', () => {
    const w = mountEditor('{\n  "a":\n}');

    const textarea = w.find('textarea');
    expect(textarea.exists()).toBe(true);
    expect((textarea.element as HTMLTextAreaElement).value).toBe('{\n  "a":\n}');
    expect(w.emitted('update:modelValue')).toBeFalsy();
  });

  it('非法旧值不重置为 {}', () => {
    const w = mountEditor('{bad');
    const textarea = w.find('textarea');

    expect((textarea.element as HTMLTextAreaElement).value).toBe('{bad');
    expect(w.find('.json-editor__error').text()).toContain('JSON');
  });

  it('空值显示占位提示', () => {
    const w = mountEditor('');

    const textarea = w.find('textarea');
    expect(textarea.exists()).toBe(true);
    expect(textarea.attributes('placeholder')).toBeTruthy();
  });

  it('格式化按钮输出两空格缩进', async () => {
    const w = mountEditor('');
    await w.find('textarea').setValue('{"a":1}');
    await w.findAll('.json-editor__btn')[0].trigger('click');

    const events = w.emitted('update:modelValue') ?? [];
    expect(events.at(-1)?.[0]).toBe('{\n  "a": 1\n}');
  });

  it('压缩按钮输出去空白文本', async () => {
    const w = mountEditor('');
    await w.find('textarea').setValue('{\n  "a": 1\n}');
    await w.findAll('.json-editor__btn')[1].trigger('click');

    const events = w.emitted('update:modelValue') ?? [];
    expect(events.at(-1)?.[0]).toBe('{"a":1}');
  });

  it('文本框非法输入原样回写模型', async () => {
    const w = mountEditor('');
    await w.find('textarea').setValue('{bad');

    const events = w.emitted('update:modelValue') ?? [];
    expect(events.at(-1)?.[0]).toBe('{bad');
  });

  it('禁用态只读展示格式化文本', () => {
    const w = mountEditor('{"a":1}', true);

    expect(w.find('pre').exists()).toBe(true);
    expect(w.find('textarea').exists()).toBe(false);
    expect(w.find('pre').text()).toContain('"a": 1');
  });
});
