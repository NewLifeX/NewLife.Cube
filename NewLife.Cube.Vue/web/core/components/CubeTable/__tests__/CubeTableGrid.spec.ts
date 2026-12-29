/**
 * `CubeTableGrid` 组件渲染测试
 *
 * 只 mock 一处外部依赖：`lovStore`（值集标签解析会打后端）。
 * 其余走真实渲染，断言「用户看得见什么」：列头、空值占位、开关、值集标签、
 * 勾选列开关、操作列按钮与插槽覆盖。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/CubeTableGrid.spec.ts
 */
import './domShims';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { defineComponent, h, nextTick } from 'vue';
import { mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import ElementPlus, { ElMessage } from 'element-plus';
import type { FieldMeta } from '../../../types/field';
import CubeTableGrid from '../CubeTableGrid.vue';
import { useUserStore } from '../../../stores/user';
import { clearFieldRenderers, registerFieldRenderer } from '../../../engine/fieldRenderers';
import { FIELDS, makeFakeActions, makeFakeCtx } from './fakeCtx';
import { testI18n } from '../../../__tests__/helpers/i18n';

const lovStubs = vi.hoisted(() => ({
  /** 默认按「未缓存」返回原值，从而触发异步解析分支 */
  getColumnLabel: vi.fn((_code: string, value: string) => value),
  getMeta: vi.fn(async (_code: string) => ({ type: 'ENUM' })),
  resolveColumnLabels: vi.fn(async (_code: string, value: string) => `类型${value}`),
}));

const requestStub = vi.hoisted(() => vi.fn(async (..._args: unknown[]): Promise<unknown> => undefined));
const openLinkStub = vi.hoisted(() => vi.fn());
vi.mock('../../../utils/request', () => ({
  default: (...args: unknown[]) => requestStub(...args),
}));
vi.mock('../../../utils/navigation', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../../../utils/navigation')>();
  return { ...actual, openLink: (...args: unknown[]) => openLinkStub(...args) };
});

vi.mock('../../LovSelect/lovStore', () => ({
  getColumnLabel: (...args: unknown[]) => lovStubs.getColumnLabel(...(args as [string, string])),
  getMeta: (...args: unknown[]) => lovStubs.getMeta(...(args as [string])),
  resolveColumnLabels: (...args: unknown[]) =>
    lovStubs.resolveColumnLabels(...(args as [string, string])),
}));

/** el-table 要先跑完一次列宽计算才有表体，挂载后必须等两拍再断言 */
async function mountGrid(
  ctx: ReturnType<typeof makeFakeCtx>,
  options: {
    slots?: Record<string, string>;
    props?: Record<string, unknown>;
    actions?: ReturnType<typeof makeFakeActions>;
    global?: Record<string, unknown>;
  } = {},
) {
  const wrapper = mount(CubeTableGrid, {
    props: { ctx, actions: options.actions ?? makeFakeActions(), ...options.props },
    slots: options.slots ?? {},
    global: { plugins: [ElementPlus, testI18n], ...options.global },
  });
  await nextTick();
  await nextTick();
  return wrapper;
}

const textOf = async (...args: Parameters<typeof mountGrid>) => (await mountGrid(...args)).text();

/** 取「操作」列的宽（自适应断言入口） */
const actionWidthOf = (wrapper: Awaited<ReturnType<typeof mountGrid>>) => {
  const column = wrapper
    .findAllComponents({ name: 'ElTableColumn' })
    .find((c) => c.props('label') === '操作');
  return column?.props('width');
};

/** 取「操作」列的最小宽，防止 auto 布局把右固定列压回单行自然宽度 */
const actionMinWidthOf = (wrapper: Awaited<ReturnType<typeof mountGrid>>) => {
  const column = wrapper
    .findAllComponents({ name: 'ElTableColumn' })
    .find((c) => c.props('label') === '操作');
  return column?.props('minWidth');
};

/** 取操作列的列级 CSS 类，验证右固定列不会漏过宽度约束 */
const actionClassNameOf = (wrapper: Awaited<ReturnType<typeof mountGrid>>) => {
  const column = wrapper
    .findAllComponents({ name: 'ElTableColumn' })
    .find((c) => c.props('label') === '操作');
  return column?.props('className');
};

