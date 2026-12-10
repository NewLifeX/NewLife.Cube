/**
 * UserProfile（顶部用户菜单）租户切换测试
 *
 * 验证导航栏租户切换入口与 /Auth/SwitchTenant 的实际契约：
 *   1. 非零租户编号、0（管理后台）都按查询参数下发，且不发送 JSON 请求体；
 *   2. 清空站点配置注入的旧 X-Tenant/X-Tenant-Id 头，避免旧租户覆盖目标；
 *   3. 成功后刷新页面；请求层未提示的异常才显示兜底文案，服务端消息不重复弹窗。
 *
 * 运行：pnpm test:unit core/__tests__/UserProfile.tenants.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus, { ElMessage } from 'element-plus';
import { createPinia, setActivePinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import UserProfile from '../components/UserProfile.vue';
import { useUserStore } from '../stores/user';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => ({
  post: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  default: { post: h.post },
  user: {},
  site: {},
}));

const reload = vi.fn();
let originalLocation: Location;

function mountProfile(tenantId = 1) {
  const pinia = createPinia();
  setActivePinia(pinia);
  const userStore = useUserStore();
  userStore.setUserInfo({
    id: 1,
    name: 'alice',
    displayName: 'Alice',
    enableTenant: true,
    tenantId,
    isSystemAdmin: true,
    tenants: [
      { id: 1, name: '租户一', code: 't1' },
      { id: 2, name: '租户二', code: 't2' },
    ],
  } as never);

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/profile', component: { template: '<div />' } },
      { path: '/profile/tenants', component: { template: '<div />' } },
    ],
  });

  return mount(UserProfile, {
    global: { plugins: [ElementPlus, testI18n, router, pinia] },
  });
}

async function clickTenant(wrapper: ReturnType<typeof mountProfile>, tenantId: number) {
  await wrapper.find('.profile-trigger').trigger('click');
  await flushPromises();
  const option = wrapper.find(`[data-cy="tenant-${tenantId}"]`);
  expect(option.exists()).toBe(true);
  await option.trigger('click');
  await flushPromises();
}

const expectedConfig = (tenantId: number) => ({
  params: { tenantId },
  headers: { 'X-Tenant': '', 'X-Tenant-Id': '' },
});

describe('UserProfile 租户切换', () => {
  beforeEach(() => {
    originalLocation = window.location;
    Object.defineProperty(window, 'location', {
      configurable: true,
      value: { ...originalLocation, reload },
    });
    reload.mockReset();
    h.post.mockReset();
    h.post.mockResolvedValue({ code: 0, data: true });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    Object.defineProperty(window, 'location', { configurable: true, value: originalLocation });
  });

  it('切换非当前租户按查询参数下发并刷新页面', async () => {
    const wrapper = mountProfile();
    await clickTenant(wrapper, 2);

    expect(h.post).toHaveBeenCalledWith('/Auth/SwitchTenant', undefined, expectedConfig(2));
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('系统管理员返回管理后台时 tenantId=0 原样下发', async () => {
    const wrapper = mountProfile(2);
    await clickTenant(wrapper, 0);

    expect(h.post).toHaveBeenCalledWith('/Auth/SwitchTenant', undefined, expectedConfig(0));
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('请求层未提示的异常显示兜底错误文案', async () => {
    const errorSpy = vi.spyOn(ElMessage, 'error');
    h.post.mockRejectedValueOnce(new Error('unexpected'));

    const wrapper = mountProfile();
    await clickTenant(wrapper, 2);

    expect(errorSpy).toHaveBeenCalledWith('切换租户失败');
    expect(reload).not.toHaveBeenCalled();
  });

  it('服务端业务错误已由请求层提示时不重复弹窗', async () => {
    const errorSpy = vi.spyOn(ElMessage, 'error');
    h.post.mockRejectedValueOnce({ response: { message: '只能进入系统管理员所属租户' } });

    const wrapper = mountProfile();
    await clickTenant(wrapper, 2);

    expect(errorSpy).not.toHaveBeenCalled();
    expect(reload).not.toHaveBeenCalled();
  });

  it('关闭多租户时后端不下发 enableTenant，下拉里也没有「我的租户」入口', async () => {
    const pinia = createPinia();
    setActivePinia(pinia);
    const userStore = useUserStore();
    // setUserInfo 是合并写入，必须先清掉前序用例遗留的 enableTenant，否则测不到「字段缺失」
    // userInfo 是普通字段，直接置空确保「字段缺失」这一真实场景成立
    userStore.userInfo = {} as never;
    // 关闭多租户时 /Auth/Info 不会带 enableTenant 字段（不是 false，是完全缺失）；
    // 入口必须与租户切换器同一严格判定，否则点进去是一张空列表
    userStore.setUserInfo({
      id: 1,
      name: 'alice',
      displayName: 'Alice',
      tenantId: 0,
      isSystemAdmin: true,
      tenants: [],
    } as never);

    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/profile', component: { template: '<div />' } },
        { path: '/profile/tenants', component: { template: '<div />' } },
      ],
    });
    const wrapper = mount(UserProfile, {
      global: { plugins: [ElementPlus, testI18n, router, pinia] },
    });

    await wrapper.find('.profile-trigger').trigger('click');
    await flushPromises();

    // 按钮是 <button> 不带 href，按可见文案判定（i18n 测试词表里 tenant.myTenants 对应中文）
    const labels = wrapper.findAll('button.dropdown-item').map((b) => (b.text() || '').trim());
    // 下拉里的项：关闭多租户时只剩个人资料/设置/退出，不应出现「我的租户」
    expect(labels.join('|')).not.toContain('我的租户');
  });
});
