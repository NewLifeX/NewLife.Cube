/**
 * `CubeTableActions`（操作栏，对应 MES ListPage 的 `.page-actions`）组件测试
 *
 * 钉住三件容易回归的事：按钮显隐优先级（页面意图 > 后端开关 > 默认）、
 * 整页只读时写入口全部消失、批量删除与勾选状态的联动。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/CubeTableActions.spec.ts
 */
import './domShims';
import { describe, expect, it, vi } from 'vitest';

const openLinkStub = vi.hoisted(() => vi.fn());
const requestStub = vi.hoisted(() => vi.fn(async (..._args: unknown[]): Promise<unknown> => undefined));
vi.mock('../../../utils/navigation', () => ({
  openLink: (...args: unknown[]) => openLinkStub(...args),
}));
vi.mock('../../../utils/request', () => ({
  default: (...args: unknown[]) => requestStub(...args),
}));
import { nextTick, ref } from 'vue';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import CubeTableActions from '../CubeTableActions.vue';
import { makeFakeActions, makeFakeCtx, FIELDS, type FakeCtxOptions } from './fakeCtx';
import type { BackendToolbarItem, PageSetting } from '../../../engine/types';
import { testI18n } from '../../../__tests__/helpers/i18n';

interface MountOptions {
  setting?: PageSetting;
  flags?: Record<string, unknown>;
  selected?: Record<string, unknown>[];
  slots?: Record<string, string>;
  submitting?: boolean;
}

async function mountActions(options: MountOptions = {}) {
  const ctx = makeFakeCtx({ setting: options.setting ?? {}, selected: options.selected ?? [] });
  ctx.submitting = ref(options.submitting ?? false);
  const actions = makeFakeActions();
  const wrapper = mount(CubeTableActions, {
    props: { ctx, actions, flags: options.flags ?? {} },
    slots: options.slots ?? {},
    global: { plugins: [ElementPlus, testI18n] },
  });
  await nextTick();
  return { wrapper, ctx, actions };
}

const buttonByText = (wrapper: Awaited<ReturnType<typeof mountActions>>['wrapper'], label: string) =>
  wrapper.findAll('button').filter((b) => b.text().includes(label))[0];

describe('CubeTableActions 按钮显隐', () => {
  it('应该默认给添加/导入/导出 当后端没表明确时', async () => {
    const { wrapper } = await mountActions();
    const text = wrapper.text();
    expect(text).toContain('新增');
    expect(text).toContain('导入');
    expect(text).toContain('导出');
    // 未勾选时不渲染批量条
    expect(wrapper.find('[data-role="batch-bar"]').exists()).toBe(false);
  });

  it('应该跟随后端 enableAdd 关添加 当控制器声明不可新增时', async () => {
    const { wrapper } = await mountActions({ setting: { enableAdd: false } });
    expect(wrapper.text()).not.toContain('新增');
  });

  it('应该让页面意图盖过后端开关 当页面显式打开时', async () => {
    const { wrapper } = await mountActions({
      setting: { enableAdd: false, enableSelect: false },
      flags: { add: true, batchDelete: true },
      selected: [{ id: 1 }],
    });
    expect(wrapper.text()).toContain('新增');
    expect(wrapper.find('[data-role="batch-delete"]').exists()).toBe(true);
  });

  it('应该在整页只读时收掉全部写入口 当后端 isReadOnly 时', async () => {
    const { wrapper } = await mountActions({ setting: { isReadOnly: true } });
    const text = wrapper.text();
    expect(text).not.toContain('新增');
    expect(text).not.toContain('批量删除');
    expect(text).not.toContain('导入');
    // 查询类动作不受只读影响
    expect(text).toContain('导出');
  });

  it('应该整行不渲染 当既无内置按钮也无业务按钮时', async () => {
    const { wrapper } = await mountActions({
      setting: { isReadOnly: true, enableAdd: false, enableSelect: false },
      flags: { exportFile: false },
    });
    expect(wrapper.find('.cta').exists()).toBe(false);
  });
});

