/**
 * 工作台专注操作（Focus workspace）状态与词表测试
 *
 * 钉住会话级共享状态：默认舒展、'1' 才表示专注态、写入 sessionStorage、
 * 刷新后恢复、新会话重置、存储不可用时退回内存状态。
 *
 * 运行：pnpm test:unit core/__tests__/focusMode.spec.ts
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { SKIN_MESSAGES } from '../i18n/skin';

const KEY = 'cube-focus-mode';

async function loadFocusModule() {
  return import('../composables/useFocusMode');
}

describe('useFocusMode — 会话级专注操作', () => {
  beforeEach(() => {
    sessionStorage.clear();
    vi.resetModules();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    sessionStorage.clear();
  });

  it('首次进入默认舒展，不预先写入会话存储', async () => {
    const { useFocusMode } = await loadFocusModule();
    expect(useFocusMode().active.value).toBe(false);
    expect(sessionStorage.getItem(KEY)).toBeNull();
  });

  it("读取 sessionStorage 中的 '1' 进入专注态", async () => {
    sessionStorage.setItem(KEY, '1');
    const { useFocusMode } = await loadFocusModule();
    expect(useFocusMode().active.value).toBe(true);
  });

  it("只有 '1' 表示专注态，'0' 与其它值都回到舒展态", async () => {
    for (const raw of ['0', 'true', '', '2']) {
      sessionStorage.setItem(KEY, raw);
      vi.resetModules();
      const { useFocusMode } = await loadFocusModule();
      expect(useFocusMode().active.value, raw).toBe(false);
    }
  });

  it('切换会同步共享状态并写入会话存储，刷新（模块重载）后恢复', async () => {
    const loaded = await loadFocusModule();
    const first = loaded.useFocusMode();
    const second = loaded.useFocusMode();

    expect(first.active.value).toBe(false);
    first.toggle();
    expect(first.active.value).toBe(true);
    expect(second.active.value).toBe(true);
    expect(sessionStorage.getItem(KEY)).toBe('1');

    second.setActive(false);
    expect(first.active.value).toBe(false);
    expect(sessionStorage.getItem(KEY)).toBe('0');

    sessionStorage.setItem(KEY, '1');
    vi.resetModules();
    const reloaded = await loadFocusModule();
    expect(reloaded.useFocusMode().active.value).toBe(true);
  });

  it('sessionStorage 不可用时静默降级为内存状态', async () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new Error('storage denied');
    });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('storage denied');
    });

    const { useFocusMode } = await loadFocusModule();
    const first = useFocusMode();
    const second = useFocusMode();

    expect(first.active.value).toBe(false);
    expect(() => first.toggle()).not.toThrow();
    expect(first.active.value).toBe(true);
    expect(second.active.value).toBe(true);

    expect(() => first.setActive(false)).not.toThrow();
    expect(second.active.value).toBe(false);
  });

  it('新标签页 / 新会话（空会话存储）从舒展态开始', async () => {
    const first = await loadFocusModule();
    first.useFocusMode().toggle();
    expect(first.useFocusMode().active.value).toBe(true);

    // 新标签页拥有独立的 sessionStorage 与 JS 上下文：清空当前存储并重载模块。
    sessionStorage.clear();
    vi.resetModules();
    const second = await loadFocusModule();
    expect(second.useFocusMode().active.value).toBe(false);
  });

  it('11 种界面语言都提供专注操作词条', () => {
    expect(Object.keys(SKIN_MESSAGES)).toHaveLength(11);
    for (const [locale, messages] of Object.entries(SKIN_MESSAGES)) {
      expect(messages['focus.collapseOverview'], `${locale} collapse`).toBeTruthy();
      expect(messages['focus.expandOverview'], `${locale} expand`).toBeTruthy();
      expect(messages['focus.toggleHint'], `${locale} hint`).toBeTruthy();
      expect(messages['listPage.help'], `${locale} page help`).toBeTruthy();
      expect(messages['listPage.overview'], `${locale} overview`).toBeTruthy();
      expect(messages['listPage.metrics'], `${locale} metrics`).toBeTruthy();
    }
    expect(SKIN_MESSAGES['zh-CN']['focus.collapseOverview']).toBe('收起概览');
    expect(SKIN_MESSAGES['zh-CN']['focus.expandOverview']).toBe('展开概览');
    expect(SKIN_MESSAGES['en-US']['focus.collapseOverview']).toBe('Collapse overview');
    expect(SKIN_MESSAGES['en-US']['focus.expandOverview']).toBe('Expand overview');
  });
});
