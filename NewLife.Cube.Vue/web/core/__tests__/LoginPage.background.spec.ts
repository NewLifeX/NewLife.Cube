/**
 * 登录页背景与认证壳层渲染回归
 *
 * 新 Vue 皮肤后台的登录背景由匿名接口 `/api/Cube/Vue/LoginBackground` 提供。
 * 背景会写进内联 `background-image: url(...)`，因此客户端只接受 HTTPS 或站内绝对路径；
 * 接口失败、响应非法或地址不安全时必须回退内置山水渐变，且不能阻塞账号表单渲染。
 */
import { flushPromises, mount } from '@vue/test-utils';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { defineComponent, h as vueH } from 'vue';
import ElementPlus from 'element-plus';
import LoginPage from '../pages/LoginPage.vue';
import i18n from '../i18n';
import { sanitizeLoginBackground } from '../pages/login/loginBackground';

const h = vi.hoisted(() => ({
  /** 模拟 /Cube/Site 返回的站点配置 */
  site: null as Record<string, unknown> | null,
  /** 模拟前端 request.baseUrl */
  backend: '',
}));

vi.mock('../configure', () => ({
  getConfig: () => ({ base: { logo: '/logo.png' }, auth: {}, request: { baseUrl: h.backend } }),
}));

vi.mock('../stores/site', () => ({
  useSiteStore: () => ({
    get config() {
      return h.site;
    },
    load: vi.fn(async () => h.site),
  }),
}));

vi.mock('../utils/loginApi', () => ({
  fetchLoginConfig: vi.fn(async () => ({ code: 0, data: { login: { password: true }, oauth: [] } })),
  loginByPassword: vi.fn(),
  registerByForm: vi.fn(),
  sendCode: vi.fn(),
  sendActivateCode: vi.fn(),
}));

vi.mock('vue-router', () => ({
  useRoute: () => ({ query: {}, path: '/login' }),
  useRouter: () => ({ push: vi.fn(), replace: vi.fn() }),
}));

const fetchMock = vi.fn();

/** 构造一次成功的登录背景接口响应 */
function backgroundResponse(value: unknown): Promise<Response> {
  return Promise.resolve({
    ok: true,
    json: async () => ({ code: 0, data: { loginBackground: value } }),
  } as unknown as Response);
}

async function mountPage(props: Record<string, unknown> = {}) {
  const wrapper = mount(LoginPage, { props, global: { plugins: [ElementPlus, i18n] } });
  await flushPromises();
  await flushPromises();
  return wrapper;
}

describe('登录页背景安全校验', () => {
  it('只接受 HTTPS 地址或站内绝对路径', () => {
    expect(sanitizeLoginBackground('https://cdn.example.com/bg.webp')).toBe('https://cdn.example.com/bg.webp');
    expect(sanitizeLoginBackground('  /uploads/bg.webp  ')).toBe('/uploads/bg.webp');

    for (const value of [
      '',
      '   ',
      'http://cdn.example.com/bg.png',
      '//evil.example/bg.png',
      'javascript:alert(1)',
      'data:image/svg+xml;base64,PHN2Zz4=',
      'https://cdn.example.com/a b.png',
      "https://cdn.example.com/a'b.png",
      'https://cdn.example.com/a"b.png',
      '/\\evil.png',
      'https://cdn.example.com/a\nb.png',
      'https://cdn.example.com/' + 'a'.repeat(2048),
    ]) {
      expect(sanitizeLoginBackground(value), value).toBe('');
    }
  });
});

