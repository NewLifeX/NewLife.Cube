import { afterEach, describe, expect, it } from 'vitest';
import {
  BUILT_IN_LAYOUTS,
  STORAGE_KEY,
  currentLayoutId,
  setLayout,
} from '../composables/useLayout';

describe('布局注册', () => {
  afterEach(() => {
    localStorage.removeItem(STORAGE_KEY);
    setLayout('top-menu');
  });

  it('注册并可切换控制台布局', () => {
    const option = BUILT_IN_LAYOUTS.find((item) => item.id === 'console');

    expect(option).toBeDefined();
    expect(option?.label).toBeTruthy();

    setLayout('console');
    expect(currentLayoutId.value).toBe('console');
    expect(localStorage.getItem(STORAGE_KEY)).toBe('console');
  });
});
