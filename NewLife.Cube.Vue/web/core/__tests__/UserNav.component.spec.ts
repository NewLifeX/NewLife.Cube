/**
 * UserNav 组件测试：本人账户导航、管理员目标用户导航、权限隐藏与目标摘要回退。
 */
import '../components/CubeTable/__tests__/domShims';
import { beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createPinia, setActivePinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import UserNav from '../components/UserNav.vue';
import { useUserStore } from '../stores/user';
import { USER_NAV_MESSAGES } from '../i18n/userNav';
import { testI18n } from './helpers/i18n';

const mocks = vi.hoisted(() => ({
  getDetail: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  page: { getDetail: mocks.getDetail },
}));

const View = { template: '<div />' };

beforeAll(() => {
  testI18n.global.mergeLocaleMessage('zh-CN', USER_NAV_MESSAGES['zh-CN']);
  testI18n.global.mergeLocaleMessage('en-US', USER_NAV_MESSAGES['en-US']);
});

beforeEach(() => {
  mocks.getDetail.mockReset();
  mocks.getDetail.mockResolvedValue({
    code: 0,
    data: { id: 42, name: 'zhangming', displayName: '张明', roleNames: '系统管理员' },
  });
});

async function mountAt(path: string, user: Record<string, unknown> = {}) {
  const pinia = createPinia();
  setActivePinia(pinia);
  const store = useUserStore();
  store.setUserInfo({
    id: 1,
    name: 'admin',
    displayName: '管理员',
    enableTenant: false,
    isSystemAdmin: false,
    ...user,
  });
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/:pathMatch(.*)*', component: View },
    ],
  });
  await router.push(path);
  await router.isReady();
  const wrapper = mount(UserNav, {
    global: { plugins: [ElementPlus, testI18n, router, pinia] },
  });
  await flushPromises();
  return { wrapper, router, store };
}

describe('UserNav', () => {
  it('本人资料页显示账户导航并标记当前项，点击可切换到安全中心', async () => {
    const { wrapper, router } = await mountAt('/profile', { enableTenant: true });
    const nav = wrapper.get('[data-testid="user-nav"]');
    expect(nav.attributes('data-user-nav-kind')).toBe('account');
    expect(wrapper.findAll('.user-nav-item').map((item) => item.text())).toEqual([
      '资料概览',
      '账号安全',
      '我的租户',
    ]);
    const active = wrapper.get('.user-nav-item.is-active');
    expect(active.attributes('data-user-nav-key')).toBe('profile');
    expect(active.attributes('aria-current')).toBe('page');

    await wrapper.get('[data-user-nav-key="security"]').trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/profile/security');
    expect(wrapper.get('.user-nav-item.is-active').attributes('data-user-nav-key')).toBe('security');
  });

  it('关闭多租户时隐藏“我的租户”', async () => {
    const { wrapper } = await mountAt('/profile', { enableTenant: false });
    expect(wrapper.findAll('.user-nav-item').map((item) => item.attributes('data-user-nav-key'))).toEqual([
      'profile',
      'security',
    ]);
  });

  it('系统管理员在令牌页看到完整目标导航、目标摘要与激活态', async () => {
    const { wrapper } = await mountAt('/Admin/UserToken?userId=42', { isSystemAdmin: true });
    const nav = wrapper.get('[data-testid="user-nav"]');
    expect(nav.attributes('data-user-nav-kind')).toBe('user');
    expect(nav.attributes('data-target-id')).toBe('42');
    expect(wrapper.get('[data-testid="user-nav-target-name"]').text()).toBe('张明');
    expect(wrapper.text()).toContain('@zhangming · 系统管理员');
    expect(wrapper.findAll('.user-nav-item').map((item) => item.attributes('data-user-nav-key'))).toEqual([
      'basic',
      'binds',
      'tokens',
      'sessions',
      'oauth',
      'logs',
      'notices',
    ]);
    expect(wrapper.get('.user-nav-item.is-active').attributes('data-user-nav-key')).toBe('tokens');
    expect(wrapper.get('[data-user-nav-key="basic"]').attributes('href')).toBe('/Admin/User/Detail?Id=42');
    expect(wrapper.get('[data-user-nav-key="notices"]').attributes('href')).toBe(
      '/Admin/NotificationRecord?channel=InApp&userId=42',
    );
    expect(wrapper.get('[data-user-nav-key="sessions"]').attributes('href')).toBe(
      '/Admin/UserOnline?userId=42',
    );
    expect(mocks.getDetail).toHaveBeenCalledWith('/Admin/User', 42);
  });

  it('目标用户摘要请求失败时回退为用户编号而不阻断导航', async () => {
    mocks.getDetail.mockRejectedValueOnce(new Error('network'));
    const { wrapper } = await mountAt('/Admin/Log?userId=42', { isSystemAdmin: true });
    expect(wrapper.get('[data-testid="user-nav-target-name"]').text()).toBe('用户 #42');
    expect(wrapper.findAll('.user-nav-item')).toHaveLength(7);
    expect(wrapper.get('.user-nav-item.is-active').attributes('data-user-nav-key')).toBe('logs');
  });

  it('非系统管理员通过 userId 指向他人时不渲染目标导航，也不请求他人资料', async () => {
    const { wrapper } = await mountAt('/Admin/UserToken?userId=42', { isSystemAdmin: false });
    expect(wrapper.find('[data-testid="user-nav"]').exists()).toBe(false);
    expect(mocks.getDetail).not.toHaveBeenCalled();
  });

  it('普通页面不显示用户导航', async () => {
    const { wrapper } = await mountAt('/Admin/User', { isSystemAdmin: true });
    expect(wrapper.find('[data-testid="user-nav"]').exists()).toBe(false);
  });
});
