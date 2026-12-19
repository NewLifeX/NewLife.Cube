import { ref, shallowRef, computed, markRaw, type Component } from 'vue';
import VueLayout from '../layouts/VueLayout/index.vue';
import i18n from '../i18n';

/**
 * 布局选项描述。
 *
 * 新 Vue 皮肤采用固定 UX 的统一壳层：旧 TopMenu / Cyber / Mix / Console
 * 四套布局不再作为内置可选布局，避免同一份皮肤出现四套导航与尺寸。
 * 仍保留 registerLayout 扩展点，供外部应用注册自己的整页工作区。
 */
export interface LayoutOption {
  id: string;
  label: string;
  icon: string;
  description?: string;
  component: Component;
}

export const STORAGE_KEY = 'cube-layout';

export const BUILT_IN_LAYOUTS: LayoutOption[] = [
  {
    id: 'vue',
    get label() { return i18n.global.t('layout.vueShell'); },
    icon: '◈',
    get description() { return i18n.global.t('layout.vueShellDescription'); },
    component: markRaw(VueLayout),
  },
];

// 模块级响应式状态
export const registeredLayouts = shallowRef<LayoutOption[]>(BUILT_IN_LAYOUTS);
export const currentLayoutId = ref<string>('');

const currentLayout = computed<LayoutOption | undefined>(() =>
  registeredLayouts.value.find((item) => item.id === currentLayoutId.value),
);

export const currentComponent = computed<Component | undefined>(() => currentLayout.value?.component);

/** 从本地恢复布局；旧的四套布局值不再合法，自动回到统一壳层。 */
function restoreLayoutSelection() {
  let stored: string | null = null;
  try {
    stored = localStorage.getItem(STORAGE_KEY);
  } catch {
    stored = null;
  }
  const valid = stored && registeredLayouts.value.some((item) => item.id === stored);
  currentLayoutId.value = valid ? stored! : (registeredLayouts.value[0]?.id ?? '');
}

restoreLayoutSelection();

/** 注册自定义布局（外部扩展点，不改变统一壳层的默认行为）。 */
export function registerLayout(option: LayoutOption, setAsCurrent = false): void {
  const index = registeredLayouts.value.findIndex((item) => item.id === option.id);
  if (index >= 0) {
    const next = [...registeredLayouts.value];
    next[index] = { ...option, component: markRaw(option.component) };
    registeredLayouts.value = next;
  } else {
    registeredLayouts.value = [...registeredLayouts.value, { ...option, component: markRaw(option.component) }];
  }

  if (setAsCurrent) {
    currentLayoutId.value = option.id;
    try {
      localStorage.setItem(STORAGE_KEY, option.id);
    } catch {
      // 存储不可用时仅本次会话生效。
    }
  }
}

export function setLayout(id: string): void {
  if (!registeredLayouts.value.some((item) => item.id === id)) return;
  currentLayoutId.value = id;
  try {
    localStorage.setItem(STORAGE_KEY, id);
  } catch {
    // 存储不可用时仅本次会话生效。
  }
}

export function useLayout() {
  return {
    layouts: registeredLayouts,
    currentLayoutId,
    currentLayout,
    currentComponent,
    setLayout,
  };
}
