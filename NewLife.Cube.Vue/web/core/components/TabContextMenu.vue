<script setup lang="ts">
/**
 * 页签右键菜单
 *
 * 右键任意页签（或按 Shift+F10 / 菜单键）打开，动作始终作用于目标页签。
 * 菜单挂在 body 上并收拢在视口内；点击外部、Esc、滚动或窗口缩放时关闭。
 */
import { computed, nextTick, onBeforeUnmount, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRouter } from 'vue-router';
import { getTabMenuState, type TabMenuAction } from '@newlifex/cube';
import { useTabsStore, type TabItem } from '../stores/tabs';
import { clampTabMenuPosition, type TabMenuPoint } from '../utils/tabMenu';

type MenuEvent = MouseEvent | KeyboardEvent;

const { t } = useI18n();
const router = useRouter();
const tabsStore = useTabsStore();

const visible = ref(false);
const targetId = ref('');
const menuEl = ref<HTMLElement | null>(null);
const position = ref<TabMenuPoint>({ left: 0, top: 0 });
let pointer = { x: 0, y: 0 };
let listening = false;

const target = computed(() => tabsStore.tabs.find((tab) => tab.id === targetId.value) ?? null);
const state = computed(() => getTabMenuState(tabsStore.tabs, targetId.value));
const menuStyle = computed(() => ({
  left: `${position.value.left}px`,
  top: `${position.value.top}px`,
}));

function placeMenu() {
  const el = menuEl.value;
  const width = el?.offsetWidth || 168;
  const height = el?.offsetHeight || 168;
  position.value = clampTabMenuPosition(
    pointer.x,
    pointer.y,
    width,
    height,
    window.innerWidth,
    window.innerHeight,
  );
}

/**
 * 打开菜单。
 *
 * @param event 触发事件；右键用鼠标坐标，键盘操作则以当前目标元素底边定位
 * @param tab 右键目标页签
 */
async function open(event: MenuEvent, tab: TabItem) {
  event.preventDefault();
  event.stopPropagation();

  if ('clientX' in event && event.type === 'contextmenu') {
    pointer = { x: event.clientX, y: event.clientY };
  } else {
    const anchor = event.currentTarget as HTMLElement | null;
    const rect = anchor?.getBoundingClientRect();
    pointer = rect ? { x: rect.left + 4, y: rect.bottom } : { x: 0, y: 0 };
  }

  targetId.value = tab.id;
  visible.value = true;
  placeMenu();
  addListeners();
  await nextTick();
  placeMenu();
}

function close() {
  if (!visible.value) return;
  visible.value = false;
  targetId.value = '';
  removeListeners();
}

async function navigate(fullPath: string) {
  try {
    await router.push(fullPath);
  } catch {
    // 导航被取消时保持当前页面，菜单动作已执行的状态不回滚。
  }
}

/**
 * 执行菜单动作。
 *
 * @param action 菜单动作
 */
async function select(action: TabMenuAction) {
  const tab = target.value;
  if (!tab) {
    close();
    return;
  }

  const wasActive = tabsStore.activeTabId === tab.id;
  close();

  if (action === 'refresh') {
    if (!wasActive) await navigate(tab.fullPath);
    tabsStore.refreshCurrentTab();
    return;
  }

  if (action === 'close') {
    const nextId = tabsStore.closeTab(tab.id);
    if (!wasActive) return;
    const next =
      (nextId ? tabsStore.tabs.find((item) => item.id === nextId) : undefined) ?? tabsStore.tabs[0];
    await navigate(next?.fullPath || '/');
    return;
  }

  if (action === 'closeOthers') {
    tabsStore.closeOthers(tab.id);
    if (!wasActive || tabsStore.activeTabId !== tab.id) await navigate(tab.fullPath);
    return;
  }

  tabsStore.closeAll();
  const home = tabsStore.homeTab ?? tabsStore.tabs[0];
  await navigate(home?.fullPath || '/');
}

function onOutsidePointer(event: Event) {
  const node = event.target as Node | null;
  if (node && menuEl.value?.contains(node)) return;
  close();
}

function onKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape') close();
}

function onDismiss() {
  close();
}

function addListeners() {
  if (listening || typeof document === 'undefined') return;
  listening = true;
  document.addEventListener('mousedown', onOutsidePointer, true);
  document.addEventListener('touchstart', onOutsidePointer, true);
  document.addEventListener('keydown', onKeydown, true);
  window.addEventListener('scroll', onDismiss, true);
  window.addEventListener('resize', onDismiss);
  window.addEventListener('blur', onDismiss);
}

function removeListeners() {
  if (!listening || typeof document === 'undefined') return;
  listening = false;
  document.removeEventListener('mousedown', onOutsidePointer, true);
  document.removeEventListener('touchstart', onOutsidePointer, true);
  document.removeEventListener('keydown', onKeydown, true);
  window.removeEventListener('scroll', onDismiss, true);
  window.removeEventListener('resize', onDismiss);
  window.removeEventListener('blur', onDismiss);
}

onBeforeUnmount(removeListeners);

defineExpose({ open, close });
</script>

<template>
  <Teleport to="body">
    <div
      v-if="visible && target"
      ref="menuEl"
      class="tab-context-menu"
      role="menu"
      :style="menuStyle"
      @contextmenu.prevent
    >
      <button
        type="button"
        class="tab-context-item"
        role="menuitem"
        data-action="refresh"
        @click="select('refresh')"
      >
        {{ t('tabs.refreshCurrent') }}
      </button>
      <div class="tab-context-separator" role="separator" />
      <button
        type="button"
        class="tab-context-item"
        role="menuitem"
        data-action="close"
        :disabled="!state.close"
        @click="select('close')"
      >
        {{ t('tabs.close') }}
      </button>
      <button
        type="button"
        class="tab-context-item"
        role="menuitem"
        data-action="close-others"
        :disabled="!state.closeOthers"
        @click="select('closeOthers')"
      >
        {{ t('tabs.closeOthers') }}
      </button>
      <button
        type="button"
        class="tab-context-item"
        role="menuitem"
        data-action="close-all"
        :disabled="!state.closeAll"
        @click="select('closeAll')"
      >
        {{ t('tabs.closeAll') }}
      </button>
    </div>
  </Teleport>
</template>

<style scoped lang="scss">
.tab-context-menu {
  position: fixed;
  z-index: 9999;
  min-width: 152px;
  padding: 4px;
  border: 1px solid var(--el-border-color-light);
  border-radius: 6px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--el-box-shadow-light);
}

.tab-context-item {
  display: flex;
  align-items: center;
  width: 100%;
  padding: 6px 12px;
  border: 0;
  border-radius: 4px;
  background: transparent;
  color: var(--el-text-color-regular);
  font: inherit;
  font-size: var(--el-font-size-small);
  line-height: 1.5;
  text-align: left;
  white-space: nowrap;
  cursor: pointer;

  &:hover:not(:disabled) {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-primary);
  }

  &:focus-visible {
    outline: 2px solid var(--el-color-primary);
    outline-offset: -2px;
  }

  &:disabled {
    color: var(--el-text-color-disabled);
    cursor: not-allowed;
  }
}

.tab-context-separator {
  height: 1px;
  margin: 4px 0;
  background: var(--el-border-color-lighter);
}
</style>
