/**
 * 个人中心导出本人数据。
 */
import '../components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createPinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import PageProfile from '../pages/PageProfile.vue';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => ({
  get: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  default: { get: h.get },
}));

describe('PageProfile 导出个人数据', () => {
  beforeEach(() => {
    h.get.mockReset();
    h.get.mockImplementation(async (url: string) => {
      if (String(url).includes('ExportData')) return new Blob(['{"id":1}'], { type: 'application/json' });
      return { code: 0, data: { id: 1, name: 'me', displayName: '我' } };
    });
  });

  it('点击导出时只请求当前用户的导出接口', async () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [{ path: '/profile', component: { template: '<div />' } }],
    });
    const wrapper = mount(PageProfile, {
      global: { plugins: [ElementPlus, testI18n, router, createPinia()] },
    });
    await flushPromises();
    await wrapper.get('[data-role="export-personal"]').trigger('click');
    await flushPromises();

    const exportCall = h.get.mock.calls.find((call) => String(call[0]).includes('ExportData'));
    expect(exportCall?.[0]).toBe('/Admin/User/ExportData');
    expect(exportCall?.[1]).toMatchObject({ responseType: 'blob' });
  });
});
