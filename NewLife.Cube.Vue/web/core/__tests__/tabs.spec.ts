/**
 * 页签标题来源与恢复刷新测试。
 *
 * 运行：pnpm test:unit core/__tests__/tabs.spec.ts
 */
import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import type { RouteLocationNormalized } from 'vue-router';
import { useTabsStore } from '../stores/tabs';

const View = { template: '<div />' };

function makeRoute(overrides: Record<string, unknown> = {}): RouteLocationNormalized {
  return {
    path: '/Admin/Role',
    fullPath: '/Admin/Role',
    name: 'admin-role',
    meta: {},
    query: {},
    params: {},
    hash: '',
    matched: [],
    ...overrides,
  } as unknown as RouteLocationNormalized;
}

describe('tabs store — 页签标题', () => {
  beforeEach(() => {
    sessionStorage.clear();
    setActivePinia(createPinia());
  });

  it('使用路由元信息标题，不把内部路由名显示为标题', () => {
    const tabs = useTabsStore();
    tabs.addTab(makeRoute({ meta: { title: '角色' } }));

    expect(tabs.tabs).toHaveLength(1);
    expect(tabs.tabs[0].title).toBe('角色');
  });

  it('使用路由的本地化标题，未声明时退回路径', () => {
    const tabs = useTabsStore();

    tabs.addTab(makeRoute({ path: '/profile/security', fullPath: '/profile/security', name: 'profile-security', meta: { title: '安全中心' } }));
    tabs.addTab(makeRoute({ path: '/unknown', fullPath: '/unknown', name: 'unknown' }));

    expect(tabs.tabs[0].title).toBe('安全中心');
    expect(tabs.tabs[1].title).toBe('/unknown');
  });

  it('路由元信息就绪后统一刷新从 sessionStorage 恢复的旧标题', () => {
    sessionStorage.setItem(
      'cube-tabs',
      JSON.stringify([
        {
          id: '/Admin/Role',
          path: '/Admin/Role',
          fullPath: '/Admin/Role',
          title: 'admin-role',
          closable: true,
        },
        {
          id: '/profile',
          path: '/profile',
          fullPath: '/profile',
          title: '旧语言标题',
          closable: true,
        },
      ]),
    );
    setActivePinia(createPinia());

    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/Admin/Role', name: 'admin-role', component: View, meta: { title: '角色' } },
        { path: '/profile', name: 'profile', component: View, meta: { title: '个人中心' } },
      ],
    });

    const tabs = useTabsStore();
    tabs.refreshTitles(router);

    expect(tabs.tabs.map((tab) => tab.title)).toEqual(['角色', '个人中心']);
  });
});
