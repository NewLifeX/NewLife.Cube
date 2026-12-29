/**
 * `ListPageHeader` 语义身份测试
 *
 * 标准列表不再有可见页头。它只输出读屏 h1，并把标题/说明写回页面上下文，供工具栏
 * 的“页面说明”使用。可见标题、眉题、总数和列表专注按钮都不应再出现。
 */
import { nextTick, ref } from 'vue';
import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import ListPageHeader from './ListPageHeader.vue';
import { useMenuStore } from '../../stores/menu';
import { ListPageChromeKey } from '../../composables/useListPageChrome';
import { testI18n } from '../../__tests__/helpers/i18n';

function mountHeader(options: { props?: Record<string, unknown>; chrome?: boolean } = {}) {
  const pinia = createPinia();
  setActivePinia(pinia);
  const menu = useMenuStore();
  menu.activeMenu = {
    id: 'user',
    name: 'User',
    path: '/admin/user',
    title: '用户管理',
    remark: '管理组织成员、角色与访问状态',
    parentMenu: { id: 'system', name: 'System', path: '/admin', title: '系统管理' },
  };
  const chrome = { title: ref(''), description: ref('') };
  const wrapper = mount(ListPageHeader, {
    props: options.props ?? {},
    global: {
      plugins: [pinia, testI18n],
      provide: options.chrome === false ? {} : { [ListPageChromeKey]: chrome },
    },
  });
  return { wrapper, chrome };
}

describe('ListPageHeader 语义身份', () => {
  it('只渲染读屏 h1，不再渲染可见标题、说明、总数或专注按钮', () => {
    const { wrapper } = mountHeader();
    expect(wrapper.find('h1.lph-sr-only').text()).toBe('用户管理');
    expect(wrapper.find('.lph-title').exists()).toBe(false);
    expect(wrapper.find('.lph-right').exists()).toBe(false);
    expect(wrapper.find('.lph-total').exists()).toBe(false);
    expect(wrapper.find('button[data-role="focus-toggle"]').exists()).toBe(false);
  });

  it('把页面覆盖的标题与副标题写给工具栏页面说明', async () => {
    const { wrapper, chrome } = mountHeader({ props: { title: '参数管理', subtitle: '站点参数' } });
    await nextTick();
    expect(wrapper.find('h1.lph-sr-only').text()).toBe('参数管理');
    expect(chrome.title.value).toBe('参数管理');
    expect(chrome.description.value).toBe('站点参数');
  });

  it('菜单来源的标题和备注也会进入页面说明上下文', async () => {
    const { chrome } = mountHeader();
    await nextTick();
    expect(chrome.title.value).toBe('用户管理');
    expect(chrome.description.value).toBe('管理组织成员、角色与访问状态');
  });

  it('脱离 CubeTable 独立使用时仍可输出读屏标题', () => {
    const { wrapper } = mountHeader({ props: { title: '独立页面' }, chrome: false });
    expect(wrapper.find('h1.lph-sr-only').text()).toBe('独立页面');
  });
});
