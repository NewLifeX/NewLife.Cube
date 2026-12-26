import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter } from 'vue-router';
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
    {
      name: 'MapProvider',
      displayName: '地图服务商',
      description:
        '离线地图使用随包的中国地图数据，无需密钥；百度地图和天地图需要配置各自的浏览器端密钥',
      typeName: 'String',
      itemType: 'singleSelect',
      dataSource: { Offline: '离线地图', Baidu: '百度地图', Tianditu: '天地图' },
      category: '地图',
    },
    {
      name: 'BaiduMapKey',
      displayName: '百度地图浏览器端密钥',
      description:
        '百度地图 JavaScript API 使用的 AK；请在百度地图开放平台申请浏览器端密钥并限制为本站域名',
      typeName: 'String',
      category: '地图',
    },
    {
      name: 'TiandituMapKey',
      displayName: '天地图浏览器端密钥',
      description:
        '天地图 JavaScript API 使用的 tk；请在天地图控制台申请浏览器端密钥并配置本站域名白名单',
      typeName: 'String',
      category: '地图',
    },
    { name: 'SiteName', displayName: '站点名称', typeName: 'String', category: '界面' },
  ],
};

const savedModel = {
  mapProvider: 'Offline',
  baiduMapKey: 'old-baidu-key',
  tiandituMapKey: 'old-tianditu-key',
  siteName: '旧站点',
};

type RequestConfig = { url?: string; method?: string; data?: Record<string, unknown> };

function installRequests() {
  h.request.mockImplementation(async (config: RequestConfig) =>
    config.method === 'put' ? { code: 0, data: true } : { code: 0, data: { ...savedModel } },
  );
}

async function mountForm() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/Admin/Cube', component: { template: '<div />' } }],
  });
  await router.push('/Admin/Cube');
  await router.isReady();

  const wrapper = mount(SettingsForm, {
    props: { meta },
    global: { plugins: [ElementPlus, testI18n, router] },
  });
  await flushPromises();
  return wrapper;
}

type FormWrapper = Awaited<ReturnType<typeof mountForm>>;

async function chooseProvider(wrapper: FormWrapper, provider: string) {
  const select = wrapper.findComponent({ name: 'ElSelect' });
  expect(select.exists()).toBe(true);
  select.vm.$emit('update:modelValue', provider);
  await flushPromises();
}

function findPutCall(): RequestConfig | undefined {
  const call = h.request.mock.calls.find(([config]) => (config as RequestConfig).method === 'put');
  return call?.[0] as RequestConfig | undefined;
}

describe('SettingsForm 地图设置显隐', () => {
  beforeEach(() => {
    localStorage.clear();
    h.request.mockReset();
    installRequests();
  });

  it('默认 Offline 时两个密钥框都不显示，字段标签来自元数据', async () => {
    const wrapper = await mountForm();

    expect(wrapper.find('#fmc-BaiduMapKey').exists()).toBe(false);
    expect(wrapper.find('#fmc-TiandituMapKey').exists()).toBe(false);
    expect(wrapper.text()).toContain('地图服务商');
    expect(wrapper.text()).toContain('离线地图');

    wrapper.unmount();
  });

  it('按服务商只显示对应密钥框，切换服务商后再切回已填值仍在', async () => {
    const wrapper = await mountForm();

    await chooseProvider(wrapper, 'Baidu');
    expect(wrapper.find('#fmc-BaiduMapKey').exists()).toBe(true);
    expect(wrapper.find('#fmc-TiandituMapKey').exists()).toBe(false);
    expect((wrapper.find('#fmc-BaiduMapKey').element as HTMLInputElement).value).toBe(
      'old-baidu-key',
    );

    await wrapper.find('#fmc-BaiduMapKey').setValue('new-baidu-key');
    await flushPromises();
    await chooseProvider(wrapper, 'Tianditu');
    expect(wrapper.find('#fmc-BaiduMapKey').exists()).toBe(false);
    expect(wrapper.find('#fmc-TiandituMapKey').exists()).toBe(true);
    expect((wrapper.find('#fmc-TiandituMapKey').element as HTMLInputElement).value).toBe(
      'old-tianditu-key',
    );

    await chooseProvider(wrapper, 'Offline');
    expect(wrapper.find('#fmc-BaiduMapKey').exists()).toBe(false);
    expect(wrapper.find('#fmc-TiandituMapKey').exists()).toBe(false);

    await chooseProvider(wrapper, 'Baidu');
    expect((wrapper.find('#fmc-BaiduMapKey').element as HTMLInputElement).value).toBe(
      'new-baidu-key',
    );

    wrapper.unmount();
  });

  it('切换服务商不清空另一家密钥，保存时完整提交服务商与两家密钥', async () => {
    const wrapper = await mountForm();

    await chooseProvider(wrapper, 'Baidu');
    await wrapper.find('#fmc-BaiduMapKey').setValue('new-baidu-key');
    await flushPromises();
    await chooseProvider(wrapper, 'Tianditu');
    await wrapper.find('#fmc-TiandituMapKey').setValue('new-tianditu-key');
    await flushPromises();
    await chooseProvider(wrapper, 'Offline');
    expect(wrapper.vm.dirty).toBe(true);

    await wrapper.vm.save();
    await flushPromises();

    const put = findPutCall();
    expect(put?.url).toBe('/api/Admin/Cube');
    expect(put?.data).toMatchObject({
      mapProvider: 'Offline',
      baiduMapKey: 'new-baidu-key',
      tiandituMapKey: 'new-tianditu-key',
      siteName: '旧站点',
    });
    expect(wrapper.vm.dirty).toBe(false);

    wrapper.unmount();
  });

  it('未显示的密钥也随完整表单保存，不会因隐藏而丢失', async () => {
    const wrapper = await mountForm();

    await chooseProvider(wrapper, 'Tianditu');
    await wrapper.vm.save();
    await flushPromises();

    expect(findPutCall()?.data).toMatchObject({
      mapProvider: 'Tianditu',
      baiduMapKey: 'old-baidu-key',
      tiandituMapKey: 'old-tianditu-key',
    });

    wrapper.unmount();
  });
});
