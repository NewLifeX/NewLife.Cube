import { describe, expect, it } from 'vitest';
import { readSharePayload, stripCredentialParams, toAbsoluteShareUrl } from '../shareList.logic';

describe('列表分享参数', () => {
  it('去掉凭据和空值', () => {
    expect(
      stripCredentialParams({
        q: '泵',
        token: 'jwt',
        share: 'tok',
        access_token: 'a',
        Name: '',
        _query: 'x',
      }),
    ).toEqual({ q: '泵' });
  });

  it('相对路径补上站点源', () => {
    expect(toAbsoluteShareUrl('/Admin/User?q=a&share=tok', 'https://cube.test')).toBe(
      'https://cube.test/Admin/User?q=a&share=tok',
    );
    expect(toAbsoluteShareUrl('https://cube.test/Admin/User', 'https://other.test')).toBe(
      'https://cube.test/Admin/User',
    );
  });

  it('从业务体读取链接', () => {
    expect(
      readSharePayload(
        { code: 0, data: { url: '/Admin/User?q=a&share=abc', expire: '2099-01-01', token: 'abc' } },
        'https://cube.test',
      ),
    ).toEqual({
      url: 'https://cube.test/Admin/User?q=a&share=abc',
      expire: '2099-01-01',
      token: 'abc',
    });
  });

  it('缺少令牌时返回空', () => {
    expect(readSharePayload({ data: { url: '/Admin/User' } })).toBeNull();
  });
});
