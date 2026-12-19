/**
 * PageUnauthorized（未授权页）组件测试
 *
 * 验证：
 *   1. 渲染本地资源 —— 无任何带 src 的在线图片（防 CDN 图标回归），本地图标徽章 + 401 状态码；
 *   2. 标题 / 描述 / 按钮文案走 i18n（zh-CN 词表）；
 *   3. 点击按钮跳转配置的登录页 —— 默认 /login，自定义 reLoginParams.loginPageUrl 跟随配置。
 *
 * 运行：pnpm test:unit core/__tests__/PageUnauthorized.spec.ts
 */
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter, type Router } from 'vue-router';
import PageUnauthorized from '../pages/PageUnauthorized.vue';
import { testI18n } from './helpers/i18n';
import { statusMessages } from '../pages/statusPage.messages';

testI18n.global.mergeLocaleMessage('zh-CN', statusMessages['zh-CN']);

// configure 桩：可变 reLoginParams 驱动「默认登录页 / 自定义登录页」两分支
const h = vi.hoisted(() => ({
  config: {
    auth: {
      reLoginParams: { loginPageUrl: '/login' } as { loginPageUrl?: string } | undefined,
    },
  },
  /** 登录用户信息，驱动租户提示与切换入口 */
  userInfo: undefined as Record<string, unknown> | undefined,
}));

vi.mock('../configure', () => ({ getConfig: () => h.config }));

// 用户 store 桩：未授权页只读取当前用户信息，不触发任何请求
vi.mock('../stores/user', () => ({
  useUserStore: () => ({ userInfo: h.userInfo }),
}));

async function mountPage(
  query = '?redirect=%2Fwork-orders%2FWO1',
): Promise<{ wrapper: ReturnType<typeof mount>; router: Router }> {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', name: 'home', component: { template: '<div class="home-page" />' } },
      { path: '/unauthorized', name: 'unauthorized', component: PageUnauthorized },
      { path: '/login', name: 'login', component: { template: '<div class="login-page" />' } },
      { path: '/profile/tenants', name: 'tenants', component: { template: '<div class="tenants-page" />' } },
    ],
  });
  await router.push(`/unauthorized${query}`);
  await router.isReady();
  const wrapper = mount(PageUnauthorized, { global: { plugins: [ElementPlus, testI18n, router] } });
  await flushPromises();
  return { wrapper, router };
}

