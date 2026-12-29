import { flushPromises, mount } from '@vue/test-utils';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import ElementPlus, { ElMessage } from 'element-plus';
import LoginPage from '../pages/LoginPage.vue';
import i18n from '../i18n';

const h = vi.hoisted(() => ({
  fetchLoginConfig: vi.fn(),
  getCaptcha: vi.fn(),
  loginByPassword: vi.fn(),
  routerPush: vi.fn(),
}));

vi.mock('../configure', () => ({
  getConfig: () => ({ base: { logo: '/logo.png' }, auth: {}, request: { baseUrl: '' } }),
}));

vi.mock('../stores/site', () => ({
  useSiteStore: () => ({
    config: { name: '测试站点', logo: '/logo.png' },
    load: vi.fn(async () => ({ name: '测试站点', logo: '/logo.png' })),
  }),
}));

vi.mock('../utils/loginApi', () => ({
  fetchLoginConfig: h.fetchLoginConfig,
  getCaptcha: h.getCaptcha,
  getOAuthPendingInfo: vi.fn(),
  loginByCode: vi.fn(),
  loginByPassword: h.loginByPassword,
  mfaVerify: vi.fn(),
  registerByForm: vi.fn(),
  sendCode: vi.fn(),
  sendActivateCode: vi.fn(),
}));

vi.mock('vue-router', () => ({
  useRoute: () => ({ query: {}, path: '/login' }),
  useRouter: () => ({ push: h.routerPush, replace: vi.fn() }),
}));

async function mountPage() {
  const wrapper = mount(LoginPage, { global: { plugins: [ElementPlus, i18n] } });
  await flushPromises();
  return wrapper;
}

