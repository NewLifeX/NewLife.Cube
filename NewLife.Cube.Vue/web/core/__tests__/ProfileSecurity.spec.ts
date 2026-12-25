/**
 * ProfileSecurity（安全中心）组件测试
 *
 * 覆盖新版安全中心的真实状态展示、改密表单（初始折叠以兼容既有 e2e）、MFA 开通与联系换绑。
 * 运行：pnpm --filter ./NewLife.Cube.Vue/web run test:unit core/__tests__/ProfileSecurity.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus, { ElMessage } from 'element-plus';
import { createPinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import ProfileSecurity from '../pages/ProfileSecurity.vue';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => ({
  get: vi.fn(),
  changePasswordPolicy: vi.fn(),
  changePassword: vi.fn(),
  closeAccount: vi.fn(),
  getBinds: vi.fn(),
  mfaActivate: vi.fn(),
  mfaDisable: vi.fn(),
  mfaSetup: vi.fn(),
  mfaStatus: vi.fn(),
  sendCode: vi.fn(),
  unbind: vi.fn(),
  verifyContact: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  default: { get: h.get },
}));

vi.mock('../utils/loginApi', () => ({
  changePassword: h.changePassword,
  changePasswordPolicy: h.changePasswordPolicy,
  closeAccount: h.closeAccount,
  getBinds: h.getBinds,
  mfaActivate: h.mfaActivate,
  mfaDisable: h.mfaDisable,
  mfaSetup: h.mfaSetup,
  mfaStatus: h.mfaStatus,
  sendCode: h.sendCode,
  unbind: h.unbind,
  verifyContact: h.verifyContact,
}));

const info = {
  enable: true,
  online: true,
  mail: 'dev@example.com',
  mailVerified: true,
  mobile: '13800000000',
  mobileVerified: true,
  logins: 12,
  lastLogin: '2026-12-18T09:00:00',
  lastLoginIP: '203.0.113.9',
  registerTime: '2026-01-01T00:00:00',
  registerIP: '198.51.100.1',
};

function mountPage() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/profile/security', component: { template: '<div />' } },
      { path: '/login', component: { template: '<div />' } },
    ],
  });
  return mount(ProfileSecurity, {
    global: { plugins: [ElementPlus, testI18n, router, createPinia()] },
  });
}

describe('ProfileSecurity', () => {
  beforeEach(() => {
    Object.values(h).forEach((fn) => fn.mockReset());
    h.get.mockImplementation(async (url: string) => {
      if (String(url).includes('/Auth/Info')) return { code: 0, data: info };
      return { code: 0, data: null };
    });
    h.changePasswordPolicy.mockResolvedValue({ code: 0, data: { requireOldPass: true } });
    h.getBinds.mockResolvedValue({
      code: 0,
      data: {
        oAuthItems: [{ name: 'github', nickName: 'GitHub', logo: '' }],
        connects: [{ provider: 'github', nickName: 'octocat' }],
      },
    });
    h.mfaStatus.mockResolvedValue({ code: 0, data: { available: true, enabled: false } });
    h.mfaSetup.mockResolvedValue({
      code: 0,
      data: { secret: 'JBSWY3DPEHPK3PXP', qrCodeUri: 'otpauth://totp/demo?secret=JBSWY3DPEHPK3PXP' },
    });
    h.mfaActivate.mockResolvedValue({ code: 0, data: { backupCodes: ['CODE-1', 'CODE-2'] } });
    h.verifyContact.mockResolvedValue({ code: 0, data: { mailVerified: true, mobileVerified: true } });
  });

  it('展示真实保护状态、评分与登录信息，不伪造设备下线能力', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const text = wrapper.text();
    expect(text).toContain('安全中心');
    expect(text).toContain('二次验证（MFA）');
    expect(text).toContain('登录信息');
    expect(text).toContain('联系方式');
    expect(text).toContain('第三方账号');
    expect(text).toContain('GitHub');
    expect(text).toContain('3 / 3 已绑定');
    expect(text).toContain('上次登录 IP');
    expect(text).toContain('203.0.113.9');
    expect(text).not.toContain('登录设备');
    expect(text).not.toContain('下线');

    // 启用 20 + 邮箱 20 + 手机 20，MFA 可用但未开启：60 分
    expect(wrapper.get('.security-score strong').text()).toBe('60');
    expect(wrapper.get('.security-score').attributes('aria-label')).toContain('60');
    expect(wrapper.get('[data-cy="bind-github"]').text()).toContain('octocat');

    expect(wrapper.find('[data-cy="password-new"]').exists()).toBe(true);
    await wrapper.get('[data-cy="password-toggle"]').trigger('click');
    expect(wrapper.find('[data-cy="password-new"]').exists()).toBe(false);
  });

  it('展开改密表单后展示即时强度条，并保留两次密码不一致的前端拦截', async () => {
    const wrapper = mountPage();
    await flushPromises();

    await wrapper.get('[data-cy="password-toggle"]').trigger('click');
    await wrapper.get('[data-cy="password-toggle"]').trigger('click');
    await flushPromises();
    expect(wrapper.find('[data-cy="password-old"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="password-new"]').exists()).toBe(true);

    await wrapper.get('[data-cy="password-new"]').setValue('NewPass#2026');
    await flushPromises();
    expect(wrapper.get('.password-strength').attributes('aria-valuenow')).toBe('4');

    await wrapper.get('[data-cy="password-confirm"]').setValue('OtherPass#2026');
    const warning = vi.spyOn(ElMessage, 'warning').mockImplementation(() => undefined as never);
    await wrapper.get('[data-cy="password-submit"]').trigger('click');
    await flushPromises();

    expect(warning).toHaveBeenCalled();
    expect(h.changePassword).not.toHaveBeenCalled();
    warning.mockRestore();
  });

  it('保留 MFA 开通、密钥展示与备用码流程', async () => {
    const wrapper = mountPage();
    await flushPromises();

    await wrapper.get('[data-cy="mfa-setup"]').trigger('click');
    await flushPromises();
    expect(h.mfaSetup).toHaveBeenCalledTimes(1);
    expect(wrapper.text()).toContain('JBSWY3DPEHPK3PXP');

    await wrapper.get('[data-cy="mfa-setup-code"]').setValue('123456');
    const activateButton = wrapper.findAll('button').find((button) => button.text().includes('激活'));
    expect(activateButton).toBeTruthy();
    await activateButton!.trigger('click');
    await flushPromises();

    expect(h.mfaActivate).toHaveBeenCalledWith('123456');
    expect(wrapper.find('[data-cy="mfa-backup-codes"]').exists()).toBe(true);
    expect(wrapper.text()).toContain('CODE-1');
  });

  it('保留邮箱验证/更换面板与验证码提交', async () => {
    const wrapper = mountPage();
    await flushPromises();

    await wrapper.get('[data-cy="bind-mail"] button').trigger('click');
    await flushPromises();
    expect(wrapper.find('[data-cy="verify-panel"]').exists()).toBe(true);

    await wrapper.get('[data-cy="verify-account"]').setValue('new@example.com');
    await wrapper.get('[data-cy="verify-code"]').setValue('123456');
    await wrapper.get('[data-cy="verify-submit"]').trigger('click');
    await flushPromises();

    expect(h.verifyContact).toHaveBeenCalledWith('mail', 'new@example.com', '123456');
  });
});
