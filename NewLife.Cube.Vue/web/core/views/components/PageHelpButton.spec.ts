/** 页面说明按钮：点击与键盘触发同一浮层，完整展示标题与说明。 */
import { describe, expect, it } from 'vitest';
import { nextTick } from 'vue';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import PageHelpButton from './PageHelpButton.vue';
import { testI18n } from '../../__tests__/helpers/i18n';

describe('PageHelpButton', () => {
  it('用页面说明作为可访问名称，点击后展示完整说明和标题', async () => {
    const wrapper = mount(PageHelpButton, {
      props: { title: '用户管理', description: '管理成员、角色与访问状态。' },
      global: { plugins: [ElementPlus, testI18n] },
      attachTo: document.body,
    });
    const trigger = wrapper.find('[data-role="page-help"]');
    expect(trigger.exists()).toBe(true);
    expect(trigger.attributes('aria-label')).toBe('页面说明');
    expect(trigger.attributes('aria-haspopup')).toBe('dialog');
    expect(trigger.attributes('aria-expanded')).toBe('false');
    await trigger.trigger('click');
    await nextTick();
    expect(trigger.attributes('aria-expanded')).toBe('true');
    expect(document.body.textContent).toContain('用户管理');
    expect(document.body.textContent).toContain('管理成员、角色与访问状态。');
    wrapper.unmount();
  });
});
