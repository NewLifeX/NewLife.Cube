/**
 * `CubeTable` 宿主组件测试
 *
 * 宿主只有两件事：上下文的三级解析、五段结构与插槽转发。
 * 因此断言全部围绕「谁被渲染了 / 顺序对不对 / 谁被业务页顶掉了」。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/CubeTable.spec.ts
 */
import './domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { nextTick, ref } from 'vue';
import { mount } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import ElementPlus from 'element-plus';
import CubeTable from '../CubeTable.vue';
import ListPageHeader from '../../../views/components/ListPageHeader.vue';
import { readDraft, removeSavedDraft, writeDraft } from '../../../utils/formDraft';
import { CubeEngineKey } from '../../../engine/useCubeEngine';
import { FIELDS, makeFakeCtx } from './fakeCtx';
import { testI18n } from '../../../__tests__/helpers/i18n';
import { ElMessageBox } from 'element-plus';

// Element Plus 表头存在 setTimeout 布局任务；让它在用例结束前落完，避免环境清理后读到空表头。
afterEach(async () => {
  await new Promise((resolve) => setTimeout(resolve, 10));
});

const downloadStubs = vi.hoisted(() => ({ saveBlob: vi.fn() }));
vi.mock('../downloadFile', () => ({
  saveBlob: (...args: unknown[]) => downloadStubs.saveBlob(...args),
}));

vi.mock('../../LovSelect/lovStore', () => ({
  getColumnLabel: (_c: string, v: string) => v,
  getMeta: async (_c: string) => ({ type: 'ENUM' }),
  resolveColumnLabels: async (_c: string, v: string) => v,
}));

const STORAGE_KEY = 'cube-table:columns:/api/Equipments/Equipment';

/**
 * options 走 makeFakeCtx 的入参（refs 由夹具构造，不能事后用普通值覆盖），
 * behavior 只用于替换动作函数（retry / search 之类）。
 */
function baseCtx(
  options: Parameters<typeof makeFakeCtx>[0] = {},
  behavior: Record<string, unknown> = {},
) {
  return {
    ...makeFakeCtx({
      listFields: [FIELDS.name, FIELDS.count],
      searchFields: [FIELDS.name],
      list: [{ Name: '泵体', Count: 3 }],
      total: 123,
      ...options,
    }),
    ...behavior,
  };
}

async function mountHost(
  options: {
    props?: Record<string, unknown>;
    slots?: Record<string, string>;
    provide?: Record<symbol, unknown>;
  } = {},
) {
  const ctx = baseCtx();
  const wrapper = mount(CubeTable, {
    props: { context: ctx, ...options.props },
    slots: options.slots ?? {},
    global: { plugins: [ElementPlus, testI18n], provide: options.provide ?? {} },
  });
  await nextTick();
  await nextTick();
  return { wrapper, ctx };
}

beforeEach(() => {
  localStorage.clear();
  downloadStubs.saveBlob.mockReset();
});

