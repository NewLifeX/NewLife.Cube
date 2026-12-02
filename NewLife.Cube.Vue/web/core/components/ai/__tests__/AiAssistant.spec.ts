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

/** 模拟 /Ai/AiChat 的 SSE 响应 */
function chatStream(events: Record<string, unknown>[]) {
  const encoder = new TextEncoder();
  const stream = new ReadableStream<Uint8Array>({
    start(controller) {
      for (const event of events) controller.enqueue(encoder.encode(`data: ${JSON.stringify(event)}\n\n`));
      controller.close();
    },
  });
  return { ok: true, body: stream };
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

  it('流式增量到达时逐段更新消息内容（响应式回归）', async () => {
    const wrapper = await mountAssistant('list', { aiSwitch: true });
    await wrapper.find('.ai-fab').trigger('click');

    const encoder = new TextEncoder();
    let controller!: ReadableStreamDefaultController<Uint8Array>;
    const stream = new ReadableStream<Uint8Array>({
      start(c) {
        controller = c;
      },
    });
    fetchMock.mockResolvedValueOnce({ ok: true, body: stream });

    await wrapper.find('textarea').setValue('分析当前列表数据');
    await wrapper.find('button[title="发送"]').trigger('click');
    await flushPromises();

    const lastHtml = () => {
      const bubbles = wrapper.findAll('.ai-bubble');
      return bubbles[bubbles.length - 1].html();
    };

    // 第一段到达后应立即出现在气泡里，而不是等流结束才一次性渲染
    controller.enqueue(encoder.encode('data: {"type":"content_delta","content":"# 第一段"}\n\n'));
    await new Promise((resolve) => setTimeout(resolve, 0));
    await flushPromises();
    await nextTick();
    expect(lastHtml()).toContain('第一段');
    expect(lastHtml()).not.toContain('第二段');

    controller.enqueue(encoder.encode('data: {"type":"content_delta","content":"\\n\\n第二段"}\n\n'));
    await new Promise((resolve) => setTimeout(resolve, 0));
    await flushPromises();
    await nextTick();
    expect(lastHtml()).toContain('第二段');

    controller.close();
    await flushPromises();
    wrapper.unmount();
  });

  it('流式 Markdown 能渲染标题/段落/代码块且不触发错误提示（marked v18 回归）', async () => {
    const wrapper = await mountAssistant('list', { aiSwitch: true });
    await wrapper.find('.ai-fab').trigger('click');

    const markdown = '# 分析结果\n\n当前共有 **2** 条记录。\n\n```js\nconsole.log(1)\n```';
    fetchMock.mockResolvedValueOnce(chatStream([{ type: 'content_delta', content: markdown }]));

    await wrapper.find('textarea').setValue('分析当前列表数据');
    await wrapper.find('button[title="发送"]').trigger('click');
    await flushPromises();
    await nextTick();

    // 消息元素不能复用根容器类名 ai-assistant，否则会命中根容器的 fixed 全屏定位
    expect(wrapper.find('.ai-msg.ai-assistant-msg').exists()).toBe(true);
    expect(wrapper.find('.ai-msg.ai-assistant').exists()).toBe(false);

    const bubbles = wrapper.findAll('.ai-bubble');
    const html = bubbles[bubbles.length - 1].html();
    expect(html).toContain('<h1>分析结果</h1>');
    expect(html).toContain('<strong>2</strong>');
    expect(html).toContain('<pre>');
    expect(html).toContain('ai-code-lang');
    expect(html).not.toContain('⚠️');
    expect(html).not.toContain('renderer');

    wrapper.unmount();
  });
});
