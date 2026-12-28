/**
 * 菜单路由与静态接管路由的标题合并测试。
 *
 * 运行：pnpm test:unit core/utils/__tests__/menuRoutes.titles.spec.ts
 */
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createMemoryHistory, createRouter } from 'vue-router';
import type { FlatMenuItem } from '../../stores/menu';
import { registerMenuRoutes } from '../menuRoutes';

const View = { template: '<div />' };

function makeMenu(overrides: Partial<FlatMenuItem> = {}): FlatMenuItem {
  return {
    id: '1',
    name: 'Role',
    path: '/Admin/Role',
    title: '角色',
    icon: 'CirclePlus',
    ...overrides,
  };
}

afterEach(() => vi.restoreAllMocks());

describe('registerMenuRoutes — 菜单元数据补全静态接管路由', () => {
  it('静态路由保留原组件与名称，只补上菜单标题和图标', () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [{ path: '/Admin/Role', name: 'admin-role', component: View }],
    });

    registerMenuRoutes(router, [makeMenu()]);

    const resolved = router.resolve('/Admin/Role');
    expect(resolved.name).toBe('admin-role');
    expect(resolved.meta.title).toBe('角色');
    expect(resolved.meta.icon).toBe('CirclePlus');
    expect(resolved.matched[0].components?.default).toBe(View);
    expect(router.getRoutes().filter((route) => route.path === '/Admin/Role')).toHaveLength(1);
  });

  it('原路由标题是 getter 时也能被菜单标题覆盖', () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        {
          path: '/Admin/Index',
          name: 'admin-index',
          component: View,
          meta: {
            get title() {
              return '旧标题';
            },
          },
        },
      ],
    });

    registerMenuRoutes(router, [makeMenu({ path: '/Admin/Index', title: '首页' })]);

    expect(router.resolve('/Admin/Index').meta.title).toBe('首页');
  });

  it('没有静态路由接管的菜单仍会动态注册', () => {
    const router = createRouter({ history: createMemoryHistory(), routes: [] });

    registerMenuRoutes(router, [makeMenu({ path: '/Admin/User', name: 'User', title: '用户' })]);

    const resolved = router.resolve('/Admin/User');
    expect(resolved.name).toBe('menu-User');
    expect(resolved.meta.title).toBe('用户');
  });

  it('注册菜单路由与当前路径刷新时不写控制台调试输出', () => {
    const spies = [
      vi.spyOn(console, 'log'),
      vi.spyOn(console, 'info'),
      vi.spyOn(console, 'debug'),
    ].map((spy) => spy.mockImplementation(() => undefined));
    const router = createRouter({ history: createMemoryHistory(), routes: [] });
    const path = `/Admin/QuietCheck${Date.now()}`;

    const result = registerMenuRoutes(router, [makeMenu({ path, name: 'QuietCheck' })], path);

    expect(result.currentPathNeedsRefresh).toBe(true);
    expect(spies.map((spy) => spy.mock.calls.length)).toEqual([0, 0, 0]);
  });
});
