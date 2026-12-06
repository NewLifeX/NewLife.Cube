import { describe, expect, it } from 'vitest';
import { isSearchableMenu, searchMenus } from '@newlifex/cube-vue/core/utils/menuSearch';
import type { FlatMenuItem } from '@newlifex/cube-vue/core/stores/menu';

/** 构造一条平铺菜单 */
function menu(overrides: Partial<FlatMenuItem> = {}): FlatMenuItem {
  return {
    id: '1',
    name: 'TenantUser',
    path: '/Admin/TenantUser',
    title: '租户关系',
    ...overrides,
  };
}

describe('菜单搜索与 searchable 门禁', () => {
  it('searchable=false 的菜单不参与搜索与最近访问', () => {
    const item = menu({ searchable: false });
    expect(isSearchableMenu(item)).toBe(false);
    expect(searchMenus([item], '租户')).toHaveLength(0);
  });

  it('未声明 searchable 的隐藏菜单仍参与搜索', () => {
    const item = menu({ visible: false });
    expect(isSearchableMenu(item)).toBe(true);
    expect(searchMenus([item], '租户')).toHaveLength(1);
  });

  it('无路径的分类节点不参与搜索', () => {
    expect(isSearchableMenu(menu({ path: '' }))).toBe(false);
  });
});
