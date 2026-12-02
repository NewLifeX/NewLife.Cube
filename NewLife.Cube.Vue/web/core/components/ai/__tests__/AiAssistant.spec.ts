/**
 * AI 助手悬浮窗组件测试
 *
 * 覆盖：
 * 1. AISwitch 开启时渲染悬浮球，点击打开面板；
 * 2. AISwitch 关闭时整体不渲染（默认关闭，不应出现悬浮球）；
 * 3. 快捷指令按页面类型适配（列表页同时给出分析与填表）。
 *
 * 运行：pnpm test:unit core/components/ai/__tests__/AiAssistant.spec.ts
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { nextTick } from 'vue';
import AiAssistant from '../AiAssistant.vue';
import { testI18n } from '../../../__tests__/helpers/i18n';

const fetchMock = vi.fn();

/** 模拟 /Cube/GetAiConfig 返回（后端为 camelCase，如 aiSwitch/aiPrimaryColor） */
function configResponse(data: Record<string, unknown>) {
  return {
    ok: true,
    json: async () => ({ code: 0, data }),
  };
}

async function mountAssistant(page = 'list', data: Record<string, unknown> = { aiSwitch: true }) {
  fetchMock.mockResolvedValue(configResponse(data));
  const wrapper = mount(AiAssistant, {
    props: { page, url: 'Admin/User' },
    global: { plugins: [ElementPlus, testI18n] },
  });
  await flushPromises();
  return wrapper;
}

describe('AiAssistant', () => {
  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('AISwitch 开启时渲染悬浮球，点击后打开对话面板', async () => {
    const wrapper = await mountAssistant('list', { aiSwitch: true });

    expect(fetchMock).toHaveBeenCalledWith('/Cube/GetAiConfig', expect.anything());
    expect(wrapper.find('.ai-assistant').exists()).toBe(true);
    expect(wrapper.find('.ai-fab').exists()).toBe(true);
    expect(wrapper.find('.ai-panel').exists()).toBe(false);

    await wrapper.find('.ai-fab').trigger('click');
    await nextTick();
    expect(wrapper.find('.ai-panel').exists()).toBe(true);

    wrapper.unmount();
  });

  it('兼容 PascalCase 配置输出（旧接口/不同序列化设置）', async () => {
    const wrapper = await mountAssistant('list', { AISwitch: true });

    expect(wrapper.find('.ai-fab').exists()).toBe(true);

    wrapper.unmount();
  });

  it('AISwitch 关闭时不渲染悬浮球', async () => {
    const wrapper = await mountAssistant('list', { aiSwitch: false });

    expect(wrapper.find('.ai-assistant').exists()).toBe(false);
    expect(wrapper.find('.ai-fab').exists()).toBe(false);

    wrapper.unmount();
  });

  it('快捷指令按页面类型显示：列表页同时提供分析与填表', async () => {
    const wrapper = await mountAssistant('list', { aiSwitch: true });
    await wrapper.find('.ai-fab').trigger('click');
    await nextTick();

    const quickTexts = () => wrapper.findAll('.ai-quick .el-button').map((b) => b.text());
    expect(quickTexts()).toHaveLength(3);
    expect(quickTexts().some((t) => t.includes('分析当前数据'))).toBe(true);
    expect(quickTexts().some((t) => t.includes('帮我填表'))).toBe(true);

    await wrapper.setProps({ page: 'form' });
    expect(quickTexts()).toHaveLength(2);
    expect(quickTexts().some((t) => t.includes('分析当前数据'))).toBe(false);
    expect(quickTexts().some((t) => t.includes('帮我填表'))).toBe(true);

    await wrapper.setProps({ page: 'detail' });
    expect(quickTexts()).toHaveLength(2);
    expect(quickTexts().some((t) => t.includes('分析当前数据'))).toBe(true);
    expect(quickTexts().some((t) => t.includes('帮我填表'))).toBe(false);

    wrapper.unmount();
  });
});
