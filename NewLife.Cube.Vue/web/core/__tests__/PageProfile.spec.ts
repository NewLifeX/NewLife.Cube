/**
 * PageProfile（个人中心）新版布局组件测试
 *
 * 覆盖资料网格、真实登录信息时间线、账号摘要与本机偏好入口（外观抽屉/语言切换）。
 * 运行：pnpm --filter ./NewLife.Cube.Vue/web run test:unit core/__tests__/PageProfile.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { defineComponent } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createPinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import PageProfile from '../pages/PageProfile.vue';
import { useVueShell } from '../layouts/VueLayout/composables/useVueShell';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => ({
  get: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  default: { get: h.get },
}));

const info = {
  id: 7,
  name: 'dev',
  displayName: '开发用户',
  roleNames: '管理员, 开发者',
  online: true,
  enable: true,
  mail: 'dev@example.com',
  mailVerified: true,
  mobile: '13800000000',
  mobileVerified: false,
  logins: 12,
  lastLogin: '2026-12-18T09:00:00',
  lastLoginIP: '203.0.113.9',
  registerTime: '2026-01-01T00:00:00',
  registerIP: '198.51.100.1',
  enableTenant: true,
  tenantId: 1,
  tenantName: '测试租户',
  tenants: [
    { id: 1, name: '测试租户', code: 't1' },
    { id: 2, name: '别家租户', code: 't2' },
  ],
};

/** 在组件 setup 内读取/重置共享外观状态，避免在组件外调用生命周期钩子 */
function readAppearanceOpen(): boolean {
  let open = false;
  const probe = mount(
    defineComponent({
      setup() {
        open = useVueShell().appearanceOpen.value;
        return () => null;
      },
    }),
  );
  probe.unmount();
  return open;
}

function resetAppearanceOpen(): void {
  const probe = mount(
    defineComponent({
      setup() {
        useVueShell().appearanceOpen.value = false;
        return () => null;
      },
    }),
  );
  probe.unmount();
}

function mountPage() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/profile', component: { template: '<div />' } },
      { path: '/profile/security', component: { template: '<div />' } },
      { path: '/profile/tenants', component: { template: '<div />' } },
    ],
  });
  return mount(PageProfile, {
    global: { plugins: [ElementPlus, testI18n, router, createPinia()] },
  });
}

describe('PageProfile', () => {
  beforeEach(() => {
    resetAppearanceOpen();
    h.get.mockReset();
    h.get.mockResolvedValue({ code: 0, data: info });
  });

  it('渲染资料网格、真实登录信息、租户摘要与账号摘要', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const text = wrapper.text();
    expect(text).toContain('开发用户');
    expect(text).toContain('显示名');
    expect(text).toContain('邮箱');
    expect(text).toContain('dev@example.com');
    expect(text).toContain('未验证');
    expect(text).toContain('管理员');
    expect(text).toContain('开发者');
    expect(text).toContain('登录信息');
    expect(text).toContain('上次登录 IP');
    expect(text).toContain('203.0.113.9');
    expect(text).toContain('注册 IP');
    expect(text).toContain('198.51.100.1');
    expect(text).toContain('我的租户');
    expect(text).toContain('别家租户');
    expect(text).toContain('查看全部');
    expect(wrapper.find('.language-switch').exists()).toBe(true);
  });

  it('点击界面主题入口会打开新壳层的外观抽屉状态', async () => {
    const wrapper = mountPage();
    await flushPromises();

    await wrapper.get('[data-role="open-appearance"]').trigger('click');
    expect(readAppearanceOpen()).toBe(true);
  });
});
