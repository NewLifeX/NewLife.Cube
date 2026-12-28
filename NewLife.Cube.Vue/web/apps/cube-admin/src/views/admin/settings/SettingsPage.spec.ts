import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createPinia, setActivePinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import { useFormSurface } from '@newlifex/cube-vue/core/composables/useFormSurface';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';
import SettingsPage from './SettingsPage.vue';
import { settingsMessages } from './settings.messages';

testI18n.global.mergeLocaleMessage('zh-CN', settingsMessages['zh-CN']);

const h = vi.hoisted(() => ({ request: vi.fn() }));

vi.mock('@newlifex/cube-vue/core/utils/request', () => ({
  default: (...args: unknown[]) => h.request(...args),
  request: (...args: unknown[]) => h.request(...args),
}));

function metaOf(controller: string) {
  return {
    entity: { displayName: `设置-${controller}` },
    form: controller === 'Cube'
      ? [{ name: 'SiteName', displayName: '站点名称', typeName: 'String' }]
      : [],
  };
}

function installRequests() {
  h.request.mockImplementation(async (config: { url?: string; method?: string }) => {
    const url = String(config.url ?? '');
    if (url.endsWith('/meta')) {
      const controller = url.split('/').filter(Boolean)[2] ?? 'Core';
      return { code: 0, data: metaOf(controller) };
    }
    if (config.method === 'put') return { code: 0, data: true };
    if (config.method === 'get') return { code: 0, data: { siteName: '旧站点' } };
    return { code: 0, data: [] };
  });
}

async function mountPage(path = '/Admin/Cube') {
  const pinia = createPinia();
  setActivePinia(pinia);
  useFormSurface().setFormSurface('drawer');
  localStorage.setItem('cube-form-surface', 'drawer');

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/Admin/Cube', component: { template: '<div />' } },
      { path: '/Admin/Core', component: { template: '<div />' } },
      { path: '/Cube/Vue', component: { template: '<div />' } },
    ],
  });
  await router.push(path);
  await router.isReady();

  const wrapper = mount(SettingsPage, {
    global: { plugins: [ElementPlus, testI18n, router, pinia] },
  });
  await flushPromises();
  await flushPromises();
  return { wrapper, router };
}

