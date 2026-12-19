import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter } from 'vue-router';
import { useFormSurface } from '@newlifex/cube-vue/core/composables/useFormSurface';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';
import SettingsForm from './SettingsForm.vue';
import { settingsMessages } from './settings.messages';

testI18n.global.mergeLocaleMessage('zh-CN', settingsMessages['zh-CN']);

const h = vi.hoisted(() => ({ request: vi.fn() }));

vi.mock('@newlifex/cube-vue/core/utils/request', () => ({
  default: (...args: unknown[]) => h.request(...args),
  request: (...args: unknown[]) => h.request(...args),
}));

const meta = {
  form: [
    { name: 'SiteName', displayName: '站点名称', typeName: 'String' },
    { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
  ],
};

const loadConfig = async (config: { method?: string }) =>
  config.method === 'put'
    ? { code: 0, data: true }
    : { code: 0, data: { siteName: '旧站点', enable: true } };

async function mountForm(showSurface = true) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/Admin/Cube', component: { template: '<div />' } }],
  });
  await router.push('/Admin/Cube');
  await router.isReady();

  const wrapper = mount(SettingsForm, {
    props: { meta, showSurface },
    global: { plugins: [ElementPlus, testI18n, router] },
  });
  await flushPromises();
  return wrapper;
}

describe('SettingsForm 表单打开方式草稿', () => {
  beforeEach(() => {
    localStorage.clear();
    useFormSurface().setFormSurface('drawer');
    localStorage.setItem('cube-form-surface', 'drawer');
    h.request.mockReset();
    h.request.mockImplementation(loadConfig);
  });

  it('初始为已保存；选择弹窗只改草稿，不立即改变全局表单方式', async () => {
    const wrapper = await mountForm();

    expect(wrapper.find('[data-form-surface]').exists()).toBe(true);
    expect(wrapper.vm.dirty).toBe(false);
    expect(wrapper.find('[data-form-surface-option="drawer"]').attributes('aria-checked')).toBe('true');
    expect(wrapper.find('[data-form-surface-option="modal"]').attributes('aria-checked')).toBe('false');
    expect(useFormSurface().formSurface.value).toBe('drawer');

    await wrapper.find('[data-form-surface-option="modal"]').trigger('click');
    await flushPromises();

    expect(wrapper.find('[data-form-surface-option="modal"]').attributes('aria-checked')).toBe('true');
    expect(wrapper.vm.dirty).toBe(true);
    expect(wrapper.find('[data-form-surface]').text()).toContain('保存后生效');
    // 只改草稿：全局有效值仍是旧值，尚未写存储
    expect(useFormSurface().formSurface.value).toBe('drawer');
    expect(localStorage.getItem('cube-form-surface')).toBe('drawer');

    wrapper.unmount();
  });

  it('「恢复上次保存」应放弃草稿并清除未保存状态', async () => {
    const wrapper = await mountForm();

    await wrapper.find('[data-form-surface-option="modal"]').trigger('click');
    expect(wrapper.vm.dirty).toBe(true);

    wrapper.vm.restore();
    await flushPromises();

    expect(wrapper.vm.dirty).toBe(false);
    expect(wrapper.find('[data-form-surface-option="drawer"]').attributes('aria-checked')).toBe('true');
    expect(useFormSurface().formSurface.value).toBe('drawer');

    wrapper.unmount();
  });

  it('保存成功后草稿才生效，并清除未保存状态', async () => {
    const wrapper = await mountForm();
    await wrapper.find('[data-form-surface-option="modal"]').trigger('click');
    await flushPromises();

    await wrapper.vm.save();
    await flushPromises();

    expect(wrapper.vm.dirty).toBe(false);
    expect(useFormSurface().formSurface.value).toBe('modal');
    expect(localStorage.getItem('cube-form-surface')).toBe('modal');
    expect(
      h.request.mock.calls.some(
        ([config]) => (config as { method?: string }).method === 'put',
      ),
    ).toBe(true);

    wrapper.unmount();
  });

  it('保存失败时保留草稿与未保存状态，不应用表单方式', async () => {
    const wrapper = await mountForm();
    await wrapper.find('[data-form-surface-option="modal"]').trigger('click');
    await flushPromises();

    h.request.mockImplementation(async (config: { method?: string }) => {
      if (config.method === 'put') throw new Error('save failed');
      return { code: 0, data: { siteName: '旧站点', enable: true } };
    });

    await wrapper.vm.save();
    await flushPromises();

    expect(wrapper.vm.dirty).toBe(true);
    expect(useFormSurface().formSurface.value).toBe('drawer');
    expect(localStorage.getItem('cube-form-surface')).toBe('drawer');
    expect(wrapper.find('[data-form-surface-option="modal"]').attributes('aria-checked')).toBe('true');

    wrapper.unmount();
  });

  it('字段改动与草稿共用脏状态，恢复后回到上次加载值', async () => {
    const wrapper = await mountForm();
    const input = wrapper.find('input');
    await input.setValue('新站点');
    await flushPromises();

    expect(wrapper.vm.dirty).toBe(true);
    expect((input.element as HTMLInputElement).value).toBe('新站点');

    wrapper.vm.restore();
    await flushPromises();

    expect(wrapper.vm.dirty).toBe(false);
    expect((wrapper.find('input').element as HTMLInputElement).value).toBe('旧站点');

    wrapper.unmount();
  });

  it('非站点设置页不渲染表单打开方式卡片', async () => {
    const wrapper = await mountForm(false);
    expect(wrapper.find('[data-form-surface]').exists()).toBe(false);
    wrapper.unmount();
  });
});