describe('CubeTableGrid 列渲染', () => {
  it('应该按元数据渲染列头与行数据 当列表有数据时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.id, FIELDS.name],
      list: [{ Id: 1, Name: '泵体' }, { Id: 2, Name: '模具' }],
      total: 2,
    });
    const text = await textOf(ctx);
    expect(text).toContain('编号');
    expect(text).toContain('名称');
    expect(text).toContain('泵体');
    expect(text).toContain('模具');
  });

  it('应该只下发最小宽度并标记伸缩格 当列声明上下限区间时', async () => {
    const ctx = makeFakeCtx({
      listFields: [{ ...FIELDS.name, minWidth: 120, maxWidth: 200 }],
      list: [{ Name: '泵体' }],
    });
    const wrapper = await mountGrid(ctx, {
      slots: { 'col-Name': '<i class="probe">{{ value }}</i>' },
    });
    const column = wrapper
      .findAllComponents({ name: 'ElTableColumn' })
      .find((c) => c.props('label') === '名称')!;

    // 给了 width 会被 Element Plus 当起始宽度钉死，区间自适应失效
    expect(column.props('width') ?? '').toBe('');
    expect(column.props('minWidth')).toBe(120);
    expect(wrapper.findAll('.ctg-cell-slot-auto').some((n) => n.find('.probe').exists())).toBe(true);  });

  it('应该把区间宽度变量下发到真实表头与单元格 当列声明上下限区间时', async () => {
    const ctx = makeFakeCtx({
      listFields: [
        { ...FIELDS.name, minWidth: 120, maxWidth: 200 },
        { ...FIELDS.enable, minWidth: 84, maxWidth: 104 },
        { ...FIELDS.time, minWidth: 80, maxWidth: 160 },
        FIELDS.count,
      ],
      list: [{ Name: '泵体', Enable: true, Time: '2026-12-27 01:12:33', Count: 3 }],
    });
    const wrapper = await mountGrid(ctx);
    const table = wrapper.findComponent({ name: 'ElTable' });

    // el-table-column 的 style 只会落到隐藏列 div，真正生效的是 el-table 的两条样式回调
    for (const prop of ['cellStyle', 'headerCellStyle'] as const) {
      const resolve = table.props(prop) as (data: {
        column: { property?: string };
      }) => Record<string, string> | undefined;
      expect(typeof resolve).toBe('function');
      expect(resolve({ column: { property: 'Name' } })).toEqual({
        '--ctg-min-width': '120px',
        '--ctg-max-width': '200px',
      });
      expect(resolve({ column: { property: 'Enable' } })).toEqual({
        '--ctg-min-width': '84px',
        '--ctg-max-width': '104px',
      });
      expect(resolve({ column: { property: 'Time' } })).toEqual({
        '--ctg-min-width': '80px',
        '--ctg-max-width': '160px',
      });
      expect(resolve({ column: { property: 'Count' } })).toBeUndefined();
      expect(resolve({ column: {} })).toBeUndefined();
    }

    const headerCell = wrapper.findAll('thead th.ctg-flex').find((th) => th.text() === '名称');
    expect(headerCell).toBeTruthy();
    expect((headerCell!.element as HTMLElement).style.getPropertyValue('--ctg-min-width')).toBe('120px');
    expect((headerCell!.element as HTMLElement).style.getPropertyValue('--ctg-max-width')).toBe('200px');

    const bodyCell = wrapper.findAll('tbody td.ctg-flex').find((td) => td.text().includes('泵体'));
    expect(bodyCell).toBeTruthy();
    expect((bodyCell!.element as HTMLElement).style.getPropertyValue('--ctg-min-width')).toBe('120px');
    expect((bodyCell!.element as HTMLElement).style.getPropertyValue('--ctg-max-width')).toBe('200px');
  });

  it('应该给空值一个占位而不是留白 当单元格为空时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: null }] });
    expect(await textOf(ctx)).toContain('—');
  });

  it('应该把性别未知显示为弱化横杠 当性别枚举值为零时', async () => {
    const sex: FieldMeta = {
      name: 'Sex',
      displayName: '性别',
      typeName: 'SexKinds',
      dataSource: { '0': '未知', '1': '男', '2': '女' },
    };
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name, sex],
      list: [
        { Name: '甲', Sex: 0 },
        { Name: '乙', Sex: 1 },
        { Name: '丙', Sex: '0' },
      ],
    });
    const wrapper = await mountGrid(ctx);
    const body = wrapper.find('.el-table__body');
    const blanks = body.findAll('.ctg-blank');
    expect(blanks).toHaveLength(2);
    expect(blanks.every((cell) => cell.text() === '—')).toBe(true);
    expect(body.text()).toContain('男');
    expect(body.text()).not.toContain('未知');
  });

  it('应该把 0 当有效值显示 当数值列为零时', async () => {
    // 0 / false 被当成「空」是列表最常见的误读来源
    const ctx = makeFakeCtx({ listFields: [FIELDS.count], list: [{ Count: 0 }] });
    const text = await textOf(ctx);
    expect(text).toContain('0');
    expect(text).not.toContain('—');
  });

  it('应该用开关表现布尔列 当列是布尔时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.enable], list: [{ Enable: true }] });
    expect((await mountGrid(ctx)).find('.el-switch').exists()).toBe(true);
  });

  it('应该点击开关只提交主键与 Enable 并刷新 当启用列可编辑时', async () => {
    requestStub.mockClear();
    requestStub.mockResolvedValueOnce({ code: 0 });
    const ctx = makeFakeCtx({ listFields: [FIELDS.id, FIELDS.enable], list: [{ Id: 9, Enable: true }] });
    const refresh = vi.fn(async () => undefined);
    ctx.refresh = refresh as never;
    const wrapper = await mountGrid(ctx);

    const toggle = wrapper.findAllComponents({ name: 'ElSwitch' }).at(-1)!;
    expect(toggle.classes()).not.toContain('is-disabled');
    toggle.vm.$emit('change', false);

    await vi.waitFor(() => expect(requestStub).toHaveBeenCalled());
    expect(requestStub.mock.calls[0][0]).toMatchObject({
      url: '/api/Equipments/Equipment/9',
      method: 'put',
      data: { Id: 9, Enable: false },
    });
    await vi.waitFor(() => expect(refresh).toHaveBeenCalled());
  });

  it('应该保持只读开关 当页面只读或字段不是 Enable 时', async () => {
    const readOnly = makeFakeCtx({
      listFields: [FIELDS.enable],
      list: [{ Enable: true }],
      setting: { isReadOnly: true },
    });
    expect((await mountGrid(readOnly)).find('.el-switch').classes()).toContain('is-disabled');

    const other = makeFakeCtx({
      listFields: [{ ...FIELDS.enable, name: 'Recommended' }],
      list: [{ Recommended: true }],
    });
    const otherToggle = (await mountGrid(other)).findComponent({ name: 'ElSwitch' });
    expect(otherToggle.exists()).toBe(true);
    expect(otherToggle.props('disabled')).toBe(true);
  });

  it('应该把值集码值翻译成标签 当列带 lovCode 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.kind], list: [{ Kind: '1' }] });
    const wrapper = await mountGrid(ctx);
    await vi.waitFor(() => expect(wrapper.text()).toContain('类型1'));
  });

  it('应该先播种 meta 再解析标签 当列是枚举值集时', async () => {
    // resolveColumnLabels 的 ENUM 快路径只读 getCachedMeta，不先 getMeta 就会一直回吐码值
    const ctx = makeFakeCtx({ listFields: [FIELDS.kind], list: [{ Kind: '1' }] });
    const wrapper = await mountGrid(ctx);
    await vi.waitFor(() => expect(lovStubs.getMeta).toHaveBeenCalledWith('EquipmentKinds'));
    expect(lovStubs.getMeta.mock.invocationCallOrder[0]).toBeLessThan(
      lovStubs.resolveColumnLabels.mock.invocationCallOrder[0],
    );
    expect(wrapper.text()).toContain('类型1');
  });

  it('应该直接采用共享缓存里已有的标签且不重复拉 meta 当搜索区已替该值集预热时', async () => {
    // 复现曾经的 bug：共享缓存已命中时旧代码把值整个跳过，本地响应式副本始终为空
    // → 单元格一直显示码值。用 mockImplementation 常驻改写（load 会跑多轮，Once 会被后续轮次打穿）
    lovStubs.getColumnLabel.mockImplementation(() => '预置标签');
    lovStubs.getMeta.mockClear();
    lovStubs.resolveColumnLabels.mockClear();
    try {
      const ctx = makeFakeCtx({ listFields: [FIELDS.kind], list: [{ Kind: '1' }] });
      const wrapper = await mountGrid(ctx);
      await vi.waitFor(() => expect(wrapper.text()).toContain('预置标签'));
      expect(lovStubs.resolveColumnLabels).not.toHaveBeenCalled();
      expect(lovStubs.getMeta).not.toHaveBeenCalled();
    } finally {
      lovStubs.getColumnLabel.mockImplementation((_code: string, value: string) => value);
    }
  });

  it('应该把图片列渲染成缩略图、附件列渲染成链接 当列形态为 image/file 时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.avatar, FIELDS.doc],
      list: [{ Avatar: '/cube/image/a.png', Doc: '/cube/file/b.pdf' }],
    });
    const wrapper = await mountGrid(ctx);
    expect(wrapper.find('.el-image').exists()).toBe(true);
    expect(wrapper.text()).toContain('查看文件');
    expect(wrapper.text()).not.toContain('/cube/image/a.png');
  });

  it('应该原样显示 Json 摘要 当列是 json 且短于截断长度时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.payload],
      list: [{ Payload: JSON.stringify({ a: 1 }) }],
    });
    // 7 个字符 < 40 不触发截断；全文由 popover 承担
    expect(await textOf(ctx)).toContain('{"a":1}');
  });

  it('应该清洗富文本列后再交给 v-html 渲染 当单元格含脚本时', async () => {
    // 后端下发的富文本是存储型 XSS 的入口：正常排版必须保留，脚本/事件属性/脚本协议必须清掉
    const rich = { ...FIELDS.loose, name: 'Content', displayName: '正文', itemType: 'html' };
    const payload =
      '<p>正文 <strong>加粗</strong></p><img src="x" onerror="alert(1)">' +
      '<a href="java&#x09;script:alert(2)">链接</a><a href="https://example.com/a">安全链接</a>' +
      '<svg><animate attributeName="href" values="javascript:alert(3)" dur="1s"/></svg><script>alert(4)</script>';
    const ctx = makeFakeCtx({ listFields: [rich], list: [{ Content: payload }] });
    // ElPopover 桩直接摊开参照元素与正文，断言 v-html 拿到的就是清洗后的 HTML（jsdom 下弹层是惰性渲染的）
    const wrapper = await mountGrid(ctx, {
      global: {
        stubs: {
          ElPopover: { template: '<div><slot name="reference" /><slot /></div>' },
        },
      },
    });
    const html = wrapper.find('.ctg-full').html();
    expect(html).toContain('<p>正文 <strong>加粗</strong></p>');
    expect(html).toContain('<img src="x">');
    expect(html).toContain('<a href="https://example.com/a">安全链接</a>');
    expect(html).not.toContain('<script');
    expect(html).not.toContain('onerror');
    expect(html).not.toContain('javascript:');
    expect(html).not.toContain('<svg');
    expect(html).not.toContain('animate');
  });

  it('应该按列显隐结果过滤列 当用户关掉了某一列时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name, FIELDS.count],
      list: [{ Name: '泵体', Count: 3 }],
    });
    const text = await textOf(ctx, { props: { visibility: { Name: false, Count: true } } });
    expect(text).not.toContain('名称');
    expect(text).toContain('数量');
  });

  it('应该按用户列序渲染列 当传入 columnOrder 时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name, FIELDS.count],
      list: [{ Name: '泵体', Count: 3 }],
    });
    const wrapper = await mountGrid(ctx, { props: { columnOrder: ['Count', 'Name'] } });
    const labels = wrapper
      .findAllComponents({ name: 'ElTableColumn' })
      .map((c) => c.props('label'))
      .filter((label): label is string => typeof label === 'string');

    expect(labels.indexOf('数量')).toBeLessThan(labels.indexOf('名称'));
  });

  it('应该阻止跳转并请求动作后刷新 当单元格配置 dataAction 时', async () => {
    requestStub.mockClear();
    requestStub.mockResolvedValueOnce({ message: '已处理' });
    const field = {
      ...FIELDS.name,
      url: '/api/Equipments/Equipment/{Id}/refresh',
      dataAction: 'post',
    };
    const ctx = makeFakeCtx({ listFields: [field], list: [{ Id: 7, Name: '泵体' }] });
    const refresh = vi.fn(async () => undefined);
    ctx.refresh = refresh as never;
    const wrapper = await mountGrid(ctx);

    await wrapper.find('.el-link').trigger('click');

    await vi.waitFor(() => expect(requestStub).toHaveBeenCalled());
    expect(requestStub.mock.calls[0][0]).toMatchObject({
      url: '/api/Equipments/Equipment/7/refresh',
      method: 'post',
    });
    await vi.waitFor(() => expect(refresh).toHaveBeenCalled());
  });

  it('应该兼容 ApiResponse 包裹的 message 当动作返回统一响应时', async () => {
    requestStub.mockClear();
    requestStub.mockResolvedValueOnce({ code: 0, data: { message: '已处理' } });
    const field = {
      ...FIELDS.name,
      url: '/Test/TestField/Touch/{Id}',
      dataAction: 'get',
    };
    const ctx = makeFakeCtx({ listFields: [field], list: [{ Id: 7, Name: '泵体' }] });
    const wrapper = await mountGrid(ctx);
    const success = vi.spyOn(ElMessage, 'success').mockImplementation(() => undefined as never);

    try {
      await wrapper.find('.el-link').trigger('click');
      await vi.waitFor(() => expect(success).toHaveBeenCalledWith('已处理'));
    } finally {
      success.mockRestore();
    }
  });
});