describe('CubeTable 五段结构', () => {
  it('应该按「搜索条→工具栏→表格→分页」自上而下排在同一工作区内', async () => {
    const { wrapper } = await mountHost();
    // 搜索条、工具栏、表格、分页同属一张工作区 `.ct-panel`
    const selectors = [
      '.ct-panel .ct-search-strip .cts-wrap',
      '.ct-panel .ctt',
      '.ct-panel .ct-table-wrap',
      '.ct-panel .ctp',
    ];
    const nodes = selectors.map((sel) => {
      const found = wrapper.find(sel);
      expect(found.exists(), sel).toBe(true);
      return found.element;
    });
    for (let i = 1; i < nodes.length; i += 1) {
      const before = nodes[i - 1].compareDocumentPosition(nodes[i]);
      // 前一段必须在文档流里早于后一段（视觉自上而下）
      expect(before & Node.DOCUMENT_POSITION_FOLLOWING, selectors[i]).toBeTruthy();
    }
    // 操作栏合并进工具栏，不再是独立一行
    expect(wrapper.find('.ctt .cta').exists()).toBe(true);
    // 不再保留独立筛选卡外框
    expect(wrapper.find('.ct-filter').exists()).toBe(false);
    expect(wrapper.find('.ct-panel > .ct-search-strip .cts-wrap').exists()).toBe(true);
  });

  it('应该渲染全套默认区块的内容 当页面自带引擎时', async () => {
    const { wrapper } = await mountHost();
    const text = wrapper.text();
    expect(text).toContain('名称');
    expect(text).toContain('数量');
    expect(text).toContain('泵体');
    expect(text).toContain('新增');
    expect(text).toContain('共 123 条');
    expect(wrapper.findComponent({ name: 'ElPagination' }).exists()).toBe(true);
  });

  it('分享页不渲染写入口、导出菜单和行操作', async () => {
    const ctx = baseCtx({
      sharing: true,
      setting: { isReadOnly: true, enableAdd: true, enableSelect: true },
    });
    const wrapper = mount(CubeTable, {
      props: { context: ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    await nextTick();

    expect(wrapper.find('[data-role="advanced"]').exists()).toBe(false);
    expect(wrapper.text()).not.toContain('新增');
    expect(wrapper.text()).not.toContain('查看');
    expect(wrapper.find('.el-table-column--selection').exists()).toBe(false);
  });

  it('应该用外部传入的 context 而不是再建一个引擎 当页面自带引擎时', async () => {
    const { ctx } = await mountHost();
    expect(ctx.error.value).toBeNull();
  });

  it('应该复用父级提供的引擎 当祖先已 useCubeEngine 时', async () => {
    const ctx = baseCtx();
    // 不传 context：只能来自 inject；若走自动创建分支会去请求后端并报错
    const wrapper = mount(CubeTable, {
      props: {},
      global: { plugins: [ElementPlus, testI18n], provide: { [CubeEngineKey]: ctx } },
    });
    await nextTick();
    await nextTick();
    expect(wrapper.text()).toContain('泵体');
    expect(ctx.error.value).toBeNull();
  });

  it('应该优先用 context prop 当父级同时提供了引擎时', async () => {
    const injected = baseCtx({ list: [{ Name: '来自注入', Count: 1 }] });
    const passed = baseCtx({ list: [{ Name: '来自prop', Count: 2 }] });
    const wrapper = mount(CubeTable, {
      props: { context: passed },
      global: { plugins: [ElementPlus, testI18n], provide: { [CubeEngineKey]: injected } },
    });
    await nextTick();
    await nextTick();
    const text = wrapper.text();
    expect(text).toContain('来自prop');
    expect(text).not.toContain('来自注入');
  });
});

describe('CubeTable 区块开关', () => {
  it('应该收掉搜索区 当 showSearch 为 false 时', async () => {
    const { wrapper } = await mountHost({ props: { showSearch: false } });
    expect(wrapper.find('.cts-wrap').exists()).toBe(false);
  });

  it('应该收掉刷新按钮 当 showRefresh 为 false 且无指标时', async () => {
    const { wrapper } = await mountHost({ props: { showRefresh: false, columnsSetting: false } });
    expect(wrapper.find('.ctm').exists()).toBe(false);
  });

  it('应该渲染统计指标行 当页面传入 metrics 时', async () => {
    const { wrapper } = await mountHost({
      props: { metrics: [{ label: '设备总数', value: 128 }] },
    });
    expect(wrapper.find('.ctm-item').text()).toContain('设备总数');
  });

  it('应该把单位文案传给分页栏 当页面覆盖 totalUnit 时', async () => {
    const { wrapper } = await mountHost({ props: { totalUnit: '台设备' } });
    expect(wrapper.find('.ctp-total').text()).toBe('共 123 台设备');
  });
});

describe('CubeTable 插槽转发', () => {
  it('应该让业务页整块顶掉搜索区 当提供 search 插槽时', async () => {
    const { wrapper } = await mountHost({
      slots: { search: '<div class="my-search">我的搜索</div>' },
    });
    expect(wrapper.find('.my-search').exists()).toBe(true);
    expect(wrapper.find('.cts-wrap').exists()).toBe(false);
  });

  it('应该只换搜索栏一行而保留条件面板能力 当提供 search-bar 插槽时', async () => {
    const { wrapper } = await mountHost({
      slots: { 'search-bar': '<div class="my-bar">自定义搜索栏</div>' },
    });
    expect(wrapper.find('.my-bar').exists()).toBe(true);
    // 默认搜索条（三列栅格）被整行接管，不再渲染
    expect(wrapper.find('.cts-grid input').exists()).toBe(false);
  });

  it('应该让业务页整块顶掉表格区 当提供 table 插槽时', async () => {
    const { wrapper } = await mountHost({
      slots: { table: '<div class="my-cards">卡片视图</div>' },
    });
    expect(wrapper.find('.my-cards').exists()).toBe(true);
    expect(wrapper.findComponent({ name: 'ElTable' }).exists()).toBe(false);
  });

  it('应该让业务页顶掉分页与表单 当提供对应插槽时', async () => {
    const { wrapper } = await mountHost({
      slots: {
        footer: '<div class="my-page">翻页</div>',
        form: '<div class="my-form">表单</div>',
      },
    });
    expect(wrapper.find('.my-page').exists()).toBe(true);
    expect(wrapper.find('.my-form').exists()).toBe(true);
    expect(wrapper.findComponent({ name: 'ElPagination' }).exists()).toBe(false);
  });

  it('应该提供 header 横幅位 当页面要放标题或提示条时', async () => {
    const { wrapper } = await mountHost({ slots: { header: '<div class="hd">顶部</div>' } });
    const hd = wrapper.find('.hd');
    expect(hd.exists()).toBe(true);
    // 页面身份排在列表工作区之前
    const following = hd.element.compareDocumentPosition(wrapper.find('.ct-panel').element);
    expect(following & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('应该把业务按钮转进操作栏、把追加内容转进统计行与分页栏 当页面使用这些插槽时', async () => {
    const { wrapper } = await mountHost({
      slots: {
        actions: '<button class="biz">派工</button>',
        'toolbar-extra': '<span class="te">视图切换</span>',
        'footer-extra': '<span class="fe">已选 2</span>',
      },
    });
    expect(wrapper.find('.cta-left .biz').exists()).toBe(true);
    expect(wrapper.find('.ctt-controls .te').exists()).toBe(true);
    expect(wrapper.find('.ctp-left .fe').exists()).toBe(true);
  });

  it('应该把按字段名的单元格插槽转进表格区 当页面写了 col-Name', async () => {
    const { wrapper } = await mountHost({
      slots: { 'col-Name': '<span class="custom-name">改名了</span>' },
    });
    expect(wrapper.find('.custom-name').exists()).toBe(true);
    expect(wrapper.text()).not.toContain('泵体');
  });

  it('应该把行操作插槽转进表格区的操作列 当页面写了 row-actions', async () => {
    const { wrapper } = await mountHost({
      slots: { 'row-actions': '<button class="row-x">派工</button>' },
    });
    expect(wrapper.find('.row-x').exists()).toBe(true);
    expect(wrapper.text()).not.toContain('编辑');
  });

  it('应该让业务自写列接管数据列 当页面写了 default 插槽', async () => {
    const { wrapper } = await mountHost({
      slots: {
        default:
          '<el-table-column label="自写列" prop="Name"><template #default><span class="mine">X</span></template></el-table-column>',
      },
    });
    expect(wrapper.find('.mine').exists()).toBe(true);
    // 元数据生成列让位（表头不再有「数量」）
    expect(wrapper.findAll('th').map((th) => th.text()).join('|')).not.toContain('数量');
    expect(wrapper.findAll('th').map((th) => th.text()).join('|')).toContain('自写列');
  });

  it('应该把 #extra 类内容排在内置齿轮之前 当页面追加工具按钮时', async () => {
    const { wrapper } = await mountHost({
      slots: { 'toolbar-extra': '<button class="ex">业务按钮</button>' },
    });
    const controls = wrapper.find('.ctt-controls');
    expect(controls.find('.ex').exists()).toBe(true);
    expect(controls.find('.ctcs-trigger').exists()).toBe(true);
    // 内置按钮仍在
    expect(wrapper.text()).toContain('新增');
  });
});

describe('CubeTable 新增入口', () => {
  it('应该只在工具栏最左侧渲染新增，页头不再重复 当页面提供 #header 时', async () => {
    const { wrapper } = await mountHost({ slots: { header: '<div class="hd">标题</div>' } });
    expect(wrapper.find('.ct-page-identity .hd').exists()).toBe(true);
    expect(wrapper.find('.ct-page-import').exists()).toBe(false);
    expect(wrapper.find('[data-role="header-add"]').exists()).toBe(false);
    // 页头不承担新增；新增在工具栏最左，导入导出固定在高级菜单
    expect(wrapper.find('[data-role="header-import"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="header-import-file"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="toolbar-import"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="toolbar-export"]').exists()).toBe(false);
    expect(wrapper.find('.ctt [data-role="add"]').exists()).toBe(true);
  });

  it('应该让工具栏新增调用引擎新增 当点击新增时', async () => {
    const { wrapper, ctx } = await mountHost({ slots: { header: '<div class="hd">标题</div>' } });
    const openCreate = vi.spyOn(ctx, 'openCreate');
    await wrapper.find('.ctt [data-role="add"]').trigger('click');
    expect(openCreate).toHaveBeenCalledTimes(1);
  });

  it('页头只保留读屏标题，结果总数只在分页出现一次', async () => {
    const ctx = baseCtx({ total: 1234 });
    const pinia = createPinia();
    setActivePinia(pinia);
    const wrapper = mount(CubeTable, {
      props: { context: ctx },
      slots: { header: '<ListPageHeader />' },
      global: { plugins: [ElementPlus, testI18n, pinia], components: { ListPageHeader } },
    });
    await nextTick();
    await nextTick();
    expect(wrapper.find('h1.lph-sr-only').exists()).toBe(true);
    const totals = wrapper.findAll('.ctp-total');
    expect(totals).toHaveLength(1);
    expect(totals[0]!.text()).toContain('1,234');
    expect(wrapper.find('.lph-total').exists()).toBe(false);
    expect(wrapper.find('.lph-right').exists()).toBe(false);
  });

  it('应该隐藏页头写入口 当页面只读时', async () => {
    const ctx = baseCtx({ setting: { isReadOnly: true } });
    const wrapper = mount(CubeTable, {
      props: { context: ctx },
      slots: { header: '<div class="hd">标题</div>' },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    expect(wrapper.find('.ct-page-identity').exists()).toBe(true);
    expect(wrapper.find('[data-role="header-add"]').exists()).toBe(false);
    expect(wrapper.find('.ctt [data-role="add"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="header-import"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="toolbar-import"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="toolbar-export"]').exists()).toBe(false);
    // 导出属于查询类动作，仍收在高级菜单里可用
    expect(wrapper.findComponent({ name: 'CubeTableAdvancedMenu' }).exists()).toBe(true);
  });

  it('应该兼容旧 headerActions 参数且新增仍只在工具栏', async () => {
    const { wrapper } = await mountHost({
      props: { headerActions: false },
      slots: { header: '<div class="hd">标题</div>' },
    });
    expect(wrapper.find('[data-role="header-add"]').exists()).toBe(false);
    expect(wrapper.find('.ctt [data-role="add"]').exists()).toBe(true);
  });

  it('应该把导入导出只放在高级菜单 当页面提供 #header 时', async () => {
    const { wrapper } = await mountHost({ slots: { header: '<div class="hd">标题</div>' } });
    const menu = wrapper.findComponent({ name: 'CubeTableAdvancedMenu' });
    expect(menu.exists()).toBe(true);
    expect(menu.props('flags')).toMatchObject({ importFile: true, exportFile: true, advanced: true });
    expect(wrapper.find('[data-role="header-import"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="toolbar-import"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="toolbar-export"]').exists()).toBe(false);
  });

  it('应该把导入导出只放在高级菜单 当页面没有 #header 时', async () => {
    const { wrapper } = await mountHost();
    const menu = wrapper.findComponent({ name: 'CubeTableAdvancedMenu' });
    expect(menu.exists()).toBe(true);
    expect(menu.props('flags')).toMatchObject({ importFile: true, exportFile: true, advanced: true });
    expect(wrapper.find('[data-role="toolbar-import"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="toolbar-export"]').exists()).toBe(false);
  });

  it('关闭高级菜单时工具栏仍提供唯一导入入口，但不恢复页头导入或导出按钮', async () => {
    const { wrapper } = await mountHost({
      props: { showAdvanced: false },
      slots: { header: '<div class="hd">标题</div>' },
    });
    expect(wrapper.find('[data-role="advanced"]').exists()).toBe(false);
    expect(wrapper.findComponent({ name: 'CubeTableAdvancedMenu' }).exists()).toBe(false);
    expect(wrapper.find('[data-role="header-import"]').exists()).toBe(false);
    expect(wrapper.find('.ct-page-import').exists()).toBe(false);
    expect(wrapper.findAll('[data-role="toolbar-import"]')).toHaveLength(1);
    expect(wrapper.findAll('[data-role="toolbar-import-file"]')).toHaveLength(1);
    expect(wrapper.find('[data-role="toolbar-export"]').exists()).toBe(false);
    expect(wrapper.find('[data-role="header-add"]').exists()).toBe(false);
    expect(wrapper.find('.ctt [data-role="add"]').exists()).toBe(true);
  });
});

describe('CubeTable 失败态与设置列', () => {
  it('已有表格先渲染，列表失败时出现重试入口且只调用列表重试', async () => {
    const load = vi.fn(async () => {});
    const ctx = baseCtx({ error: '服务暂不可用' }, { listFailed: ref(true), retry: vi.fn(async () => {}), retryList: load });
    Object.assign(ctx, { total: ref(0), list: ref([]) });
    const wrapper = mount(CubeTable, { props: { context: ctx }, global: { plugins: [ElementPlus, testI18n] } });
    await nextTick();
    expect(wrapper.find('[data-role=retry-list]').exists()).toBe(true);
    expect(wrapper.text()).toContain('服务暂不可用');
    await wrapper.findComponent(CubeTable).find('[data-role=retry-list]').trigger('click');
    expect(load).toHaveBeenCalled();
    expect(ctx.retry).not.toHaveBeenCalled();
    expect(ctx.listFailed!.value).toBe(true);
  });

  it('个人列布局和业务工具按钮同时可见', async () => {
    // 预置一份与推荐方案不同的个人列布局：启动即生效，避免测试中途动态隐藏列触发
    // Element Plus 表头重排（jsdom 下表头延时任务会读到空 ref）。
    localStorage.setItem(
      `${STORAGE_KEY}:recommendation`,
      JSON.stringify({ schema: 'factory@1', visible: { Name: false, Count: false } }),
    );
    const ctx = baseCtx({ preset: { columns: { recommendation: { owner: 'factory', version: '1', visible: { Count: false } } } } });
    const wrapper = mount({ template: '<CubeTable :context="ctx"><template #actions-extra><span class="business-tools">导出方案</span></template></CubeTable>', components: { CubeTable }, setup: () => ({ ctx }) }, { global: { plugins: [ElementPlus, testI18n] } });
    await nextTick(); await nextTick();
    expect(wrapper.text()).toContain('导出方案');
    expect(wrapper.find('.cte-view-recommendation').exists()).toBe(true);
    const table = wrapper.findComponent(CubeTable);
    const headers = table.findAll('th').map(th => th.text());
    expect(headers).not.toContain('数量');
    expect(headers).not.toContain('名称');
  });

  it('关联入口只携带业务键，无关联不出链接并可返回原分页查询', async () => {
    const relation = { id: 'process', title: '查看工艺', route: '/process', context: (row: Record<string, unknown>) => ({ CardId: row.Id }) };
    const ctx = baseCtx({ list: [{ Id: 12, Name: '泵体' }, { Id: null, Name: '暂无工艺' }], preset: { relations: [relation] } });
    const { createMemoryHistory, createRouter } = await import('vue-router');
    const router = createRouter({ history: createMemoryHistory(), routes: [{ path: '/process', component: { template: '<div>工艺详情</div>' } }, { path: '/:pathMatch(.*)*', component: { template: '<div />' } }] });
    await router.push('/test/list?page=2'); await router.isReady();
    const wrapper = mount(CubeTable, { props: { context: ctx }, global: { plugins: [ElementPlus, testI18n, router] } });
    await nextTick();
    const links = wrapper.findAll('[data-role=relation-link]');
    expect(links.length).toBeGreaterThan(0);
    expect(links[0].attributes('href')).toContain('/process?CardId=12');
    expect(wrapper.findAll('a[href*="CardId=null"]').length).toBe(0);
    await links[0].trigger('click');
    await new Promise(resolve => setTimeout(resolve, 5));
    expect(router.currentRoute.value.fullPath).toBe('/process?CardId=12');
    router.back();
    await new Promise(resolve => setTimeout(resolve, 5));
    expect(router.currentRoute.value.fullPath).toContain('/test/list?page=2');
  });

  it('带错误但尚未加载列表显示空态，不以底部分页推断有数据', async () => {
    const ctx = makeFakeCtx({ list: [] });
    Object.assign(ctx, { error: ref('保存失败'), listFailed: ref(false) });
    const wrapper = mount(CubeTable, { props: { context: ctx }, global: { plugins: [ElementPlus, testI18n] } });
    await nextTick();
    expect(wrapper.find('[data-role=retry-list]').exists()).toBe(false);
    expect(wrapper.find('.ctg-empty').exists()).toBe(true);
  });

  it('应该把失败原因就地显示在空表格里 当引擎置错时', async () => {
    const { wrapper } = await mountHost({
      props: { context: baseCtx({ error: '接口 500', list: [] }) },
    });
    expect(wrapper.text()).toContain('接口 500');
  });

  it('应该按 localStorage 的历史配置隐藏列 当用户上次关掉了名称列', async () => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ Name: false, Count: true }));
    const { wrapper } = await mountHost();
    // 只看表头：搜索区也用了同一个字段，它的标签不能算「列还在」
    const header = wrapper.findAll('th').map((th) => th.text()).join('|');
    expect(header).not.toContain('名称');
    expect(header).toContain('数量');
  });

  it('应该默认全显示并给出设置列入口 当没有历史配置时', async () => {
    const { wrapper } = await mountHost();
    expect(wrapper.findAll('th').map((th) => th.text()).join('|')).toContain('名称');
    expect(wrapper.find('.ctcs-trigger').exists()).toBe(true);
  });

  it('应该在没有开启设置列时不给齿轮也不过滤列 当页面关闭该能力时', async () => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ Name: false }));
    const { wrapper } = await mountHost({ props: { columnsSetting: false } });
    // 关掉了持久化，历史配置不再生效（避免页面作者以为列丢了）
    expect(wrapper.findAll('th').map((th) => th.text()).join('|')).toContain('名称');
    expect(wrapper.find('.ctcs-trigger').exists()).toBe(false);
  });
});

