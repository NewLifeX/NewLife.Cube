import { markRaw, type Component } from 'vue';
import * as ElementPlusIcons from '@element-plus/icons-vue';

/** 把菜单 icon 字符串解析成 Element Plus 图标。fa- 图标留给字体，这里不猜测 */
export function resolveMenuIcon(iconName?: string): Component | null {
  if (!iconName || iconName.startsWith('fa')) return null;
  const direct = iconName as keyof typeof ElementPlusIcons;
  if (ElementPlusIcons[direct]) return markRaw(ElementPlusIcons[direct]);
  const pascal = iconName
    .replace(/[-_]/g, ' ')
    .replace(/\b\w/g, (char) => char.toUpperCase())
    .replace(/\s/g, '');
  const named = pascal as keyof typeof ElementPlusIcons;
  return ElementPlusIcons[named] ? markRaw(ElementPlusIcons[named]) : null;
}
