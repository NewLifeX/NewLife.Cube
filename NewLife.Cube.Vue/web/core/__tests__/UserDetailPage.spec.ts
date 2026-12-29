/**
 * 用户详情页测试：详情加载、基本资料渲染、旧版 Tab 深链跳转、错误与缺少编号状态。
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
      { path: '/Admin/UserToken', component: { template: '<div />' } },
      { path: '/Admin/Log', component: { template: '<div />' } },
      { path: '/profile', component: { template: '<div />' } },
      { path: '/profile/security', component: { template: '<div />' } },
    ],
  });
  await router.push(path);
  await router.isReady();
  const wrapper = mount(UserDetailPage, {
    global: {
      plugins: [ElementPlus, testI18n, router, pinia],
    },
  });
  await flushPromises();
  return { wrapper, router };
}

describe('UserDetailPage', () => {
  it('加载用户详情并展示摘要与基本资料，不再渲染页内重复导航', async () => {
    const { wrapper } = await mountAt('/Admin/User/Detail?Id=42');
    expect(mocks.getPage).toHaveBeenCalledWith('/Admin/User');
    expect(mocks.getDetail).toHaveBeenCalledWith('/Admin/User', 42);
    expect(wrapper.text()).toContain('张明');
    expect(wrapper.text()).toContain('@zhangming');
    expect(wrapper.text()).toContain('管理员');
    expect(wrapper.text()).toContain('12');
    const basic = wrapper.get('[data-testid="user-detail-basic"]');
    expect(basic.text()).toContain('账号');
    expect(basic.text()).toContain('邮箱');
    expect(basic.text()).toContain('zhangming');
    expect(basic.text()).toContain('zhangming@example.com');
    expect(wrapper.find('[role="tablist"]').exists()).toBe(false);
    expect(wrapper.find('[data-user-detail-tab]').exists()).toBe(false);
    expect(wrapper.find('[data-testid="relation-table"]').exists()).toBe(false);
  });

  it('旧版 ?tab= 深链跳转到顶部导航对应页面，不在详情页内嵌加载关联表', async () => {
    const { router } = await mountAt('/Admin/User/Detail?Id=42&tab=logs');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/Admin/Log');
    expect(router.currentRoute.value.query.userId).toBe('42');
    expect(mocks.getDetail).not.toHaveBeenCalled();
  });

  it('?tab=basic 仍停留在详情页并加载基本资料', async () => {
    const { wrapper, router } = await mountAt('/Admin/User/Detail?Id=42&tab=basic');
    expect(router.currentRoute.value.path).toBe('/Admin/User/Detail');
    expect(mocks.getDetail).toHaveBeenCalledWith('/Admin/User', 42);
    expect(wrapper.find('[data-testid="user-detail-basic"]').exists()).toBe(true);
  });

  it('没有可展示的资料字段时显示基本资料空态', async () => {
    mocks.getPage.mockResolvedValueOnce({
      code: 0,
      data: {
        detail: [{ name: 'Avatar', displayName: '头像', typeName: 'String' }],
      },
    });
    mocks.getDetail.mockResolvedValueOnce({
      code: 0,
      data: { id: 42, name: 'zhangming', displayName: '张明' },
    });
    const { wrapper } = await mountAt('/Admin/User/Detail?Id=42');
    expect(wrapper.get('[data-testid="user-detail-basic"]').text()).toContain('暂无基本资料');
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
