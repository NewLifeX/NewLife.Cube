/**
 * 菜单路由视图解析测试（M3 自定义页接管路径）
 *
 * 只验证「有自定义视图 → 用视图；没有 → 回退 AutoPage」这条判定，
 * 不启动路由器，避免把菜单接口与登录态拖进单测。
 *
 * 运行：pnpm test:unit core/utils/__tests__/menuRoutes.spec.ts
 */
import { afterEach, describe, expect, it, vi } from 'vitest';
import { hasMatchingCustomView, resolvePageComponent } from '../menuRoutes';
import AutoPage from '../../views/AutoPage.vue';

const loadDefault = async (loader: () => Promise<{ default: unknown }>) => (await loader()).default;

afterEach(() => vi.restoreAllMocks());

describe('menuRoutes 自定义视图解析', () => {
  it('应该解析到业务自定义页 当存在 admin/file/index.vue 时', async () => {
    const loader = resolvePageComponent('/Admin/File');

    expect(typeof loader).toBe('function');
    const component = await loadDefault(loader);
    expect(component).toBeTruthy();
    expect(component).not.toBe(AutoPage);
  });

  it('应该支持带应用名的三段路径 当应用名参与视图查找时', async () => {
    const component = await loadDefault(resolvePageComponent('/cube-admin/admin/file'));

    expect(component).toBeTruthy();
    expect(component).not.toBe(AutoPage);
  });

  it.each(['/Admin/User', '/Admin/Parameter'])('自动发现未逐页注册的内置页面 %s', async (path) => {
    expect(hasMatchingCustomView(path)).toBe(true);
    expect(await loadDefault(resolvePageComponent(path))).not.toBe(AutoPage);
  });

  it('应该回退 AutoPage 当没有匹配的自定义视图时', async () => {
    const component = await loadDefault(resolvePageComponent('/Admin/NotExists'));

    expect(component).toBe(AutoPage);
  });

  it('应该缓存同一路径的加载器 当重复解析时', () => {
    expect(resolvePageComponent('/Admin/File')).toBe(resolvePageComponent('/Admin/File'));
  });

  it('应该匹配去掉连字符后的目录 当路由是 OAuthConfig 的 kebab 形式时', async () => {
    expect(hasMatchingCustomView('/admin/o-auth-config')).toBe(true);
    expect(await loadDefault(resolvePageComponent('/admin/o-auth-config'))).not.toBe(AutoPage);
  });

  it('应该匹配租户成员管理页 当入口是 Manage 时', () => {
    expect(hasMatchingCustomView('/Admin/TenantUser/Manage')).toBe(true);
  });

  it('Vue 皮肤设置 /Cube/Vue 应命中设置页外壳而不是回落动态页', async () => {
    expect(hasMatchingCustomView('/Cube/Vue')).toBe(true);
    expect(await loadDefault(resolvePageComponent('/Cube/Vue'))).not.toBe(AutoPage);
  });

  it('应该准确判断自定义视图是否存在 供隐藏页入口使用', () => {
    expect(hasMatchingCustomView('/Admin/File')).toBe(true);
    expect(hasMatchingCustomView('/Admin/NotExists')).toBe(false);
    expect(hasMatchingCustomView('')).toBe(false);
  });
});

describe('menuRoutes 调试输出', () => {
  it('应该保持控制台安静 当解析命中与未命中视图时', async () => {
    const spies = [
      vi.spyOn(console, 'log'),
      vi.spyOn(console, 'info'),
      vi.spyOn(console, 'debug'),
    ].map((spy) => spy.mockImplementation(() => undefined));
    vi.resetModules();
    const fresh = await import('../menuRoutes');

    fresh.resolvePageComponent('/Admin/File');
    fresh.resolvePageComponent(`/Admin/NoDebug-${Date.now()}`);

    expect(spies.map((spy) => spy.mock.calls.length)).toEqual([0, 0, 0]);
  });
});
