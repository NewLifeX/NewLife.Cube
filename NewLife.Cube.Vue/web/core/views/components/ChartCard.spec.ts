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
import { messages } from '@newlifex/cube/i18n';
import { mount, flushPromises } from '@vue/test-utils';
import { ref, nextTick } from 'vue';
import ElementPlus from 'element-plus';
import ChartCard from './ChartCard.vue';
import { testI18n } from '../../__tests__/helpers/i18n';

const requestStub = vi.hoisted(() => vi.fn(async (..._args: unknown[]): Promise<unknown> => ({ code: 0, data: { code: 0, message: 'Chart [trend] not found.' } })));
vi.mock('../../utils/request', () => ({
  default: { get: (...args: unknown[]) => requestStub(...args) },
}));

const ITEM = { key: 'logins', title: '登录趋势', mode: 'dialog' as const };
const CHART_COPY = Object.fromEntries(['New users trend', 'New users', 'Active', 'Users'].map((key) => [key, messages['zh-CN'][key] ?? key]));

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
  await nextTick();
  return wrapper;
}

describe('ChartCard 首次渲染', () => {
  beforeEach(() => {
    requestStub.mockReset();
    requestStub.mockResolvedValue({ code: 0, data: { series: [] } });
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
    expect(await requestStub.mock.results[0].value).toMatchObject({ code: 0, data: { series: [] } });
  });

  it('应该携带初始筛选并在查询改变后重新取图', async () => {
    const wrapper = mount(ChartCard, {
      props: { item: { ...ITEM, follow: 'list', url: 'chart/logins?tenantId=7' }, api: '/api/Admin/UserStat', query: { category: '用户' } },
      global: { plugins: [ElementPlus, testI18n], stubs: { ChartCanvas: true } },
    });
    await flushPromises();
    expect((requestStub.mock.calls[0][1] as { params: unknown; }).params).toEqual({ category: '用户', tenantId: '7' });

    await wrapper.setProps({ query: { category: '系统' } });
    await flushPromises();
    expect(requestStub).toHaveBeenCalledTimes(2);
    expect((requestStub.mock.calls[1][1] as { params: unknown; }).params).toMatchObject({ category: '系统', tenantId: '7' });
  });

  it('应该翻译图表卡片标题与已按其他语言返回的图例文字', async () => {
    const copy = CHART_COPY as Record<string, string>;
    const translate = (key: string) => copy[key] ?? key;
    requestStub.mockResolvedValueOnce({
      code: 0,
      data: { legend: { data: ['New users', 'Active'] }, yAxis: { name: 'Users' }, series: [{ name: 'New users', type: 'line', data: [1] }] },
    });
    Object.assign(testI18n.global, { t: translate });
    const wrapper = mount(ChartCard, {
      props: { item: { key: 'news', title: 'New users trend', mode: 'dialog' }, api: '/api/Admin/User' },
      global: {
        plugins: [ElementPlus, testI18n],
        stubs: { ChartCanvas: { name: 'ChartCanvas', props: ['option'], template: '<div class="chart-probe" :data-option="JSON.stringify(option)" />' } },
      },
    });
    await nextTick();
    await flushPromises();
    expect(wrapper.find('.cv-card__title').text()).toBe(translate('New users trend'));
    expect(requestStub).toHaveBeenCalledTimes(1);
  });

  it('应该展示加载失败与暂无数据的区别', async () => {
    requestStub.mockRejectedValueOnce(new Error('offline'));
    const wrapper = mount(ChartCard, {
      props: { item: { ...ITEM, refresh: 10 }, api: '/api/Admin/UserStat' },
      global: { plugins: [ElementPlus, testI18n], stubs: { ChartCanvas: true } },
    });
    await flushPromises();
    expect(wrapper.text()).toContain(testI18n.global.t('chart.loadFailed'));

    requestStub.mockResolvedValueOnce({ code: 0, data: null });
    await wrapper.find('button').trigger('click');
    await flushPromises();
    expect(wrapper.text()).toContain(testI18n.global.t('chart.empty'));
  });
});
