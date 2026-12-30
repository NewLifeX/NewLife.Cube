import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

const state = vi.hoisted(() => ({
  rows: [] as Record<string, unknown>[] | null,
}));

vi.mock('../utils/request', () => ({
  default: vi.fn(async () => ({ data: state.rows })),
}));

vi.mock('../configure', () => ({
  getConfig: () => ({
    menu: {
      getMenuAxiosConfig: () => ({ method: 'GET', url: '/Cube/MenuTree' }),
      isMenuTree: true,
      dataKey: 'data',
      idField: 'id',
      parentField: 'parentId',
      nameField: 'name',
      pathField: 'url',
      titleField: 'displayName',
      iconField: 'icon',
      sortField: 'sort',
      childrenField: 'children',
      visibleField: 'visible',
    },
    router: { routeNamingStyle: 'pascal' },
  }),
}));

import { useMenuStore } from '../stores/menu';

describe('menu store — 菜单树字段映射', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    state.rows = [];
    const store = useMenuStore();
    store.flatMenus = undefined;
    store.treeMenus = undefined;
    store.activeMenu = undefined;
    store.resetRoutesRegistered();
  });

  it('保留 NewWindow 字段，供菜单点击时新窗口打开', async () => {
    state.rows = [
      {
        id: 1,
        parentId: null,
        name: 'Abc',
        displayName: '自定义页',
        url: '/School/Abc',
        icon: '',
        visible: true,
        newWindow: true,
      },
    ];

    const store = useMenuStore();
    await store.fetchMenuAsync();

    expect(store.flatMenus?.[0].newWindow).toBe(true);
    expect(store.treeMenus?.[0].newWindow).toBe(true);
  });

  it.each([
    ['null', null],
    ['空数组', []],
  ])('允许 %s 空菜单数据并标记菜单已加载', async (_label, rows) => {
    state.rows = rows as Record<string, unknown>[] | null;

    const store = useMenuStore();
    await store.fetchMenuAsync();

    expect(store.hasMenus).toBe(true);
    expect(store.flatMenus).toEqual([]);
    expect(store.treeMenus).toEqual([]);
  });

  it('按路由路径查菜单：兼容 ~/ 前缀与 query/hash', () => {
    const store = useMenuStore();
    store.setFlatMenus([
      { id: '6', name: 'Role', path: '~/Admin/Role', title: '角色' },
      { id: '7', name: 'User', path: '/Admin/User', title: '用户' },
    ]);

    expect(store.findMenuByPath('/Admin/Role')?.title).toBe('角色');
    expect(store.findMenuByPath('/Admin/Role?page=2#top')?.title).toBe('角色');
    expect(store.findMenuByPath('/Admin/User')?.title).toBe('用户');
    expect(store.findMenuByPath('/Admin/NotExists')).toBeUndefined();
  });
});
