/**
 * NotificationBell 组件测试。
 *
 * 用桩 store 驱动铃铛浮层：未读角标、最近 3 条预览、未读圆点、全部已读、
 * 点击消息已读后跳转、查看全部与空态；同时确认 start/stop 生命周期。
 * 浮层内容由 Element Plus 传送到 body，因此从 document 查询。
 * 运行：pnpm test:unit core/__tests__/NotificationBell.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter } from 'vue-router';
import NotificationBell from '../components/NotificationBell.vue';
import type { NotificationItem } from '../stores/notification';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => {
  const store = {
    unread: 3,
    recent: [] as unknown[],
    hasUnread: true,
    realtime: true,
    start: vi.fn(async () => {}),
    stop: vi.fn(),
    refreshUnread: vi.fn(async () => {}),
    loadRecent: vi.fn(async () => {}),
    requestSystemPermission: vi.fn(async () => {}),
    markRead: vi.fn(async () => {}),
    markAllRead: vi.fn(async () => 0),
  };
  return { store };
});

vi.mock('../stores/notification', () => ({ useNotificationStore: () => h.store }));

const mounted: VueWrapper[] = [];

function item(id: number, patch: Partial<NotificationItem> = {}): NotificationItem {
  return {
    id,
    bizId: `biz-${id}`,
    shared: false,
    title: `通知标题 ${id}`,
    content: `通知内容 ${id}`,
    category: id % 2 ? 'Task' : 'Security',
    level: 'Info',
    read: false,
    createTime: '2026-12-19T08:00:00',
    ...patch,
  };
}

const recentItems = [
  item(1, { title: '待审批的权限申请', link: '/Admin/User' }),
  item(2, { title: '新设备登录提醒', read: true }),
  item(3, { title: '系统维护窗口通知' }),
  item(4, { title: '第四条不应出现' }),
  item(5, { title: '第五条不应出现' }),
];

/** Element Plus 浮层在 showAfter 定时器之后才真正打开。 */
async function settle() {
  await flushPromises();
  await new Promise((resolve) => setTimeout(resolve, 20));
  await flushPromises();
}

async function mountBell(props: Record<string, unknown> = {}) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: { template: '<div />' } },
      { path: '/notifications', component: { template: '<div />' } },
      { path: '/Admin/User', component: { template: '<div />' } },
    ],
  });
  await router.push('/');
  await router.isReady();
  const wrapper = mount(NotificationBell, {
    props,
    global: { plugins: [ElementPlus, testI18n, router] },
  });
  mounted.push(wrapper);
  await flushPromises();
  return { wrapper, router };
}

async function openBell(wrapper: VueWrapper) {
  await wrapper.get('.notify-badge').trigger('click');
  await settle();
  expect(document.body.querySelector('.notify-panel')).toBeTruthy();
}

function bodyText() {
  return document.body.textContent || '';
}

beforeEach(() => {
  h.store.unread = 3;
  h.store.hasUnread = true;
  h.store.realtime = true;
  h.store.recent = recentItems;
  for (const key of [
    'start',
    'stop',
    'refreshUnread',
    'loadRecent',
    'requestSystemPermission',
    'markRead',
    'markAllRead',
  ] as const) {
    h.store[key].mockClear();
  }
  h.store.markAllRead.mockResolvedValue(0);
});

afterEach(() => {
  while (mounted.length) mounted.pop()!.unmount();
  document.body.innerHTML = '';
  vi.restoreAllMocks();
});