describe('CubeTableGrid 字段级渲染器', () => {
  afterEach(() => clearFieldRenderers());

  it('应该把单元格交给已注册的 view 组件 当字段声明 view 时', async () => {
    const Badge = defineComponent({
      props: { value: { type: null, default: null } },
      setup(props) {
        return () => h('strong', { class: 'custom-badge' }, `标签:${props.value}`);
      },
    });
    registerFieldRenderer('cellBadge', { component: Badge });
    const ctx = makeFakeCtx({
      listFields: [{ ...FIELDS.name, view: 'cellBadge' }],
      list: [{ Name: '泵体' }],
    });
    const wrapper = await mountGrid(ctx);
    expect(wrapper.find('.el-table__body .custom-badge').text()).toContain('标签:泵体');
  });

  it('应该把头像与名称收成身份列 当列表同时有 AvatarImage 与 DisplayName 时', async () => {
    const ctx = makeFakeCtx({
      listFields: [
        { name: 'AvatarImage', displayName: '头像', typeName: 'String', itemType: 'image' },
        FIELDS.name,
        { name: 'DisplayName', displayName: '昵称', typeName: 'String' },
      ],
      list: [{ AvatarImage: '', Name: 'admin', DisplayName: '管理员' }],
    });
    const wrapper = await mountGrid(ctx);
    expect(wrapper.find('.el-table__body .ctg-identity').exists()).toBe(true);
    expect(wrapper.find('.el-table__body .ctg-identity').text()).toContain('管理员');
    expect(wrapper.find('.el-table__body .ctg-identity').text()).toContain('@admin');
    expect(wrapper.findAll('.el-table th').map((th) => th.text())).not.toContain('头像');
    expect(wrapper.findAll('.el-table th').map((th) => th.text())).not.toContain('名称');
  });

  it('应该让身份列沿用名称列的详情链接 当 DisplayName 自身没有 url 时', async () => {
    const ctx = makeFakeCtx({
      listFields: [
        { name: 'AvatarImage', displayName: '头像', typeName: 'String', itemType: 'image' },
        { ...FIELDS.name, url: '/Admin/User/Detail?Id={Id}' },
        { name: 'DisplayName', displayName: '昵称', typeName: 'String' },
        FIELDS.id,
      ],
      list: [{ Id: 1, AvatarImage: '', Name: 'admin', DisplayName: '管理员' }],
    });
    const wrapper = await mountGrid(ctx);
    const link = wrapper.find('.el-table__body a.ctg-identity');
    expect(link.exists()).toBe(true);
    expect(link.attributes('href')).toContain('/Admin/User/Detail?Id=1');
  });

  it('应该回退内置控件 当 view 名称未注册时', async () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    const ctx = makeFakeCtx({
      listFields: [{ ...FIELDS.name, view: 'notRegistered' }],
      list: [{ Name: '泵体' }],
    });
    expect(await textOf(ctx)).toContain('泵体');
    expect(warn).toHaveBeenCalledWith('[CubeTable] Field renderer not registered: notRegistered');
  });
});

