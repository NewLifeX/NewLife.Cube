/**
 * `ListPageHeader` 页头测试
 *
 * 钉住列表页头的新口径：标题在左、说明与总数在右，左右同一行；
 * 说明与标题都提供完整悬浮文案（超长时由样式单行省略）。
 * 独立页面（无引擎上下文）不显示总数。导入按钮仍由 CubeTable 的页头动作区负责。
 */
import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import ListPageHeader from './ListPageHeader.vue';
import { CubeEngineKey } from '../../engine/useCubeEngine';
import { useMenuStore } from '../../stores/menu';
import { makeFakeCtx } from '../../components/CubeTable/__tests__/fakeCtx';
import { testI18n } from '../../__tests__/helpers/i18n';

function mountHeader(options: { props?: Record<string, unknown>; ctx?: ReturnType<typeof makeFakeCtx> } = {}) {
  const pinia = createPinia();
  setActivePinia(pinia);
  const menu = useMenuStore();
  menu.activeMenu = {
    id: 'user',
    name: 'User',
    path: '/admin/user',
    title: '用户管理',
    remark: '管理组织成员、角色与访问状态',
  };
  const wrapper = mount(ListPageHeader, {
    props: options.props ?? {},
    global: {
      plugins: [pinia, testI18n],
      provide: options.ctx ? { [CubeEngineKey]: options.ctx } : {},
    },
  });
  return { wrapper, menu };
}

describe('ListPageHeader', () => {
  it('应该把标题放左、说明与总数放右并保持同一行结构 当存在列表上下文时', () => {
    const ctx = makeFakeCtx({ total: 9940 });
    const { wrapper } = mountHeader({ ctx });
    expect(wrapper.find('.lph-title').text()).toBe('用户管理');
    expect(wrapper.find('.lph-left .lph-title').exists()).toBe(true);
    // 说明与总数不再占用标题下方的一行，而是页头右侧的同一组内容
    expect(wrapper.find('.lph-subtitle').exists()).toBe(false);
    const right = wrapper.find('.lph-right');
    expect(right.exists()).toBe(true);
    expect(wrapper.find('.lph-left .lph-right').exists()).toBe(false);
    expect(right.find('.lph-desc').text()).toBe('管理组织成员、角色与访问状态');
    expect(right.find('.lph-total').text()).toContain('9,940');
    expect(right.find('.lph-total').text()).toContain('条');
    // 完整文案挂在悬浮 title 上，样式里再单行省略
    expect(wrapper.find('.lph-desc').attributes('title')).toBe('管理组织成员、角色与访问状态');
    expect(wrapper.find('.lph-title').attributes('title')).toBe('用户管理');
  });

  it('应该优先使用传入的标题与副标题 当页面覆盖时', () => {
    const ctx = makeFakeCtx({ total: 0 });
    const { wrapper } = mountHeader({ ctx, props: { title: '参数管理', subtitle: '站点参数' } });
    expect(wrapper.find('.lph-title').text()).toBe('参数管理');
    expect(wrapper.find('.lph-right .lph-desc').text()).toBe('站点参数');
    expect(wrapper.find('.lph-total').exists()).toBe(false);
  });

  it('应该不给总数 当没有列表上下文时', () => {
    const { wrapper } = mountHeader();
    expect(wrapper.find('.lph-right .lph-desc').text()).toBe('管理组织成员、角色与访问状态');
    expect(wrapper.find('.lph-total').exists()).toBe(false);
    expect(wrapper.text()).not.toContain('条');
  });
});
