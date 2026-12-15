import * as ElementPlusIconsVue from '@element-plus/icons-vue';
import type { Component } from 'vue';
import type { TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import { isChildMenu } from '@newlifex/cube-vue/core/utils/menuHelpers';

/** 菜单显示名：title 优先于 name */
export function menuTitleOf(menu: TreeMenuItem): string {
  return menu.title || menu.name || '';
}

/** 图标名 → Element Plus 图标组件（兼容 kebab / snake / PascalCase 三种写法） */
export function resolveMenuIcon(iconName: string | undefined, fallback: string): Component {
  const icons = ElementPlusIconsVue as unknown as Record<string, Component>;
  const fallbackIcon = icons[fallback] ?? icons.Document;
  if (!iconName) return fallbackIcon;
  if (icons[iconName]) return icons[iconName];
  const pascal = iconName
    .replace(/[-_]/g, ' ')
    .replace(/\b\w/g, (c) => c.toUpperCase())
    .replace(/\s/g, '');
  return icons[pascal] ?? fallbackIcon;
}

/** 递归过滤隐藏菜单 */
export function filterVisibleMenus(menus: TreeMenuItem[]): TreeMenuItem[] {
  return menus
    .filter((menu) => menu.visible !== false)
    .map((menu) => ({
      ...menu,
      children: menu.children ? filterVisibleMenus(menu.children) : undefined,
    }));
}

/** 可见子菜单 */
export function visibleChildren(menu: TreeMenuItem): TreeMenuItem[] {
  return (menu.children ?? []).filter((child) => child.visible !== false);
}

/** 是否有可见子菜单 */
export function hasVisibleChildren(menu: TreeMenuItem): boolean {
  return visibleChildren(menu).length > 0;
}

/**
 * 搜索过滤：父项命中保留全部子项；仅子项命中则保留该子项并强制展开。
 * 关键词为空时原样返回。
 */
export function filterMenuGroups(groups: TreeMenuItem[], keyword: string): TreeMenuItem[] {
  const query = keyword.trim().toLowerCase();
  if (!query) return groups;

  return groups
    .map((group) => {
      if (menuTitleOf(group).toLowerCase().includes(query)) return group;
      const hitChildren = visibleChildren(group).filter((child) => {
        if (menuTitleOf(child).toLowerCase().includes(query)) return true;
        return visibleChildren(child).some((leaf) =>
          menuTitleOf(leaf).toLowerCase().includes(query),
        );
      });
      if (!hitChildren.length) return null;
      return { ...group, children: hitChildren };
    })
    .filter((menu): menu is TreeMenuItem => menu !== null);
}

/** 菜单项是否处于激活态 */
export function isMenuActive(menu: TreeMenuItem, activeMenu?: TreeMenuItem): boolean {
  return activeMenu?.id === menu.id;
}

/** 菜单项（或其子孙）是否隶属于该分组 */
export function isUnderGroup(group: TreeMenuItem, activeMenu?: TreeMenuItem): boolean {
  return activeMenu ? isChildMenu(activeMenu, group) : false;
}

/** 面包屑：沿 activeMenu.parentMenu 反向指针链上溯 */
export function buildBreadcrumb(activeMenu?: TreeMenuItem): TreeMenuItem[] {
  const path: TreeMenuItem[] = [];
  let current: TreeMenuItem | undefined = activeMenu;
  while (current) {
    path.unshift(current);
    current = current.parentMenu ?? undefined;
  }
  return path;
}
