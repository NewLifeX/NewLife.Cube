import { ref, shallowRef, computed, markRaw, type Component } from 'vue';
import i18n from '../i18n';
import TopMenuLayout from '../layouts/TopMenu/index.vue';
import CyberLayout from '../layouts/CyberLayout/index.vue';
import MainLayout from '../layouts/MainLayout/index.vue';
import ConsoleLayout from '../layouts/ConsoleLayout/index.vue';

/**
 * 布局选项描述
 */
export interface LayoutOption {
  id: string;
  label: string;
  icon: string;
  description?: string;
  component: Component;
}

export const STORAGE_KEY = 'cube-layout';

/**
 * 内置布局列表（模块级常量，HMR 不会改变定义）
 */
export const BUILT_IN_LAYOUTS: LayoutOption[] = [
  {
    id: 'top-menu',
    get label() {
      return i18n.global.t('layout.topMenu');
    },
    icon: '⊟',
    get description() {
      return i18n.global.t('layout.topMenuDesc');
    },
    component: markRaw(TopMenuLayout),
  },
  {
    id: 'cyber',
    get label() {
      return i18n.global.t('layout.cyber');
    },
    icon: '◉',
    get description() {
      return i18n.global.t('layout.cyberDesc');
    },
    component: markRaw(CyberLayout),
  },
  {
    id: 'mix',
    get label() {
      return i18n.global.t('layout.mix');
    },
    icon: '▦',
    get description() {
      return i18n.global.t('layout.mixDesc');
    },
    component: markRaw(MainLayout),
  },
  {
    id: 'console',
    get label() {
      return i18n.global.t('layout.console');
    },
    icon: '▤',
    get description() {
      return i18n.global.t('layout.consoleDesc');
    },
    component: markRaw(ConsoleLayout),
  },
];

// 模块级响应式状态
export const registeredLayouts = shallowRef<LayoutOption[]>(BUILT_IN_LAYOUTS);
export const currentLayoutId = ref<string>('');

// 计算当前布局组件
const currentLayout = computed<LayoutOption | undefined>(() =>
  registeredLayouts.value.find((l) => l.id === currentLayoutId.value),
);

export const currentComponent = computed<Component | undefined>(
  () => currentLayout.value?.component,
);

// 从 localStorage 恢复布局选择
function restoreLayoutSelection() {
  const stored = localStorage.getItem(STORAGE_KEY);
  const valid = stored && registeredLayouts.value.some((l) => l.id === stored);
  currentLayoutId.value = valid ? stored! : (registeredLayouts.value[0]?.id ?? '');
}

// 初始化时恢复布局选择
restoreLayoutSelection();

/**
 * 注册自定义布局
 *
 * 将新布局添加到 registeredLayouts 中，
 * 并支持设为当前布局。
 *
 * @param option - 布局选项
 * @param setAsCurrent - 是否立即切换为该布局（默认 false）
 *
 * @example
 * ```typescript
 * import { registerLayout } from '@newlifex/cube-vue/core/composables/useLayout';
 * import AuroraLayout from './layouts/AuroraLayout/index.vue';
 *
 * registerLayout({
 *   id: 'aurora',
 *   label: '极光蓝绿',
 *   icon: '◉',
 *   description: '极光蓝绿风格布局',
 *   component: AuroraLayout,
 * }, true);
 * ```
 */
export function registerLayout(option: LayoutOption, setAsCurrent = false): void {
  // 避免重复注册
  const existIdx = registeredLayouts.value.findIndex((l) => l.id === option.id);
  if (existIdx >= 0) {
    const list = [...registeredLayouts.value];
    list[existIdx] = { ...option, component: markRaw(option.component) };
    registeredLayouts.value = list;
  } else {
    registeredLayouts.value = [...registeredLayouts.value, { ...option, component: markRaw(option.component) }];
  }

  if (setAsCurrent) {
    currentLayoutId.value = option.id;
    localStorage.setItem(STORAGE_KEY, option.id);
  }
}

/**
 * 模块级 setLayout，供外部在 setup 外使用
 */
export function setLayout(id: string): void {
  if (!registeredLayouts.value.some((l) => l.id === id)) return;
  currentLayoutId.value = id;
  localStorage.setItem(STORAGE_KEY, id);
}

/**
 * 布局组合式函数
 * 在 Topnav / RootLayout 等组件中使用
 */
export function useLayout() {
  function setLayoutFromHook(id: string): void {
    setLayout(id);
  }

  // 返回数组而非 ref，模板中 Vue 会自动处理
  return {
    layouts: registeredLayouts,
    currentLayoutId,
    currentLayout,
    currentComponent,
    setLayout: setLayoutFromHook,
  };
}