describe('NotificationBell 最近消息浮层', () => {
  it('渲染未读角标，挂载启动 store，卸载停止', async () => {
    const { wrapper } = await mountBell();

    expect(wrapper.find('.notify-badge').exists()).toBe(true);
    expect(wrapper.get('.el-badge__content').text()).toBe('3');
    expect(wrapper.find('.notify-badge button').attributes('title')).toBe('通知');
    expect(h.store.start).toHaveBeenCalledTimes(1);

    wrapper.unmount();
    expect(h.store.stop).toHaveBeenCalledTimes(1);
  });

  it('打开浮层刷新数据并只显示最近 3 条与未读圆点', async () => {
    const { wrapper } = await mountBell();
    await openBell(wrapper);

    expect(h.store.refreshUnread).toHaveBeenCalledTimes(1);
    expect(h.store.loadRecent).toHaveBeenCalledTimes(1);
    expect(h.store.requestSystemPermission).toHaveBeenCalledTimes(1);

    expect(document.body.querySelectorAll('.notify-item')).toHaveLength(3);
    expect(bodyText()).toContain('待审批的权限申请');
    expect(bodyText()).toContain('新设备登录提醒');
    expect(bodyText()).toContain('系统维护窗口通知');
    expect(bodyText()).not.toContain('第四条不应出现');
    expect(bodyText()).not.toContain('第五条不应出现');
    expect(document.body.querySelectorAll('.notify-item .unread-dot')).toHaveLength(2);
    expect(bodyText()).toContain('3 未读');
  });

  it('点击未读消息会标记已读并跳转业务页面', async () => {
    const { wrapper, router } = await mountBell();
    await openBell(wrapper);

    document.body.querySelectorAll<HTMLElement>('.notify-item')[0].click();
    await flushPromises();

    expect(h.store.markRead).toHaveBeenCalledWith(recentItems[0]);
    expect(router.currentRoute.value.path).toBe('/Admin/User');
  });

  it('点击已读消息不重复标记已读', async () => {
    const { wrapper, router } = await mountBell();
    await openBell(wrapper);

    document.body.querySelectorAll<HTMLElement>('.notify-item')[1].click();
    await flushPromises();

    expect(h.store.markRead).not.toHaveBeenCalled();
    expect(router.currentRoute.value.path).toBe('/');
  });

  it('全部已读调用 store 接口', async () => {
    h.store.markAllRead.mockResolvedValue(2);
    const { wrapper } = await mountBell();
    await openBell(wrapper);

    const markAllButton = Array.from(document.body.querySelectorAll<HTMLButtonElement>('.notify-head button')).find(
      (btn) => (btn.textContent || '').includes('全部已读'),
    );
    expect(markAllButton).toBeTruthy();
    markAllButton!.click();
    await flushPromises();

    expect(h.store.markAllRead).toHaveBeenCalledTimes(1);
  });

  it('查看全部进入通知中心', async () => {
    const { wrapper, router } = await mountBell();
    await openBell(wrapper);

    document.body.querySelector<HTMLButtonElement>('.view-all')!.click();
    await flushPromises();

    expect(router.currentRoute.value.path).toBe('/notifications');
  });

  it('没有最近消息时显示空态且全部已读禁用', async () => {
    h.store.recent = [];
    h.store.unread = 0;
    h.store.hasUnread = false;
    const { wrapper } = await mountBell();
    await openBell(wrapper);

    expect(document.body.querySelector('.notify-panel .el-empty')).toBeTruthy();
    expect(bodyText()).toContain('暂无消息');
    const markAllButton = Array.from(document.body.querySelectorAll<HTMLButtonElement>('.notify-head button')).find(
      (btn) => (btn.textContent || '').includes('全部已读'),
    );
    expect(markAllButton?.disabled).toBe(true);
  });

  it('showLabel 与自定义 label 会显示文字；自定义 onClick 优先于 emit', async () => {
    const onClick = vi.fn();
    const { wrapper } = await mountBell({ showLabel: true, label: '消息', onClick });

    expect(wrapper.get('.bell-label').text()).toBe('消息');
    await wrapper.get('.notify-badge button').trigger('click');
    expect(onClick).toHaveBeenCalledTimes(1);
    expect(wrapper.emitted('click')).toBeUndefined();
  });
});
