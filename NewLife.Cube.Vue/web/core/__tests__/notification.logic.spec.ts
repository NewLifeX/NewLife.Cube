/**
 * 通知中心纯逻辑测试。
 *
 * 覆盖筛选/标签页/分页参数、级别与分类映射、时间与占比、已读/处理/删除/设备注册编排。
 * 运行：pnpm test:unit core/__tests__/notification.logic.spec.ts
 */
import { describe, expect, it, vi } from 'vitest';
import type { NotificationItem } from '../stores/notification';
import {
  NOTIFICATION_CATEGORIES,
  NOTIFICATION_TABS,
  applyNotificationDraft,
  applyNotificationTab,
  buildNotificationQuery,
  createNotificationQuery,
  formatNotificationTime,
  handleNotification,
  hasNotificationFilter,
  isExternalNotificationLink,
  markAllNotifications,
  notificationCategoryKey,
  notificationIcon,
  notificationReadPercent,
  notificationTone,
  openNotification,
  registerNotificationDevice,
  removeNotification,
  resolveNotificationTab,
  resolveTabCount,
  unregisterNotificationDevice,
} from '../pages/notification.logic';

function item(patch: Partial<NotificationItem> = {}): NotificationItem {
  return { id: 1, bizId: 'biz-1', shared: false, title: '标题', content: '内容', read: false, ...patch };
}

const t = (key: string, named?: Record<string, unknown>) => (named ? `${key}:${named.count}` : key);

describe('通知筛选与标签页', () => {
  it('标签页覆盖全部、未读、已读与五个分类', () => {
    expect(NOTIFICATION_TABS.map((tab) => tab.key)).toEqual([
      'all',
      'unread',
      'read',
      ...NOTIFICATION_CATEGORIES,
    ]);
    expect(NOTIFICATION_TABS.find((tab) => tab.key === 'Security')?.labelKey).toBe('notify.categorySecurity');
  });

  it('分类 key 不区分大小写，未知分类返回 undefined', () => {
    expect(notificationCategoryKey('security')).toBe('notify.categorySecurity');
    expect(notificationCategoryKey('System')).toBe('notify.categorySystem');
    expect(notificationCategoryKey('Unknown')).toBeUndefined();
    expect(notificationCategoryKey()).toBeUndefined();
  });

  it('每次新建空筛选，不共享对象', () => {
    const first = createNotificationQuery();
    const second = createNotificationQuery();
    expect(first).toEqual({ category: '', read: '', keyword: '' });
    expect(first).not.toBe(second);
  });

  it('默认查询不带筛选参数', () => {
    expect(buildNotificationQuery(createNotificationQuery())).toEqual({
      pageIndex: 1,
      category: undefined,
      read: undefined,
      key: undefined,
    });
  });

  it('可组合分类、已读状态与去空后的关键字', () => {
    const query = { category: 'Security', read: 'unread' as const, keyword: '  登录  ' };
    expect(buildNotificationQuery(query, 3)).toEqual({
      pageIndex: 3,
      category: 'Security',
      read: false,
      key: '登录',
    });
    expect(buildNotificationQuery({ ...query, read: 'read' }).read).toBe(true);
  });

  it('空白关键字不发送 key 参数', () => {
    expect(buildNotificationQuery({ ...createNotificationQuery(), keyword: '   ' }).key).toBeUndefined();
  });

  it.each([
    [{ category: '', read: '', keyword: '' }, 'all'],
    [{ category: '', read: 'unread', keyword: '' }, 'unread'],
    [{ category: '', read: 'read', keyword: '' }, 'read'],
    [{ category: 'System', read: '', keyword: '' }, 'System'],
    [{ category: 'System', read: 'unread', keyword: '' }, 'System'],
    [{ category: '', read: 'unread', keyword: '维护' }, ''],
    [{ category: 'System', read: '', keyword: '维护' }, 'System'],
  ] as const)('筛选 %o 的激活标签为 %s', (query, expected) => {
    expect(resolveNotificationTab(query)).toBe(expected);
  });

  it('点击快捷标签会重置分类与已读组合，但保留关键字', () => {
    const query = { category: 'System', read: 'unread' as const, keyword: '维护' };
    expect(applyNotificationTab(query, 'Security')).toEqual({
      category: 'Security',
      read: '',
      keyword: '维护',
    });
    expect(applyNotificationTab(query, 'unread')).toEqual({
      category: '',
      read: 'unread',
      keyword: '维护',
    });
    expect(applyNotificationTab(query, 'all')).toEqual({ category: '', read: '', keyword: '维护' });
  });

  it('未知标签不改变筛选状态', () => {
    const query = { category: 'System', read: 'unread' as const, keyword: '维护' };
    expect(applyNotificationTab(query, 'nope')).toEqual(query);
    expect(applyNotificationTab(query, 'nope')).not.toBe(query);
  });

  it('高级筛选草稿只改已读状态与关键字，保留分类', () => {
    const query = { category: 'Task', read: '' as const, keyword: '旧' };
    expect(applyNotificationDraft(query, { read: 'read', keyword: '新' })).toEqual({
      category: 'Task',
      read: 'read',
      keyword: '新',
    });
  });

  it('有任意筛选条件才算已筛选', () => {
    expect(hasNotificationFilter(createNotificationQuery())).toBe(false);
    expect(hasNotificationFilter({ ...createNotificationQuery(), keyword: '  ' })).toBe(false);
    expect(hasNotificationFilter({ ...createNotificationQuery(), category: 'Security' })).toBe(true);
    expect(hasNotificationFilter({ ...createNotificationQuery(), read: 'unread' })).toBe(true);
    expect(hasNotificationFilter({ ...createNotificationQuery(), keyword: 'x' })).toBe(true);
  });

  it('激活标签显示当前结果数，未读标签始终显示未读数', () => {
    expect(resolveTabCount('all', 'all', 12, 3)).toBe(12);
    expect(resolveTabCount('unread', 'all', 12, 3)).toBe(3);
    expect(resolveTabCount('Security', 'all', 12, 3)).toBeNull();
    expect(resolveTabCount('Security', 'unread', 12, 3)).toBeNull();
  });
});