describe('CubeTable 导出下载落地', () => {
  it('应该把引擎产出的文件交给浏览器下载并清空 当导出完成时', async () => {
    const { wrapper, ctx } = await mountHost();
    const blob = new Blob(['x']);
    ctx.pendingBlob.value = { blob, name: '设备_20261019.xlsx' };
    await nextTick();
    expect(downloadStubs.saveBlob).toHaveBeenCalledWith(blob, '设备_20261019.xlsx');
    expect(ctx.pendingBlob.value).toBeNull();
    expect(wrapper.exists()).toBe(true);
  });
});

describe('CubeTable 表单草稿与提交', () => {
  it('保存未完成时保留修订，重新打开表单可恢复输入', async () => {
    sessionStorage.clear();
    const ctx = makeFakeCtx({ formFields: [FIELDS.name], formMode: 'add' });
    ctx.submitForm = vi.fn(async () => false);
    const wrapper = mount(CubeTable, { props: { context: ctx }, global: { plugins: [ElementPlus, testI18n] } });
    const draftPart = wrapper.findComponent({ name: 'CubeTableFormDialog' });
    const scope = draftPart.props('draftScope');
    expect(scope).toBeTruthy();
    expect(sessionStorage.getItem(`cube-form-draft:${scope}`)).toBeNull();
    ctx.formModel.Name = '未提交的新任务';
    ctx.dialogVisible.value = true;
    await nextTick();
    await vi.waitFor(() => expect(document.body.textContent).toContain('保存'));
    // 默认表单表面已改为右侧抽屉（设置可切回弹窗），两种容器都兼容
    const save = [...document.querySelectorAll<HTMLButtonElement>('.el-drawer button, .el-dialog button')].find(button => button.textContent?.trim() === '保存');
    expect(save).toBeTruthy();
    save!.click();
    expect(readDraft(sessionStorage, String(scope))?.values.Name).toBe('未提交的新任务');
    ctx.dialogVisible.value = false;
    const beforeReopen = readDraft(sessionStorage, String(scope));
    ctx.formModel.Name = '';
    await nextTick();
    ctx.dialogVisible.value = true;
    await nextTick();
    expect(ctx.formFields.value.map(field => field.name)).toContain('Name');
    expect(ctx.dialogVisible.value).toBe(true);
    expect(ctx.formMode.value).toBe('add');
    expect(beforeReopen).not.toBeNull();
    expect(readDraft(sessionStorage, String(scope))).toEqual(beforeReopen);
    expect(ctx.formModel.Name).toBe('未提交的新任务');
    expect(ctx.submitForm).toHaveBeenCalled();
    expect(wrapper.emitted('draftRestored')).toBeTruthy();
    expect(wrapper.emitted('draftRestored')![0]![0]).toMatchObject({ values: { Name: '未提交的新任务' } });
    ctx.formModel.Name = '';
    ctx.dialogVisible.value = false;
    ctx.dialogVisible.value = true;
    await nextTick();
    expect(readDraft(sessionStorage, String(scope))?.values.Name).toBe('未提交的新任务');
    const rev = readDraft(sessionStorage, String(scope))!.revision;
    ctx.dialogVisible.value = false;
    await nextTick();
    ctx.formModel.Name = '更晚的已编辑草稿';
    ctx.dialogVisible.value = true;
    await nextTick();
    expect(removeSavedDraft(sessionStorage, String(scope), rev)).toBe(true);
    expect(removeSavedDraft(sessionStorage, String(scope), 'replaced')).toBe(false);
    ctx.dialogVisible.value = false;
    sessionStorage.clear();
  });
});

