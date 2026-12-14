/**
 * useConsoleShell — 控制台布局外壳的运行时状态
 *
 * 负责三件事：
 *   1) 侧栏折叠状态（持久化，与其它布局的折叠键隔离）；
 *   2) 布局挂载时给 <html> 加 console-layout-active 类并写入密度档位，
 *      卸载时移除 —— 切回其它布局自动还原尺寸，互不污染；
 *   3) 向 el-config-provider 提供 EP 官方三档尺寸。
 *
 * 类与密度属性必须早于首帧写入（而非等 onMounted），
 * 否则会先按上一套布局的尺寸渲染再跳一下。
 */
import { onBeforeUnmount, onMounted, onUnmounted, ref, watch } from 'vue';
import { useDensity } from './useDensity';

/** 侧栏折叠状态持久化键 */
const STORAGE_KEY = 'console-sidebar-collapsed';

/** 密度 token 作用域 class */
const ACTIVE_CLASS = 'console-layout-active';

export function useConsoleShell() {
  const { elSize, mountDensity, unmountDensity } = useDensity();

  const collapsed = ref(localStorage.getItem(STORAGE_KEY) === 'true');
  const isMobile = ref(typeof window !== 'undefined' && window.innerWidth <= 768);
  const mobileOpen = ref(false);

  if (typeof document !== 'undefined') {
    document.documentElement.classList.add(ACTIVE_CLASS);
    mountDensity();
  }

  watch(collapsed, (value) => {
    localStorage.setItem(STORAGE_KEY, String(value));
  });

  /** 折叠 / 展开切换 */
  function toggleCollapsed() {
    collapsed.value = !collapsed.value;
  }

  function toggleMobile() {
    mobileOpen.value = !mobileOpen.value;
  }

  function updateMobile() {
    isMobile.value = window.innerWidth <= 768;
    if (!isMobile.value) mobileOpen.value = false;
  }

  onMounted(() => {
    window.addEventListener('resize', updateMobile);
  });

  onBeforeUnmount(() => {
    document.documentElement.classList.remove(ACTIVE_CLASS);
    // 密度属性一并移除：切回其它布局后 body 上的 Teleport 浮层也回到默认档
    unmountDensity();
  });

  onUnmounted(() => {
    window.removeEventListener('resize', updateMobile);
  });

  return { elSize, collapsed, isMobile, mobileOpen, toggleCollapsed, toggleMobile };
}