describe('CubeTableActions 批量启用/禁用', () => {
  async function mountWithEnable(listFields: FakeCtxOptions['listFields'], selected: Record<string, unknown>[] = []) {
    const ctx = makeFakeCtx({ setting: {}, listFields, selected });
    const actions = makeFakeActions();
    const wrapper = mount(CubeTableActions, {
      props: { ctx, actions, flags: {} },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    return { wrapper, ctx, actions };
  }

  it('应该只在含布尔 Enable 字段时出现 当实体没有启用字段时', async () => {
    const { wrapper } = await mountWithEnable([FIELDS.id, FIELDS.name]);
    expect(wrapper.find('[data-role="batch-enable"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="batch-disable"]').exists()).toBe(false);
  });

  it('应该无勾选时不渲染、勾选后可点 当实体含 Enable 字段时', async () => {
    const empty = await mountWithEnable([FIELDS.id, FIELDS.enable], []);
    expect(empty.wrapper.find('[data-role="batch-enable"]').exists()).toBe(false);

    const picked = await mountWithEnable([FIELDS.id, FIELDS.enable], [{ id: 7 }, { id: 8 }]);
    expect(picked.wrapper.find('[data-role="batch-enable"]').attributes('disabled')).toBeUndefined();
  });

  it('应该按主键集合请求 enableSelect 并刷新 当确认批量启用时', async () => {
    const { wrapper, ctx } = await mountWithEnable([FIELDS.id, FIELDS.enable], [{ id: 7 }, { id: 8 }]);
    const refresh = vi.fn(async () => undefined);
    ctx.refresh = refresh;
    requestStub.mockResolvedValueOnce({ code: 0, message: 'ok' });

    await wrapper.find('[data-role="batch-enable"]').trigger('click');
    await nextTick();
    // 二次确认弹窗：点「确定」后要等确认 Promise 与请求链结算
    const confirm = document.querySelector('.el-message-box__btns .el-button--primary') as HTMLElement;
    confirm?.click();
    for (let i = 0; i < 4; i++) await new Promise((resolve) => setTimeout(resolve, 0));

    const call = requestStub.mock.calls.at(-1)?.[0] as { url: string; method: string; data: { keys: string } };
    expect(call.url).toContain('enableSelect');
    expect(call.method).toBe('post');
    expect(call.data.keys).toBe('7,8');
    expect(refresh).toHaveBeenCalled();
  });
});

describe('CubeTableActions 动作', () => {
  it('应该打开新增弹窗 当点添加时', async () => {
    const { wrapper, ctx } = await mountActions();
    const openCreate = vi.fn();
    ctx.openCreate = openCreate;
    await buttonByText(wrapper, '新增').trigger('click');
    expect(openCreate).toHaveBeenCalled();
  });

  it('应该把导出打到动作集 当点导出时', async () => {
    const { wrapper, actions } = await mountActions();
    await buttonByText(wrapper, '导出').trigger('click');
    expect(actions.exportNow).toHaveBeenCalled();
  });

  it('应该在提交中把导入按钮置忙 当引擎正在写时', async () => {
    const { wrapper } = await mountActions({ submitting: true });
    expect(buttonByText(wrapper, '导入').classes()).toContain('is-loading');
  });
});

describe('CubeTableActions 批量删除与勾选联动', () => {
  it('应该在没有勾选时不渲染批量条 当选中数为零时', async () => {
    const { wrapper, actions } = await mountActions();
    expect(wrapper.find('[data-role="batch-bar"]').exists()).toBe(false);
    expect(actions.removeSelectedRows).not.toHaveBeenCalled();
  });

  it('应该在批量条显示勾选数量并可点删除 当有勾选时', async () => {
    const { wrapper, actions } = await mountActions({ selected: [{ id: 1 }, { id: 2 }] });
    const bar = wrapper.find('[data-role="batch-bar"]');
    expect(bar.exists()).toBe(true);
    expect(bar.text()).toContain('已选 2 项');

    const button = wrapper.find('[data-role="batch-delete"]');
    expect(button.attributes('disabled')).toBeUndefined();
    await button.trigger('click');
    expect(actions.removeSelectedRows).toHaveBeenCalled();
  });
});

describe('CubeTableActions 导入文件框', () => {
  it('应该由按钮触发隐藏文件框 当点导入时', async () => {
    const { wrapper, actions } = await mountActions();
    await buttonByText(wrapper, '导入').trigger('click');
    expect(actions.openFilePicker).toHaveBeenCalled();
    const passed = actions.openFilePicker.mock.calls[0][0] as HTMLInputElement;
    expect(passed?.type).toBe('file');
  });

  it('应该把选中的文件交给动作集 当文件框变化时', async () => {
    const { wrapper, actions } = await mountActions();
    await wrapper.find('input[type=file]:not([data-role="toolbar-upload"])').trigger('change');
    expect(actions.onImportFileChange).toHaveBeenCalled();
  });
});

describe('CubeTableActions 插槽', () => {
  it('应该把新增排在最左，业务按钮排在其后 当页面使用默认插槽时', async () => {
    const { wrapper } = await mountActions({ slots: { default: '<button class="biz">派工</button>' } });
    const buttons = wrapper.findAll('.cta-left button');
    const bizIndex = buttons.findIndex((b) => b.classes().includes('biz'));
    const addIndex = buttons.findIndex((b) => b.text().includes('新增'));
    expect(bizIndex).toBeGreaterThanOrEqual(0);
    expect(addIndex).toBeLessThan(bizIndex);
  });

  it('应该把追加内容排在行尾 当使用 #extra 时', async () => {
    const { wrapper } = await mountActions({ slots: { extra: '<span class="x">右侧动作</span>' } });
    expect(wrapper.find('.cta-right .x').exists()).toBe(true);
  });
});
describe('CubeTableActions 后端声明的工具栏按钮', () => {
  const toolbar = [
    { name: '导入数据', displayName: '导入数据', kind: 'link' as const, url: '/School/Student/Import', target: '_blank', icon: 'Upload' },
    { name: '批量刷新', displayName: '批量刷新', kind: 'request' as const, action: 'Refresh', include: ['keys'], requiresSelection: true },
    { name: '高级导入', displayName: '高级导入', kind: 'custom' as const, renderer: 'not-registered' },
  ];

  async function mountWithToolbar(selected: Record<string, unknown>[], override?: BackendToolbarItem[]) {
    const toolbarItems = override ?? toolbar;
    const ctx = makeFakeCtx({ setting: {}, selected, toolbar: toolbarItems });
    const wrapper = mount(CubeTableActions, {
      props: { ctx, actions: makeFakeActions(), flags: {} },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    return wrapper;
  }

  it('应该渲染后端声明的按钮，并跳过未注册渲染器的 custom 按钮', async () => {
    const wrapper = await mountWithToolbar([{ Id: 1 }]);
    const text = wrapper.text();

    expect(text).toContain('导入数据');
    expect(text).toContain('批量刷新');
    expect(text).not.toContain('高级导入');
  });

  it('应该渲染后端下发的按钮图标 当 icon 为已注册图标名时', async () => {
    const wrapper = await mountWithToolbar([{ Id: 1 }]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('导入数据'))[0];

    expect(btn.find('.el-icon').exists()).toBe(true);
    expect(btn.find('svg').exists()).toBe(true);
  });

  it('应该忽略未知图标名而不影响按钮渲染 当 icon 拼写错误时', async () => {
    const wrapper = await mountWithToolbar([{ Id: 1 }], [
      { name: '未知图标', displayName: '未知图标', kind: 'link' as const, url: '/x', icon: 'NotARealIcon' },
    ]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('未知图标'))[0];

    expect(btn.exists()).toBe(true);
    expect(btn.find('.el-icon').exists()).toBe(false);
  });

  it('应该禁用需要选中数据的按钮 当没有勾选时', async () => {
    const wrapper = await mountWithToolbar([]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('批量刷新'))[0];

    expect(btn.attributes('disabled')).toBeDefined();
  });

  it('应该启用需要选中数据的按钮 当已勾选时', async () => {
    const wrapper = await mountWithToolbar([{ Id: 1 }]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('批量刷新'))[0];

    expect(btn.attributes('disabled')).toBeUndefined();
  });

  it('应该用新浏览器标签打开链接按钮 当目标为 _blank 时', async () => {
    openLinkStub.mockClear();
    const wrapper = await mountWithToolbar([{ Id: 1 }]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('导入数据'))[0];

    await btn.trigger('click');

    expect(openLinkStub).toHaveBeenCalledWith('/School/Student/Import', { newTab: true });
  });

  it('应该交给站内路由打开默认链接按钮 当目标为当前标签时', async () => {
    openLinkStub.mockClear();
    const wrapper = await mountWithToolbar([{ Id: 1 }], [
      { name: '查看汇总', displayName: '查看汇总', kind: 'link' as const, url: '/Admin/Report', target: '_self' },
    ]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('查看汇总'))[0];

    await btn.trigger('click');

    expect(openLinkStub).toHaveBeenCalledWith('/Admin/Report');
  });

  it('应该交给站内路由打开请求返回的地址 当 toolbar 动作要求跳转时', async () => {
    openLinkStub.mockClear();
    requestStub.mockClear();
    requestStub.mockResolvedValueOnce({ data: { url: '/Admin/Report?done=1', delay: 0 } });
    const wrapper = await mountWithToolbar([{ Id: 1 }]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('批量刷新'))[0];

    await btn.trigger('click');

    await vi.waitFor(() => expect(openLinkStub).toHaveBeenCalledWith('/Admin/Report?done=1'));
  });

  it('应该按 action 发请求并携带选中主键 当点 request 按钮时', async () => {
    requestStub.mockClear();
    requestStub.mockResolvedValueOnce({ data: { refresh: true } });
    const wrapper = await mountWithToolbar([{ Id: 1 }, { Id: 2 }]);
    const btn = wrapper.findAll('button').filter((b) => b.text().includes('批量刷新'))[0];

    await btn.trigger('click');

    await vi.waitFor(() => expect(requestStub).toHaveBeenCalled());
    expect(requestStub.mock.calls[0][0]).toMatchObject({
      url: '/api/Equipments/Equipment/Refresh',
      method: 'GET',
      params: { keys: '1,2' },
    });
  });

  it('应该把选中文件与参数提交给 upload 动作 当选择文件后', async () => {
    requestStub.mockClear();
    const ctx = makeFakeCtx({
      setting: {},
      selected: [{ Id: 9 }],
      toolbar: [
        {
          name: '上传数据',
          displayName: '上传数据',
          kind: 'upload' as const,
          action: 'Upload',
          include: ['keys'],
          accept: '.xlsx',
        },
      ],
    });
    const wrapper = mount(CubeTableActions, {
      props: { ctx, actions: makeFakeActions(), flags: {} },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();

    const uploadButton = wrapper.findAll('button').filter((b) => b.text().includes('上传数据'))[0];
    await uploadButton.trigger('click');
    const upload = wrapper.find('input[data-role="toolbar-upload"]');
    const file = new File(['x'], 'data.xlsx', { type: 'application/vnd.ms-excel' });
    Object.defineProperty(upload.element, 'files', { value: [file], configurable: true });
    await upload.trigger('change');

    await vi.waitFor(() => expect(requestStub).toHaveBeenCalled());
    const config = requestStub.mock.calls[0][0] as {
      url: string;
      method: string;
      data: FormData;
      headers: Record<string, string>;
    };
    expect(config.url).toBe('/api/Equipments/Equipment/Upload');
    expect(config.method).toBe('POST');
    expect(config.headers['Content-Type']).toBe('multipart/form-data');
    expect((config.data.get('file') as File).name).toBe('data.xlsx');
    expect(config.data.get('keys')).toBe('9');
  });
});
