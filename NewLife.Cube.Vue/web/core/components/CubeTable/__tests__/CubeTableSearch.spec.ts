/**
 * `CubeTableSearch` 组件渲染测试
 *
 * 结构对齐设计稿的筛选卡：关键字带标签固定第一格，收起态露出前两个条件 +
 * 右侧「查询、重置、更多/收起」，展开把其余条件铺进后续行。
 * 断言点：展开入口的有无、条件按元数据出控件、范围类拆两格、内联字典出下拉、
 * 动作格查/重置打到引擎、插槽整块接管。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/CubeTableSearch.spec.ts
 */
import './domShims';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { defineComponent, h, nextTick } from 'vue';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import CubeTableSearch from '../CubeTableSearch.vue';
import { clearFieldRenderers, registerFieldRenderer } from '../../../engine/fieldRenderers';
import { FIELDS, makeFakeCtx } from './fakeCtx';
import { testI18n } from '../../../__tests__/helpers/i18n';
import type { FieldMeta } from '../../../types/field';

/**
 * LovSelect 会在挂载时拉值集元数据（lov-api → 真实网络）。
 * 单测里把 lovStore 整个桩掉：本组件测的是「哪种字段出哪种控件」，不是值集取数。
 */
const lovStubs = vi.hoisted(() => ({
  getMeta: vi.fn(async (_code: string) => ({ type: 'ENUM', options: [] })),
  getCachedMeta: vi.fn((_code: string) => null),
  getListData: vi.fn(async (_code: string) => ({ data: [], total: 0 })),
  getColumnLabel: vi.fn((_c: string, v: string) => v),
  resolveColumnLabels: vi.fn(async (_c: string, v: string) => v),
  getSelectedLabel: vi.fn(async (_c: string, v: string) => v),
  resolveSelectedLabel: vi.fn(async (_c: string, v: string) => v),
  registerRows: vi.fn(),
  registerSelectedRow: vi.fn(),
  invalidateLov: vi.fn(),
}));

vi.mock('../../LovSelect/lovStore', () => ({
  getMeta: (...a: unknown[]) => lovStubs.getMeta(...(a as [string])),
  getCachedMeta: (...a: unknown[]) => lovStubs.getCachedMeta(...(a as [string])),
  getListData: (...a: unknown[]) => lovStubs.getListData(...(a as [string])),
  getColumnLabel: (...a: unknown[]) => lovStubs.getColumnLabel(...(a as [string, string])),
  resolveColumnLabels: (...a: unknown[]) => lovStubs.resolveColumnLabels(...(a as [string, string])),
  getSelectedLabel: (...a: unknown[]) => lovStubs.getSelectedLabel(...(a as [string, string])),
  resolveSelectedLabel: (...a: unknown[]) => lovStubs.resolveSelectedLabel(...(a as [string, string])),
  registerRows: (...a: unknown[]) => lovStubs.registerRows(...(a as [])),
  registerSelectedRow: (...a: unknown[]) => lovStubs.registerSelectedRow(...(a as [])),
  invalidateLov: (...a: unknown[]) => lovStubs.invalidateLov(...(a as [])),
}));

vi.mock('../../UserSearchSelect.vue', () => ({
  default: { name: 'UserSearchSelect', render: () => null },
}));

async function mountSearch(
  searchFields: FieldMeta[],
  patch: Partial<ReturnType<typeof makeFakeCtx>> = {},
  slots: Record<string, string> = {},
  keyword = '',
) {
  const ctx = { ...makeFakeCtx({ searchFields, keyword }), ...patch };
  const wrapper = mount(CubeTableSearch, {
    props: { ctx },
    global: { plugins: [ElementPlus, testI18n] },
    slots,
  });
  await nextTick();
  return { wrapper, ctx };
}

/** 六个纯文本条件，用来验证展开前后看到几条 */
const MANY: FieldMeta[] = Array.from({ length: 6 }, (_v, i): FieldMeta => ({
  name: `F${i}`,
  displayName: `条件${i}`,
  typeName: 'String',
}));

