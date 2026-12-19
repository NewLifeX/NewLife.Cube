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
    setLayout('vue');
  });

  it('内置布局为新 Vue 统一壳层，旧布局值不再可选', () => {
    expect(BUILT_IN_LAYOUTS.map((item) => item.id)).toEqual(['vue']);
    expect(BUILT_IN_LAYOUTS[0]?.id).toBe('vue');
    expect(BUILT_IN_LAYOUTS[0]?.label).toBeTruthy();
    expect(BUILT_IN_LAYOUTS.some((item) => item.id === 'top-menu')).toBe(false);
  });

  it('切换未注册布局时保持当前布局', () => {
    setLayout('vue');
    setLayout('top-menu');
    expect(currentLayoutId.value).toBe('vue');
    expect(localStorage.getItem(STORAGE_KEY)).toBe('vue');
  });
});