describe('通知样式映射', () => {
  it.each([
    [{ category: 'Security', level: 'Info' }, 'danger'],
    [{ category: 'Task', level: 'Info' }, 'warning'],
    [{ category: 'Task', handled: true }, 'success'],
    [{ category: 'System', level: 'Info' }, 'primary'],
    [{ category: 'Business' }, 'info'],
    [{ category: 'Marketing' }, 'info'],
    [{ category: 'Unknown' }, 'info'],
    [{ category: 'Security', level: 'Warning' }, 'warning'],
    [{ category: 'Security', level: 'Error' }, 'danger'],
    [{ category: 'Security', level: 'Urgent' }, 'danger'],
    [{ category: 'Security', level: 'Success' }, 'success'],
  ])('语义色 %o → %s', (patch, expected) => {
    expect(notificationTone(item(patch))).toBe(expected);
  });

  it.each([
    [{ category: 'Security' }, 'lock'],
    [{ category: 'Task' }, 'clock'],
    [{ category: 'Task', handled: true }, 'check'],
    [{ category: 'System' }, 'info'],
    [{ category: 'Business' }, 'document'],
    [{ category: 'Marketing' }, 'promotion'],
    [{ category: 'Unknown' }, 'info'],
    [{ category: 'Security', level: 'Warning' }, 'warning'],
    [{ category: 'Security', level: 'Success' }, 'check'],
    [{ category: 'Security', level: 'Urgent' }, 'warning'],
  ])('图标种类 %o → %s', (patch, expected) => {
    expect(notificationIcon(item(patch))).toBe(expected);
  });

  it('时间按语言格式化，空值与非法值保留可读原值', () => {
    expect(formatNotificationTime()).toBe('');
    expect(formatNotificationTime(null)).toBe('');
    expect(formatNotificationTime('not-a-date')).toBe('not-a-date');
    expect(formatNotificationTime('2026-05-06T07:08:00', 'zh-CN')).toContain('2026');
    expect(formatNotificationTime('2026-05-06T07:08:00', 'en-US')).not.toBe('2026-05-06T07:08:00');
  });

  it('已读占比按当前页四舍五入，空列表为 0', () => {
    expect(notificationReadPercent([])).toBe(0);
    expect(notificationReadPercent([item(), item()])).toBe(0);
    expect(notificationReadPercent([item({ read: true }), item(), item(), item()])).toBe(25);
    expect(notificationReadPercent([item({ read: true }), item({ read: true }), item()])).toBe(67);
    expect(notificationReadPercent([item({ read: true })])).toBe(100);
  });

  it('只把 http(s) 链接视为站外地址', () => {
    expect(isExternalNotificationLink('https://example.com/a')).toBe(true);
    expect(isExternalNotificationLink('HTTP://example.com/a')).toBe(true);
    expect(isExternalNotificationLink('/Admin/User')).toBe(false);
    expect(isExternalNotificationLink('//example.com/a')).toBe(false);
    expect(isExternalNotificationLink(undefined)).toBe(false);
  });
});

