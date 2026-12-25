/**
 * 壳层 AI 开关：与 /Cube/GetAiConfig 的 AISwitch 对齐，默认关闭。
 *
 * 运行：pnpm test:unit core/composables/__tests__/useAiEnabled.spec.ts
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { defineComponent, nextTick } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import { resetAiEnabledForTests, useAiEnabled } from '../useAiEnabled';

const fetchMock = vi.fn();

const Probe = defineComponent({
  setup() {
    const enabled = useAiEnabled();
    return { enabled };
  },
  template: '<span class="ai-flag">{{ enabled ? "on" : "off" }}</span>',
});

describe('useAiEnabled', () => {
  beforeEach(() => {
    resetAiEnabledForTests();
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    resetAiEnabledForTests();
  });

  it('AISwitch 关闭时保持关闭', async () => {
    fetchMock.mockResolvedValue({
      ok: true,
      json: async () => ({ data: { aiSwitch: false } }),
    });
    const wrapper = mount(Probe);
    await flushPromises();
    await nextTick();
    expect(wrapper.find('.ai-flag').text()).toBe('off');
    wrapper.unmount();
  });

  it('AISwitch 开启时变为可用', async () => {
    fetchMock.mockResolvedValue({
      ok: true,
      json: async () => ({ data: { AISwitch: true } }),
    });
    const wrapper = mount(Probe);
    await flushPromises();
    await nextTick();
    expect(wrapper.find('.ai-flag').text()).toBe('on');
    wrapper.unmount();
  });
});
