import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import Loading from '../pages/Loading.vue';
import { testI18n } from './helpers/i18n';
import { statusMessages } from '../pages/statusPage.messages';

testI18n.global.mergeLocaleMessage('zh-CN', statusMessages['zh-CN']);

describe('Loading — 加载状态页', () => {
  it('应渲染骨架屏卡片、解释与 aria 状态', () => {
    const wrapper = mount(Loading, { global: { plugins: [testI18n] } });

    expect(wrapper.find('[data-cy="page-loading"]').exists()).toBe(true);
    expect(wrapper.attributes('aria-busy')).toBe('true');
    expect(wrapper.find('.loading-title').text()).toBe('正在整理数据');
    expect(wrapper.find('.loading-desc').text()).toContain('骨架屏');
    expect(wrapper.findAll('.skeleton--row')).toHaveLength(3);
    expect(wrapper.find('.loading-spinner').exists()).toBe(true);

    wrapper.unmount();
  });
});
