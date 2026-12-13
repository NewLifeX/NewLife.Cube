import { type TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';

/**
 * 判断 childMenu 的祖先是否是parentMenu
 * @param childMenu 子菜单
 * @param parentMenu 父菜单
 * @returns 是否为子菜单
 */
export function isChildMenu(childMenu?: TreeMenuItem, parentMenu?: TreeMenuItem): boolean {
  if (!childMenu || !parentMenu) {
    return false;
  }

  if (parentMenu.id === childMenu.id) {
    return true;
  } else if (childMenu.parentMenu) {
    return isChildMenu(childMenu.parentMenu, parentMenu);
  }

  return false;
}

/**
 * 获取菜单的标题
 * @param menu 菜单项
 * @returns 菜单标题
 */
export function renderMenuTitle(menu: TreeMenuItem): string {
  const lastPathSegment = menu.path.split('/').filter(Boolean).pop() || '...';
  return menu.title || menu.name || lastPathSegment;
}

/**
 * 检查菜单是否有子菜单
 * @param menu 菜单项
 * @returns 是否有子菜单
 */
export function hasChildren(menu?: TreeMenuItem): boolean {
  return Boolean(menu?.children && menu.children.length > 0);
}

/**
 * 获取顶层菜单
 * @param menu 菜单项
 * @returns 顶层菜单
 */
export function getTopLevelMenu(menu: TreeMenuItem): TreeMenuItem {
  if (menu.parentMenu) {
    return getTopLevelMenu(menu.parentMenu);
  }
  return menu;
}

/**
 * 过滤掉隐藏菜单（visible=false），用于导航与全局搜索渲染。
 *
 * 隐藏菜单仍保留在 menuStore 中并参与路由注册（隐藏页可通过链接或其它页面跳转打开），
 * 只是不出现在菜单列表里。
 * @param menus 菜单树
 * @returns 过滤后的菜单树（不修改入参）
 */
/** 首页路径：这些页面属于「后台首页」，进入后最前面第一组菜单应默认展开（对齐 ACE） */
const HOME_PATHS = ['/', '/home', '/Admin/Index', '/Admin/Dashboard'];

/**
 * 是否属于后台首页
 * @param path 页面路径
 * @returns 是否为首页
 */
export function isHomePath(path?: string): boolean {
  if (!path) return false;
  return HOME_PATHS.some((p) => p.toLowerCase() === path.toLowerCase());
}

/**
 * 判断首页场景下应默认展开的菜单分组（对齐 ACE：访问后台首页时最前面第一组菜单默认展开）
 *
 * 首页不属于任何菜单节点，侧栏分组没有激活链路可自动展开，故取第一个有可见子菜单的分组。
 * 非首页返回 null，由激活菜单链路自行展开。
 * @param menus 菜单树（顶层）
 * @param activeMenu 当前激活菜单
 * @returns 需要默认展开的分组 ID
 */
export function getDefaultExpandedMenuId(
  menus: TreeMenuItem[],
  activeMenu?: TreeMenuItem,
): string | null {
  if (!isHomePath(activeMenu?.path)) return null;
  const group = filterVisibleMenuTree(menus).find((m) => (m.children?.length ?? 0) > 0);
  return group ? String(group.id) : null;
}

export function filterVisibleMenuTree(menus: TreeMenuItem[]): TreeMenuItem[] {
  const list: TreeMenuItem[] = [];
  for (const menu of menus) {
    if (menu.visible === false) continue;
    list.push(menu.children?.length
      ? { ...menu, children: filterVisibleMenuTree(menu.children) }
      : menu);
  }

  return list;
}