describe('CubeTableGrid 勾选列与操作列', () => {
  it('应该默认给勾选列 当后端没关 enableSelect 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    expect((await mountGrid(ctx)).find('.el-table th .el-checkbox').exists()).toBe(true);
  });

  it('应该收起勾选列 当后端 enableSelect 为 false 时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      list: [{ Name: 'a' }],
      setting: { enableSelect: false },
    });
    expect((await mountGrid(ctx)).find('.el-table th .el-checkbox').exists()).toBe(false);
  });

  it('应该把勾选结果交回引擎 当表格选中变化时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const setSelected = vi.fn();
    ctx.setSelected = setSelected;
    const wrapper = await mountGrid(ctx);
    wrapper.findComponent({ name: 'ElTable' }).vm.$emit('selection-change', [{ Name: 'a' }]);
    await nextTick();
    expect(setSelected).toHaveBeenCalledWith([{ Name: 'a' }]);
  });

  it('应该默认只给编辑与删除两个动作 当可写且有修改权限时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }, { Name: 'b' }] });
    const text = await textOf(ctx);
    expect(text).toContain('操作');
    // 两行数据 → 每行一组按钮；可编辑时只在「查看 / 编辑」中给「编辑」，不得重复入口
    expect(text).not.toContain('查看');
    expect(text.match(/编辑/g)?.length).toBe(2);
    expect(text.match(/删除/g)?.length).toBe(2);
  });

  it('应该点击编辑打开编辑弹窗且不出现查看 当可写且有修改权限时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const openEdit = vi.fn(async () => undefined);
    ctx.openEdit = openEdit;
    const wrapper = await mountGrid(ctx);
    expect(wrapper.text()).not.toContain('查看');

    const editButton = wrapper.findAll('button').find((b) => b.text().includes('编辑'));
    expect(editButton).toBeTruthy();
    await editButton!.trigger('click');
    expect(openEdit).toHaveBeenCalledWith({ Name: 'a' });
  });

  it('应该在无编辑权限时把首键换成查看 当用户只有查看权限时', async () => {
    setActivePinia(createPinia());
    const user = useUserStore();
    user.userInfo = { permission: '5#1', isSystemAdmin: false };
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      list: [{ Name: 'a' }],
      setting: { menuId: 5, requiredPermissions: { update: 4, delete: 8 } },
    });
    const text = await textOf(ctx);
    expect(text).toContain('查看');
    expect(text).not.toContain('编辑');
    expect(text).not.toContain('删除');
  });

  it('应该只给查看不给编辑删除 当后端 isReadOnly 时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      list: [{ Name: 'a' }],
      setting: { isReadOnly: true },
    });
    const openView = vi.fn(async () => undefined);
    ctx.openView = openView;
    const wrapper = await mountGrid(ctx);
    const text = wrapper.text();
    // 只读页仍需查看详情（对齐 MVC 只读列表），但后端没有写入端点，编辑/删除必须收掉
    expect(text).toContain('操作');
    expect(text).toContain('查看');
    expect(text).not.toContain('编辑');
    expect(text).not.toContain('删除');

    const viewButton = wrapper.findAll('button').find((b) => b.text().includes('查看'));
    await viewButton!.trigger('click');
    expect(openView).toHaveBeenCalledWith({ Name: 'a' });
  });

  it('应该让删除按钮走确认动作而不是直连引擎 当用户点删除时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const actions = makeFakeActions();
    const remove = vi.fn(async () => true);
    ctx.remove = remove;
    const wrapper = await mountGrid(ctx, { actions });
    const deleteButton = wrapper.findAll('button').filter((b) => b.text().includes('删除'))[0];
    expect(deleteButton).toBeTruthy();
    await deleteButton!.trigger('click');
    expect(actions.removeRow).toHaveBeenCalledWith({ Name: 'a' });
    // 组件不得绕过确认层直接调引擎
    expect(remove).not.toHaveBeenCalled();
  });

  it('应该让业务页整列替换操作按钮 当提供 row-actions 插槽时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const wrapper = await mountGrid(ctx, {
      slots: { 'row-actions': '<button class="mine">派工</button>' },
    });
    expect(wrapper.find('.mine').exists()).toBe(true);
    expect(wrapper.text()).not.toContain('编辑');
  });

  it('应该让插槽动作也收起并撑开列宽 当插槽给 4 个按钮时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const wrapper = await mountGrid(ctx, {
      slots: { 'row-actions': '<button>甲</button><button>乙</button><button>丙</button><button>丁</button>' },
    });
    // 只看单元格里的动作（隐藏探针也会渲染全部 4 个，不能拿整棵树的文本断言）
    const cell = wrapper.findAll('.ctg-actions')[0];
    expect(cell.text()).toContain('甲');
    expect(cell.text()).toContain('丙');
    expect(cell.text()).toContain('更多');
    expect(cell.text()).not.toContain('丁');
    // jsdom 量不到宽度 → 回落到按个数估算（3 直显 + 1 个「更多」= 4 单元）
    expect(actionWidthOf(wrapper)).toBe(272);
  });

  it('应该按动作最多的那一行量宽 当各行动作数不同时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }, { Name: 'b' }] });
    const wrapper = await mountGrid(ctx, {
      slots: {
        // 首行只有「丁」，第二行才有 3 个：列宽要按第二行算，不能拿首行定死
        'row-actions':
          '<button v-if="row.Name === \'b\'">甲</button><button v-if="row.Name === \'b\'">乙</button><button v-if="row.Name === \'b\'">丙</button><button v-else>丁</button>',
      },
    });
    expect(actionWidthOf(wrapper)).toBe(208);
  });

  it('应该按动作文案自适应列宽 当未显式指定 actionWidth 时', async () => {
    // 内置两键（编辑/删除）按中文文案估算；固定 56/单元会按偏窄的下限处理
    const ctx = makeFakeCtx({
      listFields: [{ ...FIELDS.name, minWidth: 120, maxWidth: 160 }],
      list: [{ Name: 'a' }],
    });
    const wrapper = await mountGrid(ctx);
    expect(actionWidthOf(wrapper)).toBe(152);
    expect(actionMinWidthOf(wrapper)).toBe(152);
    expect(actionClassNameOf(wrapper)).toBe('ctg-action-column');
    expect(wrapper.findComponent({ name: 'ElTable' }).props('tableLayout')).toBe('auto');
  });

  it('应该让页面显式列宽当作下限 当传入更宽的 actionWidth 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const wrapper = await mountGrid(ctx, { props: { actionWidth: 300 } });
    expect(actionWidthOf(wrapper)).toBe(300);
  });

  it('应该把追加动作直接排在编辑/删除之后 当内置两键再加 1 个动作时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const extra = { key: 'dispatch', label: '派工', onClick: vi.fn() };
    const wrapper = await mountGrid(ctx, { props: { extraRowActions: [extra] } });
    // 内置是编辑/删除两键，追加「派工」后恰好三键全部直显，不出现空的「更多」
    expect(wrapper.text()).not.toContain('查看');
    expect(wrapper.text()).toContain('编辑');
    expect(wrapper.text()).toContain('派工');
    expect(wrapper.text()).not.toContain('更多');
    expect(actionWidthOf(wrapper)).toBe(220);
  });

  it('应该只露前 3 个加更多 当单行动作超过 3 个时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const dispatch = { key: 'dispatch', label: '派工', onClick: vi.fn() };
    const suspend = { key: 'suspend', label: '停用', onClick: vi.fn() };
    const wrapper = await mountGrid(ctx, { props: { extraRowActions: [dispatch, suspend] } });
    const text = wrapper.text();
    expect(text).toContain('更多');
    expect(text).toContain('编辑');
    expect(text).toContain('派工');
    expect(text).not.toContain('查看');
    // 追加动作收进下拉（popper 未展开不渲染）
    expect(text).not.toContain('停用');
    // 列宽按 4 个单元封顶（3 个直接动作 + 「更多」），不再随动作数继续增长
    expect(actionWidthOf(wrapper)).toBe(288);
    // 下拉 command 接回原动作回调，带的是本行数据
    wrapper.findComponent({ name: 'ElDropdown' }).vm.$emit('command', 0);
    await nextTick();
    expect(suspend.onClick).toHaveBeenCalledWith({ Name: 'a' });
    expect(dispatch.onClick).not.toHaveBeenCalled();
  });

  it('应该把行级不可见的追加动作剔除 当 visible 返回 false 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }, { Name: 'b' }] });
    const extras = [
      { key: 'dispatch', label: '派工', onClick: vi.fn(), visible: (row: Record<string, unknown>) => row.Name === 'a' },
      { key: 'suspend', label: '停用', onClick: vi.fn(), visible: (row: Record<string, unknown>) => row.Name === 'a' },
    ];
    const wrapper = await mountGrid(ctx, { props: { extraRowActions: extras } });
    // a 行 4 个动作 → 有「更多」；b 行只剩内置 2 个 → 不硬塞空的「更多」
    expect(wrapper.findAll('.ctg-more')).toHaveLength(1);
    expect(wrapper.text()).not.toContain('停用');
  });

  it('应该给禁用行的追加动作置灰而不是隐藏 当 disabled 返回 true 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    // 条目文本带唯一后缀：EP 的 popper 是常驻 DOM 的（未展开也在），
    // 用上一条用例的「派工」查会拿到上一份残留
    const extras = [
      { key: 'dispatch', label: '派工', onClick: vi.fn() },
      { key: 'suspend', label: '停用-禁用', onClick: vi.fn(), disabled: () => true },
    ];
    const wrapper = await mountGrid(ctx, { props: { extraRowActions: extras } });
    // 收进「更多」后仍保留 disabled：展开下拉，条目要是置灰态而不是消失
    const dropdown = wrapper.findComponent({ name: 'ElDropdown' });
    dropdown.vm.handleOpen();
    await nextTick();
    await nextTick();
    const items = Array.from(document.body.querySelectorAll('.el-dropdown-menu__item'));
    const suspend = items.find((el) => el.textContent?.includes('停用-禁用'));
    expect(suspend).toBeTruthy();
    expect(suspend!.classList.contains('is-disabled')).toBe(true);
    dropdown.vm.handleClose();
  });

  it('应该让按字段名的插槽覆盖该列内置渲染 当业务页写了 col-Name 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const wrapper = await mountGrid(ctx, {
      slots: { 'col-Name': '<span class="custom">自定义列</span>' },
    });
    expect(wrapper.find('.custom').exists()).toBe(true);
  });

  it('应该双击进编辑 当后端开了 enableTableDoubleClick 时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      list: [{ Name: 'a' }],
      setting: { enableTableDoubleClick: true },
    });
    const openEdit = vi.fn(async () => undefined);
    ctx.openEdit = openEdit;
    const wrapper = await mountGrid(ctx);
    wrapper.findComponent({ name: 'ElTable' }).vm.$emit('row-dblclick', { Name: 'a' });
    await nextTick();
    expect(openEdit).toHaveBeenCalledWith({ Name: 'a' });
  });

  it('应该双击不做任何事 当全局表格双击配置关闭时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      list: [{ Name: 'a' }],
      setting: { enableTableDoubleClick: false, isReadOnly: true },
    });
    const openEdit = vi.fn(async () => undefined);
    const openView = vi.fn(async () => undefined);
    ctx.openEdit = openEdit;
    ctx.openView = openView;
    const wrapper = await mountGrid(ctx);
    wrapper.findComponent({ name: 'ElTable' }).vm.$emit('row-dblclick', { Name: 'a' });
    await nextTick();
    expect(openEdit).not.toHaveBeenCalled();
    expect(openView).not.toHaveBeenCalled();
  });

  it('应该双击进入查看而不是编辑 当页面只读时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      list: [{ Name: 'a' }],
      setting: { enableTableDoubleClick: true, isReadOnly: true },
    });
    const openEdit = vi.fn(async () => undefined);
    const openView = vi.fn(async () => undefined);
    ctx.openEdit = openEdit;
    ctx.openView = openView;
    const wrapper = await mountGrid(ctx);
    wrapper.findComponent({ name: 'ElTable' }).vm.$emit('row-dblclick', { Name: 'a' });
    await nextTick();
    expect(openView).toHaveBeenCalledWith({ Name: 'a' });
    expect(openEdit).not.toHaveBeenCalled();
  });

  it('应该双击进入查看而不是编辑 当用户没有编辑权限时', async () => {
    setActivePinia(createPinia());
    const user = useUserStore();
    user.userInfo = { permission: '5#1', isSystemAdmin: false };
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      list: [{ Name: 'a' }],
      setting: {
        enableTableDoubleClick: true,
        menuId: 5,
        requiredPermissions: { update: 4, delete: 8 },
      },
    });
    const openEdit = vi.fn(async () => undefined);
    const openView = vi.fn(async () => undefined);
    ctx.openEdit = openEdit;
    ctx.openView = openView;
    const wrapper = await mountGrid(ctx);
    wrapper.findComponent({ name: 'ElTable' }).vm.$emit('row-dblclick', { Name: 'a' });
    await nextTick();
    expect(openView).toHaveBeenCalledWith({ Name: 'a' });
    expect(openEdit).not.toHaveBeenCalled();
  });
});

