/**
 * 响应解包工具测试
 *
 * `request` 已把 axios 响应解包为业务体 ApiResponse，页面取数必须走 `data`；
 * unwrapApiData 负责这条约定，并兼容少数返回裸数组/裸对象的接口。
 *
 * 运行：pnpm test:unit core/utils/__tests__/response.spec.ts
 */
import { afterEach, describe, expect, it, vi } from 'vitest';
import { handleApiResponse, unwrapApiData } from '../response';

afterEach(() => vi.restoreAllMocks());

describe('unwrapApiData 业务体解包', () => {
  it('应该取出 data 当返回标准 ApiResponse 时', () => {
    expect(unwrapApiData({ code: 0, data: { system: '/api/Admin/Index/Main' } })).toEqual({
      system: '/api/Admin/Index/Main',
    });
  });

  it('应该原样返回裸数组 当接口直接返回数组时', () => {
    expect(unwrapApiData([{ name: 'a' }])).toEqual([{ name: 'a' }]);
  });

  it('应该原样返回裸对象 当响应不是信封时', () => {
    expect(unwrapApiData({ count: 1 })).toEqual({ count: 1 });
  });

  it('应该返回 undefined 当响应为空或 data 为空时', () => {
    expect(unwrapApiData(undefined)).toBeUndefined();
    expect(unwrapApiData(null)).toBeUndefined();
    expect(unwrapApiData({ code: 0, data: null })).toBeUndefined();
  });
});

describe('handleApiResponse 调试输出', () => {
  it('应该在处理正常与失败响应时不输出调试日志', () => {
    const spies = [
      vi.spyOn(console, 'log'),
      vi.spyOn(console, 'info'),
      vi.spyOn(console, 'debug'),
    ].map((spy) => spy.mockImplementation(() => undefined));

    expect(handleApiResponse({ code: 0, data: { ok: true } }).success).toBe(true);
    expect(handleApiResponse({ code: 500, message: 'failed' }, { showErrorMessage: false }).success).toBe(false);
    expect(spies.map((spy) => spy.mock.calls.length)).toEqual([0, 0, 0]);
  });
});
