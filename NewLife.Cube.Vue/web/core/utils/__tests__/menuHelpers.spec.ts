import { describe, expect, it } from 'vitest';
import { filterVisibleMenuTree, getDefaultExpandedMenuId, isHomePath } from '../menuHelpers';
import type { TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';

const menu = (id: string, visible?: boolean, children?: TreeMenuItem[]): TreeMenuItem =>
  ({ id, name: id, path: `/${id}`, visible, children }) as TreeMenuItem;

const item = (id: string, path: string): TreeMenuItem => ({ id, name: id, path }) as TreeMenuItem;

describe('isHomePath', () => {
  it('识别后台首页路径（忽略大小写）', () => {
    expect(isHomePath('/admin/dashboard')).toBe(true);
    expect(isHomePath('/Admin/Index')).toBe(true);
    expect(isHomePath('/Admin/User')).toBe(false);
    expect(isHomePath(undefined)).toBe(false);
  });
});

describe('getDefaultExpandedMenuId', () => {
  it('首页时返回第一个有可见子菜单的分组', () => {
    const tree = [
      item('Dashboard', '/Admin/Dashboard'),
      menu('Admin', true, [item('User', '/Admin/User')]),
      menu('Cube', true, [item('App', '/Cube/App')]),
    ];

    expect(getDefaultExpandedMenuId(tree, item('Dashboard', '/Admin/Dashboard'))).toBe('Admin');
  });

  it('跳过隐藏分组', () => {
    const tree = [menu('Hidden', false, [item('X', '/X')]), menu('Cube', true, [item('App', '/Cube/App')])];

    expect(getDefaultExpandedMenuId(tree, item('Home', '/'))).toBe('Cube');
  });

  it('非首页不默认展开', () => {
    const tree = [menu('Admin', true, [item('User', '/Admin/User')])];

    expect(getDefaultExpandedMenuId(tree, item('User', '/Admin/User'))).toBeNull();
  });

  it('首页没有分组时返回 null', () => {
    expect(getDefaultExpandedMenuId([item('Dashboard', '/Admin/Dashboard')], item('Dashboard', '/Admin/Dashboard'))).toBeNull();
  });
});

describe('filterVisibleMenuTree', () => {
  it('隐藏菜单不进入导航，但仍保留在原始数据中（用于注册路由）', () => {
    const tree = [menu('Admin', true, [menu('User', true), menu('MailConfig', false)])];

    const nav = filterVisibleMenuTree(tree);

    expect(nav.map((m) => m.id)).toEqual(['Admin']);
    expect(nav[0].children?.map((m) => m.id)).toEqual(['User']);
    // 入参不被修改：隐藏菜单仍在，路由注册依赖它
    expect(tree[0].children?.map((m) => m.id)).toEqual(['User', 'MailConfig']);
  });

  it('visible 缺省视为可见', () => {
    const tree = [menu('Test', undefined), menu('Hidden', false)];

    expect(filterVisibleMenuTree(tree).map((m) => m.id)).toEqual(['Test']);
  });

  it('隐藏父菜单同时隐藏其子树', () => {
    const tree = [menu('Root', false, [menu('Child', true)])];

    expect(filterVisibleMenuTree(tree)).toEqual([]);
  });
});
