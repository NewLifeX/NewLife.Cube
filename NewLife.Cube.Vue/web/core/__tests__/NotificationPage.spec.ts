/**
 * NotificationPage 组件测试。
 *
 * 用桩 store 驱动新的两栏布局：首屏加载、分类/已读筛选、列表操作、偏好保存、
 * 空态重置、分页和推送设备注册都走真实模板与交互。
 * 运行：pnpm test:unit core/__tests__/NotificationPage.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import ElementPlus, { ElMessageBox } from 'element-plus';
import { createMemoryHistory, createRouter } from 'vue-router';
import NotificationPage from '../pages/NotificationPage.vue';
import type { NotificationItem } from '../stores/notification';
import { testI18n } from './helpers/i18n';

const h = vi.hoisted(() => {
  const store = {
    unread: 1,
    recent: [] as unknown[],
    list: [] as unknown[],
    total: 0,
    pageIndex: 1,
    pageSize: 20,
    loading: false,
    realtime: true,
    hasUnread: true,
    start: vi.fn(async () => {}),
    stop: vi.fn(),
    loadList: vi.fn(async (_query: unknown) => {}),
    refreshUnread: vi.fn(async () => {}),
    markRead: vi.fn(async () => {}),
    markAllRead: vi.fn(async () => 0),
    handle: vi.fn(async () => {}),
    remove: vi.fn(async () => {}),
    loadPreferences: vi.fn(async () => [] as Array<{ category: string; channels: string[] }>),
    savePreferences: vi.fn(async () => {}),
    loadRecent: vi.fn(async () => {}),
    requestSystemPermission: vi.fn(async () => {}),
  };
  const post = vi.fn(async () => ({ code: 0 }));
  return { store, post };
});

vi.mock('../stores/notification', () => ({ useNotificationStore: () => h.store }));
vi.mock('../utils/request', () => ({ default: { post: h.post } }));

const firstItem: NotificationItem = {
  id: 1,
  bizId: 'biz-1',
  shared: false,
  title: '待审批的权限申请',
  content: '内容一',
  category: 'Task',
  level: 'Info',
  link: '/Admin/User',
  read: false,
  createTime: '2026-12-19T08:00:00',
};

const secondItem: NotificationItem = {
  id: 2,
  bizId: 'biz-2',
  shared: true,
  title: '检测到新的登录设备',
  content: '内容二',
  category: 'Security',
  level: 'Warning',
  read: true,
  handled: true,
  createTime: '2026-12-18T08:00:00',
};

async function createTestRouter() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/notifications', component: { template: '<div />' } },
      { path: '/Admin/User', component: { template: '<div />' } },
      { path: '/', component: { template: '<div />' } },
    ],
  });
  await router.push('/notifications');
  await router.isReady();
  return router;
}

const mounted: VueWrapper[] = [];

async function mountPage(options: { teleportStub?: boolean } = {}) {
  const router = await createTestRouter();
  const wrapper = mount(NotificationPage, {
    global: {
      plugins: [ElementPlus, testI18n, router],
      stubs: options.teleportStub === false ? undefined : { teleport: true },
    },
  });
  mounted.push(wrapper);
  await flushPromises();
  return { wrapper, router };
}

function resetStore() {
  h.store.unread = 1;
  h.store.hasUnread = true;
  h.store.recent = [];
  h.store.list = [];
  h.store.total = 0;
  h.store.pageIndex = 1;
  h.store.pageSize = 20;
  h.store.loading = false;
  h.store.realtime = true;
  for (const key of [
    'start',
    'stop',
    'loadList',
    'refreshUnread',
    'markRead',
    'markAllRead',
    'handle',
    'remove',
    'loadPreferences',
    'savePreferences',
    'loadRecent',
    'requestSystemPermission',
  ] as const) {
    h.store[key].mockClear();
  }
  h.store.loadList.mockResolvedValue(undefined);
  h.store.loadPreferences.mockResolvedValue([]);
  h.store.markAllRead.mockResolvedValue(0);
  h.post.mockClear();
  h.post.mockResolvedValue({ code: 0 });
}

beforeEach(resetStore);

afterEach(() => {
  while (mounted.length) mounted.pop()!.unmount();
  document.body.innerHTML = '';
  vi.restoreAllMocks();
});

describe('NotificationPage 两栏通知中心', () => {
  it('首屏加载列表与偏好，并渲染消息概况、标签与操作', async () => {
    h.store.list = [firstItem, secondItem];
    h.store.total = 2;
    h.store.loadPreferences.mockResolvedValue([
      { category: 'System', channels: ['InApp', 'Mail'] },
      { category: 'Security', channels: [] },
    ]);

    const { wrapper } = await mountPage();

    expect(h.store.start).toHaveBeenCalledTimes(1);
    expect(h.store.loadList).toHaveBeenCalledWith({
      pageIndex: 1,
      category: undefined,
      read: undefined,
      key: undefined,
    });
    expect(h.store.loadPreferences).toHaveBeenCalledTimes(1);

    expect(wrapper.text()).toContain('消息中心');
    expect(wrapper.text()).toContain('通知偏好');
    expect(wrapper.findAll('.notify-tab')).toHaveLength(8);
    expect(wrapper.find('.notify-tab.is-active').text()).toContain('全部');
    expect(wrapper.find('.notify-tab.is-active').text()).toContain('2');
    expect(wrapper.findAll('.notify-row')).toHaveLength(2);
    expect(wrapper.findAll('.notify-row.is-unread')).toHaveLength(1);
    expect(wrapper.text()).toContain('待审批的权限申请');
    expect(wrapper.text()).toContain('任务');
    expect(wrapper.text()).toContain('团队共享');
    expect(wrapper.text()).toContain('已闭环');
    expect(wrapper.text()).toContain('检测到新的登录设备');
    expect(wrapper.text()).toContain('50%');
    expect(wrapper.findAll('.preference-row')).toHaveLength(2);

    wrapper.unmount();
    mounted.splice(mounted.indexOf(wrapper), 1);
    expect(h.store.stop).toHaveBeenCalledTimes(1);
  });

  it('点击分类与已读标签会带上对应查询参数并切换激活态', async () => {
    const { wrapper } = await mountPage();

    await wrapper.get('[data-filter="unread"]').trigger('click');
    await flushPromises();
    expect(h.store.loadList.mock.calls.at(-1)?.[0]).toEqual({
      pageIndex: 1,
      category: undefined,
      read: false,
      key: undefined,
    });
    expect(wrapper.get('[data-filter="unread"]').classes()).toContain('is-active');

    await wrapper.get('[data-filter="Security"]').trigger('click');
    await flushPromises();
    expect(h.store.loadList.mock.calls.at(-1)?.[0]).toEqual({
      pageIndex: 1,
      category: 'Security',
      read: undefined,
      key: undefined,
    });
    expect(wrapper.get('[data-filter="Security"]').classes()).toContain('is-active');
  });

  it('全部已读调用 store 并应用分页变更', async () => {
    h.store.list = [firstItem];
    h.store.total = 42;
    h.store.hasUnread = true;
    h.store.markAllRead.mockResolvedValue(3);
    const { wrapper } = await mountPage();

    await wrapper.get('[data-testid="notify-mark-all"]').trigger('click');
    await flushPromises();
    expect(h.store.markAllRead).toHaveBeenCalledTimes(1);

    const pagination = wrapper.findComponent({ name: 'ElPagination' });
    expect(pagination.exists()).toBe(true);
    pagination.vm.$emit('current-change', 2);
    await flushPromises();
    expect(h.store.loadList.mock.calls.at(-1)?.[0]).toMatchObject({ pageIndex: 2 });
  });

  it('点击未读消息会先标记已读再跳转，行内操作各自调用对应接口', async () => {
    h.store.list = [firstItem];
    h.store.total = 1;
    const promptSpy = vi.spyOn(ElMessageBox, 'prompt').mockResolvedValue({ value: '已同意' } as never);
    const confirmSpy = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
    const { wrapper, router } = await mountPage();

    await wrapper.get('.notify-main').trigger('click');
    await flushPromises();
    expect(h.store.markRead).toHaveBeenCalledWith(firstItem);
    expect(router.currentRoute.value.path).toBe('/Admin/User');

    h.store.markRead.mockClear();
    const actions = wrapper.findAll('.notify-actions button');
    const markReadButton = actions.find((btn) => btn.text().includes('标记已读'));
    expect(markReadButton).toBeTruthy();
    await markReadButton!.trigger('click');
    await flushPromises();
    expect(h.store.markRead).toHaveBeenCalledWith(firstItem);

    const handleButton = actions.find((btn) => btn.text().includes('处理'));
    expect(handleButton).toBeTruthy();
    await handleButton!.trigger('click');
    await flushPromises();
    expect(promptSpy).toHaveBeenCalledTimes(1);
    expect(h.store.handle).toHaveBeenCalledWith(firstItem, '已同意');

    const deleteButton = actions.find((btn) => btn.text().includes('删除'));
    expect(deleteButton).toBeTruthy();
    await deleteButton!.trigger('click');
    await flushPromises();
    expect(confirmSpy).toHaveBeenCalledTimes(1);
    expect(h.store.remove).toHaveBeenCalledWith(firstItem);
  });

  it('偏好勾选变更后保存该分类的渠道', async () => {
    h.store.loadPreferences.mockResolvedValue([{ category: 'System', channels: ['InApp', 'Mail'] }]);
    const { wrapper } = await mountPage();

    const checkbox = wrapper.get('.preference-row[data-category="System"] .el-checkbox input');
    await checkbox.setValue(false);
    await flushPromises();

    expect(h.store.savePreferences).toHaveBeenCalledWith('System', ['Mail']);
  });

  it('筛选空态给出重置入口，重置后回到全部筛选', async () => {
    h.store.list = [];
    h.store.total = 0;
    const { wrapper } = await mountPage();

    expect(wrapper.find('.el-empty').exists()).toBe(true);
    expect(wrapper.text()).toContain('暂无消息');
    expect(wrapper.find('[data-testid="notify-empty-reset"]').exists()).toBe(false);

    await wrapper.get('[data-filter="unread"]').trigger('click');
    await flushPromises();
    expect(wrapper.find('[data-testid="notify-empty-reset"]').exists()).toBe(true);

    await wrapper.get('[data-testid="notify-empty-reset"]').trigger('click');
    await flushPromises();
    expect(h.store.loadList.mock.calls.at(-1)?.[0]).toEqual({
      pageIndex: 1,
      category: undefined,
      read: undefined,
      key: undefined,
    });
    expect(wrapper.get('[data-filter="all"]').classes()).toContain('is-active');
  });

  it('高级筛选可组合阅读状态与关键字，重置入口清空筛选', async () => {
    const { wrapper } = await mountPage({ teleportStub: false });

    await wrapper.get('[data-testid="notify-filter-trigger"]').trigger('click');
    await flushPromises();
    await new Promise((resolve) => setTimeout(resolve, 20));
    await flushPromises();

    const panel = document.body.querySelector('.filter-panel');
    expect(panel).toBeTruthy();
    const unread = panel!.querySelector<HTMLInputElement>('.filter-read input[value="unread"]');
    expect(unread).toBeTruthy();
    unread!.click();
    const keyword = panel!.querySelector<HTMLInputElement>('.el-input input');
    expect(keyword).toBeTruthy();
    keyword!.value = '权限';
    keyword!.dispatchEvent(new Event('input', { bubbles: true }));
    await flushPromises();

    panel!.querySelector<HTMLButtonElement>('[data-testid="notify-filter-apply"]')!.click();
    await flushPromises();
    expect(h.store.loadList.mock.calls.at(-1)?.[0]).toEqual({
      pageIndex: 1,
      category: undefined,
      read: false,
      key: '权限',
    });
    expect(wrapper.text()).toContain('权限');
    expect(wrapper.findAll('.notify-tab.is-active')).toHaveLength(0);

    await wrapper.get('.active-filters .el-button').trigger('click');
    await flushPromises();
    expect(h.store.loadList.mock.calls.at(-1)?.[0]).toEqual({
      pageIndex: 1,
      category: undefined,
      read: undefined,
      key: undefined,
    });
    expect(wrapper.get('[data-filter="all"]').classes()).toContain('is-active');
  });

  it('推送设备表单把令牌与平台发给现有接口', async () => {
    const { wrapper } = await mountPage();
    const device = wrapper.get('[data-cy="notify-device"]');
    const input = device.findAll('input').find((item) => item.attributes('placeholder') === '推送令牌');
    expect(input).toBeTruthy();
    await input!.setValue('  token-1  ');

    const buttons = device.findAll('button');
    const registerButton = buttons.find((btn) => btn.text().trim() === '注册');
    const unregisterButton = buttons.find((btn) => btn.text().trim() === '注销');
    expect(registerButton).toBeTruthy();
    expect(unregisterButton).toBeTruthy();

    await registerButton!.trigger('click');
    await flushPromises();
    expect(h.post).toHaveBeenCalledWith('/Notify/RegisterDevice', { token: 'token-1', platform: 'Android' });

    h.post.mockClear();
    await unregisterButton!.trigger('click');
    await flushPromises();
    expect(h.post).toHaveBeenCalledWith('/Notify/UnregisterDevice', { token: 'token-1' });
  });
});
