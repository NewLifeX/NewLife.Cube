import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  getSite: vi.fn(),
  getLoginConfig: vi.fn(),
  post: vi.fn(),
  changePassword: vi.fn(),
  changePasswordPolicy: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  default: { post: mocks.post },
  user: {
    getLoginConfig: mocks.getLoginConfig,
    changePassword: mocks.changePassword,
    changePasswordPolicy: mocks.changePasswordPolicy,
  },
  site: { getSite: mocks.getSite },
}));

import { changePassword, changePasswordPolicy, fetchLoginConfig, fetchSiteConfig, isRequestLayerError, switchTenant } from '../utils/loginApi';

beforeEach(() => {
  mocks.getSite.mockReset();
  mocks.getLoginConfig.mockReset();
  mocks.post.mockReset();
  mocks.changePassword.mockReset();
  mocks.changePasswordPolicy.mockReset();
});

describe('fetchSiteConfig', () => {
  it('把租户标识透传给站点接口', async () => {
    mocks.getSite.mockResolvedValueOnce({
      code: 0,
      data: { name: 'Acme', tenantCode: 'acme' },
    });

    const res = await fetchSiteConfig('acme');

    expect(mocks.getSite).toHaveBeenCalledWith('acme');
    expect(res.code).toBe(0);
    expect(res.data?.name).toBe('Acme');
  });

  it('未指定租户时不带租户参数', async () => {
    mocks.getSite.mockResolvedValueOnce({ code: 0, data: { name: 'Cube' } });

    await fetchSiteConfig();

    expect(mocks.getSite).toHaveBeenCalledWith(undefined);
  });

  it('站点接口异常时向上抛出，交由调用方统一处理', async () => {
    mocks.getSite.mockRejectedValueOnce(new Error('network error'));

    await expect(fetchSiteConfig()).rejects.toThrow('network error');
  });
});

describe('fetchLoginConfig', () => {
  it('把租户标识透传给登录配置接口', async () => {
    mocks.getLoginConfig.mockResolvedValueOnce({
      code: 0,
      data: { enableTenant: true, code: 'acme' },
    });

    const res = await fetchLoginConfig('acme');

    expect(mocks.getLoginConfig).toHaveBeenCalledWith('acme');
    expect(res.data?.code).toBe('acme');
  });

  it('未指定租户时不带租户参数', async () => {
    mocks.getLoginConfig.mockResolvedValueOnce({ code: 0, data: { enableTenant: false } });

    await fetchLoginConfig();

    expect(mocks.getLoginConfig).toHaveBeenCalledWith(undefined);
  });

  it('登录配置接口异常时向上抛出，交由调用方统一处理', async () => {
    mocks.getLoginConfig.mockRejectedValueOnce(new Error('network error'));

    await expect(fetchLoginConfig()).rejects.toThrow('network error');
  });
});

describe('switchTenant', () => {
  it('非零租户编号走查询参数且不发送 JSON 请求体', async () => {
    mocks.post.mockResolvedValueOnce({ code: 0, data: true });

    const res = await switchTenant(42);

    expect(mocks.post).toHaveBeenCalledWith('/Auth/SwitchTenant', undefined, {
      params: { tenantId: 42 },
      headers: { 'X-Tenant': '', 'X-Tenant-Id': '' },
    });
    expect(res).toEqual({ code: 0, data: true });
  });

  it('tenantId=0（管理后台）原样下发，不被真值过滤', async () => {
    mocks.post.mockResolvedValueOnce({ code: 0, data: true });

    await switchTenant(0);

    expect(mocks.post).toHaveBeenCalledWith('/Auth/SwitchTenant', undefined, {
      params: { tenantId: 0 },
      headers: { 'X-Tenant': '', 'X-Tenant-Id': '' },
    });
  });

  it('切换失败原样抛出，交给调用方处理', async () => {
    const boom = new Error('switch failed');
    mocks.post.mockRejectedValueOnce(boom);

    await expect(switchTenant(3)).rejects.toBe(boom);
  });
});

describe('isRequestLayerError', () => {
  it('业务错误（含服务端 message）已由请求层提示', () => {
    expect(isRequestLayerError({ response: { message: '仅系统管理员可进入管理后台' } })).toBe(true);
  });

  it('Axios 网络/HTTP 错误已由请求层提示', () => {
    expect(isRequestLayerError({ isAxiosError: true })).toBe(true);
  });

  it('普通异常需要页面兜底提示', () => {
    expect(isRequestLayerError(new Error('unexpected'))).toBe(false);
    expect(isRequestLayerError(null)).toBe(false);
  });
});

describe('changePassword', () => {
  it('透传三个密码字段给共享层', async () => {
    mocks.changePassword.mockResolvedValueOnce({ code: 0, data: true });

    const res = await changePassword({ oldPassword: 'Old1!aaa', newPassword: 'New1!aaa', newPassword2: 'New1!aaa' });

    expect(mocks.changePassword).toHaveBeenCalledWith({
      oldPassword: 'Old1!aaa',
      newPassword: 'New1!aaa',
      newPassword2: 'New1!aaa',
    });
    expect(res.code).toBe(0);
  });

  it('SSO 登录可不传旧密码', async () => {
    mocks.changePassword.mockResolvedValueOnce({ code: 0, data: true });

    await changePassword({ newPassword: 'New1!aaa', newPassword2: 'New1!aaa' });

    expect(mocks.changePassword).toHaveBeenCalledWith({ newPassword: 'New1!aaa', newPassword2: 'New1!aaa' });
  });
});

describe('changePasswordPolicy', () => {
  it('返回是否必须校验旧密码', async () => {
    mocks.changePasswordPolicy.mockResolvedValueOnce({ code: 0, data: { requireOldPass: false, ssoName: 'github' } });

    const res = await changePasswordPolicy();

    expect(res.data?.requireOldPass).toBe(false);
    expect(res.data?.ssoName).toBe('github');
  });
});
