import { onMounted, onUnmounted, ref, watch } from 'vue';
import { useSkinDensity } from '../../../composables/useSkinDensity';

/** 侧栏折叠偏好（仅本机）。 */
export const VUE_SIDEBAR_COLLAPSED_KEY = 'vue-sidebar-collapsed';

/** 移动端断点：≤992px 侧栏变为遮罩抽屉。 */
export const VUE_MOBILE_BREAKPOINT = 992;

/** 全局面板状态：顶栏「外观」按钮与 AppearanceDrawer 共享。 */
const appearanceOpen = ref(false);

function readCollapsed(): boolean {
  if (typeof localStorage === 'undefined') return false;
  try {
    return localStorage.getItem(VUE_SIDEBAR_COLLAPSED_KEY) === 'true';
  } catch {
    return false;
  }
}

function readMobile(): boolean {
  return typeof window !== 'undefined' && window.innerWidth <= VUE_MOBILE_BREAKPOINT;
}

/**
 * 新壳层的运行时状态：折叠、移动抽屉、外观抽屉。
 * 所有布局组件共用同一个实例；不把尺寸或状态写入主题。
 */
export function useVueShell() {
  const { elSize } = useSkinDensity();
  const collapsed = ref(readCollapsed());
  const isMobile = ref(readMobile());
  const mobileOpen = ref(false);

  watch(collapsed, (value) => {
    if (typeof localStorage === 'undefined') return;
    try {
      localStorage.setItem(VUE_SIDEBAR_COLLAPSED_KEY, String(value));
    } catch {
      // 忽略不可写存储。
    }
  });

  function toggleCollapsed() {
    collapsed.value = !collapsed.value;
  }

  function openMobile() {
    mobileOpen.value = true;
  }

  function closeMobile() {
    mobileOpen.value = false;
  }

  function toggleMobile() {
    mobileOpen.value = !mobileOpen.value;
  }

  function openAppearance() {
    appearanceOpen.value = true;
  }

  function closeAppearance() {
    appearanceOpen.value = false;
  }

  function syncViewport() {
    isMobile.value = window.innerWidth <= VUE_MOBILE_BREAKPOINT;
    if (!isMobile.value) mobileOpen.value = false;
  }

  onMounted(() => {
    syncViewport();
    window.addEventListener('resize', syncViewport, { passive: true });
  });

  onUnmounted(() => {
    window.removeEventListener('resize', syncViewport);
  });

  return {
    elSize,
    collapsed,
    isMobile,
    mobileOpen,
    appearanceOpen,
    toggleCollapsed,
    toggleMobile,
    openMobile,
    closeMobile,
    openAppearance,
    closeAppearance,
  };
}