describe('LoginPage 图片验证码登录', () => {
  beforeEach(() => {
    h.fetchLoginConfig.mockReset();
    h.fetchLoginConfig.mockResolvedValue({ code: 0, data: { login: { password: true }, oauth: [] } });
    h.getCaptcha.mockReset();
    h.getCaptcha.mockResolvedValue({ code: 0, data: { captchaId: 'preloaded', image: 'data:image/png;base64,preloaded' } });
    h.loginByPassword.mockReset();
    h.routerPush.mockReset();
    window.matchMedia = vi.fn().mockImplementation((query: string) => ({
      matches: true,
      media: query,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
    })) as unknown as typeof window.matchMedia;
  });

  it('收到 code=-6 后展示验证码输入框和标准 image 图片，第二次登录携带 captchaId/captchaCode', async () => {
    h.loginByPassword
      .mockResolvedValueOnce({
        code: -6,
        message: '需要验证码',
        data: { captchaRequired: true, captchaId: 'cid-1', image: 'data:image/png;base64,challenge' },
      })
      .mockResolvedValueOnce({ code: 0, data: { accessToken: 'token-1' } });
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'pwd' });
    await flushPromises();

    expect(wrapper.find('[data-cy="captcha-code"]').exists()).toBe(true);
    expect(wrapper.find('.captcha-image').attributes('src')).toBe('data:image/png;base64,challenge');
    const passwordInput = wrapper.find('[data-cy="password"]').element;
    const captchaRow = wrapper.find('.captcha-row').element;
    const loginOptions = wrapper.find('.login-options').element;
    expect(passwordInput.compareDocumentPosition(captchaRow) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(captchaRow.compareDocumentPosition(loginOptions) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();

    await wrapper.find('[data-cy="captcha-code"]').setValue('4321');
    await vm.handleLogin({ username: 'admin', password: 'pwd' });

    expect(h.loginByPassword.mock.calls[1]).toEqual(['admin', 'pwd', 'cid-1', '4321']);
  });

  it('兼容 code=-6 返回的 captchaImage 字段', async () => {
    h.loginByPassword.mockResolvedValueOnce({
      code: -6,
      message: '需要验证码',
      data: { captchaRequired: true, captchaId: 'cid-old', captchaImage: '/captcha/old.png' },
    });
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'pwd' });
    await flushPromises();

    expect(wrapper.find('.captcha-image').attributes('src')).toBe('/captcha/old.png');
  });

  it('收到只有 code=-6 时自动获取一次验证码', async () => {
    h.loginByPassword.mockResolvedValueOnce({
      code: -6,
      message: '需要验证码',
      data: null,
    });
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'pwd' });
    await flushPromises();

    expect(h.getCaptcha).toHaveBeenCalledTimes(1);
    expect(wrapper.find('[data-cy="captcha-code"]').exists()).toBe(true);
    expect(wrapper.find('.captcha-image').attributes('src')).toBe('data:image/png;base64,preloaded');
  });

  it('收到只有 captchaId 的 code=-6 时补取验证码图片', async () => {
    h.loginByPassword.mockResolvedValueOnce({
      code: -6,
      message: '需要验证码',
      data: { captchaRequired: true, captchaId: 'cid-only' },
    });
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'pwd' });
    await flushPromises();

    expect(h.getCaptcha).toHaveBeenCalledTimes(1);
    expect(wrapper.find('[data-cy="captcha-code"]').exists()).toBe(true);
  });

  it('异常形态返回 code=-6 时仍自动获取验证码', async () => {
    h.loginByPassword.mockRejectedValueOnce({
      code: -6,
      message: '需要验证码',
      data: null,
    });
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'pwd' });
    await flushPromises();

    expect(h.getCaptcha).toHaveBeenCalledTimes(1);
    expect(wrapper.find('[data-cy="captcha-code"]').exists()).toBe(true);
  });

  it('验证码接口非零响应不由登录页重复提示', async () => {
    h.getCaptcha.mockResolvedValueOnce({ code: -1, message: '验证码接口失败', data: null });
    const error = vi.spyOn(ElMessage, 'error').mockImplementation(() => undefined as never);
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as { loadCaptcha: () => Promise<void> };

    await vm.loadCaptcha();

    expect(error).not.toHaveBeenCalled();
    expect(wrapper.find('[data-cy="captcha-code"]').exists()).toBe(false);
    error.mockRestore();
  });

  it('用户名密码业务错误已由请求层提示时，登录页不再重复 toast', async () => {
    h.loginByPassword.mockRejectedValueOnce(Object.assign(new Error('用户名或密码错误'), {
      response: { message: '用户名或密码错误' },
    }));
    const error = vi.spyOn(ElMessage, 'error').mockImplementation(() => undefined as never);
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'bad' });

    expect(error).not.toHaveBeenCalled();
    error.mockRestore();
  });

  it('通过 code=-7/data.mfaToken 进入 MFA，不依赖 message 格式', async () => {
    h.loginByPassword.mockResolvedValueOnce({
      code: -7,
      data: { mfaToken: 'mfa-token-1' },
      message: '需要二次验证',
    });
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'bad' });

    expect(wrapper.find('[data-cy="mfa-panel"]').exists()).toBe(true);
  });

  it('通过 code=-8 展示前端多语言账号禁用提示', async () => {
    h.loginByPassword.mockResolvedValueOnce({
      code: -8,
      data: null,
      message: 'User is disabled.',
    });
    const error = vi.spyOn(ElMessage, 'error').mockImplementation(() => undefined as never);
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'admin', password: 'pwd' });
    await flushPromises();

    expect(error).toHaveBeenCalledWith(i18n.global.t('login.accountDisabled'));
    expect(error).not.toHaveBeenCalledWith('User is disabled.');
    error.mockRestore();
  });

  it('通过 code=-9 进入激活页并预填联系方式', async () => {
    h.loginByPassword.mockResolvedValueOnce({
      code: -9,
      data: null,
      message: 'Account not activated.',
    });
    const warning = vi.spyOn(ElMessage, 'warning').mockImplementation(() => undefined as never);
    const wrapper = await mountPage();
    const vm = wrapper.vm as unknown as {
      handleLogin: (payload: { username: string; password: string }) => Promise<void>;
    };

    await vm.handleLogin({ username: 'stone@example.com', password: 'pwd' });
    await flushPromises();

    expect(warning).toHaveBeenCalledWith(i18n.global.t('login.notActivated'));
    expect(h.routerPush).toHaveBeenCalledWith({
      path: '/activate',
      query: { account: 'stone@example.com' },
    });
    warning.mockRestore();
  });
});
