/**
 * User_Nav 纯逻辑测试：本人账户区、管理员查看指定用户、权限边界、目标编号解析与路由风格。
 */
import { describe, expect, it } from 'vitest';
import {
  buildUserNavModel,
  buildUserNavTarget,
  parseUserId,
  resolveAccountKey,
  resolveTargetUserId,
  resolveUserRouteKey,
} from '../utils/userNav';

describe('userNav —— 目标编号解析', () => {
  it.each([
    [7, 7],
    ['7', 7],
    [' 42 ', 42],
    [['9', '10'], 9],
    [0, 0],
    [-1, 0],
    ['0', 0],
    ['-5', 0],
    ['1.5', 0],
    ['1e3', 0],
    ['0x10', 0],
    ['7abc', 0],
    ['', 0],
    [null, 0],
    [Number.MAX_SAFE_INTEGER + 1, 0],
  ])('parseUserId(%j) = %i', (value, expected) => {
    expect(parseUserId(value)).toBe(expected);
  });

  it('关联列表页的普通记录 id 不会被误认为用户编号', () => {
    expect(resolveTargetUserId({ path: '/Admin/Log', query: { id: '99' } })).toBe(0);
    expect(resolveTargetUserId({ path: '/Admin/Log', query: { userId: '7', id: '99' } })).toBe(7);
  });

  it('资料详情与编辑页支持路由 id、userId、Id 三种来源', () => {
    expect(resolveTargetUserId({ path: '/Admin/User/Detail/12', query: {} })).toBe(12);
    expect(resolveTargetUserId({ path: '/Admin/User/Detail', query: { Id: '13' } })).toBe(13);
    expect(resolveTargetUserId({ path: '/Admin/User/Edit', query: { id: '14' } })).toBe(14);
    expect(resolveTargetUserId({ path: '/Admin/User/Edit', query: { userId: '15', Id: '16' } })).toBe(15);
  });
});

describe('userNav —— 路径识别', () => {
  it('识别本人账户的三种路径', () => {
    expect(resolveAccountKey('/profile')).toBe('profile');
    expect(resolveAccountKey('/profile/security?tab=1')).toBe('security');
    expect(resolveAccountKey('/profile/tenants/')).toBe('tenants');
    expect(resolveAccountKey('/Admin/User')).toBeNull();
  });

  it('识别 PascalCase 与 kebab 两种路由风格的指定用户页面', () => {
    expect(resolveUserRouteKey('/Admin/User/Detail')).toBe('basic');
    expect(resolveUserRouteKey('/Admin/User/Detail/42')).toBe('basic');
    expect(resolveUserRouteKey('/Admin/User/Edit?Id=42')).toBe('basic');
    expect(resolveUserRouteKey('/Admin/UserConnect')).toBe('binds');
    expect(resolveUserRouteKey('/admin/user-token')).toBe('tokens');
    expect(resolveUserRouteKey('/Admin/UserOnline')).toBe('sessions');
    expect(resolveUserRouteKey('/admin/user-online')).toBe('sessions');
    expect(resolveUserRouteKey('/admin/o-auth-log')).toBe('oauth');
    expect(resolveUserRouteKey('/Admin/Log')).toBe('logs');
    expect(resolveUserRouteKey('/Admin/NotificationRecord')).toBe('notices');
    expect(resolveUserRouteKey('/Admin/User')).toBeNull();
    expect(resolveUserRouteKey('/Admin/LogDetail')).toBeNull();
  });
});

describe('userNav —— 本人账户导航', () => {
  it('多租户开启时显示三项，并标出当前页', () => {
    const model = buildUserNavModel({ path: '/profile/security', enableTenant: true });
    expect(model?.kind).toBe('account');
    expect(model?.items.map((item) => [item.key, item.path, item.active])).toEqual([
      ['profile', '/profile', false],
      ['security', '/profile/security', true],
      ['tenants', '/profile/tenants', false],
    ]);
  });

  it('多租户关闭时只有两项；已经位于租户页时保留入口避免标签消失', () => {
    const closed = buildUserNavModel({ path: '/profile', enableTenant: false });
    expect(closed?.items.map((item) => item.key)).toEqual(['profile', 'security']);

    const onTenants = buildUserNavModel({ path: '/profile/tenants', enableTenant: false });
    expect(onTenants?.items.map((item) => item.key)).toEqual(['profile', 'security', 'tenants']);
    expect(onTenants?.items[2].active).toBe(true);
  });

  it('普通列表页不显示账户导航', () => {
    expect(buildUserNavModel({ path: '/Admin/User', enableTenant: true })).toBeNull();
  });
});