describe('CubeTable 表单草稿清理', () => {
  it('异步保存失败保留新修订，取消经确认后清理当前草稿', async () => {
    sessionStorage.clear();
    const ctx = makeFakeCtx({ formFields: [FIELDS.name], list: [] });
    let resolveSave: ((ok: boolean) => void) | undefined;
    const save = vi.fn(() => new Promise<boolean>(resolve => { ctx.dialogVisible.value = false; resolveSave = resolve; }));
    ctx.submitForm = save;
    const wrapper = mount(CubeTable, { props: { context: ctx }, global: { plugins: [ElementPlus, testI18n] } });
    try {
      const dialog = wrapper.findComponent({ name: 'CubeTableFormDialog' });
      const active = () => wrapper.findAllComponents({ name: 'CubeTableFormDialog' }).at(-1)!;
      const scope = dialog.props('draftScope') as string;
      expect(scope).toBeTruthy();
      const elButton = (name: string) => dialog.findAllComponents({ name: 'ElButton' }).find(item => item.text() === name)!;

      ctx.formModel.Name = '尚未提交';
      ctx.dialogVisible.value = true;
      await nextTick();
      await elButton('保存').trigger('click');
      await vi.waitFor(() => expect(resolveSave).toBeDefined());
      ctx.submitting.value = false;
      writeDraft(sessionStorage, scope, { Name: '保存中又写入的新草案' });
      const newer = readDraft(sessionStorage, scope)!;
      expect(ctx.dialogVisible.value).toBe(false);
      resolveSave!(false);
      await Promise.resolve();
      await nextTick();
      expect(dialog.emitted('approvedSaved')).toBeFalsy();
      expect(readDraft(sessionStorage, scope)).toEqual(newer);
      ctx.dialogVisible.value = true;
      await nextTick();
      await nextTick();
      expect(ctx.formModel.Name).toBe('保存中又写入的新草案');
      expect(active().props('draftScope')).toBe(scope);
      await nextTick();
      await vi.waitFor(() => expect(active().findAllComponents({name:'ElButton'}).length).toBe(2));
      await nextTick();
      const current = active();
      const prompt = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
      expect(readDraft(sessionStorage, scope)?.values.Name).toBe('保存中又写入的新草案');
      await current.findAllComponents({ name: 'ElButton' }).find(item => item.text() === '取消')!.trigger('click');
      await vi.waitFor(() => expect(prompt).toHaveBeenCalledTimes(1));
      await vi.waitFor(() => expect(readDraft(sessionStorage, scope)).toBeNull());
      expect(current.emitted('discarded')).toBeTruthy();
      expect(wrapper.emitted('draftDiscarded')).toBeTruthy();
      expect(save).toHaveBeenCalledTimes(1);
    } finally {
      vi.restoreAllMocks();
      // 等 Element Plus 表头延时布局跑完再卸载，避免卸载后的定时回调读到空表头
      await new Promise((resolve) => setTimeout(resolve, 10));
      wrapper.unmount();
      sessionStorage.clear();
    }
  });
});

describe('CubeTable 表单弹窗', () => {
  it('应该在弹窗打开时渲染字段与保存按钮 当新增弹窗可见时', async () => {
    const ctx = makeFakeCtx({
      listFields: [FIELDS.name],
      formFields: [FIELDS.name, { ...FIELDS.enable, nullable: true }],
    });
    ctx.dialogVisible.value = true;
    mount(CubeTable, { props: { context: ctx }, global: { plugins: [ElementPlus, testI18n] } });
    // el-dialog 是 append-to-body 的，内容不在 wrapper 里
    await vi.waitFor(() => expect(document.body.textContent).toContain('保存'));
    expect(document.body.textContent).toContain('启用');
  });
});