describe('CubeTableGrid 空态与失败态', () => {
  it('应该说明是「暂无数据」 当列表为空且没有错误时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [] });
    expect(await textOf(ctx)).toContain('暂无数据');
  });

  it('应该把失败原因就地显示 当取数失败且列表为空时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [], error: '接口 500' });
    const text = await textOf(ctx);
    expect(text).toContain('接口 500');
    expect(text).not.toContain('暂无数据');
  });
});

describe('CubeTableGrid 业务自写列', () => {
  /** 业务页在 #default 里写 el-table-column（与 MES ListPage 同一用法） */
  const CUSTOM = `<template #default="scope"><el-table-column label="自写列" prop="Name"><template #default="s"><span class="mine">{{ s.row.Name }}/{{ scope.visibleColumns.Name === false ? '隐藏' : '显示' }}</span></template></el-table-column></template>`;

  it('应该让元数据生成列整块让位 当业务页写了 #default 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.id, FIELDS.name], list: [{ Id: 1, Name: '泵体' }] });
    const wrapper = await mountGrid(ctx, { slots: { default: CUSTOM } });
    expect(wrapper.find('.mine').exists()).toBe(true);
    const text = wrapper.text();
    // 生成列的列头（编号/名称）不再出现，只剩业务自写的那一列
    expect(text).toContain('自写列');
    expect(text).not.toContain('编号');
    expect(text).not.toContain('名称');
  });

  it('应该把列显隐结果与恢复函数放进作用域 当业务自写列时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: '泵体' }] });
    const resetVisibility = vi.fn();
    const wrapper = await mountGrid(ctx, {
      props: { visibility: { Name: false }, resetVisibility },
      slots: {
        default:
          '<template #default="scope"><el-table-column label="L"><template #default><span class="kind">{{ typeof scope.resetColumnVisibility }}</span></template></el-table-column></template>',
      },
    });
    expect(wrapper.find('.kind').text()).toBe('function');
    expect(typeof resetVisibility).toBe('function');
  });

  it('应该保留勾选列与操作列 当业务自写数据列时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: '泵体' }] });
    const wrapper = await mountGrid(ctx, { slots: { default: CUSTOM } });
    expect(wrapper.find('.el-table th .el-checkbox').exists()).toBe(true);
    expect(wrapper.text()).toContain('操作');
  });
});