describe('userNav —— 管理员查看指定用户', () => {
  it('系统管理员在令牌页获得完整七项，目标编号写入查询参数', () => {
    const model = buildUserNavModel({
      path: '/Admin/UserToken',
      query: { userId: '42', pageIndex: '2' },
      currentUserId: 1,
      isSystemAdmin: true,
    });

    expect(model?.kind).toBe('user');
    expect(model?.targetId).toBe(42);
    expect(model?.items.map((item) => item.key)).toEqual([
      'basic',
      'binds',
      'tokens',
      'sessions',
      'oauth',
      'logs',
      'notices',
    ]);
    expect(model?.items.map((item) => item.path)).toEqual([
      '/Admin/User/Detail',
      '/Admin/UserConnect',
      '/Admin/UserToken',
      '/Admin/UserOnline',
      '/Admin/OAuthLog',
      '/Admin/Log',
      '/Admin/NotificationRecord',
    ]);
    expect(model?.items.every((item) => item.active === (item.key === 'tokens'))).toBe(true);
    expect(model?.items[0].query).toEqual({ Id: '42' });
    expect(model?.items[1].query).toEqual({ userId: '42' });
    expect(model?.items[3].query).toEqual({ userId: '42' });
    expect(model?.items[6].query).toEqual({ channel: 'InApp', userId: '42' });
  });

  it('可单独构建某个导航目标，用于旧版 ?tab= 深链跳转', () => {
    expect(buildUserNavTarget('logs', 42)).toMatchObject({
      key: 'logs',
      path: '/Admin/Log',
      query: { userId: '42' },
    });
    expect(buildUserNavTarget('basic', 42)).toMatchObject({
      path: '/Admin/User/Detail',
      query: { Id: '42' },
    });
    expect(buildUserNavTarget('notices', 42, 'kebab')).toMatchObject({
      path: '/admin/notification-record',
      query: { channel: 'InApp', userId: '42' },
    });
    expect(buildUserNavTarget('unknown', 42)).toBeNull();
    expect(buildUserNavTarget('logs', 0)).toBeNull();
  });

  it('资料详情/编辑页都以资料项为激活项', () => {
    const detail = buildUserNavModel({
      path: '/Admin/User/Detail/42',
      currentUserId: 1,
      isSystemAdmin: true,
    });
    expect(detail?.targetId).toBe(42);
    expect(detail?.items.find((item) => item.active)?.key).toBe('basic');

    const edit = buildUserNavModel({
      path: '/Admin/User/Edit',
      query: { Id: '42' },
      currentUserId: 1,
      isSystemAdmin: true,
    });
    expect(edit?.targetId).toBe(42);
    expect(edit?.items.find((item) => item.active)?.key).toBe('basic');
  });

  it('缺少目标编号或路径不匹配时不显示', () => {
    expect(
      buildUserNavModel({ path: '/Admin/UserToken', currentUserId: 1, isSystemAdmin: true }),
    ).toBeNull();
    expect(
      buildUserNavModel({ path: '/Admin/UserToken', query: { userId: 'abc' }, currentUserId: 1, isSystemAdmin: true }),
    ).toBeNull();
    expect(
      buildUserNavModel({ path: '/Cube/Widget', query: { userId: '2' }, currentUserId: 1, isSystemAdmin: true }),
    ).toBeNull();
  });

  it('非系统管理员不能通过查询参数打开他人上下文', () => {
    expect(
      buildUserNavModel({ path: '/Admin/UserToken', query: { userId: '2' }, currentUserId: 1 }),
    ).toBeNull();
    expect(
      buildUserNavModel({
        path: '/Admin/UserToken',
        query: { userId: '2' },
        currentUserId: 1,
        isSystemAdmin: false,
      }),
    ).toBeNull();
    // 未提供当前用户编号时同样拒绝
    expect(buildUserNavModel({ path: '/Admin/Log', query: { userId: '1' }, isSystemAdmin: false })).toBeNull();
  });

  it('非系统管理员查看本人关联页时可以使用本人上下文', () => {
    const model = buildUserNavModel({
      path: '/Admin/Log',
      query: { userId: '7' },
      currentUserId: 7,
      isSystemAdmin: false,
    });
    expect(model?.kind).toBe('user');
    expect(model?.targetId).toBe(7);
    expect(model?.items.find((item) => item.active)?.key).toBe('logs');
  });
});

describe('userNav —— 路由命名风格', () => {
  it('kebab 风格生成小写短横线路由，并能匹配激活项', () => {
    const model = buildUserNavModel({
      path: '/admin/user-token',
      query: { userId: '9' },
      currentUserId: 1,
      isSystemAdmin: true,
      routeNamingStyle: 'kebab',
    });
    expect(model?.items.map((item) => item.path)).toEqual([
      '/admin/user/detail',
      '/admin/user-connect',
      '/admin/user-token',
      '/admin/user-online',
      '/admin/o-auth-log',
      '/admin/log',
      '/admin/notification-record',
    ]);
    expect(model?.items.find((item) => item.active)?.key).toBe('tokens');
  });
});
