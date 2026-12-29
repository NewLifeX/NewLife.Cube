import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { nextTick } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';

const h = vi.hoisted(() => ({ getList: vi.fn() }));

vi.mock('@newlifex/cube-vue/core/composables/useCubeApi', () => ({
  usePageApi: () => ({ getList: h.getList }),
}));
vi.mock('@newlifex/cube-vue/core/components/CubeListPager.vue', () => ({
  default: { name: 'CubeListPager', template: '<div />' },
}));
vi.mock('./config.vue', () => ({
  default: { name: 'LovConfig', template: '<div />' },
}));

import LovPage from './index.vue';

function mountPage() {
  return mount(LovPage, {
    global: {
      plugins: [ElementPlus, testI18n],
    },
  });
}

function findSearchButton(wrapper: ReturnType<typeof mountPage>) {
  return wrapper.findAll('.search-bar button').find((button) => button.text() === '搜索');
}

describe('LovPage 搜索日期区间', () => {
  beforeEach(() => {
    h.getList.mockReset();
    h.getList.mockResolvedValue({ code: 0, data: [], page: { totalCount: 0 } });
  });

  it('日期区间作为 dtStart/dtEnd 提交，结束日补到 23:59:59，关键字与类型仍生效', async () => {
    const wrapper = mountPage();
    await flushPromises();
    expect(h.getList).toHaveBeenLastCalledWith({ pageIndex: 1, pageSize: 10 });

    const picker = wrapper.findComponent({ name: 'ElDatePicker' });
    expect(picker.exists()).toBe(true);
    expect(picker.props('type')).toBe('daterange');
    expect(picker.props('valueFormat')).toBe('YYYY-MM-DD');
    expect(picker.props('modelValue')).toBeNull();

    const keywordInput = wrapper.find('input[placeholder="编码/名称搜索"]');
    await keywordInput.setValue('Enum');
    const typeSelect = wrapper.find('.search-bar').findComponent({ name: 'ElSelect' });
    typeSelect.vm.$emit('update:modelValue', 'ENUM');
    picker.vm.$emit('update:modelValue', ['2026-12-01', '2026-12-29']);
    await nextTick();
    expect(picker.props('modelValue')).toEqual(['2026-12-01', '2026-12-29']);

    const searchButton = findSearchButton(wrapper);
    expect(searchButton).toBeDefined();
    await searchButton!.trigger('click');
    await flushPromises();

    expect(h.getList).toHaveBeenLastCalledWith({
      pageIndex: 1,
      pageSize: 10,
      Q: 'Enum',
      type: 'ENUM',
      dtStart: '2026-12-01',
      dtEnd: '2026-12-29 23:59:59',
    });
  });

  it('重置清空日期、关键字与类型后重新查询', async () => {
    const wrapper = mountPage();
    await flushPromises();
    const picker = wrapper.findComponent({ name: 'ElDatePicker' });
    const keywordInput = wrapper.find('input[placeholder="编码/名称搜索"]');
    const typeSelect = wrapper.find('.search-bar').findComponent({ name: 'ElSelect' });

    await keywordInput.setValue('List');
    typeSelect.vm.$emit('update:modelValue', 'LIST');
    picker.vm.$emit('update:modelValue', ['2026-12-01', '2026-12-29']);
    await nextTick();
    const searchButton = findSearchButton(wrapper);
    await searchButton!.trigger('click');
    await flushPromises();
    expect(h.getList).toHaveBeenLastCalledWith(
      expect.objectContaining({ dtStart: '2026-12-01', dtEnd: '2026-12-29 23:59:59' }),
    );

    const resetButton = wrapper
      .findAll('.search-bar button')
      .find((button) => button.text() === '重置');
    expect(resetButton).toBeDefined();
    await resetButton!.trigger('click');
    await flushPromises();

    expect(h.getList).toHaveBeenLastCalledWith({ pageIndex: 1, pageSize: 10 });
    expect(picker.props('modelValue')).toBeNull();
    expect((keywordInput.element as HTMLInputElement).value).toBe('');
    expect(typeSelect.props('modelValue')).toBe('');
  });
});
