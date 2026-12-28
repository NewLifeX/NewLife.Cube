/**
 * 表单弹层页头：不重复面包屑，标题与操作提示同排，提示可悬浮读全文。
 */
import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import FormSurfaceShell from './FormSurfaceShell.vue';
import { testI18n } from '../../__tests__/helpers/i18n';

function mountShell(props: Record<string, unknown> = {}) {
  return mount(FormSurfaceShell, {
    props: { title: '查看用户', subtitle: '只读资料，内容不可修改。', ...props },
    global: { plugins: [ElementPlus, testI18n] },
  });
}

describe('FormSurfaceShell 弹层页头', () => {
  it('不再渲染菜单面包屑，标题与操作提示同属一个页头主体', () => {
    const wrapper = mountShell();
    expect(wrapper.find('.fss-kicker').exists()).toBe(false);
    expect(wrapper.find('.fss-head-main .fss-title').text()).toBe('查看用户');
    const hint = wrapper.find('.fss-head-main .fss-subtitle');
    expect(hint.text()).toBe('只读资料，内容不可修改。');
    expect(hint.attributes('title')).toBe('只读资料，内容不可修改。');
  });

  it('只有标题时仍渲染单行页头；关闭按钮向父级发出 close', async () => {
    const wrapper = mountShell({ subtitle: undefined });
    expect(wrapper.find('.fss-title').text()).toBe('查看用户');
    expect(wrapper.find('.fss-subtitle').exists()).toBe(false);

    const close = wrapper.find('.fss-close');
    expect(close.attributes('aria-label')).toBe('关闭');
    await close.trigger('click');
    expect(wrapper.emitted('close')).toHaveLength(1);
  });
});
