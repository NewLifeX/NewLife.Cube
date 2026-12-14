import { describe, expect, it } from 'vitest';
import type { TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import {
  buildBreadcrumb,
  filterMenuGroups,
  hasVisibleChildren,
  isMenuActive,
  isUnderGroup,
  visibleChildren,
} from './console.logic';

function menu(id: string, title: string, children?: TreeMenuItem[]): TreeMenuItem {
  return { id, name: title, title, path: `/${id}`, visible: true, children };
}

describe('ConsoleLayout 菜单逻辑', () => {
  it('过滤时保留命中分组及可见子菜单', () => {
    const group = menu('production', '生产管理', [
      menu('plan', '生产计划'),
      menu('quality', '质量检验'),
    ]);

    expect(filterMenuGroups([group], '检验').map((item) => item.id)).toEqual(['production']);
    expect(filterMenuGroups([group], '检验')[0].children?.map((item) => item.id)).toEqual(['quality']);
  });

  it('隐藏和可见子菜单按契约过滤', () => {
    const child = menu('visible', '可见');
    const hidden = { ...menu('hidden', '隐藏'), visible: false };

    expect(visibleChildren(menu('group', '分组', [child, hidden])).map((item) => item.id)).toEqual(['visible']);
    expect(hasVisibleChildren(menu('group', '分组', [hidden]))).toBe(false);
  });

  it('沿 parentMenu 链生成面包屑和祖先激活态', () => {
    const group = menu('production', '生产管理');
    const leaf = menu('plan', '生产计划');
    leaf.parentMenu = group;

    expect(buildBreadcrumb(leaf).map((item) => item.id)).toEqual(['production', 'plan']);
    expect(isUnderGroup(group, leaf)).toBe(true);
    expect(isMenuActive(leaf, leaf)).toBe(true);
  });
});