/** 展开条件内联行（只用到 find/trigger，结构类型即可，避免绑死 VTU 的包装类型） */
async function expand(wrapper: {
  find: (selector: string) => { exists: () => boolean; trigger: (event: string) => Promise<void> };
}) {
  const toggle = wrapper.find('.cts-toggle');
  if (toggle.exists()) await toggle.trigger('click');
  await nextTick();
}

describe('CubeTableSearch 字段级渲染器', () => {
  afterEach(() => clearFieldRenderers());

  it('应该用已注册的 view 组件替换搜索控件并回写模型', async () => {
    const Picker = defineComponent({
      props: { value: { type: null, default: null } },
      emits: ['update:value'],
      setup(props, { emit }) {
        return () =>
          h('input', {
            class: 'custom-search',
            value: String(props.value ?? ''),
            onInput: (e: Event) => emit('update:value', (e.target as HTMLInputElement).value),
          });
      },
    });
    registerFieldRenderer('searchPicker', { component: Picker });

    const field: FieldMeta = {
      name: 'Org',
      displayName: '组织',
      typeName: 'String',
      view: 'searchPicker',
    };
    const { wrapper, ctx } = await mountSearch([field]);
    const input = wrapper.find('.custom-search');
    expect(input.exists()).toBe(true);

    await input.setValue('abc');
    expect(ctx.searchModel.Org).toBe('abc');
  });
});

