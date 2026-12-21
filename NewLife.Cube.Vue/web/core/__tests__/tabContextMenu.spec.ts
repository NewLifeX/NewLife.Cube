/**
 * 页签右键菜单：位置收拢、固定标签保护、动作作用于目标标签。
 */
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { nextTick } from 'vue';
import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import { createMemoryHistory, createRouter, type Router } from 'vue-router';
import ElementPlus from 'element-plus';
import TabContextMenu from '../components/TabContextMenu.vue';
import VueTabs from '../layouts/VueLayout/VueTabs.vue';
import { useTabsStore, type TabItem } from '../stores/tabs';
import { clampTabMenuPosition } from '../utils/tabMenu';
import { testI18n } from './helpers/i18n';

const Page = { template: '<div />' };

const home: TabItem = {
  id: '/home',
  path: '/home',
  fullPath: '/home',
  title: '首页',
  closable: false,
};
const tabA: TabItem = { id: '/a', path: '/a', fullPath: '/a', title: 'A', closable: true };
const tabB: TabItem = { id: '/b', path: '/b', fullPath: '/b', title: 'B', closable: true };

async function createEnv() {
  const pinia = createPinia();
  setActivePinia(pinia);
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/home', component: Page },
      { path: '/a', component: Page },
      { path: '/b', component: Page },
    ],
  });
  await router.push('/a');
  await router.isReady();

  const tabsStore = useTabsStore();
  tabsStore.tabs = [home, tabA, tabB];
  tabsStore.activeTabId = '/a';

  return { pinia, router, tabsStore };
}

async function setup() {
  const env = await createEnv();
  const wrapper = mount(TabContextMenu, {
    attachTo: document.body,
    global: { plugins: [env.pinia, env.router, testI18n] },
  });

  return { ...env, wrapper };
}

async function openMenu(wrapper: VueWrapper, tab: TabItem) {
  const event = new MouseEvent('contextmenu', { bubbles: true, clientX: 20, clientY: 30 });
  await (
    wrapper.vm as unknown as { open: (event: MouseEvent, tab: TabItem) => Promise<void> }
  ).open(event, tab);
  await nextTick();
  return document.body.querySelector<HTMLElement>('.tab-context-menu');
}

describe('clampTabMenuPosition', () => {
  it('靠近右下角时回收到视口内', () => {
    expect(clampTabMenuPosition(1010, 790, 160, 170, 1024, 768)).toEqual({ left: 856, top: 590 });
  });

  it('常规位置保持鼠标坐标', () => {
    expect(clampTabMenuPosition(40, 50, 160, 170, 1024, 768)).toEqual({ left: 40, top: 50 });
  });
});

describe('TabContextMenu', () => {
  let current: {
    wrapper: VueWrapper<any>;
    router: Router;
    tabsStore: ReturnType<typeof useTabsStore>;
  } | null = null;

  beforeEach(() => {
    document.body.innerHTML = '';
  });

  afterEach(() => {
    current?.wrapper.unmount();
    current = null;
    document.body.innerHTML = '';
  });

  it('右键固定首页：可刷新和关闭其他，关闭当前置灰', async () => {
    current = await setup();
    const menu = await openMenu(current.wrapper, home);

    expect(menu).not.toBeNull();
    expect(menu!.getAttribute('role')).toBe('menu');
    expect(menu!.querySelector('[data-action="refresh"]')?.hasAttribute('disabled')).toBe(false);
    expect(menu!.querySelector('[data-action="close"]')?.hasAttribute('disabled')).toBe(true);
    expect(menu!.querySelector('[data-action="close-others"]')?.hasAttribute('disabled')).toBe(
      false,
    );
    expect(menu!.querySelector('[data-action="close-all"]')?.hasAttribute('disabled')).toBe(false);
  });

  it('仅剩首页时关闭类菜单全部置灰', async () => {
    current = await setup();
    current.tabsStore.tabs = [home];
    current.tabsStore.activeTabId = '/home';
    const menu = await openMenu(current.wrapper, home);

    expect(menu!.querySelector('[data-action="close"]')?.hasAttribute('disabled')).toBe(true);
    expect(menu!.querySelector('[data-action="close-others"]')?.hasAttribute('disabled')).toBe(
      true,
    );
    expect(menu!.querySelector('[data-action="close-all"]')?.hasAttribute('disabled')).toBe(true);
  });

  it('对非激活标签「关闭其他」会保留目标并切换到目标', async () => {
    current = await setup();
    const menu = await openMenu(current.wrapper, tabB);

    menu!.querySelector<HTMLButtonElement>('[data-action="close-others"]')!.click();
    await flushPromises();

    expect(current.tabsStore.tabs.map((tab) => tab.id)).toEqual(['/home', '/b']);
    expect(current.tabsStore.activeTabId).toBe('/b');
    expect(current.router.currentRoute.value.path).toBe('/b');
    expect(document.body.querySelector('.tab-context-menu')).toBeNull();
  });

  it('「关闭全部」只保留首页并回到首页', async () => {
    current = await setup();
    const menu = await openMenu(current.wrapper, tabA);

    menu!.querySelector<HTMLButtonElement>('[data-action="close-all"]')!.click();
    await flushPromises();

    expect(current.tabsStore.tabs.map((tab) => tab.id)).toEqual(['/home']);
    expect(current.tabsStore.activeTabId).toBe('/home');
    expect(current.router.currentRoute.value.path).toBe('/home');
  });

  it('刷新非激活标签：切换目标并递增刷新计数', async () => {
    current = await setup();
    const menu = await openMenu(current.wrapper, tabB);
    const before = current.tabsStore.refreshVersion;

    menu!.querySelector<HTMLButtonElement>('[data-action="refresh"]')!.click();
    await flushPromises();

    expect(current.router.currentRoute.value.path).toBe('/b');
    expect(current.tabsStore.refreshVersion).toBe(before + 1);
  });

  it('按 Esc 关闭菜单', async () => {
    current = await setup();
    await openMenu(current.wrapper, tabA);

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await nextTick();

    expect(document.body.querySelector('.tab-context-menu')).toBeNull();
  });

  it('VueTabs 把页签的右键事件接到同一份菜单', async () => {
    const env = await createEnv();
    const wrapper = mount(VueTabs, {
      attachTo: document.body,
      global: { plugins: [env.pinia, env.router, testI18n, ElementPlus] },
    });
    current = { ...env, wrapper };

    await wrapper.findAll('.vue-tab')[2]!.trigger('contextmenu', { clientX: 20, clientY: 30 });
    await nextTick();

    expect(document.body.querySelector('.tab-context-menu')).not.toBeNull();
    expect(
      document.body.querySelector('.tab-context-menu [data-action="close-others"]'),
    ).not.toBeNull();
  });
});
