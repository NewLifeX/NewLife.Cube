/**
 * 页签右键菜单位置计算（纯逻辑）。
 */

/** 菜单在视口内的安全边距 */
export const TAB_MENU_GAP = 8;

/** 视口内的菜单位置 */
export interface TabMenuPoint {
  left: number;
  top: number;
}

/**
 * 将菜单位置收拢到视口内，优先保留鼠标所在的位置。
 *
 * @param x 鼠标横坐标
 * @param y 鼠标纵坐标
 * @param menuWidth 菜单实际宽度
 * @param menuHeight 菜单实际高度
 * @param viewportWidth 视口宽度
 * @param viewportHeight 视口高度
 * @param gap 视口安全边距
 * @returns 不超出视口的菜单位置
 */
export function clampTabMenuPosition(
  x: number,
  y: number,
  menuWidth: number,
  menuHeight: number,
  viewportWidth: number,
  viewportHeight: number,
  gap = TAB_MENU_GAP,
): TabMenuPoint {
  const maxLeft = Math.max(gap, viewportWidth - menuWidth - gap);
  const maxTop = Math.max(gap, viewportHeight - menuHeight - gap);

  return {
    left: Math.min(Math.max(x, gap), maxLeft),
    top: Math.min(Math.max(y, gap), maxTop),
  };
}
