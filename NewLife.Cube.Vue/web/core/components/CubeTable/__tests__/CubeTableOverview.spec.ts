/**
 * 列表概览折叠与去重测试
 *
 * 大卡片概览按页面保存，默认展开；收起后整块不占空间，只在工具栏保留展开入口。
 * 内联指标、筛选、表格、分页和操作全程保留；v2.6 的列表全局专注模式不再参与。
 */
import './domShims';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { nextTick } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import ElementPlus from 'element-plus';
import CubeTable from '../CubeTable.vue';
import ListPageHeader from '../../../views/components/ListPageHeader.vue';
import { useFocusMode } from '../../../composables/useFocusMode';
import { useMenuStore } from '../../../stores/menu';
import { LIST_OVERVIEW_STORAGE_PREFIX } from '../../../composables/useListOverview';
import { FIELDS, makeFakeCtx } from './fakeCtx';
import { testI18n } from '../../../__tests__/helpers/i18n';

function isShown(element: Element | null): boolean {
  let current: Element | null = element;
  while (current) {
    if (current instanceof HTMLElement && current.style.display === 'none') return false;
    current = current.parentElement;
  }
  return Boolean(element);
}

async function mountList(options: { top?: boolean; bottom?: boolean; attach?: boolean } = {}) {
  const ctx = makeFakeCtx({
    listFields: [FIELDS.name, FIELDS.count],
    searchFields: [FIELDS.name],
    list: [{ Name: '泵体', Count: 3 }],
    total: 123,
    cards: [
      ...(options.top === false ? [] : [{ key: 'total', title: '总数', value: '10', layout: { toolbar: false } }]),
      ...(options.bottom === false ? [] : [{ key: 'bottom', title: '补充', value: '2', zone: 'bottom' }]),
    ],
  });
  const pinia = createPinia();
  setActivePinia(pinia);
  const menu = useMenuStore();
  menu.activeMenu = {
    id: 'equipment',
    name: 'Equipment',
    path: '/admin/equipment',
    title: '设备管理',
    remark: '设备台账与运行状态总览',
    parentMenu: { id: 'system', name: 'System', path: '/admin', title: '系统管理' },
  };
  const wrapper = mount(CubeTable, {
    props: {
      context: ctx,
      metrics: [{ label: '设备总数', value: 128 }],
    },
    slots: {
      header: '<ListPageHeader />',
      'header-extra': '<div class="overview-card">概览卡片</div>',
      'inline-cards': '<span class="overview-inline">工具栏概览</span>',
      'below-table': '<div class="overview-bottom">补充图表</div>',
      'toolbar-extra': '<button type="button" class="toolbar-chart-btn">图表视图</button>',
    },
    global: {
      plugins: [ElementPlus, testI18n, pinia],
      components: { ListPageHeader },
    },
    attachTo: options.attach ? document.body : undefined,
  });
  await nextTick();
  await nextTick();
  wrappers.push(wrapper);
  return { wrapper, ctx };
}

const wrappers: Array<{ unmount: () => void }> = [];

beforeEach(() => {
  localStorage.clear();
  sessionStorage.clear();
  useFocusMode().setActive(false);
  sessionStorage.clear();
});

afterEach(async () => {
  await new Promise((resolve) => setTimeout(resolve, 10));
  for (const wrapper of wrappers.splice(0)) wrapper.unmount();
  localStorage.clear();
  useFocusMode().setActive(false);
  sessionStorage.clear();
});

