/**
 * PageProfile（个人中心）租户摘要测试
 *
 * 验证多租户开启时基本信息页展示「我的租户」摘要与查看全部入口。
 *
 * 运行：pnpm test:unit core/__tests__/PageProfile.tenants.spec.ts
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

const info = {
  id: 1,
  name: 'tenant01',
  displayName: '测试用户',
  roles: [],
  roleNames: '普通用户',
  enableTenant: true,
  tenantId: 1,
  tenantName: '测试租户',
  tenants: [
    { id: 1, code: 't1', name: '测试租户' },
    { id: 2, code: 't2', name: '别家租户' },
  ],
};

describe('PageProfile 我的租户摘要', () => {
  beforeEach(() => {
    h.get.mockReset();
    h.get.mockResolvedValue({ code: 0, data: info });
  });

  it('渲染当前租户与所属租户标签', async () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/profile', component: { template: '<div />' } },
        { path: '/profile/tenants', component: { template: '<div />' } },
      ],
    });
    const wrapper = mount(PageProfile, {
      global: { plugins: [ElementPlus, testI18n, router, createPinia()] },
    });
    await flushPromises();

    const text = wrapper.text();
    expect(text).toContain('我的租户');
    expect(text).toContain('测试租户');
    expect(text).toContain('别家租户');
    expect(text).toContain('查看全部');
  });
});
