import { readonly, ref, toValue, watch, type MaybeRefOrGetter } from 'vue';

/** 每个列表页各自记住大卡片概览的折叠状态；默认展开。 */
export const LIST_OVERVIEW_STORAGE_PREFIX = 'cube-list-overview:';

let overviewIdSeed = 0;

/** 为当前实例生成唯一的概览区/触发按钮 DOM id。 */
export function nextListOverviewId(): string {
  overviewIdSeed += 1;
  return `cube-list-overview-${overviewIdSeed}`;
}

function readCollapsed(key: string, fallback: boolean): boolean {
  if (!key || typeof window === 'undefined') return fallback;
  try {
    return window.localStorage.getItem(`${LIST_OVERVIEW_STORAGE_PREFIX}${key}`) === '1';
  } catch {
    return fallback;
  }
}

function persistCollapsed(key: string, collapsed: boolean): void {
  if (!key || typeof window === 'undefined') return;
  try {
    window.localStorage.setItem(`${LIST_OVERVIEW_STORAGE_PREFIX}${key}`, collapsed ? '1' : '0');
  } catch {
    // 隐私模式或存储禁用时只在当前页面生命周期内保留状态。
  }
}

/**
 * 按页面保存概览折叠状态。
 *
 * @param key 当前页面的稳定标识（通常为路由路径），变化时重新读取
 * @param defaultCollapsed 用户尚未选择时的默认值
 */
export function useListOverview(key: MaybeRefOrGetter<string>, defaultCollapsed = false) {
  const currentKey = () => toValue(key);
  const collapsed = ref(readCollapsed(currentKey(), defaultCollapsed));

  watch(
    () => toValue(key),
    (next) => {
      collapsed.value = readCollapsed(next, defaultCollapsed);
    },
  );

  function setCollapsed(value: boolean): void {
    collapsed.value = value;
    persistCollapsed(currentKey(), value);
  }

  return {
    collapsed: readonly(collapsed),
    setCollapsed,
    toggle: () => setCollapsed(!collapsed.value),
  };
}
