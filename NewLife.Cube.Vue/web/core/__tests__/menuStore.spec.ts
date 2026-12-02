import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

const state = vi.hoisted(() => ({ rows: [] as Record<string, unknown>[] }));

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
});
