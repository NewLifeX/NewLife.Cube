/**
 * TenantSwitcher（顶部栏租户切换器）测试
 *
 * 对齐 ACE 皮肤右上角租户菜单，验证：
 *   1. 多租户关闭时不渲染，开启即渲染（哪怕只有一个租户）；
 *   2. 租户内始终可看到「系统后台（0）」入口，点击后按查询参数提交并回到首页；
 *   3. 当前租户不出现在可切换列表里，切换中显示反馈且不重复提交。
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

let originalLocation: Location;

/** 切换成功后跳到首页（location.href 赋值），用可写的替身捕获 */
let locationHref = '';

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
    locationHref = '';
    Object.defineProperty(window, 'location', {
      configurable: true,
      value: {
        get href() {
          return locationHref;
        },
        set href(v: string) {
          locationHref = v;
        },
      },
    });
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

  it('多租户开启但只有当前租户时也渲染，并可进入管理后台', async () => {
    const wrapper = mountSwitcher({
      ...baseInfo,
      isSystemAdmin: false,
      tenantId: 1,
      tenants: [{ id: 1, name: '租户一' }],
    });
    expect(wrapper.find('[data-cy="tenant-switcher"]').exists()).toBe(true);
    expect(wrapper.find('.tenant-label').text()).toBe('租户一');

    await wrapper.find('.tenant-trigger').trigger('click');
    const console = wrapper.find('[data-cy="tenant-switch-0"]');
    expect(console.exists()).toBe(true);
    expect(console.text()).toContain('系统后台');
  });

  it('普通用户有多个所属租户时可渲染，并可进入管理后台', async () => {
    const wrapper = mountSwitcher({ ...baseInfo, isSystemAdmin: false });
    expect(wrapper.find('[data-cy="tenant-switcher"]').exists()).toBe(true);

    await wrapper.find('.tenant-trigger').trigger('click');
    expect(wrapper.find('[data-cy="tenant-switch-0"]').exists()).toBe(true);
  });

  it('渲染当前租户名称', () => {
    const wrapper = mountSwitcher(baseInfo);
    expect(wrapper.find('.tenant-label').text()).toBe('租户一');
  });

  it('租户内选择系统后台：按查询参数提交并回到首页', async () => {
    const wrapper = mountSwitcher(baseInfo);
    await wrapper.find('.tenant-trigger').trigger('click');

    const console = wrapper.find('[data-cy="tenant-switch-0"]');
    expect(console.exists()).toBe(true);
    expect(console.text()).toContain('系统后台');

    await console.trigger('click');
    await flushPromises();

    expect(h.switchTenant).toHaveBeenCalledWith(0);
    // 目标租户可能没有当前页面的菜单，切换后统一回首页
    expect(locationHref).toBe('/');
  });

  it('切换中显示反馈，且不会重复提交', async () => {
    let resolveSwitch: (v: unknown) => void = () => {};
    h.switchTenant.mockReturnValue(new Promise((resolve) => (resolveSwitch = resolve)));

    const wrapper = mountSwitcher(baseInfo);
    await wrapper.find('.tenant-trigger').trigger('click');
    await wrapper.find('[data-cy="tenant-switch-2"]').trigger('click');

    expect(wrapper.find('.tenant-trigger').attributes('disabled')).toBeDefined();
    // 编译后的词表已含 tenant.switching 译文，此处断言文案真实渲染（不是原始键）
    const switching = wrapper.text();
    expect(switching).toContain('切换中');
    expect(switching).not.toContain('tenant.switching');

    // 进行中再点同一目标不重复提交
    await wrapper.find('[data-cy="tenant-switch-2"]').trigger('click');
    expect(h.switchTenant).toHaveBeenCalledTimes(1);

    resolveSwitch({ code: 0, data: true });
    await flushPromises();
  });

  it('当前租户不出现在可切换列表里', async () => {
    const wrapper = mountSwitcher(baseInfo);
    await wrapper.find('.tenant-trigger').trigger('click');

    expect(wrapper.find('[data-cy="tenant-switch-1"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="tenant-switch-2"]').exists()).toBe(true);
  });
});
