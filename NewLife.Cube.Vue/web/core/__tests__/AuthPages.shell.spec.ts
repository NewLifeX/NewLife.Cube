/**
 * 认证页统一壳层回归
 *
 * 找回密码与账号激活页不再各自维护一套卡片壳体，统一渲染 AuthShell
 * （左侧品牌山水 + 右侧单列表单），业务表单与 data-cy 钩子保持不变。
 */
import { flushPromises, mount } from '@vue/test-utils';
import { describe, expect, it, vi } from 'vitest';
import ElementPlus from 'element-plus';
import AuthShell from '../pages/login/AuthShell.vue';
import ForgotPasswordPage from '../pages/ForgotPasswordPage.vue';
import ActivatePage from '../pages/ActivatePage.vue';
import i18n from '../i18n';

vi.mock('../stores/site', () => ({
  useSiteStore: () => ({
    config: null,
    load: vi.fn(async () => null),
  }),
}));

vi.mock('../utils/loginApi', () => ({
  sendCode: vi.fn(),
  resetPassword: vi.fn(),
  activateByCode: vi.fn(),
  activateByLink: vi.fn(),
}));

vi.mock('vue-router', () => ({
  useRoute: () => ({ query: {} }),
  useRouter: () => ({ push: vi.fn() }),
}));

async function render(component: typeof ForgotPasswordPage | typeof ActivatePage) {
  const wrapper = mount(component, { global: { plugins: [ElementPlus, i18n] } });
  await flushPromises();
  return wrapper;
}

describe('认证页共用登录壳层', () => {
  it('支持只替换登录外壳区域，保留传入的表单内容', () => {
    const wrapper = mount(
      AuthShell,
      {
        props: {
          title: '自定义登录',
          description: '自定义外壳',
          bodyClass: 'custom-login-body',
        },
        slots: {
          showcase: '<aside class="custom-showcase">自定义品牌区</aside>',
          body: '<div class="custom-login-body"><div class="custom-form-slot"></div></div>',
          footer: '<footer class="custom-login-footer">自定义页脚</footer>',
        },
        global: { plugins: [ElementPlus, i18n] },
      },
    );

    expect(wrapper.find('.custom-showcase').exists()).toBe(true);
    expect(wrapper.find('.custom-login-body').exists()).toBe(true);
    expect(wrapper.find('.custom-login-footer').exists()).toBe(true);
    wrapper.unmount();
  });

  it('找回密码页渲染 AuthShell + 账号验证码表单，入口钩子保留', async () => {
    const wrapper = await render(ForgotPasswordPage);

    expect(wrapper.find('.login-shell').exists()).toBe(true);
    expect(wrapper.find('.login-showcase').exists()).toBe(true);
    expect(wrapper.find('.login-panel').exists()).toBe(true);
    expect(wrapper.find('.login-heading h1').text()).toBe(i18n.global.t('forgot.title'));
    expect(wrapper.find('[data-cy="forgot-username"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="forgot-channel-mail"]').exists()).toBe(true);
    expect(wrapper.find('.primary-btn').exists()).toBe(true);
    wrapper.unmount();
  });

  it('账号激活页渲染 AuthShell + 激活表单，入口钩子保留', async () => {
    const wrapper = await render(ActivatePage);

    expect(wrapper.find('.login-shell').exists()).toBe(true);
    expect(wrapper.find('.login-showcase').exists()).toBe(true);
    expect(wrapper.find('.login-heading h1').text()).toBe(i18n.global.t('activate.title'));
    expect(wrapper.find('[data-cy="activate-account"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="activate-code"]').exists()).toBe(true);
    expect(wrapper.find('.primary-btn').exists()).toBe(true);
    wrapper.unmount();
  });
});
