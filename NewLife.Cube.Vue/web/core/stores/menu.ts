import { defineStore } from 'pinia';
import { getConfig } from '@newlifex/cube-vue/core/configure';
import { getDataByKey } from '../utils/common';
import { normalizeMenuUrl } from '../utils/url';
import { type AxiosRequestConfig } from 'axios';
import request from '../utils/request';

export interface FlatMenuItem {
  id: string;
  name: string;
  path: string;
  title?: string;
  /** 菜单备注（描述），用于列表页头右侧说明 */
  remark?: string;
  icon?: string;
  sort?: number;
  parentId?: string | null;
  visible?: boolean;
  /** 是否参与菜单搜索。false 表示页面只能从业务入口进入（如租户成员） */
  searchable?: boolean;
  /** 新窗口打开（Menu.NewWindow）。为真时 SPA 不做前端路由，直接打开服务端页面 */
  newWindow?: boolean;
  active?: boolean;
  /** 拼音全拼。后端按库中源文显示名计算，用于菜单搜索 */
  pinYin?: string;
  /** 拼音首字母。后端按库中源文显示名计算，用于菜单搜索 */
  initials?: string;
}

export interface TreeMenuItem {
  id: string;
  name: string;
  path: string;
  title?: string;
  /** 菜单备注（描述），用于列表页头右侧说明 */
  remark?: string;
  icon?: string;
  sort?: number;
  parentId?: string | null;
  parentMenu?: TreeMenuItem;
  children?: TreeMenuItem[];
  visible?: boolean;
  /** 是否参与菜单搜索。false 表示页面只能从业务入口进入（如租户成员） */
  searchable?: boolean;
  /** 新窗口打开（Menu.NewWindow）。为真时 SPA 不做前端路由，直接打开服务端页面 */
  newWindow?: boolean;
  active?: boolean;
  /** 拼音全拼。后端按库中源文显示名计算，用于菜单搜索 */
  pinYin?: string;
  /** 拼音首字母。后端按库中源文显示名计算，用于菜单搜索 */
  initials?: string;
}

/** 平铺菜单转换成树形菜单 */
export function convertFlatMenuToTreeMenu(flatMenu: FlatMenuItem[]): TreeMenuItem[] {
  const menuMap: { [id: string]: TreeMenuItem; } = {};

  // Create a map of menu items using their IDs as keys
  flatMenu.forEach((item) => {
    menuMap[item.id] = item;
  });

  const treeMenu: TreeMenuItem[] = [];

  // Iterate over the flat menu items and build the tree menu
  flatMenu.forEach((item) => {
    const menuItem = menuMap[item.id];

    if (item.parentId) {
      const parentItem = menuMap[item.parentId];
      if (parentItem) {
        parentItem.children = parentItem.children || [];
        parentItem.children.push(menuItem);
        menuItem.parentMenu = parentItem;
      }
    } else {
      treeMenu.push(menuItem);
    }
  });

  return treeMenu;
}

/** 树形菜单转换成平铺菜单 */
export function convertTreeMenuToFlatMenu(
  treeMenuList: TreeMenuItem[],
  parentMenu?: TreeMenuItem,
): FlatMenuItem[] {
  const flatMenu: FlatMenuItem[] = [];

  const flatten = (menuList: TreeMenuItem[], parentMenu2?: TreeMenuItem) => {
    menuList.forEach((item) => {
      item.parentMenu = parentMenu2;
      flatMenu.push(item);
      if (item.children) {
        flatten(item.children, item);
      }
    });
  };

  flatten(treeMenuList, parentMenu);

  return flatMenu;
}

/** 将菜单数据按照配置的字段名称进行转换，支持平铺数据和树形数据 */
const covertMenu = (list: Record<string, unknown>[]): TreeMenuItem[] => {
  const menuConfig = getConfig().menu;

  const convertItem = (item: Record<string, unknown>): TreeMenuItem | null => {
    // 隐藏菜单（visible=false）照常保留：它仍需要注册路由（隐藏页可被链接/其它页面跳转打开），
    // 导航渲染处按 visible 过滤；菜单搜索包含隐藏菜单（设置页等隐藏页可被搜到并直达）。
    // 后端 BuildMenuTree 同样保留隐藏菜单下发。
    const children = item[menuConfig.childrenField] as Record<string, unknown>[] | undefined;
    return {
      id: item[menuConfig.idField] as string,
      parentId: item[menuConfig.parentField] as string | null,
      name: item[menuConfig.nameField] as string,
      path: item[menuConfig.pathField] as string,
      title: item[menuConfig.titleField] as string,
      remark: item['remark'] as string | undefined,
      icon: item[menuConfig.iconField] as string,
      sort: item[menuConfig.sortField] as number,
      visible: item[menuConfig.visibleField as string] as boolean | undefined,
      // 是否参与菜单搜索由 /Cube/MenuTree 固定下发（MenuAttribute.Searchable），不参与可配置字段映射
      searchable: item['searchable'] === false ? false : undefined,
      // 新窗口由 /Cube/MenuTree 固定下发（MenuItem.NewWindow），不参与可配置字段映射
      newWindow: item['newWindow'] === true,
      // 拼音字段由 Cube 菜单树固定下发（/Cube/MenuTree），不参与可配置字段映射
      pinYin: item['pinYin'] as string,
      initials: item['initials'] as string,
      children: children ? covertMenu(children).filter(Boolean) as TreeMenuItem[] : undefined,
    };
  };

  return list.map(convertItem).filter(Boolean) as TreeMenuItem[];
};

