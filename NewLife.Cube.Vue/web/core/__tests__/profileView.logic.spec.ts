/**
 * 个人中心展示层纯函数测试（不依赖浏览器）。
 *
 * 运行：pnpm --filter ./NewLife.Cube.Vue/web run test:unit core/__tests__/profileView.logic.spec.ts
 */
import { describe, expect, it } from 'vitest';
import {
  buildProfileSubtitleParts,
  buildProfileTimeline,
  formatProfileDate,
  profileInitial,
  splitRoleNames,
} from '../pages/profileView.logic';

describe('profileView.logic', () => {
  it('空日期与 0001-01-01 显示占位符，其余原样展示', () => {
    expect(formatProfileDate()).toBe('-');
    expect(formatProfileDate('')).toBe('-');
    expect(formatProfileDate('0001-01-01T00:00:00')).toBe('-');
    expect(formatProfileDate('2026-01-01T08:00:00')).toBe('2026-01-01T08:00:00');
  });

  it('头像首字母兼容英文与中文，空值回退问号', () => {
    expect(profileInitial('alice')).toBe('A');
    expect(profileInitial('测试用户')).toBe('测');
    expect(profileInitial('  ')).toBe('?');
    expect(profileInitial(undefined)).toBe('?');
  });

  it('拆分中英文逗号拼接的角色名并去掉空项', () => {
    expect(splitRoleNames('系统管理员, 普通用户，访客, ')).toEqual(['系统管理员', '普通用户', '访客']);
    expect(splitRoleNames(undefined)).toEqual([]);
    expect(splitRoleNames('')).toEqual([]);
  });

  it('摘要片段只包含真实存在的数据，缺省时不产生空分隔项', () => {
    expect(
      buildProfileSubtitleParts({
        roleNames: '管理员',
        enableTenant: true,
        tenantName: '',
        systemConsoleName: '系统后台',
        registerTime: '2026-02-03',
        registerLabel: '注册时间',
      }),
    ).toEqual(['管理员', '系统后台', '注册时间 2026-02-03']);

    expect(
      buildProfileSubtitleParts({
        enableTenant: false,
        systemConsoleName: '系统后台',
        registerTime: '0001-01-01',
        registerLabel: '注册时间',
      }),
    ).toEqual([]);
  });

  it('最近活动只由上次登录与注册两条真实时间线组成', () => {
    expect(
      buildProfileTimeline({
        lastLogin: '2026-01-01T10:00:00',
        lastLoginIP: '10.0.0.1',
        registerTime: '',
        registerIP: '',
      }),
    ).toEqual([
      { kind: 'login', time: '2026-01-01T10:00:00', ip: '10.0.0.1' },
      { kind: 'register', time: '-', ip: '-' },
    ]);
    expect(buildProfileTimeline(null)).toEqual([]);
  });
});
