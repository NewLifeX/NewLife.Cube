import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { computed, defineComponent, nextTick, reactive, ref } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';

const h = vi.hoisted(() => ({
  http: vi.fn(),
  state: null as Record<string, any> | null,
}));

vi.mock('vue-router', () => ({ useRoute: () => ({ path: '/Admin/Parameter' }) }));
vi.mock('@newlifex/cube-vue/core/engine/useCubeEngine', () => ({
  createDefaultCubeEngineDeps: () => ({ http: h.http }),
  useCubeEngine: () => h.state,
}));

import ParameterPage from './index.vue';

const CubeTableStub = defineComponent({
  name: 'CubeTable',
  props: ['context', 'showAdd', 'pageDescription', 'columnsStorageKey'],
  template:
    '<div class="ct-stub"><slot name="search" :ctx="context" /><slot name="actions" /></div>',
});

function createState() {
  const searchModel = reactive<Record<string, unknown>>({
    Category: undefined,
    dtStart: undefined,
    dtEnd: undefined,
  });
  const keyword = ref('');
  const search = vi.fn(async () => {});
  const resetSearch = vi.fn(async () => {
    // 模拟引擎重置关键字与类别；故意保留日期，验证页面自身会显式清空 dtStart/dtEnd
    keyword.value = '';
    searchModel.Category = undefined;
  });
  return {
    searchFields: computed(() => [
      { name: 'Category', typeName: 'String' },
      { name: 'Q', typeName: 'String' },
      { name: 'dtStart', typeName: 'DateTime' },
      { name: 'dtEnd', typeName: 'DateTime' },
    ]),
    keyword,
    hasKeyword: computed(() => true),
    total: computed(() => 0),
    pageSetting: ref({ isReadOnly: false }),
    listFields: computed(() => []),
    apiPrefix: computed(() => '/api/Admin/Parameter'),
    formModel: reactive<Record<string, unknown>>({}),
    openCreate: vi.fn(),
    refresh: vi.fn(async () => {}),
    search,
    resetSearch,
    list: computed(() => []),
    schemaReady: ref(true),
    loading: ref(false),
    searchModel,
  };
}

function mountPage() {
  return mount(ParameterPage, {
    global: {
      plugins: [ElementPlus, testI18n],
      stubs: { CubeTable: CubeTableStub },
    },
  });
}

describe('ParameterPage 搜索日期区间', () => {
  beforeEach(() => {
    h.http.mockReset();
    h.http.mockResolvedValue({
      code: 0,
      data: [{ Category: '系统', Name: 'Test' }],
      page: { totalCount: 1 },
    });
    h.state = createState();
  });

  it('使用单个 daterange 日期控件，选择后写入起止时间且界面只显示日期', async () => {
    const wrapper = mountPage();
    await flushPromises();
    const state = h.state!;
    const picker = wrapper.findComponent({ name: 'ElDatePicker' });

    expect(picker.exists()).toBe(true);
    expect(picker.props('type')).toBe('daterange');
    expect(picker.props('valueFormat')).toBe('YYYY-MM-DD');
    expect(picker.props('modelValue')).toBeNull();

    picker.vm.$emit('update:modelValue', ['2026-12-01', '2026-12-29']);
    await nextTick();

    expect(state.searchModel.dtStart).toBe('2026-12-01');
    expect(state.searchModel.dtEnd).toBe('2026-12-29 23:59:59');
    expect(picker.props('modelValue')).toEqual(['2026-12-01', '2026-12-29']);

    const buttons = wrapper.findAll('.parameter-search-actions button');
    await buttons[1].trigger('click');
    await flushPromises();
    expect(state.search).toHaveBeenCalled();
  });

  it('重置时清空日期与仅系统级条件，保留已选类别并继续触发查询', async () => {
    const wrapper = mountPage();
    await flushPromises();
    const state = h.state!;

    const categoryButton = wrapper
      .findAll('.parameter-nav-item')
      .find((item) => item.text().includes('系统'));
    expect(categoryButton).toBeDefined();
    await categoryButton!.trigger('click');
    await flushPromises();
    expect(state.searchModel.Category).toBe('系统');

    const keywordInput = wrapper.find('.parameter-search-keyword input');
    await keywordInput.setValue('abc');
    expect(state.keyword.value).toBe('abc');

    const picker = wrapper.findComponent({ name: 'ElDatePicker' });
    picker.vm.$emit('update:modelValue', ['2026-12-01', '2026-12-29']);
    await nextTick();
    expect(state.searchModel.dtStart).toBe('2026-12-01');

    const checkbox = wrapper.findComponent({ name: 'ElCheckbox' });
    await checkbox.find('input').setValue(true);
    await nextTick();
    expect(state.searchModel.UserId_min).toBe(0);

    state.search.mockClear();
    state.resetSearch.mockClear();
    const buttons = wrapper.findAll('.parameter-search-actions button');
    await buttons[0].trigger('click');
    await flushPromises();

    expect(state.resetSearch).toHaveBeenCalledTimes(1);
    expect(state.searchModel.dtStart).toBeUndefined();
    expect(state.searchModel.dtEnd).toBeUndefined();
    expect(state.searchModel.UserId_min).toBeUndefined();
    expect(state.searchModel.UserId_max).toBeUndefined();
    expect(state.searchModel.UserID_min).toBeUndefined();
    expect(state.searchModel.UserID_max).toBeUndefined();
    expect(state.searchModel.Category).toBe('系统');
    expect(state.keyword.value).toBe('');
    expect(checkbox.props('modelValue')).toBe(false);
    expect(picker.props('modelValue')).toBeNull();
    expect(state.search).toHaveBeenCalledTimes(1);

    const rows = wrapper.findAll('.parameter-nav-item');
    expect(rows[1]?.classes()).toContain('active');
  });
});