describe('SettingsPage 设置中心页面', () => {
  beforeEach(() => {
    localStorage.clear();
    h.request.mockReset();
    installRequests();
  });

  it('应渲染左侧设置导航与右侧设置卡片，标题来自 /meta 本地化名称', async () => {
    const { wrapper } = await mountPage();

    expect(wrapper.find('.settings-title').exists()).toBe(true);
    expect(wrapper.findAll('.settings-nav-item')).toHaveLength(9);
    expect(wrapper.find('.settings-nav-item.is-active').text()).toContain('设置-Cube');
    expect(wrapper.find('.settings-panel-title').text()).toBe('站点外观');
    // 9 个分类都通过 /meta 取标题，当前页同时取详情
    expect(
      h.request.mock.calls.filter(([config]) => String((config as { url?: string }).url).endsWith('/meta')),
    ).toHaveLength(9);
    expect(
      h.request.mock.calls.some(
        ([config]) => (config as { url?: string }).url === '/api/Cube/Vue/meta',
      ),
    ).toBe(true);
    expect(wrapper.find('[data-testid="settings-status"]').text()).toBe('已保存');
    expect(wrapper.find('[data-testid="settings-restore"]').attributes('disabled')).toBeDefined();

    wrapper.unmount();
  });

  it('页头说明与卡片说明应分别紧随标题，放在同行的右侧区域', async () => {
    const { wrapper } = await mountPage();

    const headingChildren = Array.from(
      (wrapper.find('.settings-heading').element as HTMLElement).children,
    );
    expect(headingChildren.map((node) => node.className)).toEqual([
      'settings-heading-copy',
      'settings-subtitle',
      'settings-heading-actions',
    ]);
    expect(wrapper.find('.settings-subtitle').text()).toContain(
      '表单打开方式当前仅保存在本浏览器',
    );

    const panelChildren = Array.from(
      (wrapper.find('.settings-panel-head').element as HTMLElement).children,
    );
    expect(panelChildren.map((node) => node.className)).toEqual([
      'settings-panel-title',
      'settings-panel-hint',
      'settings-status',
    ]);
    expect(wrapper.find('.settings-panel-hint').text()).toBe('站点品牌、表单打开方式与登录设置');

    wrapper.unmount();
  });

  it('魔方设置之后应出现 Vue 皮肤设置，并按 /Cube/Vue 读取 meta 与保存', async () => {
    const { wrapper } = await mountPage('/Cube/Vue');

    const titles = wrapper.findAll('.settings-nav-copy strong').map((node) => node.text());
    expect(titles.indexOf('设置-Vue')).toBe(titles.indexOf('设置-Cube') + 1);
    expect(wrapper.find('.settings-nav-item.is-active').text()).toContain('设置-Vue');
    expect(wrapper.find('.settings-panel-title').text()).toBe('设置-Vue');
    await wrapper.find('[data-testid="settings-save"]').trigger('click');
    await flushPromises();
    const putCall = h.request.mock.calls.find(
      ([config]) => (config as { method?: string }).method === 'put',
    );
    expect(putCall).toBeDefined();
    expect((putCall![0] as { url?: string }).url).toBe('/api/Cube/Vue');

    wrapper.unmount();
  });

  it('页头「保存设置」应保存草稿并让表单打开方式生效，未保存时状态提示会变化', async () => {
    const { wrapper } = await mountPage();

    await wrapper.find('[data-form-surface-option="modal"]').trigger('click');
    await flushPromises();
    expect(wrapper.find('[data-testid="settings-status"]').text()).toBe('有未保存的修改');
    expect(wrapper.find('[data-testid="settings-restore"]').attributes('disabled')).toBeUndefined();
    expect(useFormSurface().formSurface.value).toBe('drawer');

    await wrapper.find('[data-testid="settings-save"]').trigger('click');
    await flushPromises();
    await flushPromises();

    const putCall = h.request.mock.calls.find(
      ([config]) => (config as { method?: string }).method === 'put',
    );
    expect(putCall).toBeDefined();
    expect((putCall![0] as { url?: string }).url).toBe('/api/Admin/Cube');
    expect(useFormSurface().formSurface.value).toBe('modal');
    expect(localStorage.getItem('cube-form-surface')).toBe('modal');
    expect(wrapper.find('[data-testid="settings-status"]').text()).toBe('已保存');

    wrapper.unmount();
  });

  it('页头「恢复上次保存」应放弃草稿与字段修改', async () => {
    const { wrapper } = await mountPage();
    await wrapper.find('input').setValue('新站点');
    await wrapper.find('[data-form-surface-option="modal"]').trigger('click');
    await flushPromises();
    expect(wrapper.find('[data-testid="settings-status"]').text()).toBe('有未保存的修改');

    await wrapper.find('[data-testid="settings-restore"]').trigger('click');
    await flushPromises();

    expect(wrapper.find('[data-testid="settings-status"]').text()).toBe('已保存');
    expect((wrapper.find('input').element as HTMLInputElement).value).toBe('旧站点');
    expect(wrapper.find('[data-form-surface-option="drawer"]').attributes('aria-checked')).toBe('true');
    expect(useFormSurface().formSurface.value).toBe('drawer');

    wrapper.unmount();
  });

  it('非 Cube 设置页不显示表单打开方式卡片', async () => {
    localStorage.setItem('cube-form-surface', 'drawer');
    const pinia = createPinia();
    setActivePinia(pinia);
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/Admin/Core', component: { template: '<div />' } },
      ],
    });
    await router.push('/Admin/Core');
    await router.isReady();
    const wrapper = mount(SettingsPage, {
      global: { plugins: [ElementPlus, testI18n, router, pinia] },
    });
    await flushPromises();
    await flushPromises();

    expect(wrapper.find('.settings-nav-item.is-active').text()).toContain('设置-Core');
    expect(wrapper.find('[data-form-surface]').exists()).toBe(false);
    expect(wrapper.find('[data-testid="settings-status"]').exists()).toBe(true);

    wrapper.unmount();
  });
});
