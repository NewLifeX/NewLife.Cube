/**
 * `ListPageHeader` 页头测试
 *
 * 钉住列表页头的新口径：标题在左、说明与总数在右，左右同一行；
 * 说明与标题都提供完整悬浮文案（超长时由样式单行省略）。
 * 独立页面（无引擎上下文）不显示总数。导入按钮仍由 CubeTable 的页头动作区负责。
 */
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import { ref } from 'vue';
import { createPinia, setActivePinia } from 'pinia';
import ListPageHeader from './ListPageHeader.vue';
import { CubeEngineKey } from '../../engine/useCubeEngine';
import { useMenuStore } from '../../stores/menu';
import { makeFakeCtx } from '../../components/CubeTable/__tests__/fakeCtx';
import { testI18n } from '../../__tests__/helpers/i18n';
import { FOCUS_OVERVIEW_IDS, focusOverviewIdsKey, useFocusMode } from '../../composables/useFocusMode';

/** jsdom 会缓存 getComputedStyle；沿父链检查 v-show 写入的内联 display。 */
function isShown(target: { element: Element }): boolean {
  let current: Element | null = target.element;
  while (current) {
    if (current instanceof HTMLElement && current.style.display === 'none') return false;
    current = current.parentElement;
  }
  return true;
}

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
    parentMenu: { id: 'system', name: 'System', path: '/admin', title: '系统管理' },
  };
  const wrapper = mount(ListPageHeader, {
    props: options.props ?? {},
    global: {
      plugins: [pinia, testI18n],
      provide: options.ctx
        ? {
            [CubeEngineKey]: options.ctx,
            [focusOverviewIdsKey]: ref([FOCUS_OVERVIEW_IDS.listCards]),
          }
        : {},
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

describe('ListPageHeader 专注操作', () => {
  beforeEach(() => {
    sessionStorage.clear();
    useFocusMode().setActive(false);
    sessionStorage.clear();
  });

  afterEach(() => {
    sessionStorage.clear();
    useFocusMode().setActive(false);
    sessionStorage.clear();
  });

  it('默认舒展：提供原生按钮、收起概览文案与 aria-expanded / aria-controls', () => {
    const ctx = makeFakeCtx({ total: 9940 });
    const { wrapper } = mountHeader({ ctx });
    const button = wrapper.find('button[data-role="focus-toggle"]');

    expect(button.exists()).toBe(true);
    expect(button.attributes('type')).toBe('button');
    expect(button.text()).toBe('收起概览');
    expect(button.attributes('aria-expanded')).toBe('true');
    expect(button.attributes('title')).toBe('专注操作：收起非操作内容，留出更多操作空间');

    const controls = (button.attributes('aria-controls') ?? '').split(/\s+/);
    expect(controls).toContain(FOCUS_OVERVIEW_IDS.listHeader);
    expect(controls).toContain(FOCUS_OVERVIEW_IDS.listCards);
    expect(wrapper.find(`#${FOCUS_OVERVIEW_IDS.listHeader}`).exists()).toBe(true);

    expect(isShown(wrapper.find('.lph-kicker'))).toBe(true);
    expect(isShown(wrapper.find('.lph-desc'))).toBe(true);
  });

  it('点击收起概览：说明与眉题不占位，保留标题、总数和按钮，并写入会话记忆', async () => {
    const ctx = makeFakeCtx({ total: 9940 });
    const { wrapper } = mountHeader({ ctx });

    await wrapper.find('button[data-role="focus-toggle"]').trigger('click');

    const button = wrapper.find('button[data-role="focus-toggle"]');
    expect(button.text()).toBe('展开概览');
    expect(button.attributes('aria-expanded')).toBe('false');
    expect(isShown(button)).toBe(true);
    expect(isShown(wrapper.find('.lph-title'))).toBe(true);
    expect(wrapper.find('.lph-title').text()).toBe('用户管理');
    expect(isShown(wrapper.find('.lph-total'))).toBe(true);
    expect(wrapper.find('.lph-total').text()).toContain('9,940');
    expect(isShown(wrapper.find('.lph-kicker'))).toBe(false);
    expect(isShown(wrapper.find('.lph-desc'))).toBe(false);
    expect(isShown(wrapper.find('.lph-sep'))).toBe(false);
    expect(wrapper.find(`#${FOCUS_OVERVIEW_IDS.listHeader}`).exists()).toBe(true);
    expect(sessionStorage.getItem('cube-focus-mode')).toBe('1');

    await button.trigger('click');

    expect(wrapper.find('button[data-role="focus-toggle"]').text()).toBe('收起概览');
    expect(wrapper.find('button[data-role="focus-toggle"]').attributes('aria-expanded')).toBe('true');
    expect(isShown(wrapper.find('.lph-kicker'))).toBe(true);
    expect(isShown(wrapper.find('.lph-desc'))).toBe(true);
    expect(sessionStorage.getItem('cube-focus-mode')).toBe('0');
  });

  it('共享会话偏好：在别处切到专注态后，新挂载的页头直接是专注态', () => {
    const ctx = makeFakeCtx({ total: 6 });
    useFocusMode().setActive(true);
    const { wrapper } = mountHeader({ ctx });

    const button = wrapper.find('button[data-role="focus-toggle"]');
    expect(button.text()).toBe('展开概览');
    expect(button.attributes('aria-expanded')).toBe('false');
    expect(isShown(wrapper.find('.lph-desc'))).toBe(false);
    expect(isShown(wrapper.find('.lph-title'))).toBe(true);
  });

  it('没有列表上下文时只关联页头说明容器', () => {
    const { wrapper } = mountHeader();
    const button = wrapper.find('button[data-role="focus-toggle"]');

    expect(button.attributes('aria-controls')).toBe(FOCUS_OVERVIEW_IDS.listHeader);
    expect(wrapper.find('.lph-total').exists()).toBe(false);
  });
});
