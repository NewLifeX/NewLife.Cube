/**
 * AI 填表桥接单测
 *
 * 覆盖：无表单时安全失败、注册后应用字段值、多层表单只填最上层、注销后恢复。
 *
 * 运行：pnpm test:unit core/components/ai/__tests__/aiFormBridge.spec.ts
 */
import { describe, expect, it, vi } from 'vitest';
import { applyAiFillValues, registerAiFillTarget } from '../aiFormBridge';

describe('aiFormBridge', () => {
  it('没有注册表单时返回 false', () => {
    expect(applyAiFillValues({ Name: 'demo' })).toBe(false);
  });

  it('注册后把字段值交给目标表单', () => {
    const target = vi.fn();
    const off = registerAiFillTarget(target);
    try {
      expect(applyAiFillValues({ Name: 'demo' })).toBe(true);
      expect(target).toHaveBeenCalledWith({ Name: 'demo' });
    } finally {
      off();
    }
  });

  it('多层表单只填充最后注册的目标', () => {
    const lower = vi.fn();
    const upper = vi.fn();
    const offLower = registerAiFillTarget(lower);
    const offUpper = registerAiFillTarget(upper);
    try {
      expect(applyAiFillValues({ Name: 'demo' })).toBe(true);
      expect(upper).toHaveBeenCalledTimes(1);
      expect(lower).not.toHaveBeenCalled();
    } finally {
      offUpper();
      offLower();
    }
  });

  it('注销后可重复调用，并回退到下层表单', () => {
    const lower = vi.fn();
    const upper = vi.fn();
    const offLower = registerAiFillTarget(lower);
    const offUpper = registerAiFillTarget(upper);
    try {
      offUpper();
      offUpper();
      expect(applyAiFillValues({ Name: 'demo' })).toBe(true);
      expect(lower).toHaveBeenCalledTimes(1);
      expect(upper).not.toHaveBeenCalled();
    } finally {
      offLower();
    }
    expect(applyAiFillValues({ Name: 'demo' })).toBe(false);
  });
});
