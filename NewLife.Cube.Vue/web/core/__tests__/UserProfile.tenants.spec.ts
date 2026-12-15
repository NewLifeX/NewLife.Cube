/**
 * UserProfile（顶部用户菜单）测试
 *
 * 租户切换统一由右上角 TenantSwitcher 提供，用户下拉里只保留「我的租户」入口：
 *   1. 开启多租户时下拉出现「我的租户」，点击进入 /profile/tenants；
 *   2. 关闭多租户（/Auth/Info 不下发 enableTenant 字段）时整项隐藏；
 *   3. 下拉不再重复渲染租户切换列表，避免与顶部切换器两套入口。
 *
 * 运行：pnpm test:unit core/__tests__/UserProfile.tenants.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createPinia, setActivePinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import UserProfile from '../components/UserProfile.vue';
import { useUserStore } from '../stores/user';
import { testI18n } from './helpers/i18n';

vi.mock('../utils/request', () => ({
  default: { get: vi.fn(), post: vi.fn() },
  user: {},
  site: {},
}));

const originalLocation: Location = window.location;

const mountProfile = (info: Record<string, unknown> | null) => {
  const pinia = createPinia();
  setActivePinia(pinia);
  // setUserInfo 是合并写入，先清空，确保「/Auth/Info 未下发 enableTenant 字段」这一真实场景成立
  useUserStore().userInfo = {} as never;
  if (info) useUserStore().setUserInfo(info as never);

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/profile', component: { template: '<div />' } },
      { path: '/profile/tenants', component: { template: '<div />' } },
    ],
  });
  router.push('/profile').catch(() => {});

  return {
    wrapper: mount(UserProfile, {
      global: { plugins: [ElementPlus, testI18n, router, pinia] },
    }),
    router,
  };
}

const tenantUser = {
  id: 1,
  name: 'alice',
  displayName: 'Alice',
  enableTenant: true,
  tenantId: 1,
  tenants: [
    { id: 1, name: '租户一', code: 't1' },
    { id: 2, name: '租户二', code: 't2' },
  ],
};

describe('UserProfile 租户入口', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    Object.defineProperty(window, 'location', { configurable: true, value: originalLocation });
  });

  it('开启多租户时下拉出现「我的租户」并可进入租户页', async () => {
    const { wrapper, router } = mountProfile(tenantUser);

    await wrapper.find('.profile-trigger').trigger('click');
    await flushPromises();

    const entry = wrapper.findAll('button.dropdown-item').find((b) => b.text().includes('我的租户'));
    expect(entry).toBeTruthy();

    await entry!.trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/profile/tenants');
  });

  it('下拉不再重复租户切换列表', async () => {
    const { wrapper } = mountProfile(tenantUser);

    await wrapper.find('.profile-trigger').trigger('click');
    await flushPromises();

    expect(wrapper.find('[data-cy="tenant-switch"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="tenant-0"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="tenant-2"]').exists()).toBe(false);
  });

  it('关闭多租户（字段缺失）时没有「我的租户」入口', async () => {
    const { wrapper } = mountProfile({
      id: 1,
      name: 'alice',
      displayName: 'Alice',
      tenantId: 0,
      tenants: [],
    });
    await wrapper.find('.profile-trigger').trigger('click');
    await flushPromises();

    const labels = wrapper.findAll('button.dropdown-item').map((b) => (b.text() || '').trim());
    expect(labels.join('|')).not.toContain('我的租户');
  });
});
