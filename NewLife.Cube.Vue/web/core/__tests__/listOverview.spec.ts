/** 按页面保存的大卡片概览折叠状态。 */
import { nextTick, ref } from 'vue';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { LIST_OVERVIEW_STORAGE_PREFIX, useListOverview } from '../composables/useListOverview';

afterEach(() => {
  localStorage.clear();
  vi.restoreAllMocks();
});

describe('useListOverview', () => {
  it('默认展开，按页面键分别记忆，切换不串页', async () => {
    const key = ref('/Admin/User');
    const first = useListOverview(key);
    expect(first.collapsed.value).toBe(false);
    first.setCollapsed(true);
    expect(first.collapsed.value).toBe(true);
    expect(localStorage.getItem(`${LIST_OVERVIEW_STORAGE_PREFIX}/Admin/User`)).toBe('1');
    const other = useListOverview('/Admin/Role');
    expect(other.collapsed.value).toBe(false);
    key.value = '/Admin/Role';
    await nextTick();
    expect(first.collapsed.value).toBe(false);
    first.setCollapsed(false);
    expect(localStorage.getItem(`${LIST_OVERVIEW_STORAGE_PREFIX}/Admin/Role`)).toBe('0');
  });

  it('本地存储不可用时静默退回内存状态，不阻断折叠', () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new Error('storage denied');
    });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('storage denied');
    });
    const state = useListOverview('/Admin/User');
    expect(state.collapsed.value).toBe(false);
    expect(() => state.setCollapsed(true)).not.toThrow();
    expect(state.collapsed.value).toBe(true);
    expect(() => state.toggle()).not.toThrow();
    expect(state.collapsed.value).toBe(false);
  });
});
