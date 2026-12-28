/**
 * `CardRow` 紧凑指标测试
 *
 * 紧凑模式放进列表工具栏后是单行 chip：图标 + 标签 + 数值同一行。
 * 这里钉住紧凑结构、完整标签的悬浮文案、0 值照常显示、失败后的重试入口，
 * 以及链接卡片在新浏览器标签打开、不重建当前页面。
 */
import { describe, expect, it, vi, beforeEach } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import { nextTick } from 'vue';
import ElementPlus from 'element-plus';
import CardRow from './CardRow.vue';
import { testI18n } from '../../__tests__/helpers/i18n';
import type { CubeCardItem } from '../../engine/types';

const openLinkStub = vi.hoisted(() => vi.fn());
const requestStub = vi.hoisted(() => vi.fn());
vi.mock('../../utils/navigation', () => ({
  openLink: (...args: unknown[]) => openLinkStub(...args),
}));
vi.mock('../../utils/request', () => ({
  default: { get: (...args: unknown[]) => requestStub(...args) },
}));

const CARDS: CubeCardItem[] = [
  { key: 'login', title: '30天登录', icon: 'user', value: '1,033' },
  { key: 'active', title: '30天活跃', icon: 'user-filled', value: '34' },
  { key: 'online', title: '30天最高在线', icon: 'data-line', value: '200' },
  { key: 'new', title: '30天新增', icon: 'histogram', value: '0' },
];

function mountRow(props: Record<string, unknown> = {}) {
  return mount(CardRow, {
    props: { items: CARDS, ...props },
    global: { plugins: [ElementPlus, testI18n] },
  });
}

describe('CardRow 紧凑指标', () => {
  beforeEach(() => {
    requestStub.mockReset();
    openLinkStub.mockReset();
  });

  it('应该用图标 + 标签 + 数值三个横向部分呈现每个紧凑指标', () => {
    const wrapper = mountRow({ compact: true });
    expect(wrapper.find('.cv-cards--compact').exists()).toBe(true);
    const items = wrapper.findAll('.cv-cards--compact .cv-cards__item');
    expect(items).toHaveLength(4);
    for (const item of items) {
      expect(item.find('.cv-cards__icon').exists()).toBe(true);
      expect(item.find('.cv-cards__main').exists()).toBe(true);
      const main = item.find('.cv-cards__main').element;
      expect(main.children[0]!.classList.contains('cv-cards__title')).toBe(true);
      expect(main.children[1]!.classList.contains('cv-cards__value')).toBe(true);
    }
    // 标签超长时由样式省略，完整文案仍挂在 title 上
    expect(items[2]!.find('.cv-cards__title').text()).toBe('30天最高在线');
    expect(items[2]!.find('.cv-cards__title').attributes('title')).toBe('30天最高在线');
    // 0 值不能被当成空值吞掉
    expect(items[3]!.find('.cv-cards__value').text()).toBe('0');
    expect(items[0]!.find('.cv-cards__value').text()).toBe('1,033');
  });

  it('应该保留非紧凑卡片的原有结构与卡片类名', () => {
    const wrapper = mountRow();
    expect(wrapper.find('.cv-cards--compact').exists()).toBe(false);
    expect(wrapper.findAll('.cv-cards__item')).toHaveLength(4);
  });

  it('应该展示失败重试入口并在重试成功后显示数值 当取数失败时', async () => {
    requestStub.mockRejectedValueOnce(new Error('offline'));
    const wrapper = mount(CardRow, {
      props: {
        compact: true,
        api: '/api/Admin/UserStat',
        items: [{ key: 'login', title: '30天登录', icon: 'user' }],
      },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    await flushPromises();
    expect(requestStub).toHaveBeenCalledTimes(1);
    expect(wrapper.find('.cv-cards--compact .cv-cards__value--error').exists()).toBe(true);

    requestStub.mockResolvedValueOnce({ code: 0, data: { login: { value: '1,033' } } });
    await wrapper.find('.cv-cards__value--error button').trigger('click');
    await flushPromises();
    expect(requestStub).toHaveBeenCalledTimes(2);
    expect(wrapper.find('.cv-cards__value').text()).toBe('1,033');
  });
});

describe('CardRow 链接卡片', () => {
  beforeEach(() => {
    requestStub.mockReset();
    openLinkStub.mockReset();
  });

  it('应该在新浏览器标签打开链接卡片并保留当前页面 当点击在线用户卡片时', async () => {
    const wrapper = mountRow({
      compact: true,
      items: [{ key: 'online', title: '在线用户', icon: 'connection', value: '92', link: '/Admin/UserOnline' }],
    });

    await wrapper.find('.cv-cards__item').trigger('click');

    expect(openLinkStub).toHaveBeenCalledWith('/Admin/UserOnline', { newTab: true });
    expect(requestStub).not.toHaveBeenCalled();
  });

  it('应该在新标签打开统计接口返回的链接 当卡片未声明 link 时', async () => {
    requestStub.mockResolvedValueOnce({
      code: 0,
      data: { online: { value: '92', url: '/Admin/User?online=true' } },
    });
    const wrapper = mountRow({
      compact: true,
      api: '/api/Admin/User',
      items: [{ key: 'online', title: '在线用户', icon: 'connection' }],
    });
    await nextTick();
    await flushPromises();

    await wrapper.find('.cv-cards__item').trigger('click');

    expect(openLinkStub).toHaveBeenCalledWith('/Admin/User?online=true', { newTab: true });
  });
});
