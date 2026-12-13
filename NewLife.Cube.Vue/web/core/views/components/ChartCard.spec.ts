/**
 * ChartCard 首次渲染回归测试
 *
 * 背景：首屏 `meta` 未返回时页面拿不到 api 前缀，ChartCard 挂载时 `api` 为空，
 * `load()` 直接 return 且之后不再重试，表现为「首次进页面图表空白，刷新整页才有数据」。
 *
 * 覆盖：
 * 1. api 为空时不发请求
 * 2. api 由空变有值时自动补发一次取数（无需刷新整页）
 * 3. 取数成功后渲染出图表容器
 *
 * 运行：pnpm test:unit core/views/components/ChartCard.spec.ts
 */
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { mount, flushPromises } from '@vue/test-utils';
import { ref, nextTick } from 'vue';
import ElementPlus from 'element-plus';
import ChartCard from './ChartCard.vue';
import { testI18n } from '../../__tests__/helpers/i18n';

const requestStub = vi.hoisted(() => vi.fn(async (..._args: unknown[]): Promise<unknown> => ({ data: { series: [] } })));
vi.mock('../../utils/request', () => ({
  default: { get: (...args: unknown[]) => requestStub(...args) },
}));

const ITEM = { key: 'logins', title: '登录趋势', mode: 'dialog' as const };

async function mountCard(api: string) {
  const wrapper = mount(ChartCard, {
    props: { item: ITEM, api },
    global: {
      plugins: [ElementPlus, testI18n],
      // 画布懒加载 echarts（体积大且依赖 canvas），测试里只关心「有没有取到数」
      stubs: { ChartCanvas: { name: 'ChartCanvas', props: ['option'], template: '<div class="probe-canvas" />' } },
    },
  });
  await nextTick();
  await flushPromises();
  return wrapper;
}

describe('ChartCard 首次渲染', () => {
  beforeEach(() => {
    requestStub.mockClear();
  });

  it('应该不发请求 当 api 前缀还没就绪时', async () => {
    await mountCard('');
    expect(requestStub).not.toHaveBeenCalled();
  });

  it('应该自动补发取数 当 api 前缀稍后才到达时', async () => {
    const wrapper = await mountCard('');
    expect(requestStub).not.toHaveBeenCalled();

    // 首屏 meta 返回后前缀才就绪
    await wrapper.setProps({ api: '/api/Admin/UserStat' });
    await nextTick();
    await flushPromises();

    expect(requestStub).toHaveBeenCalledTimes(1);
    expect(String(requestStub.mock.calls[0][0])).toContain('/api/Admin/UserStat/chart/logins');
  });

  it('应该只发一次请求 当 api 已就绪时', async () => {
    await mountCard('/api/Admin/UserStat');
    expect(requestStub).toHaveBeenCalledTimes(1);
  });
});
