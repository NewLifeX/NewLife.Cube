/**
 * 系统通知点击跳转测试
 *
 * 这里的站内链接点击原先直接改 `location`，会把整个 Vue 应用重新加载；
 * 钉住站内通知交给统一导航工具处理，而不是浏览器整页跳转。
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { flushPromises } from '@vue/test-utils';

const { openLink, notify, api } = vi.hoisted(() => ({
  openLink: vi.fn(),
  notify: vi.fn(),
  api: { get: vi.fn(), post: vi.fn() },
}));

vi.mock('../utils/navigation', () => ({ openLink: (...args: unknown[]) => openLink(...args) }));
vi.mock('element-plus', () => ({ ElNotification: (...args: unknown[]) => notify(...args) }));
vi.mock('../utils/request', () => ({ default: api }));

import { useNotificationStore, type NotificationItem } from '../stores/notification';

class FakeEventSource extends EventTarget {
  static latest: FakeEventSource | null = null;
  onopen: ((event: Event) => void) | null = null;
  onerror: ((event: Event) => void) | null = null;

  constructor(
    public readonly url: string,
    public readonly options?: EventSourceInit,
  ) {
    super();
    FakeEventSource.latest = this;
  }

  close() {}
}

const notification: NotificationItem = {
  id: 7,
  bizId: 'biz-7',
  shared: false,
  title: '待审批的权限申请',
  content: '请前往用户页处理',
  level: 'Warning',
  link: '/Admin/User',
  read: false,
};

describe('notification store 站内通知点击', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setActivePinia(createPinia());
    FakeEventSource.latest = null;
    vi.stubGlobal('EventSource', FakeEventSource as unknown as typeof EventSource);
    api.get.mockImplementation(async (url: string) => {
      if (url === '/Notify/Count') return { code: 0, data: { count: 0 } };
      if (url === '/Notify/Recent') return { code: 0, data: [] };
      return { code: 0, data: { items: [], totalCount: 0, pageIndex: 1, pageSize: 1 } };
    });
    api.post.mockResolvedValue({ code: 0, data: { ticket: 'stream-ticket' } });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('应该通过统一导航工具打开站内链接 当点击站内提示时', async () => {
    const store = useNotificationStore();
    await store.start();
    await flushPromises();
    expect(FakeEventSource.latest).toBeTruthy();

    FakeEventSource.latest!.dispatchEvent(
      new MessageEvent('notification', { data: JSON.stringify(notification) }),
    );
    expect(notify).toHaveBeenCalledTimes(1);

    const options = notify.mock.calls[0][0] as { onClick?: () => void };
    options.onClick?.();

    expect(openLink).toHaveBeenCalledWith('/Admin/User');
    store.stop();
  });
});