describe('通知交互编排', () => {
  it('点击未读消息先标记已读再跳转', async () => {
    const events: string[] = [];
    const target = item({ link: '/Admin/User' });
    const markRead = vi.fn(async () => {
      events.push('read');
    });
    const navigate = vi.fn(() => events.push('navigate'));

    await openNotification(target, { markRead, navigate });

    expect(markRead).toHaveBeenCalledWith(target);
    expect(navigate).toHaveBeenCalledWith('/Admin/User');
    expect(events).toEqual(['read', 'navigate']);
  });

  it('标记已读失败仍继续跳转', async () => {
    const markRead = vi.fn(async () => {
      throw new Error('network');
    });
    const navigate = vi.fn();

    await openNotification(item({ link: '/Admin/User' }), { markRead, navigate });

    expect(navigate).toHaveBeenCalledWith('/Admin/User');
  });

  it('已读消息不重复标记；无链接时只标记不跳转', async () => {
    const markRead = vi.fn(async () => {});
    const navigate = vi.fn();

    await openNotification(item({ read: true, link: '/Admin/User' }), { markRead, navigate });
    expect(markRead).not.toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/Admin/User');

    navigate.mockClear();
    await openNotification(item(), { markRead, navigate });
    expect(markRead).toHaveBeenCalledTimes(1);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('全部已读成功提示数量，失败不提示成功', async () => {
    const notifySuccess = vi.fn();
    const markAllRead = vi.fn(async () => 3);

    await markAllNotifications({ markAllRead, t, notifySuccess });
    expect(notifySuccess).toHaveBeenCalledWith('notify.markedAll:3');

    notifySuccess.mockClear();
    markAllRead.mockRejectedValueOnce(new Error('boom'));
    await expect(markAllNotifications({ markAllRead, t, notifySuccess })).resolves.toBeUndefined();
    expect(notifySuccess).not.toHaveBeenCalled();
  });

  it('处理通知传回填写结果，取消时不调用接口', async () => {
    const notifySuccess = vi.fn();
    const handle = vi.fn(async () => {});
    const prompt = vi.fn(async () => ({ value: '已批准' }));

    await handleNotification(item(), { t, notifySuccess, handle, prompt });
    expect(handle).toHaveBeenCalledWith(expect.anything(), '已批准');
    expect(notifySuccess).toHaveBeenCalledWith('notify.handled');

    handle.mockClear();
    notifySuccess.mockClear();
    prompt.mockRejectedValueOnce(new Error('cancel'));
    await handleNotification(item(), { t, notifySuccess, handle, prompt });
    expect(handle).not.toHaveBeenCalled();
    expect(notifySuccess).not.toHaveBeenCalled();
  });

  it('处理接口失败不提示成功', async () => {
    const notifySuccess = vi.fn();
    const handle = vi.fn(async () => {
      throw new Error('boom');
    });
    await handleNotification(item(), {
      t,
      notifySuccess,
      handle,
      prompt: async () => ({ value: '' }),
    });
    expect(handle).toHaveBeenCalledWith(expect.anything(), '');
    expect(notifySuccess).not.toHaveBeenCalled();
  });

  it('删除通知需确认，取消时不调用接口', async () => {
    const notifySuccess = vi.fn();
    const remove = vi.fn(async () => {});

    await removeNotification(item(), { t, notifySuccess, remove, confirm: async () => 'confirm' });
    expect(remove).toHaveBeenCalledTimes(1);
    expect(notifySuccess).toHaveBeenCalledWith('notify.deleted');

    remove.mockClear();
    notifySuccess.mockClear();
    await removeNotification(item(), {
      t,
      notifySuccess,
      remove,
      confirm: async () => {
        throw new Error('cancel');
      },
    });
    expect(remove).not.toHaveBeenCalled();
    expect(notifySuccess).not.toHaveBeenCalled();
  });
});

describe('推送设备令牌操作', () => {
  function deps(post: (url: string, data: Record<string, unknown>) => Promise<unknown>) {
    return {
      post: vi.fn(post),
      t,
      success: vi.fn(),
      error: vi.fn(),
    };
  }

  it('注册前去除令牌空白；成功后提示并返回 true', async () => {
    const d = deps(async () => ({ code: 0 }));

    await expect(registerNotificationDevice('  token-1  ', 'iOS', d)).resolves.toBe(true);
    expect(d.post).toHaveBeenCalledWith('/Notify/RegisterDevice', { token: 'token-1', platform: 'iOS' });
    expect(d.success).toHaveBeenCalledWith('notify.deviceRegistered');
    expect(d.error).not.toHaveBeenCalled();
  });

  it('注册失败优先显示后端消息，没有消息时用 i18n 兜底', async () => {
    const withMessage = deps(async () => ({ code: 500, message: 'expired' }));
    await expect(registerNotificationDevice('token', 'Android', withMessage)).resolves.toBe(false);
    expect(withMessage.error).toHaveBeenCalledWith('expired');

    const withoutMessage = deps(async () => ({ code: 500 }));
    await expect(registerNotificationDevice('token', 'Android', withoutMessage)).resolves.toBe(false);
    expect(withoutMessage.error).toHaveBeenCalledWith('notify.deviceRegisterFailed');
  });

  it('空令牌不发请求；请求异常由请求层提示并返回 false', async () => {
    const empty = deps(async () => ({ code: 0 }));
    await expect(registerNotificationDevice('  ', 'Web', empty)).resolves.toBe(false);
    expect(empty.post).not.toHaveBeenCalled();

    const failed = deps(async () => {
      throw new Error('network');
    });
    await expect(registerNotificationDevice('token', 'Web', failed)).resolves.toBe(false);
    expect(failed.success).not.toHaveBeenCalled();
  });

  it('注销令牌成功返回 true，失败返回 false', async () => {
    const ok = deps(async () => ({ code: 0 }));
    await expect(unregisterNotificationDevice('  token-2 ', ok)).resolves.toBe(true);
    expect(ok.post).toHaveBeenCalledWith('/Notify/UnregisterDevice', { token: 'token-2' });
    expect(ok.success).toHaveBeenCalledWith('notify.deviceUnregistered');

    const fail = deps(async () => ({ code: 404, message: 'missing' }));
    await expect(unregisterNotificationDevice('token-2', fail)).resolves.toBe(false);
    expect(fail.error).toHaveBeenCalledWith('missing');
  });
});
