import { computed, type ComputedRef } from 'vue';
import { useMenuStore, type TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';

/**
 * 表单页头 / 表单弹层页头共用的菜单面包屑。
 *
 * 单独挂载表单组件的单元测试不一定会安装 Pinia；拿不到菜单时降级为空数组，
 * 不能因为页头装饰性文案导致整个表单（含弹窗里的控件）都无法挂载。
 */
export function useFormBreadcrumbs(): ComputedRef<TreeMenuItem[]> {
  let store: ReturnType<typeof useMenuStore> | undefined;
  try {
    store = useMenuStore();
  } catch {
    store = undefined;
  }
  return computed(() => {
    const active = store?.activeMenu;
    if (!active) return [];
    const path: TreeMenuItem[] = [];
    let cur: TreeMenuItem | undefined = active;
    while (cur) {
      path.unshift(cur);
      cur = cur.parentMenu;
    }
    return path;
  });
}

/** 把菜单链拼成页头的分组路径，例如「系统管理 / 用户」。 */
export function formBreadcrumbText(items: TreeMenuItem[]): string {
  return items.map((item) => item.title || renderMenuTitle(item)).join(' / ');
}
