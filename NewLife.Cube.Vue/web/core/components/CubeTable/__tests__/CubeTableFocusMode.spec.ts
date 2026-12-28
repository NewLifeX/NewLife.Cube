/**
 * 列表页专注操作模式组件测试
 *
 * 通过真实 CubeTable + ListPageHeader 挂载，验证专注态只收起概览内容，
 * 筛选、表格、分页、导入、新增、刷新、列设置、图表按钮等操作入口全部保留。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/CubeTableFocusMode.spec.ts
 */
import './domShims';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { nextTick } from 'vue';
import { mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import ElementPlus from 'element-plus';
import CubeTable from '../CubeTable.vue';
import ListPageHeader from '../../../views/components/ListPageHeader.vue';
import { FOCUS_OVERVIEW_IDS, useFocusMode } from '../../../composables/useFocusMode';
import { useMenuStore } from '../../../stores/menu';
import { FIELDS, makeFakeCtx } from './fakeCtx';
import { testI18n } from '../../../__tests__/helpers/i18n';

/** jsdom 会缓存 getComputedStyle；沿父链检查 v-show 写入的内联 display。 */
function isShown(target: { element: Element }): boolean {
  let current: Element | null = target.element;
  while (current) {
    if (current instanceof HTMLElement && current.style.display === 'none') return false;
    current = current.parentElement;
  }
  return true;
}

async function mountList() {
  const ctx = makeFakeCtx({
    listFields: [FIELDS.name, FIELDS.count],
    searchFields: [FIELDS.name],
    list: [{ Name: '泵体', Count: 3 }],
    total: 123,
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
      'header-extra': '<div class="overview-card" role="button" tabindex="0">概览卡片</div>',
      'inline-cards': '<span class="overview-inline">工具栏概览</span>',
      'below-table': '<div class="overview-bottom">补充图表</div>',
      'toolbar-extra': '<button type="button" class="toolbar-chart-btn">图表视图</button>',
    },
    global: {
      plugins: [ElementPlus, testI18n, pinia],
      components: { ListPageHeader },
    },
  });
  await nextTick();
  await nextTick();
  return { wrapper, ctx };
}

function resetFocus() {
  sessionStorage.clear();
  useFocusMode().setActive(false);
  sessionStorage.clear();
}

beforeEach(() => {
  resetFocus();
});

afterEach(async () => {
  // Element Plus 表头有 setTimeout 布局任务；等它落完再清理。
  await new Promise((resolve) => setTimeout(resolve, 10));
  resetFocus();
});

