import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter, type Router } from 'vue-router';
import PageNotFound from '../pages/PageNotFound.vue';
import { testI18n } from './helpers/i18n';
import { statusMessages } from '../pages/statusPage.messages';

testI18n.global.mergeLocaleMessage('zh-CN', statusMessages['zh-CN']);

async function mountPage(
  query = '',
): Promise<{ wrapper: ReturnType<typeof mount>; router: Router }> {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', name: 'home', component: { template: '<div class="home-page" />' } },
      { path: '/previous', name: 'previous', component: { template: '<div class="previous-page" />' } },
      { path: '/:pathMatch(.*)*', name: 'not-found', component: PageNotFound },
    ],
  });
  await router.push(`/missing-page${query}`);
  await router.isReady();

  const wrapper = mount(PageNotFound, {
    global: { plugins: [ElementPlus, testI18n, router] },
  });
  await flushPromises();
  return { wrapper, router };
}

describe('PageNotFound — 404 状态页', () => {
  beforeEach(() => {
    window.history.replaceState(null, '');
  });

  it('应渲染 404 卡片、解释文案与两个出口', async () => {
    const { wrapper } = await mountPage();

    expect(wrapper.find('.status-code').text()).toBe('404');
    expect(wrapper.find('.title').text()).toBe('页面走丢了');
    expect(wrapper.find('.desc').text()).toContain('你访问的地址不存在');
    expect(wrapper.find('[data-cy="not-found-home"]').text()).toBe('返回工作台');
    expect(wrapper.find('[data-cy="not-found-back"]').text()).toBe('返回上一页');
    // 没有 traceId 时不显示错误编号 / 复制入口
    expect(wrapper.find('[data-testid="state-copy-code"]').exists()).toBe(false);

    wrapper.unmount();
  });

  it('点击「返回工作台」应跳转到首页', async () => {
    const { wrapper, router } = await mountPage();

    await wrapper.find('[data-cy="not-found-home"]').trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/');

    wrapper.unmount();
  });

  it('没有站内上一页时「返回上一页」回退到工作台', async () => {
    const { wrapper, router } = await mountPage();

    await wrapper.find('[data-cy="not-found-back"]').trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/');

    wrapper.unmount();
  });

  it('有站内上一页时「返回上一页」调用 router.back()', async () => {
    window.history.replaceState({ back: '/previous' }, '');
    const { wrapper, router } = await mountPage();
    const back = vi.spyOn(router, 'back').mockImplementation(() => undefined);

    await wrapper.find('[data-cy="not-found-back"]').trigger('click');
    await flushPromises();
    expect(back).toHaveBeenCalledOnce();

    wrapper.unmount();
  });

  it('带真实 traceId 时显示错误编号且可复制', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } });
    const { wrapper } = await mountPage('?traceId=TRACE-AB12');

    expect(wrapper.text()).toContain('错误编号');
    expect(wrapper.text()).toContain('TRACE-AB12');
    await wrapper.find('[data-testid="state-copy-code"]').trigger('click');
    await flushPromises();
    expect(writeText).toHaveBeenCalledWith('TRACE-AB12');

    wrapper.unmount();
  });
});
