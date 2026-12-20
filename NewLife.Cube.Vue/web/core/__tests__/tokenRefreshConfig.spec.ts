import { describe, expect, it } from 'vitest';
import { config } from '../../configs/config';

describe('官方 Vue 认证配置', () => {
  it('启用访问令牌过期后的自动续期', () => {
    expect(config.auth?.tokenRefresh?.enabled).toBe(true);
  });
});
