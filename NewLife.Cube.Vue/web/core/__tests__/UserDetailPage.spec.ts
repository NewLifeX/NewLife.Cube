/**
 * 用户详情页测试：详情加载、基本资料渲染、关联 Tab 切换、错误与缺少编号状态。
 */
import '../components/CubeTable/__tests__/domShims';
import { beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createPinia, setActivePinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import UserDetailPage from '../pages/UserDetailPage.vue';
import { USER_NAV_MESSAGES } from '../i18n/userNav';
import { testI18n } from './helpers/i18n';

const mocks = vi.hoisted(() => ({
  getPage: vi.fn(),
  getDetail: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  page: { getPage: mocks.getPage, getDetail: mocks.getDetail },
}));

const META = {
  detail: [
    { name: 'Name', displayName: '账号', typeName: 'String' },
    { name: 'DisplayName', displayName: '昵称', typeName: 'String' },
    { name: 'Mail', displayName: '邮箱', typeName: 'String' },
    { name: 'RoleName', displayName: '角色', typeName: 'String' },
  ],
  ui: {
    userCard: {
      relations: [
        { key: 'tokens', title: '令牌', entity: 'Admin/UserToken', query: { userId: '{id}' } },
        { key: 'logs', title: '日志', entity: 'Admin/Log', query: { userId: '{id}' } },
      ],
    },
  },
};

beforeAll(() => {
  testI18n.global.mergeLocaleMessage('zh-CN', USER_NAV_MESSAGES['zh-CN']);
  testI18n.global.mergeLocaleMessage('en-US', USER_NAV_MESSAGES['en-US']);
});

beforeEach(() => {
  mocks.getPage.mockReset();
  mocks.getDetail.mockReset();
  mocks.getPage.mockResolvedValue({ code: 0, data: META });
  mocks.getDetail.mockResolvedValue({
    code: 0,
    data: {
      id: 42,
      name: 'zhangming',
      displayName: '张明',
      mail: 'zhangming@example.com',
      roleNames: '管理员',
      roleName: '管理员',
      enable: true,
      online: true,
      logins: 12,
      lastLogin: '2026-12-19 08:30:00',
    },
  });
});

async function mountAt(path: string) {
  const pinia = createPinia();
  setActivePinia(pinia);
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/Admin/User/Detail', component: { template: '<div />' } },
      { path: '/Admin/User/Detail/:id', component: { template: '<div />' } },
      { path: '/Admin/User', component: { template: '<div />' } },
      { path: '/profile', component: { template: '<div />' } },
      { path: '/profile/security', component: { template: '<div />' } },
    ],
  });
  await router.push(path);
  await router.isReady();
  const wrapper = mount(UserDetailPage, {
    global: {
      plugins: [ElementPlus, testI18n, router, pinia],
      stubs: { CubeTable: { template: '<div data-testid="relation-table" />' } },
    },
  });
  await flushPromises();
  return { wrapper, router };
}

describe('UserDetailPage', () => {
  it('加载用户详情并展示摘要、基本资料与关联 Tab', async () => {
    const { wrapper } = await mountAt('/Admin/User/Detail?Id=42');
    expect(mocks.getPage).toHaveBeenCalledWith('/Admin/User');
    expect(mocks.getDetail).toHaveBeenCalledWith('/Admin/User', 42);
    expect(wrapper.text()).toContain('张明');
    expect(wrapper.text()).toContain('@zhangming');
    expect(wrapper.text()).toContain('管理员');
    expect(wrapper.text()).toContain('12');
    expect(wrapper.find('[data-testid="user-detail-basic"]').text()).toContain('zhangming');
    expect(wrapper.find('[data-testid="user-detail-basic"]').text()).toContain('zhangming@example.com');
    expect(wrapper.findAll('[data-user-detail-tab]').map((tab) => tab.attributes('data-user-detail-tab'))).toEqual([
      'basic',
      'tokens',
      'logs',
      'binds',
      'sessions',
      'oauth',
      'notices',
    ]);
  });

  it('点击关联 Tab 切换内容并同步到地址栏，刷新可按 tab 恢复', async () => {
    const { wrapper, router } = await mountAt('/Admin/User/Detail?Id=42&tab=logs');
    expect(wrapper.find('[data-testid="user-detail-basic"]').exists()).toBe(false);
    expect(wrapper.find('[data-testid="relation-table"]').exists()).toBe(true);
    expect(wrapper.get('[data-user-detail-tab="logs"]').attributes('aria-selected')).toBe('true');

    await wrapper.get('[data-user-detail-tab="tokens"]').trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.query.tab).toBe('tokens');
    expect(wrapper.get('[data-user-detail-tab="tokens"]').attributes('aria-selected')).toBe('true');

    await wrapper.get('[data-user-detail-tab="basic"]').trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.query.tab).toBeUndefined();
  });

  it('缺少用户编号时不发起请求并展示错误状态', async () => {
    const { wrapper } = await mountAt('/Admin/User/Detail');
    expect(mocks.getPage).not.toHaveBeenCalled();
    expect(wrapper.find('[data-testid="user-detail-error"]').exists()).toBe(true);
    expect(wrapper.text()).toContain('缺少用户编号');
  });

  it('详情 404 时展示未找到，而不是空白页', async () => {
    mocks.getDetail.mockRejectedValueOnce({ response: { status: 404 } });
    const { wrapper } = await mountAt('/Admin/User/Detail/999');
    expect(wrapper.find('[data-testid="user-detail-error"]').exists()).toBe(true);
    expect(wrapper.text()).toContain('未找到该用户');
  });
});
