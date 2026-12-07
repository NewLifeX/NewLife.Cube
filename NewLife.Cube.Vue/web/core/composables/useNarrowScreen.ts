import { onMounted, onUnmounted, ref, type Ref } from 'vue';

/** 窄屏断点。与列表抽屉、设计规范的手机宽度一致 */
export function useNarrowScreen(maxWidth = 768): Ref<boolean> {
  const narrow = ref(false);
  let media: MediaQueryList | null = null;

  function sync(): void {
    narrow.value = media?.matches === true;
  }

  onMounted(() => {
    media = window.matchMedia(`(max-width: ${maxWidth}px)`);
    sync();
    media.addEventListener('change', sync);
  });

  onUnmounted(() => media?.removeEventListener('change', sync));
  return narrow;
}
