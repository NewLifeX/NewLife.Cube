/**
 * useTabbarScroll — 控制台页签栏的横向滚动逻辑
 *
 * 把 DOM 读取、滚动边界计算与 ResizeObserver 生命周期从视图组件里分离出来，
 * 组件只负责渲染与点击行为。页签数据仍来自框架的 useTabsStore。
 */
import { nextTick, onMounted, onUnmounted, ref, watch } from 'vue';
import { useTabsStore } from '@newlifex/cube-vue/core/stores/tabs';

/** 单次箭头滚动的步长（约一屏页签宽度） */
const SCROLL_STEP = 150;

export function useTabbarScroll() {
  const tabsStore = useTabsStore();
  const scroller = ref<HTMLDivElement | null>(null);
  const canLeft = ref(false);
  const canRight = ref(false);

  /** 同步左右滚动箭头的可用状态 */
  function sync() {
    const el = scroller.value;
    if (!el) return;
    canLeft.value = el.scrollLeft > 2;
    canRight.value = el.scrollLeft + el.clientWidth < el.scrollWidth - 2;
  }

  /** 按页签宽度滚动 */
  function scrollBy(direction: 1 | -1) {
    scroller.value?.scrollBy({ left: direction * SCROLL_STEP, behavior: 'smooth' });
  }

  /** 激活页签滚入可视区 */
  function scrollActiveIntoView() {
    const el = scroller.value;
    if (!el) return;
    const active = el.querySelector<HTMLElement>('.tab.is-active');
    if (!active) return;
    const rect = active.getBoundingClientRect();
    const parentRect = el.getBoundingClientRect();
    if (rect.right > parentRect.right) {
      el.scrollLeft += rect.right - parentRect.right + 24;
    } else if (rect.left < parentRect.left) {
      el.scrollLeft -= parentRect.left - rect.left + 24;
    }
    sync();
  }

  watch(
    () => tabsStore.activeTabId,
    () => nextTick(scrollActiveIntoView),
  );
  watch(
    () => tabsStore.tabs.length,
    () => nextTick(scrollActiveIntoView),
  );

  let resizeObserver: ResizeObserver | null = null;

  onMounted(() => {
    const el = scroller.value;
    if (!el) return;
    resizeObserver = new ResizeObserver(sync);
    resizeObserver.observe(el);
    nextTick(scrollActiveIntoView);
  });

  onUnmounted(() => {
    resizeObserver?.disconnect();
    resizeObserver = null;
  });

  return { scroller, canLeft, canRight, sync, scrollBy };
}
