/**
 * `ListPageHeader` 页头测试
 *
 * 钉住设计稿的页头口径：标题在上、说明在下；有列表上下文时把总数并进说明行；
 * 独立页面（无引擎上下文）不显示总数。导入与新增按钮由 CubeTable 的页头动作区负责。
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
  it('应该把标题与菜单说明放在左侧并附上总数 当存在列表上下文时', () => {
    const ctx = makeFakeCtx({ total: 9940 });
    const { wrapper } = mountHeader({ ctx });
    expect(wrapper.find('.lph-title').text()).toBe('用户管理');
    const subtitle = wrapper.find('.lph-subtitle').text();
    expect(subtitle).toContain('管理组织成员、角色与访问状态');
    expect(subtitle).toContain('9,940');
    expect(subtitle).toContain('条');
    // 设计稿把说明放标题下面，不再另占右侧一列
    expect(wrapper.find('.lph-right').exists()).toBe(false);
  });

  it('应该优先使用传入的标题与副标题 当页面覆盖时', () => {
    const ctx = makeFakeCtx({ total: 0 });
    const { wrapper } = mountHeader({ ctx, props: { title: '参数管理', subtitle: '站点参数' } });
    expect(wrapper.find('.lph-title').text()).toBe('参数管理');
    expect(wrapper.find('.lph-subtitle').text()).toBe('站点参数');
  });

  it('应该不给总数 当没有列表上下文时', () => {
    const { wrapper } = mountHeader();
    expect(wrapper.find('.lph-subtitle').text()).toBe('管理组织成员、角色与访问状态');
    expect(wrapper.text()).not.toContain('条');
  });
});