describe('CubeTableGrid 滚动模型', () => {
  it('应该默认 height=100% 让表体内部滚动 当未指定高度时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const wrapper = await mountGrid(ctx);
    expect(wrapper.findComponent({ name: 'ElTable' }).props('height')).toBe('100%');
  });

  it('应该允许页面覆盖高度 当业务页给定 height 时', async () => {
    const ctx = makeFakeCtx({ listFields: [FIELDS.name], list: [{ Name: 'a' }] });
    const wrapper = await mountGrid(ctx, { props: { height: 360 } });
    expect(wrapper.findComponent({ name: 'ElTable' }).props('height')).toBe(360);
  });
});

describe('CubeTableGrid 链接列单元格', () => {
  const linkField: FieldMeta = {
    name: 'Down',
    displayName: '下载',
    typeName: 'String',
    url: '/cube/file?id={Id}',
    target: '_blank',
  };
  const traceField: FieldMeta = {
    name: 'TraceId',
    displayName: '追踪',
    typeName: 'String',
    url: 'http://star.example/trace?id={TraceId}',
    text: '追踪',
    target: '_blank',
  };

  it('应该只渲染一份链接文字 当链接列同时有 url 和 text 时', async () => {
    // 回归：单元格分支里曾用 v-if 打断 v-else-if 链，导致链接后又多渲染一份纯文本
    const ctx = makeFakeCtx({
      listFields: [FIELDS.id, traceField],
      list: [{ Id: 1, TraceId: 'abc123' }],
    });
    const wrapper = await mountGrid(ctx);
    const links = wrapper.findAll('tbody a');
    expect(links).toHaveLength(1);
    expect(links[0].text()).toBe('追踪');

    // 该单元格里不得再出现第二份纯文本（el-link 自身内部的 span 除外）
    const cell = links[0].element.closest('td')!;
    const plain = [...cell.querySelectorAll('span')].filter(
      (n) => n.textContent?.trim() === '追踪' && !n.closest('a'),
    );
    expect(plain).toHaveLength(0);
  });

  it('应该可以点击跳转 当链接列有 url 且该行有值时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.id, linkField],
      list: [{ Id: 7 }],
    });
    const wrapper = await mountGrid(ctx);
    const link = wrapper.find('tbody a');

    expect(link.exists()).toBe(true);
    expect(link.attributes('href')).toBe('/cube/file?id=7');
    expect(link.attributes('target')).toBe('_blank');
    // 没写 text 时回退显示名，且只出现一次
    expect(link.text()).toBe('下载');
  });

  it('应该由站内路由打开链接 当链接列目标为当前标签时', async () => {
    openLinkStub.mockClear();
    const detailField: FieldMeta = {
      name: 'Detail',
      displayName: '详情',
      typeName: 'String',
      url: '/Admin/User/Detail/{Id}',
      target: '_self',
    };
    const ctx = makeFakeCtx({
      listFields: [FIELDS.id, detailField],
      list: [{ Id: 7, Detail: '查看' }],
    });
    const wrapper = await mountGrid(ctx);
    const link = wrapper.find('tbody a');

    await link.trigger('click');

    expect(openLinkStub).toHaveBeenCalledWith('/Admin/User/Detail/7');
    expect(link.attributes('href')).toBe('/Admin/User/Detail/7');
  });

  it('应该保留浏览器原生跳转 当链接列配置 _blank 或点击带修饰键时', async () => {
    openLinkStub.mockClear();
    const detailField: FieldMeta = {
      name: 'Detail',
      displayName: '详情',
      typeName: 'String',
      url: '/Admin/User/Detail/{Id}',
    };
    const ctx = makeFakeCtx({
      listFields: [FIELDS.id, detailField],
      list: [{ Id: 7, Detail: '查看' }],
    });
    const wrapper = await mountGrid(ctx);
    const link = wrapper.find('tbody a');

    let preventedByComponent = true;
    link.element.addEventListener('click', (e) => {
      preventedByComponent = e.defaultPrevented;
      e.preventDefault();
    });
    const event = new MouseEvent('click', { bubbles: true, cancelable: true, ctrlKey: true });
    link.element.dispatchEvent(event);
    await nextTick();

    expect(preventedByComponent).toBe(false);
    expect(openLinkStub).not.toHaveBeenCalled();

    const newTabWrapper = await mountGrid(makeFakeCtx({
      listFields: [FIELDS.id, linkField],
      list: [{ Id: 7 }],
    }));
    const newTabLink = newTabWrapper.find('tbody a');
    const newTabEvent = new MouseEvent('click', { bubbles: true, cancelable: true });
    let newTabPreventedByComponent = true;
    newTabLink.element.addEventListener('click', (e) => {
      newTabPreventedByComponent = e.defaultPrevented;
      e.preventDefault();
    });
    newTabLink.element.dispatchEvent(newTabEvent);
    await nextTick();

    expect(newTabLink.attributes('target')).toBe('_blank');
    expect(newTabPreventedByComponent).toBe(false);
    expect(openLinkStub).not.toHaveBeenCalled();
  });

  it('应该保留布尔结论列的图标状态 当同一行还有链接列时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.id, linkField, FIELDS.enable],
      list: [{ Id: 9, Enable: true }],
    });
    const wrapper = await mountGrid(ctx);
    // 链接列不受布尔分支影响
    expect(wrapper.findAll('tbody a')).toHaveLength(1);
    // 布尔列仍按开关渲染
    expect(wrapper.findAll('tbody .el-switch').length).toBeGreaterThan(0);
  });
});