describe('LoginPage 登录背景', () => {
  beforeEach(() => {
    h.site = { name: '测试站点', logo: '/logo.png' };
    h.backend = '';
    fetchMock.mockReset();
    fetchMock.mockImplementation(() => backgroundResponse('/uploads/bg.webp'));
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('读取 /api/Cube/Vue/LoginBackground 并把合法背景应用到品牌区', async () => {
    h.backend = 'https://api.example.com/api';
    fetchMock.mockImplementation(() => backgroundResponse('https://cdn.example.com/bg.webp'));

    const wrapper = await mountPage();

    expect(fetchMock).toHaveBeenCalledWith(
      'https://api.example.com/api/Cube/Vue/LoginBackground',
      expect.objectContaining({ credentials: 'same-origin' }),
    );
    expect(wrapper.find('.login-shell').classes()).toContain('has-custom-background');
    expect(wrapper.find('.login-showcase').attributes('style')).toContain('https://cdn.example.com/bg.webp');
    wrapper.unmount();
  });

  it('站内绝对路径背景可用，且内置山水插画仍作为底图保留', async () => {
    h.backend = 'http://localhost:5000';
    const wrapper = await mountPage();

    expect(fetchMock).toHaveBeenCalledWith(
      'http://localhost:5000/api/Cube/Vue/LoginBackground',
      expect.any(Object),
    );
    expect(wrapper.find('.login-showcase').attributes('style')).toContain('/uploads/bg.webp');
    expect(wrapper.find('.showcase-scene').exists()).toBe(true);
    wrapper.unmount();
  });

  it('拒绝注入或非 HTTPS 的背景地址（不写入样式）', async () => {
    for (const value of [
      'javascript:alert(1)',
      'http://cdn.example.com/bg.png',
      '//evil.example/bg.png',
      'data:image/svg+xml;base64,PHN2Zz4=',
      'https://cdn.example.com/a"b.png',
    ]) {
      fetchMock.mockImplementation(() => backgroundResponse(value));
      const wrapper = await mountPage();
      expect(wrapper.find('.login-shell').classes(), value).not.toContain('has-custom-background');
      expect(wrapper.find('.login-showcase').attributes('style') ?? '', value).not.toContain('background-image');
      wrapper.unmount();
    }
  });

  it('接口失败或非 2xx 时回退内置背景，不阻塞账号表单', async () => {
    fetchMock.mockRejectedValue(new Error('offline'));
    const offline = await mountPage();
    expect(offline.find('.login-shell').classes()).not.toContain('has-custom-background');
    expect(offline.find('.showcase-scene').exists()).toBe(true);
    expect(offline.find('[data-cy="username"]').exists()).toBe(true);
    offline.unmount();

    fetchMock.mockResolvedValue({ ok: false, json: async () => ({}) } as unknown as Response);
    const failure = await mountPage();
    expect(failure.find('.login-shell').classes()).not.toContain('has-custom-background');
    failure.unmount();
  });

  it('接口未返回背景时兼容旧 siteConfig.loginBackground，并同样校验', async () => {
    fetchMock.mockImplementation(() => backgroundResponse(''));
    h.site = { name: '测试站点', logo: '/logo.png', loginBackground: '/legacy-bg.webp' };
    const legacy = await mountPage();
    expect(legacy.find('.login-showcase').attributes('style')).toContain('/legacy-bg.webp');
    legacy.unmount();

    h.site = { name: '测试站点', logo: '/logo.png', loginBackground: 'javascript:alert(1)' };
    const unsafeLegacy = await mountPage();
    expect(unsafeLegacy.find('.login-shell').classes()).not.toContain('has-custom-background');
    unsafeLegacy.unmount();
  });
});

describe('LoginPage 认证壳层核心渲染', () => {
  beforeEach(() => {
    h.site = { name: '测试站点', logo: '/logo.png' };
    h.backend = '';
    fetchMock.mockReset();
    fetchMock.mockImplementation(() => backgroundResponse(''));
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('47 / 53 双栏渲染：左侧品牌区 + 右侧单列表单与品牌信息', async () => {
    const wrapper = await mountPage();

    expect(wrapper.find('.login-shell').exists()).toBe(true);
    expect(wrapper.find('.login-showcase').exists()).toBe(true);
    expect(wrapper.find('.login-panel').exists()).toBe(true);
    expect(wrapper.find('.login-showcase').text()).toContain('测试站点');
    expect(wrapper.find('.login-heading h1').exists()).toBe(true);
    expect(wrapper.find('[data-cy="username"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="password"]').exists()).toBe(true);
    expect(wrapper.find('button[type="submit"].login-btn').exists()).toBe(true);
    expect(wrapper.find('.login-language').exists()).toBe(true);
    wrapper.unmount();
  });

  it('可只覆盖外壳展示类名和登录主体样式', async () => {
    const wrapper = await mountPage({
      showcaseClass: 'custom-showcase',
      panelClass: 'custom-panel',
      bodyClass: 'custom-login-body',
      bodyStyle: { padding: '12px' },
    });

    expect(wrapper.find('.custom-showcase').exists()).toBe(true);
    expect(wrapper.find('.custom-panel').exists()).toBe(true);
    expect(wrapper.find('.custom-login-body').attributes('style')).toContain('padding');
    wrapper.unmount();
  });

  it('可通过 shellComponent 替换外壳，登录表单与逻辑保持复用', async () => {
    const CustomAuthShell = defineComponent({
      name: 'CustomAuthShell',
      setup(_, { slots }) {
        return () => vueH(
          'div',
          { class: 'custom-auth-shell' },
          vueH('main', { class: 'custom-login-body' }, slots.default?.()),
        );
      },
    });

    const wrapper = await mountPage({ shellComponent: CustomAuthShell });

    expect(wrapper.find('.custom-auth-shell').exists()).toBe(true);
    expect(wrapper.find('.custom-login-body').exists()).toBe(true);
    expect(wrapper.find('[data-cy="username"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="password"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="forgot-entry"]').exists()).toBe(false);
    wrapper.unmount();
  });
});
