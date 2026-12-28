import { beforeEach, describe, expect, it, vi } from 'vitest';

const { gotoPage, config } = vi.hoisted(() => ({
  gotoPage: vi.fn(),
  config: { style: 'kebab' as 'kebab' | 'pascal' },
}));

vi.mock('../router', () => ({ gotoPage }));
vi.mock('../../configure', () => ({
  getConfig: () => ({ router: { routeNamingStyle: config.style } }),
}));

import { isInAppUrl, openLink, resolveLinkUrl } from '../navigation';

describe('navigation: 站内地址识别', () => {
  it('只把站内页面路径交给 SPA 路由', () => {
    expect(isInAppUrl('/Admin/UserOnline')).toBe(true);
    expect(isInAppUrl('Admin/UserOnline?online=true')).toBe(true);
    expect(isInAppUrl('https://example.com/user')).toBe(false);
    expect(isInAppUrl('//example.com/user')).toBe(false);
    expect(isInAppUrl('mailto:admin@example.com')).toBe(false);
    expect(isInAppUrl('#section')).toBe(false);
    expect(isInAppUrl('?online=true')).toBe(false);
    expect(isInAppUrl('')).toBe(false);
    expect(isInAppUrl(undefined)).toBe(false);
  });
});

describe('navigation: 地址归一化', () => {
  it('站内地址按配置的路由命名风格归一化，外链保持原样', () => {
    config.style = 'kebab';
    expect(resolveLinkUrl('/Admin/UserOnline?source=card')).toBe('/admin/user-online?source=card');
    expect(resolveLinkUrl('https://example.com/Admin/UserOnline')).toBe('https://example.com/Admin/UserOnline');

    config.style = 'pascal';
    expect(resolveLinkUrl('/admin/user-online')).toBe('/admin/user-online');
    expect(resolveLinkUrl('/Admin/UserOnline')).toBe('/Admin/UserOnline');
  });
});

describe('navigation: 打开链接', () => {
  beforeEach(() => {
    config.style = 'kebab';
    vi.clearAllMocks();
  });

  it('空地址不执行任何跳转', () => {
    const open = vi.spyOn(window, 'open').mockImplementation(() => null);
    expect(openLink(undefined)).toBe(false);
    expect(gotoPage).not.toHaveBeenCalled();
    expect(open).not.toHaveBeenCalled();
    open.mockRestore();
  });

  it('站内同标签链接交给 vue-router，不刷新整个页面', () => {
    expect(openLink('/Admin/UserOnline')).toBe(true);
    expect(gotoPage).toHaveBeenCalledWith('/admin/user-online');
  });

  it('新标签打开站内链接时使用归一化地址并保留原页面', () => {
    const open = vi.spyOn(window, 'open').mockImplementation(() => null);
    expect(openLink('/Admin/UserOnline', { newTab: true })).toBe(true);
    expect(open).toHaveBeenCalledWith('/admin/user-online', '_blank', 'noopener,noreferrer');
    expect(gotoPage).not.toHaveBeenCalled();
    open.mockRestore();
  });

  it('新标签打开站外链接时原样传入且不带 opener', () => {
    const open = vi.spyOn(window, 'open').mockImplementation(() => null);
    expect(openLink('https://example.com/Admin/UserOnline', { newTab: true })).toBe(true);
    expect(open).toHaveBeenCalledWith('https://example.com/Admin/UserOnline', '_blank', 'noopener,noreferrer');
    expect(gotoPage).not.toHaveBeenCalled();
    open.mockRestore();
  });
});
