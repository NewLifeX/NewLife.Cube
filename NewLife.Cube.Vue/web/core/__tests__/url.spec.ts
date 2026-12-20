import { describe, it, expect, vi } from 'vitest';
import {
  getValueByKey,
  isExternalUrl,
  normalizeMenuUrl,
  pickQueryParams,
  resolveAssetUrl,
  resolveKey,
  routeToApiPrefix,
} from '@newlifex/cube-vue/core/utils/url';

// 用可变变量驱动 mock，便于覆盖不同 baseUrl 形态
const state = vi.hoisted(() => ({ baseUrl: 'http://localhost:5000' }));
vi.mock('@newlifex/cube-vue/core/configure', () => ({
  getConfig: () => ({ request: { baseUrl: state.baseUrl } }),
}));

describe('resolveAssetUrl（资源地址拼接 baseUrl）', () => {
  it('空值返回空串', () => {
    expect(resolveAssetUrl('')).toBe('');
    expect(resolveAssetUrl(null)).toBe('');
    expect(resolveAssetUrl(undefined)).toBe('');
  });

  it('绝对地址（http/https/协议相对/data/blob）原样返回', () => {
    expect(resolveAssetUrl('https://x.com/a.png')).toBe('https://x.com/a.png');
    expect(resolveAssetUrl('http://x.com/a.png')).toBe('http://x.com/a.png');
    expect(resolveAssetUrl('//x.com/a.png')).toBe('//x.com/a.png');
    expect(resolveAssetUrl('data:image/png;base64,abc')).toBe('data:image/png;base64,abc');
    expect(resolveAssetUrl('blob:http://x/uuid')).toBe('blob:http://x/uuid');
  });

  it('以「/」开头的相对路径拼接 baseUrl', () => {
    expect(resolveAssetUrl('/cube/image?id=1.png')).toBe(
      'http://localhost:5000/cube/image?id=1.png',
    );
  });

  it('不带「/」的相对地址拼接 baseUrl + 斜杠', () => {
    expect(resolveAssetUrl('cube/image.png')).toBe('http://localhost:5000/cube/image.png');
  });

  it('baseUrl 带尾斜杠时归一，不出现双斜杠', () => {
    state.baseUrl = 'http://localhost:5000/';
    expect(resolveAssetUrl('/cube/image.png')).toBe('http://localhost:5000/cube/image.png');
    state.baseUrl = 'http://localhost:5000';
  });

  it('baseUrl 为完整地址且带 /api 前缀时，剥离 /api 再拼接（资源走根路径）', () => {
    state.baseUrl = 'http://localhost:6100/api';
    expect(resolveAssetUrl('/cube/image?id=1.png')).toBe('http://localhost:6100/cube/image?id=1.png');
    expect(resolveAssetUrl('/Content/images/logo.png')).toBe('http://localhost:6100/Content/images/logo.png');
    expect(resolveAssetUrl('/Sso/Avatar?id=1')).toBe('http://localhost:6100/Sso/Avatar?id=1');
    expect(resolveAssetUrl('cube/image.png')).toBe('http://localhost:6100/cube/image.png');
    state.baseUrl = 'http://localhost:5000';
  });

  it('baseUrl 为空时返回原始路径（前后端同域回退）', () => {
    state.baseUrl = '';
    expect(resolveAssetUrl('/cube/image.png')).toBe('/cube/image.png');
    state.baseUrl = 'http://localhost:5000';
  });

  it('baseUrl 为路径前缀（如 /api）时原样返回（资源无 /api 前缀）', () => {
    state.baseUrl = '/api';
    expect(resolveAssetUrl('/cube/image.png')).toBe('/cube/image.png');
    expect(resolveAssetUrl('/Content/images/logo.png')).toBe('/Content/images/logo.png');
    expect(resolveAssetUrl('/Sso/Avatar?id=1')).toBe('/Sso/Avatar?id=1');
    state.baseUrl = 'http://localhost:5000';
  });
});

