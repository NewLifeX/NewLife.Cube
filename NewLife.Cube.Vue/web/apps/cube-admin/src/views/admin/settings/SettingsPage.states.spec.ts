import { beforeEach, describe, expect, it, vi } from 'vitest';
import { computed } from 'vue';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter } from 'vue-router';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';
import SettingsPage from './SettingsPage.vue';
import { settingsMessages } from './settings.messages';

testI18n.global.mergeLocaleMessage('zh-CN', settingsMessages['zh-CN']);

const h = vi.hoisted(() => ({
  status: 'pending' as 'pending' | 'ok' | 'error',
}));

vi.mock('./useSettingsPage', () => ({
  useSettingsPage: () => ({
    entry: computed(() => ({ controller: 'Cube', path: '/Admin/Cube', kind: 'form' as const })),
    pageTitle: computed(() => '设置中心'),
    status: computed(() => h.status),
    meta: computed(() => ({ entity: { displayName: '设置-Cube' }, form: [] })),
    tabs: computed(() => []),
    activeController: computed(() => 'Cube'),
    go: vi.fn(),
    loadAll: vi.fn(async () => []),
  }),
}));

async function mountPage() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/Admin/Cube', component: { template: '<div />' } }],
  });
  await router.push('/Admin/Cube');
  await router.isReady();
  return mount(SettingsPage, {
    global: {
      plugins: [ElementPlus, testI18n, router],
      stubs: { SettingsTabs: true, SettingsForm: true },
    },
  });
}

describe('SettingsPage 加载与错误态操作区', () => {
  beforeEach(() => {
    h.status = 'pending';
  });

  it.each([
    ['pending', '.settings-loading'],
    ['error', '.settings-unavailable'],
  ] as const)('%s 状态下不显示保存恢复按钮', async (status, selector) => {
    h.status = status;
    const wrapper = await mountPage();

    expect(wrapper.find(selector).exists()).toBe(true);
    expect(wrapper.find('[data-testid="settings-save"]').exists()).toBe(false);
    expect(wrapper.find('[data-testid="settings-restore"]').exists()).toBe(false);

    wrapper.unmount();
  });

  it('ok 状态显示保存恢复按钮与状态', async () => {
    h.status = 'ok';
    const wrapper = await mountPage();

    expect(wrapper.find('[data-testid="settings-save"]').exists()).toBe(true);
    expect(wrapper.find('[data-testid="settings-restore"]').exists()).toBe(true);
    expect(wrapper.find('[data-testid="settings-status"]').exists()).toBe(true);

    wrapper.unmount();
  });
});