const getTopLevelMenu = (menu: TreeMenuItem) => {
  if (menu.parentMenu) {
    return getTopLevelMenu(menu.parentMenu);
  }
  return menu;
};

export const useMenuStore = defineStore('menu', {
  state: () => ({
    /** 平铺菜单  */
    flatMenus: undefined as Array<FlatMenuItem> | undefined,
    /** 树形菜单 */
    treeMenus: undefined as Array<TreeMenuItem> | undefined,
    activeMenu: undefined as TreeMenuItem | undefined,
    loading: false,
    /** 菜单路由是否已注册 */
    routesRegistered: false,
  }),
  getters: {
    hasMenus: (state) =>
      state.flatMenus !== undefined &&
      state.treeMenus !== undefined,
    topLevelActiveMenu: (state) => {
      return state.activeMenu && getTopLevelMenu(state.activeMenu);
    },
  },
  actions: {
    setFlatMenus(data: Array<FlatMenuItem>) {
      this.flatMenus = data;
      this.treeMenus = convertFlatMenuToTreeMenu(data);
    },
    setTreeMenus(data: Array<TreeMenuItem>) {
      this.treeMenus = data;
      this.flatMenus = convertTreeMenuToFlatMenu(data);
    },
    setActiveMenu(menu: TreeMenuItem) {
      this.activeMenu = menu;
    },
    /**
     * 按当前前端路由路径查找对应菜单。
     *
     * 菜单里保存的是后端原始 URL（可能带 `~/` 前缀），当前路由路径则按配置的命名风格生成；
     * 两边统一归一化后只比较路径部分，忽略 query/hash，避免因命名风格或查询参数不同而失配。
     *
     * @param path 当前路由路径
     * @returns 匹配的菜单项；菜单未加载或找不到时返回 undefined
     */
    findMenuByPath(path: string) {
      if (!path) return undefined;

      const { router: { routeNamingStyle } } = getConfig();
      const target = path.split(/[?#]/)[0];
      return this.flatMenus?.find((item) => {
        if (!item.path) return false;
        return normalizeMenuUrl(item.path, routeNamingStyle).split(/[?#]/)[0] === target;
      });
    },
    setActiveMenuByPath(path: string) {
      // 高亮匹配须与路由命名风格一致：flatMenus 存的是后端原始 URL（PascalCase），
      // 而传入 path 是按配置风格归一化后的当前路由路径。pascal 下两边同值恰好相等；
      // kebab 等风格下若直接精确比较会失配、导致左侧高亮丢失，故先按同一风格归一化再比。
      const activeMenu = this.findMenuByPath(path);
      this.setActiveMenu(activeMenu as TreeMenuItem);
    },
    /** 标记路由已注册 */
    markRoutesRegistered() {
      this.routesRegistered = true;
    },
    /** 重置路由注册状态（用于重新登录时） */
    resetRoutesRegistered() {
      this.routesRegistered = false;
    },
    async fetchMenuAsync() {
      if (this.loading) return;
      this.loading = true;
      // 如果没有菜单信息，则获取菜单信息
      if (!this.hasMenus) {
        try {
          const config = getConfig();
          const menuConfig = config.menu;
          const getMenuAxiosConfig = menuConfig.getMenuAxiosConfig;

          // 处理不同类型的 getMenuAxiosConfig
          const processMenuRequestAsync = async (requestConfig: AxiosRequestConfig) => {
            try {
              const res = await request(requestConfig);
              if (!res) {
                throw new Error('Failed to get menu data');
              }

              const data = getDataByKey(res as never, menuConfig.dataKey);

              // null/undefined 与空数组都表示无菜单，不是菜单接口失败。
              // 写入空数组并标记菜单已加载，避免路由守卫反复请求。
              if (data == null) {
                if (menuConfig.isMenuTree) {
                  this.setTreeMenus([]);
                } else {
                  this.setFlatMenus([]);
                }
              } else {
                if (menuConfig.isMenuTree) {
                  const convertedData = covertMenu(data as Record<string, unknown>[]);
                  this.setTreeMenus(convertedData);
                } else {
                  const convertedData = covertMenu(data as Record<string, unknown>[]);
                  // 转换树形菜单为平铺菜单
                  this.setFlatMenus(convertTreeMenuToFlatMenu(convertedData));
                }
              }
              this.setActiveMenuByPath(window.location.pathname);
            } catch (error) {
              console.error('Failed to get menus:', error);
              throw error;
            }
          };

          // 根据类型执行不同操作
          if (typeof getMenuAxiosConfig === 'function') {
            const configResult = getMenuAxiosConfig();
            if (configResult instanceof Promise) {
              // 处理返回 Promise 类型的配置
              await processMenuRequestAsync(await configResult);
            } else {
              await processMenuRequestAsync(configResult);
            }
          } else {
            // 处理直接配置对象
            await processMenuRequestAsync(getMenuAxiosConfig);
          }
        } catch (error) {
          console.error('Failed to load menu configuration:', error);
        } finally {
          // 增加延时，避免下面的赋值触发更新再次请求
          setTimeout(() => {
            this.loading = false;
          }, 1000);
        }
      } else {
        this.loading = false;
      }
    },
  },
});