describe('菜单地址：站外识别与命名风格转换', () => {
  it('isExternalUrl 只认完整 URL 与协议相对地址', () => {
    expect(isExternalUrl('https://example.com/a')).toBe(true);
    expect(isExternalUrl('http://example.com/a')).toBe(true);
    expect(isExternalUrl('//example.com/a')).toBe(true);
    expect(isExternalUrl('/Admin/User')).toBe(false);
    expect(isExternalUrl('Admin/User')).toBe(false);
    expect(isExternalUrl('')).toBe(false);
  });

  it('站外地址原样返回，不拆段拼接成 /https:/...', () => {
    expect(normalizeMenuUrl('https://example.com/a/b', 'kebab')).toBe('https://example.com/a/b');
    expect(normalizeMenuUrl('//example.com/a/b', 'kebab')).toBe('//example.com/a/b');
  });

  it('站内路径仍按命名风格转换', () => {
    expect(normalizeMenuUrl('/Admin/User', 'kebab')).toBe('/admin/user');
    expect(normalizeMenuUrl('/EMS/EnergyReport', 'pascal')).toBe('/EMS/EnergyReport');
  });

  it('历史菜单的 ~/ 前缀转为站点根路径', () => {
    expect(normalizeMenuUrl('~/Admin/User', 'kebab')).toBe('/admin/user');
    expect(normalizeMenuUrl('~/Admin/User', 'pascal')).toBe('/Admin/User');
    expect(normalizeMenuUrl('~/Admin/User?tab=list', 'kebab')).toBe('/admin/user?tab=list');
    expect(normalizeMenuUrl('/~/Admin/User', 'kebab')).toBe('/admin/user');
    expect(normalizeMenuUrl('/~/Admin/User', 'pascal')).toBe('/Admin/User');
    expect(normalizeMenuUrl('/~/Admin/User?tab=list', 'kebab')).toBe('/admin/user?tab=list');
  });
});

describe('routeToApiPrefix（路由路径转 API 前缀）', () => {
  it('普通路由与短横线路由转为 PascalCase API 路径', () => {
    expect(routeToApiPrefix('/Admin/User')).toBe('/api/Admin/User');
    expect(routeToApiPrefix('/admin/user-profile')).toBe('/api/Admin/UserProfile');
  });

  it('历史 ~/ 前缀（含前导斜杠）按站点根路径处理，不产生 /api/~/ 请求', () => {
    expect(routeToApiPrefix('~/Admin/Log')).toBe('/api/Admin/Log');
    expect(routeToApiPrefix('/~/Admin/Log')).toBe('/api/Admin/Log');
  });
});

describe('resolveKey（字段名大小写容错）', () => {
  it('精确命中优先', () => {
    expect(resolveKey({ Name: 'a' }, 'Name')).toBe('Name');
    expect(resolveKey({ name: 'a' }, 'name')).toBe('name');
  });

  it('翻转首字母命中常规 PascalCase ↔ camelCase', () => {
    expect(resolveKey({ enable: true }, 'Enable')).toBe('enable');
    expect(resolveKey({ Enable: true }, 'enable')).toBe('Enable');
    expect(resolveKey({ createIP: '1.1.1.1' }, 'CreateIP')).toBe('createIP');
  });

  it('首部连续大写缩写经 camelCase 序列化后仍能命中', () => {
    expect(resolveKey({ aiSwitch: true }, 'AISwitch')).toBe('aiSwitch');
    expect(resolveKey({ ipAddress: '1.1.1.1' }, 'IPAddress')).toBe('ipAddress');
    expect(resolveKey({ aiModel: 'm' }, 'AIModel')).toBe('aiModel');
  });

  it('反向（数据 PascalCase、字段 camelCase）与全大写简写仍能命中', () => {
    expect(resolveKey({ AISwitch: true }, 'aiSwitch')).toBe('AISwitch');
    expect(resolveKey({ id: 1 }, 'ID')).toBe('id');
    expect(resolveKey({ ID: 1 }, 'id')).toBe('ID');
  });

  it('未命中时返回原 key', () => {
    expect(resolveKey({}, 'AISwitch')).toBe('AISwitch');
  });

  it('getValueByKey 能读取缩写字段值', () => {
    expect(getValueByKey({ aiSwitch: true, aiModel: 'm' }, 'AISwitch')).toBe(true);
    expect(getValueByKey({ aiSwitch: true, aiModel: 'm' }, 'AIModel')).toBe('m');
  });
});

describe('pickQueryParams（URL query → 列表附加筛选）', () => {
  it('保留标量参数并忽略内部参数', () => {
    expect(pickQueryParams({ tenantId: '5', lang: 'zh-CN', _query: 'x' })).toEqual({
      tenantId: '5',
      lang: 'zh-CN',
    });
  });

  it('数组只取第一个值，空数组忽略', () => {
    expect(pickQueryParams({ tenantId: ['5', '6'], empty: [] })).toEqual({ tenantId: '5' });
  });

  it('丢掉分享凭据和登录令牌', () => {
    expect(pickQueryParams({ q: 'abc', share: 'tok', token: 'jwt', access_token: 'a' })).toEqual({
      q: 'abc',
    });
  });

  it('空 query 返回空对象', () => {
    expect(pickQueryParams(null)).toEqual({});
    expect(pickQueryParams(undefined)).toEqual({});
  });
});
