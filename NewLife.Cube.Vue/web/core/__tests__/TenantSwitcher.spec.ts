/**
 * TenantSwitcher（顶部栏租户切换器）测试
 *
 * 对齐 ACE 皮肤右上角租户菜单，验证：
 *   1. 多租户关闭或多租户开启但无可切换目标时不渲染，避免污染单租户界面；
 *   2. 系统管理员在租户内可看到「系统后台（0）」入口，点击后按查询参数提交并刷新；
 *   3. 当前租户不出现在可切换列表里，重复点击不发请求。
 *
 * 运行：pnpm test:unit core/__tests__/TenantSwitcher.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import TenantSwitcher from '../components/TenantSwitcher.vue';
import { useUserStore } from '../stores/user';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => ({ switchTenant: vi.fn() }));

vi.mock('../utils/loginApi', () => ({
  switchTenant: (...args: unknown[]) => h.switchTenant(...args),
  isRequestLayerError: (err: unknown) => (err as { thrown?: boolean })?.thrown === true,
}));

const reload = vi.fn();
let originalLocation: Location;

function mountSwitcher(info: Record<string, unknown> | null) {
  const pinia = createPinia();
  setActivePinia(pinia);
  if (info) useUserStore().setUserInfo(info as never);

  return mount(TenantSwitcher, { global: { plugins: [pinia, testI18n] } });
}

const baseInfo = {
  id: 1,
  name: 'alice',
  displayName: 'Alice',
  enableTenant: true,
  isSystemAdmin: true,
  tenantId: 1,
  tenants: [
    { id: 1, name: '租户一', code: 't1' },
    { id: 2, name: '租户二', code: 't2' },
  ],
};

describe('TenantSwitcher', () => {
  beforeEach(() => {
    originalLocation = window.location;
    Object.defineProperty(window, 'location', { configurable: true, value: { ...originalLocation, reload } });
    reload.mockReset();
    h.switchTenant.mockReset();
    h.switchTenant.mockResolvedValue({ code: 0, data: true });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    Object.defineProperty(window, 'location', { configurable: true, value: originalLocation });
  });

  it('多租户未开启时不渲染', () => {
    const wrapper = mountSwitcher({ ...baseInfo, enableTenant: false });
    expect(wrapper.find('[data-cy="tenant-switcher"]').exists()).toBe(false);
  });

  it('普通用户只有当前租户时无切换目标，不渲染', () => {
    const wrapper = mountSwitcher({
      ...baseInfo,
      isSystemAdmin: false,
      tenantId: 1,
      tenants: [{ id: 1, name: '租户一' }],
    });
    expect(wrapper.find('[data-cy="tenant-switcher"]').exists()).toBe(false);
  });

  it('普通用户有多个所属租户时可渲染', () => {
    const wrapper = mountSwitcher({ ...baseInfo, isSystemAdmin: false });
    expect(wrapper.find('[data-cy="tenant-switcher"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="tenant-switch-0"]').exists()).toBe(false);
  });

  it('渲染当前租户名称', () => {
    const wrapper = mountSwitcher(baseInfo);
    expect(wrapper.find('.tenant-label').text()).toBe('租户一');
  });

  it('系统管理员在租户内可选择系统后台并刷新', async () => {
    const wrapper = mountSwitcher(baseInfo);
    await wrapper.find('.tenant-trigger').trigger('click');

    const console = wrapper.find('[data-cy="tenant-switch-0"]');
    expect(console.exists()).toBe(true);
    expect(console.text()).toContain('系统后台');

    await console.trigger('click');
    await flushPromises();

    expect(h.switchTenant).toHaveBeenCalledWith(0);
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('当前租户不出现在可切换列表里', async () => {
    const wrapper = mountSwitcher(baseInfo);
    await wrapper.find('.tenant-trigger').trigger('click');

    expect(wrapper.find('[data-cy="tenant-switch-1"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="tenant-switch-2"]').exists()).toBe(true);
  });
});
