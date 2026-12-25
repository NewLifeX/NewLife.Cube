import { defineStore } from 'pinia';
import { type RouteLocationNormalized, type Router } from 'vue-router';

/**
 * 标签页数据结构
 */
export interface TabItem {
  /** 唯一标识（由 path + query hash 生成） */
  id: string;
  /** 路由路径（不含 query） */
  path: string;
  /** 完整路径（含 query 和 hash） */
  fullPath: string;
  /** 标签标题 */
  title: string;
  /** 图标 */
  icon?: string;
  /** 路由 query 参数（支持主从过滤等场景） */
  query?: Record<string, unknown>;
  /** 是否可关闭（首页标签不可关闭） */
  closable: boolean;
}

const STORAGE_KEY = 'cube-tabs';

function buildTabId(route: RouteLocationNormalized): string {
  const queryStr = JSON.stringify(route.query || {});
  return route.path + (queryStr !== '{}' ? `?${queryStr}` : '');
}

/**
 * 从 sessionStorage 恢复标签列表
 */
function restoreTabs(): TabItem[] {
  try {
    const stored = sessionStorage.getItem(STORAGE_KEY);
    if (stored) {
      return JSON.parse(stored) as TabItem[];
    }
  } catch {
    // ignore
  }
  return [];
}

/**
 * 保存标签列表到 sessionStorage
 */
function saveTabs(tabs: TabItem[]) {
  try {
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(tabs));
  } catch {
    // ignore
  }
}

/**
 * 解析页签标题：使用路由的本地化标题，未声明时退回路径。
 *
 * 不以内部路由名兜底，避免把 `admin-role` 这类标识直接展示给用户。
 *
 * @param route 路由对象（或解析后的路由）
 * @returns 用于页签的标题
 */
function resolveTabTitle(
  route: Pick<RouteLocationNormalized, 'path' | 'meta'>,
): string {
  const metaTitle = typeof route.meta?.title === 'string' ? route.meta.title.trim() : '';
  return metaTitle || route.path;
}

export const useTabsStore = defineStore('tabs', {
  state: () => ({
    tabs: restoreTabs(),
    activeTabId: '' as string,
    /** 路由视图的刷新计数；递增后由 App.vue 的路由出口重建当前页面 */
    refreshVersion: 0,
  }),

  getters: {
    activeTab: (state) => state.tabs.find((t) => t.id === state.activeTabId),
    /** 首页标签（第一个或固定 '/' 的标签） */
    homeTab: (state) => state.tabs.find((t) => t.path === '/' || t.path === '/home'),
    /** 标签数量（用于 badge 显示） */
    tabCount: (state) => state.tabs.length,
  },

  actions: {
    /** 固定首页在首位，保留当前业务页的激活状态。 */
    ensureHome(title: string) {
      const home = this.homeTab;
      if (home && this.tabs[0] === home) return;
      if (home) this.tabs.splice(this.tabs.indexOf(home), 1);
      this.tabs.unshift(home ?? { id: '/', path: '/', fullPath: '/', title, closable: false });
      saveTabs(this.tabs);
    },

    /**
     * 根据路由对象添加标签
     * 如果已存在则激活，不存在则追加
     */
    addTab(route: RouteLocationNormalized) {
      const id = buildTabId(route);
      const existing = this.tabs.find((t) => t.id === id);
      const title = resolveTabTitle(route);
      const icon = route.meta?.icon as string | undefined;

      if (existing) {
        // 更新标题（菜单名、语言可能变化）
        existing.title = title;
        if (icon) existing.icon = icon;
        existing.fullPath = route.fullPath;
        existing.query = route.query as Record<string, unknown>;
        this.activeTabId = id;
        saveTabs(this.tabs);
        return;
      }

      const isHome = route.path === '/' || route.path === '/home';

      const tab: TabItem = {
        id,
        path: route.path,
        fullPath: route.fullPath,
        title,
        icon,
        query: route.query as Record<string, unknown>,
        closable: !isHome,
      };

      this.tabs.push(tab);
      this.activeTabId = id;
      saveTabs(this.tabs);
    },

    /**
     * 按当前路由元信息刷新所有页签标题。
     *
     * 页签会从 sessionStorage 恢复，旧标题可能是内部路由名；菜单标题也会随界面语言
     * 由后端下发并合并进路由 meta。菜单与路由就绪后统一重算，避免未激活的标签继续显示旧标题。
     *
     * @param router Vue Router 实例，用于解析页签对应的路由元信息
     */
    refreshTitles(router: Router) {
      let changed = false;

      for (const tab of this.tabs) {
        const resolved = router.resolve(tab.fullPath || tab.path);
        const title = resolveTabTitle(resolved);
        if (title !== tab.title) {
          tab.title = title;
          changed = true;
        }
      }

      if (changed) saveTabs(this.tabs);
    },

    /**
     * 关闭指定标签，返回应该激活的标签 id
     */
    closeTab(tabId: string): string | null {
      const idx = this.tabs.findIndex((t) => t.id === tabId);
      if (idx === -1) return null;

      const tab = this.tabs[idx];
      if (!tab.closable) return null;

      this.tabs.splice(idx, 1);

      // 如果关闭的是激活标签，切换到相邻标签
      if (this.activeTabId === tabId) {
        const next = this.tabs[Math.min(idx, this.tabs.length - 1)];
        this.activeTabId = next?.id || '';
        saveTabs(this.tabs);
        return this.activeTabId || null;
      }

      saveTabs(this.tabs);
      return null;
    },

    /**
     * 关闭其他标签，只保留当前和首页
     */
    closeOthers(tabId: string) {
      const home = this.tabs.find((t) => !t.closable);
      this.tabs = this.tabs.filter(
        (t) => !t.closable || t.id === tabId,
      );
      if (!this.tabs.some((t) => t.id === tabId) && tabId) {
        // 被关闭了，激活首页
        this.activeTabId = home?.id || this.tabs[0]?.id || '';
      } else {
        this.activeTabId = tabId;
      }
      saveTabs(this.tabs);
    },

    /**
     * 关闭全部标签（保留首页）
     */
    closeAll() {
      const home = this.tabs.find((t) => !t.closable);
      this.tabs = home ? [home] : [];
      this.activeTabId = home?.id || '';
      saveTabs(this.tabs);
    },

    /**
     * 请求重建当前页面视图（保留标签与会话状态）
     */
    refreshCurrentTab() {
      this.refreshVersion += 1;
    },

    /**
     * 设置激活标签
     */
    setActive(tabId: string) {
      if (this.tabs.some((t) => t.id === tabId)) {
        this.activeTabId = tabId;
        saveTabs(this.tabs);
      }
    },

    /**
     * 根据 fullPath 查找标签
     */
    findByFullPath(fullPath: string): TabItem | undefined {
      return this.tabs.find((t) => t.fullPath === fullPath);
    },
  },
});
