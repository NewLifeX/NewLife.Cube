import { readonly, ref, type InjectionKey, type Ref } from 'vue';

/**
 * 工作台专注操作（Focus workspace）模式。
 *
 * 列表页已改用 `useListOverview` 按页面折叠大卡片概览；本状态仅服务于工作台，
 * 同一个标签页内工作台保留两种展示密度：
 * - 舒展态（默认）：保留页头说明、概览卡片等上下文；
 * - 专注态：收起非操作概览，把空间还给筛选、表格、工作区部件。
 *
 * 偏好只写入当前标签页的 `sessionStorage['cube-focus-mode']`：'1' 为专注态，
 * '0' 或不存在为舒展态。存储不可用时（隐私模式 / SSR）静默退回内存状态。
 */
export const FOCUS_MODE_STORAGE_KEY = 'cube-focus-mode';

/**
 * 专注态会收起的概览区容器 id。
 *
 * 列表条目的 ID 仅为兼容旧导出保留，v2.7 后不再由列表消费。
 */
export const FOCUS_OVERVIEW_IDS = {
  listHeader: 'cube-list-header-overview',
  listCards: 'cube-list-overview',
  listInline: 'cube-list-overview-inline',
  listBelow: 'cube-list-overview-below',
  workbenchHero: 'workbench-hero-overview',
  workbenchKpis: 'workbench-kpis',
} as const;

/** CubeTable 向页头提供当前页实际渲染的概览区 id，避免 aria-controls 指向不存在的元素。 */
export const focusOverviewIdsKey: InjectionKey<Ref<string[]>> = Symbol('cube-focus-overview-ids');

function readStoredFocusMode(): boolean {
  if (typeof window === 'undefined') return false;
  try {
    return window.sessionStorage.getItem(FOCUS_MODE_STORAGE_KEY) === '1';
  } catch {
    // 隐私模式或存储被禁用：退回内存状态（默认舒展）。
    return false;
  }
}

/** 当前标签页的专注态；仅本标签页内共享，不写服务端，也不写长期本地偏好。 */
const focusMode = ref(readStoredFocusMode());
const activeFocusMode = readonly(focusMode);

function persistFocusMode(active: boolean): void {
  if (typeof window === 'undefined') return;
  try {
    window.sessionStorage.setItem(FOCUS_MODE_STORAGE_KEY, active ? '1' : '0');
  } catch {
    // 存储不可用时只在本次页面生命周期内保留内存状态。
  }
}

/** 设置专注态，并写入当前标签页的会话存储。 */
export function setFocusMode(active: boolean): void {
  focusMode.value = active;
  persistFocusMode(active);
}

/** 读取与切换专注态；供工作台及仍需要该状态的调用方使用。 */
export function useFocusMode() {
  return {
    active: activeFocusMode,
    toggle: () => setFocusMode(!focusMode.value),
    setActive: setFocusMode,
  };
}