describe('CubeTable 专注操作模式', () => {
  it('默认舒展：概览区、指标、筛选与全部操作入口都可见', async () => {
    const { wrapper } = await mountList();
    const toggle = wrapper.find('button[data-role="focus-toggle"]');

    expect(toggle.exists()).toBe(true);
    expect(toggle.attributes('aria-expanded')).toBe('true');
    expect(toggle.text()).toBe('收起概览');

    const controls = (toggle.attributes('aria-controls') ?? '').split(/\s+/);
    expect(controls).toEqual([
      FOCUS_OVERVIEW_IDS.listHeader,
      FOCUS_OVERVIEW_IDS.listCards,
      FOCUS_OVERVIEW_IDS.listInline,
      FOCUS_OVERVIEW_IDS.listBelow,
    ]);
    for (const id of controls) {
      expect(wrapper.find(`#${id}`).exists(), id).toBe(true);
    }

    expect(isShown(wrapper.find('.lph-desc'))).toBe(true);
    expect(isShown(wrapper.find('.lph-kicker'))).toBe(true);
    expect(isShown(wrapper.find('#cube-list-overview'))).toBe(true);
    expect(isShown(wrapper.find('.overview-card'))).toBe(true);
    expect(isShown(wrapper.find('#cube-list-overview-inline'))).toBe(true);
    expect(isShown(wrapper.find('.overview-inline'))).toBe(true);
    expect(isShown(wrapper.find('#cube-list-overview-below'))).toBe(true);
    expect(isShown(wrapper.find('.ctm-item'))).toBe(true);

    // 操作入口：筛选、表格、分页、导入、新增、刷新、列设置、图表按钮
    expect(isShown(wrapper.find('.ct-filter'))).toBe(true);
    expect(isShown(wrapper.find('.ct-table-wrap'))).toBe(true);
    expect(isShown(wrapper.find('.ctp'))).toBe(true);
    expect(isShown(wrapper.find('.ct-page-import'))).toBe(true);
    expect(isShown(wrapper.find('.ctt [data-role="add"]'))).toBe(true);
    expect(isShown(wrapper.find('[data-role="refresh"]'))).toBe(true);
    expect(isShown(wrapper.find('.toolbar-chart-btn'))).toBe(true);
    expect(wrapper.text()).toContain('泵体');
  });

  it('点击收起概览：非操作块不占位，操作控件全部保留，再次点击恢复', async () => {
    const { wrapper } = await mountList();

    await wrapper.find('button[data-role="focus-toggle"]').trigger('click');

    const toggle = wrapper.find('button[data-role="focus-toggle"]');
    expect(toggle.text()).toBe('展开概览');
    expect(toggle.attributes('aria-expanded')).toBe('false');
    expect(sessionStorage.getItem('cube-focus-mode')).toBe('1');

    // 非操作概览整体不占位（v-show display:none）
    expect(isShown(wrapper.find('.lph-desc'))).toBe(false);
    expect(isShown(wrapper.find('.lph-kicker'))).toBe(false);
    expect(isShown(wrapper.find('#cube-list-overview'))).toBe(false);
    expect(isShown(wrapper.find('.overview-card'))).toBe(false);
    expect(isShown(wrapper.find('#cube-list-overview-inline'))).toBe(false);
    expect(isShown(wrapper.find('.overview-inline'))).toBe(false);
    expect(isShown(wrapper.find('#cube-list-overview-below'))).toBe(false);
    expect(isShown(wrapper.find('.ctm-item'))).toBe(false);

    // 保留：标题、总数、切换按钮、筛选、表格、分页与所有操作入口
    expect(isShown(wrapper.find('.lph-title'))).toBe(true);
    expect(wrapper.find('.lph-title').text()).toBe('设备管理');
    expect(isShown(wrapper.find('.lph-total'))).toBe(true);
    expect(isShown(toggle)).toBe(true);
    expect(isShown(wrapper.find('.ct-filter'))).toBe(true);
    expect(isShown(wrapper.find('.ct-table-wrap'))).toBe(true);
    expect(wrapper.find('.ct-table-wrap').text()).toContain('泵体');
    expect(isShown(wrapper.find('.ctp'))).toBe(true);
    expect(isShown(wrapper.find('.ct-page-import'))).toBe(true);
    expect(isShown(wrapper.find('.ctt [data-role="add"]'))).toBe(true);
    expect(isShown(wrapper.find('[data-role="refresh"]'))).toBe(true);
    expect(isShown(wrapper.find('.toolbar-chart-btn'))).toBe(true);
    expect(isShown(wrapper.find('.ctcs-trigger'))).toBe(true);

    // 收起后仍然挂载，避免重新展开时重新发起卡片 / 图表请求
    expect(wrapper.find('.overview-card').exists()).toBe(true);
    expect(wrapper.find('.overview-inline').exists()).toBe(true);
    expect(wrapper.find('.overview-bottom').exists()).toBe(true);

    await toggle.trigger('click');

    expect(wrapper.find('button[data-role="focus-toggle"]').text()).toBe('收起概览');
    expect(wrapper.find('button[data-role="focus-toggle"]').attributes('aria-expanded')).toBe('true');
    expect(isShown(wrapper.find('#cube-list-overview'))).toBe(true);
    expect(isShown(wrapper.find('.overview-card'))).toBe(true);
    expect(isShown(wrapper.find('.overview-inline'))).toBe(true);
    expect(isShown(wrapper.find('.overview-bottom'))).toBe(true);
    expect(isShown(wrapper.find('.ctm-item'))).toBe(true);
    expect(sessionStorage.getItem('cube-focus-mode')).toBe('0');
  });
});