describe('CubeTable 概览折叠', () => {
  it('默认展开：概览卡、内联指标、筛选、表格和分页都在，且总数只出现一次', async () => {
    const { wrapper } = await mountList();
    const toggle = wrapper.find('[data-role="overview-toggle"][data-overview-state="expanded"]');
    expect(toggle.exists()).toBe(true);
    expect(toggle.attributes('aria-expanded')).toBe('true');
    expect(toggle.text()).toContain('收起概览');
    const controls = (toggle.attributes('aria-controls') ?? '').split(/\s+/).filter(Boolean);
    expect(controls.length).toBe(2);
    for (const id of controls) expect(wrapper.find(`#${id}`).exists(), id).toBe(true);
    expect(isShown(wrapper.find('.ct-overview').element)).toBe(true);
    expect(isShown(wrapper.find('.ct-below').element)).toBe(true);
    expect(wrapper.find('.overview-inline').exists()).toBe(true);
    expect(wrapper.find('.ct-search-strip').exists()).toBe(true);
    expect(wrapper.find('.ct-table-wrap').text()).toContain('泵体');
    expect(wrapper.findAll('.ctp-total')).toHaveLength(1);
    expect(wrapper.find('h1.lph-sr-only').text()).toBe('设备管理');
    expect(wrapper.find('[data-role="page-help"]').exists()).toBe(true);
    expect(wrapper.find('[data-role="add"]').exists()).toBe(true);
    expect(wrapper.find('[data-role="refresh"]').exists()).toBe(true);
    expect(wrapper.findComponent({ name: 'ElPagination' }).exists()).toBe(true);
  });

  it('收起后整块不占空间，只留工具栏展开入口，焦点随之移动；筛选、指标和操作保留', async () => {
    const { wrapper } = await mountList({ attach: true });
    await wrapper.find('[data-role="overview-toggle"][data-overview-state="expanded"]').trigger('click');
    await flushPromises();

    const expand = wrapper.find('[data-role="overview-toggle"][data-overview-state="collapsed"]');
    expect(expand.exists()).toBe(true);
    expect(expand.attributes('aria-expanded')).toBe('false');
    expect(expand.text()).toContain('展开概览');
    expect(document.activeElement).toBe(expand.element);
    expect(isShown(expand.element)).toBe(true);
    expect(isShown(wrapper.find('[data-role="overview-toggle"][data-overview-state="expanded"]').element)).toBe(false);
    expect(isShown(wrapper.find('.ct-overview').element)).toBe(false);
    expect(isShown(wrapper.find('.ct-below').element)).toBe(false);
    expect(isShown(wrapper.find('.overview-inline').element)).toBe(true);
    expect(isShown(wrapper.find('.ct-table-wrap').element)).toBe(true);
    expect(wrapper.findAll('.ctp-total')).toHaveLength(1);
    expect(wrapper.find('[data-role="add"]').exists()).toBe(true);
    expect(wrapper.find('[data-role="refresh"]').exists()).toBe(true);
    expect(wrapper.find('[data-role="page-help"]').exists()).toBe(true);
    const stored = Object.keys(localStorage).some((key) =>
      key.startsWith(LIST_OVERVIEW_STORAGE_PREFIX) && localStorage.getItem(key) === '1',
    );
    expect(stored).toBe(true);
    // 列表不写全局专注状态
    expect(sessionStorage.getItem('cube-focus-mode')).toBeNull();

    await expand.trigger('click');
    await flushPromises();
    const collapse = wrapper.find('[data-role="overview-toggle"][data-overview-state="expanded"]');
    expect(collapse.exists()).toBe(true);
    expect(document.activeElement).toBe(collapse.element);
    expect(isShown(wrapper.find('.ct-overview').element)).toBe(true);
    expect(isShown(wrapper.find('.ct-below').element)).toBe(true);
    expect(localStorage.getItem(Object.keys(localStorage).find((key) => key.startsWith(LIST_OVERVIEW_STORAGE_PREFIX))!)).toBe('0');
  });

  it('按页面记住折叠状态：重新挂载后保持收起，记录不属于其他列表', async () => {
    const first = await mountList();
    await first.wrapper.find('[data-role="overview-toggle"][data-overview-state="expanded"]').trigger('click');
    await flushPromises();
    const second = await mountList();
    expect(isShown(second.wrapper.find('.ct-overview').element)).toBe(false);
    expect(isShown(second.wrapper.find('[data-role="overview-toggle"][data-overview-state="collapsed"]').element)).toBe(true);
    expect(isShown(second.wrapper.find('[data-role="overview-toggle"][data-overview-state="expanded"]').element)).toBe(false);
  });

  it('v2.6 的全局专注状态不再隐藏列表的概览或内联指标', async () => {
    useFocusMode().setActive(true);
    const { wrapper } = await mountList();
    expect(isShown(wrapper.find('.ct-overview').element)).toBe(true);
    expect(isShown(wrapper.find('.overview-inline').element)).toBe(true);
    expect(wrapper.find('.toolbar-chart-btn').exists()).toBe(true);
    expect(wrapper.find('[data-role="page-help"]').exists()).toBe(true);
    expect(wrapper.find('.ct-search-strip').exists()).toBe(true);
  });

  it('没有元数据大卡片时，不画空的概览头或折叠入口；自定义插槽仍照常渲染', async () => {
    const { wrapper } = await mountList({ top: false, bottom: false });
    expect(wrapper.find('.ct-overview').exists()).toBe(false);
    expect(wrapper.find('[data-role="overview-toggle"]').exists()).toBe(false);
    expect(wrapper.find('.ct-overview-legacy .overview-card').exists()).toBe(true);
    expect(wrapper.find('.overview-inline').exists()).toBe(true);
  });
});
