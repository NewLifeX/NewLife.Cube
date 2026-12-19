/**
 * 安全中心展示层纯函数测试（不依赖浏览器）。
 *
 * 运行：pnpm --filter ./NewLife.Cube.Vue/web run test:unit core/__tests__/security.logic.spec.ts
 */
import { describe, expect, it } from 'vitest';
import {
  buildBindingItems,
  computeSecurityScore,
  countBoundAccounts,
  scorePasswordStrength,
} from '../pages/security.logic';

describe('scorePasswordStrength', () => {
  it('空密码为 0，非空弱密码至少 1', () => {
    expect(scorePasswordStrength('')).toBe(0);
    expect(scorePasswordStrength('a')).toBe(1);
    expect(scorePasswordStrength('abcdefgh')).toBe(1);
  });

  it('随长度与字符种类递增，复杂密码达到 4 档', () => {
    expect(scorePasswordStrength('abcdefgh1')).toBe(2);
    expect(scorePasswordStrength('Abcdefgh1')).toBe(3);
    expect(scorePasswordStrength('NewPass#2026')).toBe(4);
  });
});

describe('computeSecurityScore', () => {
  it('启用 + 邮箱 + 手机已验证但未开 MFA 时为 60', () => {
    expect(
      computeSecurityScore({
        enable: true,
        mailVerified: true,
        mobileVerified: true,
        mfaEnabled: false,
        mfaAvailable: true,
      }),
    ).toBe(60);
  });

  it('全部保护开启时为 100', () => {
    expect(
      computeSecurityScore({
        enable: true,
        mailVerified: true,
        mobileVerified: true,
        mfaEnabled: true,
        mfaAvailable: true,
      }),
    ).toBe(100);
  });

  it('后端未提供 MFA 能力时不把该项计入分母', () => {
    expect(
      computeSecurityScore({
        enable: true,
        mailVerified: true,
        mobileVerified: true,
        mfaEnabled: false,
        mfaAvailable: false,
      }),
    ).toBe(100);
  });

  it('未加载或未启用时返回与现状相符的低分', () => {
    expect(computeSecurityScore({})).toBe(0);
    expect(
      computeSecurityScore({ enable: true, mailVerified: true, mfaAvailable: false }),
    ).toBe(67);
  });
});

describe('buildBindingItems', () => {
  it('按 provider 名称忽略大小写配对，展示昵称优先于名称', () => {
    const items = buildBindingItems(
      [
        { name: 'GitHub', nickName: 'GitHub 账号', logo: '/g.png' },
        { name: 'Weixin', nickName: '企业微信' },
      ],
      [{ provider: 'github', nickName: 'octocat', name: 'octo' }],
    );

    expect(items).toEqual([
      {
        name: 'GitHub',
        nickName: 'GitHub 账号',
        logo: '/g.png',
        bound: true,
        account: 'octocat',
      },
      { name: 'Weixin', nickName: '企业微信', logo: undefined, bound: false, account: undefined },
    ]);
  });

  it('没有 provider 时返回空列表', () => {
    expect(buildBindingItems([], [{ provider: 'github' }])).toEqual([]);
  });
});

describe('countBoundAccounts', () => {
  it('手机、邮箱与第三方一起统计已绑定数', () => {
    const { bound, total } = countBoundAccounts({
      mailVerified: true,
      mobileVerified: false,
      bindItems: [
        { name: 'GitHub', bound: true, account: 'octocat' },
        { name: 'Weixin', bound: false },
      ],
    });
    expect(bound).toBe(2);
    expect(total).toBe(4);
  });
});