describe('CubeTableSearch 一体式结构', () => {
  it('应该收起态只出前两个条件与动作格 当有多条件未展开时', async () => {
    const { wrapper } = await mountSearch(MANY);
    expect(wrapper.find('.cts-grid').exists()).toBe(true);
    expect(wrapper.findAll('.cts-item')).toHaveLength(2);
    expect(wrapper.text()).toContain('条件0');
    expect(wrapper.text()).toContain('条件1');
    expect(wrapper.text()).not.toContain('条件2');
    expect(wrapper.find('.cts-toggle').text()).toContain('更多');
    // 动作格常驻三钮：查询 / 重置 / 更多；关键字带标签固定在最前
    expect(wrapper.findAll('.cts-actions button')).toHaveLength(3);
    expect(wrapper.find('.cts-keyword-cell .cts-keyword').exists()).toBe(true);
    expect(wrapper.find('.cts-keyword-cell .cts-label').text()).toContain('关键字');
    expect(wrapper.find('.cts-actions .cts-keyword').exists()).toBe(false);
  });

  it('应该把全部条件铺进栅格并切成「收起」文案 当点了展开按钮时', async () => {
    const { wrapper } = await mountSearch(MANY);
    await expand(wrapper);
    // 条件不再进独立面板，而是排进 .cts-grid 的格子里
    expect(wrapper.find('.cts-panel').exists()).toBe(false);
    expect(wrapper.findAll('.cts-grid .cts-item')).toHaveLength(6);
    expect(wrapper.text()).toContain('条件0');
    expect(wrapper.text()).toContain('条件5');
    expect(wrapper.find('.cts-toggle').text()).toContain('收起');
  });

  it('应该关键字在最前、条件居中、动作格最后 当收起与展开时', async () => {
    const { wrapper } = await mountSearch(MANY);
    for (const _round of [0, 1]) {
      const cells = wrapper.find('.cts-grid').element.children;
      // 关键字固定第一格，条件依次铺格，动作格固定在最后
      expect(cells[0]!.classList.contains('cts-keyword-cell')).toBe(true);
      const end = cells[cells.length - 1]!;
      expect(end.classList.contains('cts-cell--end')).toBe(true);
      expect(end.querySelector('.cts-actions')).not.toBeNull();
      expect(end.querySelector('.cts-toggle')).not.toBeNull();
      await expand(wrapper);
    }
  });

  it('应该不给展开按钮也不出面板 当元数据没有搜索条件时', async () => {
    const { wrapper } = await mountSearch([]);
    expect(wrapper.find('.cts-toggle').exists()).toBe(false);
    expect(wrapper.find('.cts-panel').exists()).toBe(false);
    expect(wrapper.findAll('.cts-item')).toHaveLength(0);
    // 没有条件时关键字框仍显示
    expect(wrapper.find('.cts-keyword').exists()).toBe(true);
  });

  it('应该用页面的占位文案 当业务页覆盖 placeholder 时', async () => {
    const ctx = makeFakeCtx({ searchFields: [] });
    const wrapper = mount(CubeTableSearch, {
      props: { ctx, placeholder: '输入名称搜索' },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    expect(wrapper.find('input').attributes('placeholder')).toBe('输入名称搜索');
  });

  it('应该给展开入口 当业务页自带条件面板但没有元数据条件时', async () => {
    const { wrapper } = await mountSearch([], {}, { advanced: '<div class="mine">自定义</div>' });
    expect(wrapper.find('.cts-toggle').exists()).toBe(true);
    await expand(wrapper);
    expect(wrapper.find('.mine').exists()).toBe(true);
  });

  it('应该整块接管搜索栏 当使用 #bar 插槽时', async () => {
    const { wrapper } = await mountSearch(MANY, {}, { bar: '<div class="mybar">自定义搜索栏</div>' });
    expect(wrapper.find('.mybar').exists()).toBe(true);
    expect(wrapper.find('input').exists()).toBe(false);
  });
});

describe('CubeTableSearch 条件渲染', () => {
  it('应该给关键字框并回车即查 当组件挂载时', async () => {
    const { wrapper, ctx } = await mountSearch([]);
    const search = vi.fn(async () => undefined);
    ctx.search = search;
    const keyword = wrapper.find('input');
    await keyword.setValue('泵');
    await keyword.trigger('keyup.enter');
    expect(search).toHaveBeenCalled();
  });

  it('应该按字段出控件形态 当条件类型不同', async () => {
    // 数值列有字典数据源才进入搜索（无数据源的数值列按约定不提供搜索），这里用带 dataSource 的数值字段
    const dictCount = { ...FIELDS.count, dataSource: { '1': '小', '2': '大' } };
    const { wrapper } = await mountSearch([FIELDS.name, dictCount, FIELDS.enable, FIELDS.time]);
    await expand(wrapper);
    expect(wrapper.text()).toContain('名称');
    expect(wrapper.text()).toContain('启用');
    expect(wrapper.findAll('.el-date-editor')).toHaveLength(1);
    // 布尔条件与数值字典各是一个下拉
    expect(wrapper.findAll('.el-select')).toHaveLength(2);
  });

  it('应该用 min/max 两格表现数值区间 当条件是时间范围时', async () => {
    const { wrapper } = await mountSearch([{ ...FIELDS.name, typeName: 'TimeSpan' }]);
    await expand(wrapper);
    // 占位文案在 input 的属性上，不是文本节点
    const placeholders = wrapper.findAll('input').map((i) => i.attributes('placeholder') ?? '');
    expect(placeholders).toEqual(expect.arrayContaining(['起', '止']));
    expect(wrapper.findAll('.el-date-editor')).toHaveLength(2);
  });

  it('应该把内联字典渲染成下拉选项 当条件带 dataSource 时', async () => {
    const { wrapper } = await mountSearch([FIELDS.dict]);
    await expand(wrapper);
    await wrapper.find('.el-select').trigger('click');
    await nextTick();
    const options = document.body.querySelectorAll('.el-select-dropdown__item');
    expect(Array.from(options).map((o) => o.textContent?.trim())).toEqual(
      expect.arrayContaining(['小时', '班次']),
    );
  });

  it('应该给是/否三档 当条件是布尔时', async () => {
    const { wrapper } = await mountSearch([FIELDS.enable]);
    await expand(wrapper);
    await wrapper.find('.el-select').trigger('click');
    await nextTick();
    const options = Array.from(document.body.querySelectorAll('.el-select-dropdown__item')).map((o) =>
      o.textContent?.trim(),
    );
    expect(options).toEqual(expect.arrayContaining(['All', 'Yes', 'No']));
  });

  it('应该把值集条件交给 LovSelect 当条件带 lovCode 时', async () => {
    const { wrapper } = await mountSearch([FIELDS.kind]);
    await expand(wrapper);
    expect(wrapper.findComponent({ name: 'LovSelect' }).exists()).toBe(true);
  });

  it('应该给用户条件渲染远程用户选择 当 itemType=user 时', async () => {
    const userField: FieldMeta = {
      name: 'UserId',
      displayName: '用户',
      typeName: 'Int32',
      itemType: 'user',
    };
    const { wrapper } = await mountSearch([userField]);
    await expand(wrapper);
    expect(wrapper.findComponent({ name: 'UserSearchSelect' }).exists()).toBe(true);
  });
});

describe('CubeTableSearch 动作', () => {
  it('应该把搜索与重置打到引擎 当点击动作格两个按钮时', async () => {
    const search = vi.fn(async () => undefined);
    const resetSearch = vi.fn(async () => undefined);
    const { wrapper } = await mountSearch([FIELDS.name], { search, resetSearch });
    await expand(wrapper);
    const buttons = wrapper.findAll('.cts-actions button');
    await buttons.find((b) => b.text().includes('查询'))!.trigger('click');
    await buttons.find((b) => b.text().includes('重置'))!.trigger('click');
    expect(search).toHaveBeenCalledTimes(1);
    expect(resetSearch).toHaveBeenCalledTimes(1);
  });

  it('应该清空关键字即查 当触发关键字框的 clear 时', async () => {
    const search = vi.fn(async () => undefined);
    const { wrapper } = await mountSearch([], { search }, {}, '泵');
    wrapper.findComponent({ name: 'ElInput' }).vm.$emit('clear');
    await nextTick();
    expect(search).toHaveBeenCalled();
  });
});

describe('CubeTableSearch 展开后的动作位置与隐藏条件', () => {
  it('展开后左下是收起，右下是重置与查询，不重复动作', async () => {
    const { wrapper } = await mountSearch(MANY);
    await wrapper.find('[data-role="search-more"]').trigger('click');
    await nextTick();

    const actions = wrapper.find('.cts-actions');
    expect(actions.find('.cts-toggle--collapse').exists()).toBe(true);
    expect(actions.find('[data-role="search-more"]').exists()).toBe(false);
    const endButtons = actions.findAll('.cts-actions__end button');
    expect(endButtons.map((button) => button.text())).toEqual(['重置', '查询']);
    expect(wrapper.findAll('.cts-actions button')).toHaveLength(3);
  });

  it('深链带入隐藏条件时自动展开；主动收起后“更多”显示数量且不被再次弹开', async () => {
    const ctx = makeFakeCtx({ searchFields: MANY });
    ctx.searchModel.F2 = '生效值';
    const wrapper = mount(CubeTableSearch, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();

    expect(wrapper.find('.cts-grid--expanded').exists()).toBe(true);
    expect(wrapper.findAll('.cts-item')).toHaveLength(6);
    await wrapper.find('.cts-toggle--collapse').trigger('click');
    await nextTick();
    expect(wrapper.find('.cts-grid--expanded').exists()).toBe(false);
    expect(wrapper.findAll('.cts-item')).toHaveLength(2);
    expect(wrapper.find('[data-role="search-more"] .cts-count').text()).toBe('1');
    await nextTick();
    expect(wrapper.find('.cts-grid--expanded').exists()).toBe(false);

    await wrapper.find('[data-role="search-more"]').trigger('click');
    await nextTick();
    expect(wrapper.find('.cts-grid--expanded').exists()).toBe(true);
  });

  it('没有隐藏条件时“更多”不显示数量角标', async () => {
    const { wrapper } = await mountSearch(MANY);
    expect(wrapper.find('[data-role="search-more"] .cts-count').exists()).toBe(false);
  });
});

describe('CubeTableSearch 默认关键字与日期区间', () => {
  const dateField: FieldMeta = {
    name: 'dtStart',
    displayName: '创建时间',
    typeName: 'DateTime',
    kind: 'range',
    end: 'dtEnd',
    itemType: 'Date',
  };
  const dateWithExtras = [FIELDS.name, FIELDS.enable, dateField, { ...FIELDS.count, dataSource: { '1': '小' } }];

  it('收起态固定显示关键字与单日期区间，其他条件收进更多', async () => {
    const { wrapper } = await mountSearch(dateWithExtras, {}, {}, '泵');
    const grid = wrapper.find('.cts-grid');
    expect(grid.classes()).toContain('cts-grid--lead');
    expect(wrapper.findAll('.cts-item')).toHaveLength(1);
    expect(wrapper.find('.cts-item').text()).toContain('创建时间');
    expect(wrapper.text()).not.toContain('名称');
    expect(wrapper.text()).not.toContain('启用');
    expect(wrapper.find('[data-role="search-more"]').exists()).toBe(true);

    const datePicker = wrapper.findComponent({ name: 'ElDatePicker' });
    expect(datePicker.exists()).toBe(true);
    expect(datePicker.props('type')).toBe('daterange');
    expect(datePicker.props('valueFormat')).toBe('YYYY-MM-DD');
    expect(wrapper.findAll('.cts-actions button')).toHaveLength(3);
  });

  it('只有日期区间而没有其他条件时不给无意义的更多按钮', async () => {
    const { wrapper } = await mountSearch([dateField]);
    expect(wrapper.findAll('.cts-item')).toHaveLength(1);
    expect(wrapper.find('.cts-toggle').exists()).toBe(false);
    expect(wrapper.findAll('.cts-actions button')).toHaveLength(2);
  });

  it('日期区间只显示日期，选择后为结束日补上当天末尾，清空时移除两端', async () => {
    const ctx = makeFakeCtx({ searchFields: [dateField] });
    const wrapper = mount(CubeTableSearch, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    const picker = wrapper.findComponent({ name: 'ElDatePicker' });
    picker.vm.$emit('update:model-value', ['2026-12-01', '2026-12-29']);
    await nextTick();
    expect(ctx.searchModel.dtStart).toBe('2026-12-01');
    expect(ctx.searchModel.dtEnd).toBe('2026-12-29 23:59:59');
    expect(picker.props('modelValue')).toEqual(['2026-12-01', '2026-12-29']);

    picker.vm.$emit('update:model-value', null);
    await nextTick();
    expect(ctx.searchModel.dtStart).toBeUndefined();
    expect(ctx.searchModel.dtEnd).toBeUndefined();
  });

  it('展开后显示全部条件，日期区间仍在并参与展开文档顺序', async () => {
    const { wrapper } = await mountSearch(dateWithExtras);
    await wrapper.find('[data-role="search-more"]').trigger('click');
    await nextTick();
    expect(wrapper.find('.cts-grid').classes()).toContain('cts-grid--expanded');
    expect(wrapper.findAll('.cts-item')).toHaveLength(4);
    expect(wrapper.find('.cts-item').text()).toContain('创建时间');
    expect(wrapper.find('.cts-date-range').exists()).toBe(true);
  });

  it('被折叠的其他条件已生效时自动展开，仅日期区间生效不触发自动展开', async () => {
    const ctx = makeFakeCtx({ searchFields: dateWithExtras });
    ctx.searchModel.dtStart = '2026-12-01';
    ctx.searchModel.dtEnd = '2026-12-29 23:59:59';
    const wrapper = mount(CubeTableSearch, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    expect(wrapper.find('.cts-grid').classes()).not.toContain('cts-grid--expanded');

    ctx.searchModel.Name = '已选条件';
    await nextTick();
    expect(wrapper.find('.cts-grid').classes()).toContain('cts-grid--expanded');
  });
});

describe('CubeTableSearch 工具栏紧凑形态', () => {
  it('variant=toolbar 时保留关键字、单个日期区间与更多，并标记工具栏样式', async () => {
    const dateField: FieldMeta = {
      name: 'dtStart',
      displayName: '更新时间',
      typeName: 'DateTime',
      kind: 'range',
      end: 'dtEnd',
      itemType: 'Date',
    };
    const ctx = makeFakeCtx({ searchFields: [dateField, FIELDS.enable], keyword: '角色' });
    const wrapper = mount(CubeTableSearch, {
      props: { ctx, variant: 'toolbar' },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();

    expect(wrapper.classes()).toContain('cts-wrap--toolbar');
    expect(wrapper.find('.cts-keyword').exists()).toBe(true);
    expect(wrapper.find('[data-role="search-more"]').exists()).toBe(true);
    const picker = wrapper.findComponent({ name: 'ElDatePicker' });
    expect(picker.exists()).toBe(true);
    expect(picker.props('type')).toBe('daterange');
    expect(picker.props('valueFormat')).toBe('YYYY-MM-DD');
  });
});
