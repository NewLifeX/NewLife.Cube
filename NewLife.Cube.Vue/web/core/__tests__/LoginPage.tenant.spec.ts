/**
 * 登录页租户上下文提示
 *
 * 多租户下登录页以前完全不提示"正在登录哪个租户"，
 * 用户登进去才发现进错租户。现口径：
 * - loginShowTenant=true 时在品牌区显示租户名；
 * - loginTenantSwitch=true 时额外提供租户下拉，切换后重新拉取 /Auth/LoginConfig?tenant={code}。
 */
import { flushPromises, mount } from '@vue/test-utils';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import LoginPage from '../pages/LoginPage.vue';
import i18n from '../i18n';

const h = vi.hoisted(() => ({
  /** 模拟 /Auth/LoginConfig 返回的数据 */
  loginConfig: null as Record<string, unknown> | null,
  /** 记录 fetchLoginConfig 的调用参数 */
  calls: [] as Array<string | undefined>,
}));

vi.mock('../configure', () => ({
  getConfig: () => ({ base: { logo: '/logo.png' }, auth: {} }),
}));

vi.mock('../stores/site', () => ({
  useSiteStore: () => ({
    config: null,
    load: vi.fn(async () => null),
  }),
}));

vi.mock('../utils/loginApi', () => ({
  fetchLoginConfig: vi.fn(async (tenant?: string) => {
    h.calls.push(tenant);
    return { code: 0, data: h.loginConfig };
  }),
  loginByPassword: vi.fn(),
  registerByForm: vi.fn(),
  sendCode: vi.fn(),
  sendActivateCode: vi.fn(),
}));

vi.mock('vue-router', () => ({
  useRoute: () => ({ query: {} }),
  useRouter: () => ({ push: vi.fn(), replace: vi.fn() }),
}));

async function mountPage() {
  const wrapper = mount(LoginPage, { global: { plugins: [i18n] } });
  await flushPromises();
  return wrapper;
}

describe('LoginPage 租户上下文', () => {
  beforeEach(() => {
    h.calls = [];
    h.loginConfig = null;
    window.matchMedia = vi.fn().mockImplementation((query: string) => ({
      matches: true,
      media: query,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
    })) as unknown as typeof window.matchMedia;
  });

  it('开关关闭时不渲染租户提示', async () => {
    h.loginConfig = { loginShowTenant: false, tenantName: '默认租户', login: { password: true } };
    const wrapper = await mountPage();

    expect(wrapper.find('[data-cy="login-tenant-context"]').exists()).toBe(false);
  });

  it('开启显示后渲染当前租户名', async () => {
    h.loginConfig = { loginShowTenant: true, tenantName: '默认租户', login: { password: true } };
    const wrapper = await mountPage();

    const banner = wrapper.find('[data-cy="login-tenant-context"]');
    expect(banner.exists()).toBe(true);
    expect(banner.text()).toContain('默认租户');
  });

  it('未开启切换开关时不渲染租户下拉', async () => {
    h.loginConfig = {
      loginShowTenant: true,
      loginTenantSwitch: false,
      tenantName: '默认租户',
      tenants: [{ id: 1, code: 'Default', name: '默认租户' }],
      login: { password: true },
    };
    const wrapper = await mountPage();

    expect(wrapper.find('[data-cy="login-tenant-switch"]').exists()).toBe(false);
  });

  it('开启切换且有多租户时渲染下拉，并按租户编码重新拉取登录配置', async () => {
    h.loginConfig = {
      loginShowTenant: true,
      loginTenantSwitch: true,
      code: 'Default',
      tenantName: '默认租户',
      tenants: [
        { id: 1, code: 'Default', name: '默认租户' },
        { id: 2, code: 'acme', name: 'Acme 公司' },
      ],
      login: { password: true },
    };
    const wrapper = await mountPage();

    expect(wrapper.find('[data-cy="login-tenant-switch"]').exists()).toBe(true);
    // 首屏按空租户标识拉取（服务端按当前上下文解析）
    expect(h.calls).toEqual([undefined]);

    // 模拟用户在下拉中选择 Acme（模板绑定 update:model-value）
    const vm = wrapper.vm as unknown as { handleTenantSwitch: (id: number) => Promise<void> };
    h.loginConfig = {
      loginShowTenant: true,
      loginTenantSwitch: true,
      code: 'acme',
      tenantName: 'Acme 公司',
      tenants: [
        { id: 1, code: 'Default', name: '默认租户' },
        { id: 2, code: 'acme', name: 'Acme 公司' },
      ],
      login: { password: true },
    };
    await vm.handleTenantSwitch(2);
    await flushPromises();

    expect(h.calls).toEqual([undefined, 'acme']);
    expect(wrapper.find('[data-cy="login-tenant-context"]').text()).toContain('Acme 公司');
  });
});
