import { beforeEach, describe, expect, it, vi } from 'vitest';

const { gotoPage } = vi.hoisted(() => ({ gotoPage: vi.fn() }));

vi.mock('../utils/router', () => ({ gotoPage }));
vi.mock('../configure', () => ({
  getConfig: () => ({ router: { routeNamingStyle: 'pascal' } }),
}));

import { openMenuTab, resolveMenuTarget } from '../utils/menuTab';

describe('resolveMenuTarget — 菜单打开方式', () => {
  it('空地址不打开', () => {
    expect(resolveMenuTarget('')).toEqual({ kind: 'none', url: '' });
  });

  it('普通相对路径走前端路由', () => {
    expect(resolveMenuTarget('/School/Abc')).toEqual({ kind: 'route', url: '/School/Abc' });
  });

  it('站外地址整页跳转', () => {
    expect(resolveMenuTarget('https://example.com/a')).toEqual({
      kind: 'external',
      url: 'https://example.com/a',
    });
    expect(resolveMenuTarget('//example.com/a')).toEqual({
      kind: 'external',
      url: '//example.com/a',
    });
  });

  it('NewWindow 优先于站外判断，新窗口打开', () => {
    expect(resolveMenuTarget('/School/Abc', true)).toEqual({
      kind: 'newWindow',
      url: '/School/Abc',
    });
    expect(resolveMenuTarget('https://example.com/a', true)).toEqual({
      kind: 'newWindow',
      url: 'https://example.com/a',
    });
  });
});

describe('openMenuTab — 非实体控制器自定义页新窗口打开', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('NewWindow 菜单调用 window.open，不进入 vue-router', () => {
    const open = vi.spyOn(window, 'open').mockImplementation(() => null);

    openMenuTab({ url: '/School/Abc', title: '自定义页', newWindow: true });

    expect(open).toHaveBeenCalledWith('/School/Abc', '_blank', 'noopener,noreferrer');
    expect(gotoPage).not.toHaveBeenCalled();
  });

  it('普通菜单仍走前端路由', () => {
    openMenuTab({ url: '/Admin/User' });

    expect(gotoPage).toHaveBeenCalledWith('/Admin/User');
  });
});
