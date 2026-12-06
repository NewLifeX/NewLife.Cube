/**
 * PageTenants（我的租户）组件测试
 *
 * 验证：
 *   1. 渲染后端返回的全部成员关系（含停用状态与当前标记）；
 *   2. 点击切换调用 /Auth/SwitchTenant；
 *   3. 系统管理员显示「系统后台」入口。
 *
 * 运行：pnpm test:unit core/__tests__/PageTenants.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus, { ElMessage } from 'element-plus';
import { createMemoryHistory, createRouter } from 'vue-router';
import PageTenants from '../pages/PageTenants.vue';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => ({
  get: vi.fn(),
  post: vi.fn(),
}));

vi.mock('../utils/request', () => ({
  default: { get: h.get, post: h.post },
}));

const payload = {
  enableTenant: true,
  currentTenantId: 1,
  isSystemAdmin: true,
  items: [
    {
      tenantId: 1,
      code: 't1',
      name: '测试租户',
      enable: true,
      tenantEnable: true,
      roleNames: '管理员',
      joinTime: '2026-01-01T00:00:00',
      isCurrent: true,
      canSwitch: true,
    },
    {
      tenantId: 2,
      code: 't2',
      name: '别家租户',
      enable: false,
      tenantEnable: true,
      roleNames: '访客',
      joinTime: '2026-02-01T00:00:00',
      isCurrent: false,
      canSwitch: false,
    },
  ],
};

function mountPage() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/profile', component: { template: '<div />' } },
      { path: '/profile/tenants', component: { template: '<div />' } },
    ],
  });
  return mount(PageTenants, {
    global: { plugins: [ElementPlus, testI18n, router] },
  });
}

const reload = vi.fn();
let originalLocation: Location;

describe('PageTenants', () => {
  beforeEach(() => {
    originalLocation = window.location;
    Object.defineProperty(window, 'location', {
      configurable: true,
      value: { ...originalLocation, reload },
    });
    reload.mockReset();
    h.get.mockReset();
    h.post.mockReset();
    h.get.mockResolvedValue({ code: 0, data: payload });
    h.post.mockResolvedValue({ code: 0, data: true });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    Object.defineProperty(window, 'location', { configurable: true, value: originalLocation });
  });

  it('渲染全部成员关系与当前标记', async () => {
    const wrapper = mountPage();
    await flushPromises();

    expect(h.get).toHaveBeenCalledWith('/Auth/Tenants');
    const text = wrapper.text();
    expect(text).toContain('测试租户');
    expect(text).toContain('别家租户');
    expect(text).toContain('当前租户');
    expect(text).toContain('已停用');
  });

  it('切换可用的非当前租户调用 SwitchTenant', async () => {
    h.get.mockResolvedValue({
      code: 0,
      data: {
        ...payload,
        items: [
          payload.items[0],
          { ...payload.items[1], enable: true, canSwitch: true },
        ],
      },
    });

    const wrapper = mountPage();
    await flushPromises();

    const buttons = wrapper.findAll('button');
    const switchButton = buttons.find((btn) => btn.text().includes('切换租户'));
    expect(switchButton).toBeTruthy();
    await switchButton!.trigger('click');
    await flushPromises();

    expect(h.post).toHaveBeenCalledWith('/Auth/SwitchTenant', undefined, {
      params: { tenantId: 2 },
      headers: { 'X-Tenant': '', 'X-Tenant-Id': '' },
    });
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('系统管理员返回系统后台时 tenantId=0 原样下发', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const consoleButton = wrapper.findAll('button').find((btn) => btn.text().includes('系统后台'));
    expect(consoleButton).toBeTruthy();
    await consoleButton!.trigger('click');
    await flushPromises();

    expect(h.post).toHaveBeenCalledWith('/Auth/SwitchTenant', undefined, {
      params: { tenantId: 0 },
      headers: { 'X-Tenant': '', 'X-Tenant-Id': '' },
    });
    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('请求层未提示的异常显示兜底错误文案', async () => {
    const errorSpy = vi.spyOn(ElMessage, 'error');
    h.get.mockResolvedValue({
      code: 0,
      data: {
        ...payload,
        items: [payload.items[0], { ...payload.items[1], enable: true, canSwitch: true }],
      },
    });
    h.post.mockRejectedValueOnce(new Error('unexpected'));

    const wrapper = mountPage();
    await flushPromises();
    await wrapper.findAll('button').find((btn) => btn.text().includes('切换租户'))!.trigger('click');
    await flushPromises();

    expect(errorSpy).toHaveBeenCalledWith('切换租户失败');
    expect(reload).not.toHaveBeenCalled();
  });

  it('服务端业务错误已由请求层提示时不重复弹窗', async () => {
    const errorSpy = vi.spyOn(ElMessage, 'error');
    h.get.mockResolvedValue({
      code: 0,
      data: {
        ...payload,
        items: [payload.items[0], { ...payload.items[1], enable: true, canSwitch: true }],
      },
    });
    h.post.mockRejectedValueOnce({ response: { message: '只能进入系统管理员所属租户' } });

    const wrapper = mountPage();
    await flushPromises();
    await wrapper.findAll('button').find((btn) => btn.text().includes('切换租户'))!.trigger('click');
    await flushPromises();

    expect(errorSpy).not.toHaveBeenCalled();
    expect(reload).not.toHaveBeenCalled();
  });
});