describe('PageUnauthorized — 未授权页', () => {
  beforeEach(() => {
    h.config.auth.reLoginParams = { loginPageUrl: '/login' };
  });

  it('应该只渲染本地资源与本地图标 当页面挂载', async () => {
    const { wrapper } = await mountPage();

    // 回归守卫：原实现引用 jsdelivr 在线 404.png（内网/离线裂图），页面不得再含任何带 src 的资源
    expect(wrapper.find('img').exists()).toBe(false);
    expect(wrapper.findAll('[src]')).toHaveLength(0);

    // 本地图标徽章 + 401 状态码 + 登录按钮齐备
    expect(wrapper.find('[data-cy="page-unauthorized"]').exists()).toBe(true);
    expect(wrapper.find('.status-badge svg').exists()).toBe(true);
    expect(wrapper.find('.status-code').text()).toBe('401');
    expect(wrapper.find('[data-cy="unauthorized-login"]').exists()).toBe(true);

    wrapper.unmount();
  });

  it('应该用 i18n 词表渲染标题、描述与按钮文案 当使用 zh-CN', async () => {
    const { wrapper } = await mountPage();

    expect(wrapper.find('.title').text()).toBe('登录已失效');
    expect(wrapper.find('.desc').text()).toBe('抱歉，您未登录或身份认证已失效，请点击下方按钮重新登录！');
    expect(wrapper.find('[data-cy="unauthorized-login"]').text()).toContain('立即跳转');

    wrapper.unmount();
  });

  it('应该跳转默认登录页 /login 当点击重新登录按钮', async () => {
    const { wrapper, router } = await mountPage();

    await wrapper.find('[data-cy="unauthorized-login"]').trigger('click');
    await flushPromises();

    expect(router.currentRoute.value.path).toBe('/login');
    expect(router.currentRoute.value.query.redirect).toBe('/work-orders/WO1');

    wrapper.unmount();
  });

  it('应该跟随自定义 loginPageUrl 当配置了 reLoginParams', async () => {
    h.config.auth.reLoginParams = { loginPageUrl: '/sso-login' };
    const { wrapper, router } = await mountPage();

    await wrapper.find('[data-cy="unauthorized-login"]').trigger('click');
    await flushPromises();

    expect(router.currentRoute.value.path).toBe('/sso-login');

    wrapper.unmount();
  });

  it('应该显示当前租户并在点击后跳转租户页 当处于租户上下文', async () => {
    h.userInfo = {
      id: 2,
      tenantId: 1,
      tenantName: '默认租户',
      enableTenant: true,
      tenants: [{ id: 1, code: 'Default', name: '默认租户' }],
    };
    const { wrapper, router } = await mountPage();

    const hint = wrapper.find('[data-cy="unauthorized-tenant"]');
    expect(hint.exists()).toBe(true);
    expect(hint.text()).toContain('默认租户');

    await wrapper.find('[data-cy="unauthorized-switch-tenant"]').trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/profile/tenants');

    wrapper.unmount();
  });

  it('TenantDeniedTip 关闭时不显示租户提示 但仍提供切换入口', async () => {
    h.userInfo = {
      id: 2,
      tenantId: 1,
      tenantName: '默认租户',
      enableTenant: true,
      // 管理员关掉了「租户内无权限提示租户名」开关（与 MVC 授权层同一开关）
      tenantDeniedTip: false,
      tenants: [{ id: 1, code: 'Default', name: '默认租户' }],
    };
    const { wrapper } = await mountPage();

    expect(wrapper.find('[data-cy="unauthorized-tenant"]').exists()).toBe(false);
    // 切换入口不依赖该提示开关：用户仍需要一个出口换到有权限的租户
    expect(wrapper.find('[data-cy="unauthorized-switch-tenant"]').exists()).toBe(true);

    wrapper.unmount();
  });

  it('应该不显示租户提示 当未登录或不在租户上下文', async () => {
    h.userInfo = { id: 1, tenantId: 0, enableTenant: true, tenants: [] };
    const { wrapper } = await mountPage();

    expect(wrapper.find('[data-cy="unauthorized-tenant"]').exists()).toBe(false);
    // 开启多租户时即使当前在管理后台也提供「我的租户」入口（可切回自己的租户）
    expect(wrapper.find('[data-cy="unauthorized-switch-tenant"]').exists()).toBe(true);

    wrapper.unmount();
  });

  it('关闭多租户时不显示切换入口', async () => {
    h.userInfo = { id: 1, tenantId: 0, enableTenant: false, tenants: [] };
    const { wrapper } = await mountPage();

    expect(wrapper.find('[data-cy="unauthorized-switch-tenant"]').exists()).toBe(false);

    wrapper.unmount();
  });

  it('403 模式应展示无权限文案、所需权限与返回工作台出口', async () => {
    const { wrapper, router } = await mountPage('?status=403&permission=AuditLog%3AView');

    expect(wrapper.find('.status-code').text()).toBe('403');
    expect(wrapper.find('.title').text()).toBe('你没有访问这个页面的权限');
    expect(wrapper.find('.desc').text()).toContain('当前账号缺少访问该页面的权限');
    expect(wrapper.find('[data-cy="forbidden-permission"]').text()).toContain('AuditLog:View');
    expect(wrapper.find('[data-cy="unauthorized-login"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="forbidden-home"]').text()).toBe('返回工作台');

    await wrapper.find('[data-cy="forbidden-home"]').trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/');

    wrapper.unmount();
  });

  it('有真实错误编号时可复制并反馈，无编号时不显示复制块', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } });
    const { wrapper } = await mountPage('?traceId=TRACE-7F3C92A1');

    const copy = wrapper.find('[data-testid="state-copy-code"]');
    expect(copy.exists()).toBe(true);
    expect(wrapper.text()).toContain('TRACE-7F3C92A1');
    await copy.trigger('click');
    await flushPromises();
    expect(writeText).toHaveBeenCalledWith('TRACE-7F3C92A1');
    expect(wrapper.find('.state-copy-state').text()).toBe('已复制错误编号');

    wrapper.unmount();

    const plain = await mountPage();
    expect(plain.wrapper.find('[data-testid="state-copy-code"]').exists()).toBe(false);
    plain.wrapper.unmount();
  });
});
