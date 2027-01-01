import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import WorkbenchView from '../components/WorkbenchView.vue';
import type { DataStudioWorkbenchOverview } from '../api';

const apiMocks = vi.hoisted(() => ({
  fetchWorkbenchOverview: vi.fn(),
}));

vi.mock('../api', () => ({
  fetchWorkbenchOverview: apiMocks.fetchWorkbenchOverview,
  errorMessage: (error: unknown) => (error instanceof Error ? error.message : '操作失败'),
}));

const routerMocks = vi.hoisted(() => ({ push: vi.fn() }));

vi.mock('vue-router', () => ({
  useRouter: () => ({ push: routerMocks.push }),
}));

const overview: DataStudioWorkbenchOverview = {
  databaseCount: 2,
  manualDatabaseCount: 1,
  tableCount: 2,
  enabledTableCount: 1,
  pageCount: 2,
  queryPageCount: 1,
  dashboardPageCount: 0,
  customPageCount: 1,
  pendingSuggestionCount: 1,
  pendingMetadataCount: 0,
  pendingSqlCount: 1,
  pendingHtmlCount: 0,
  pendingDdlCount: 0,
  databases: [
    { id: 1, name: 'prod', enable: true },
    { id: 2, name: 'manual', isManual: true, enable: true },
  ],
  tables: [
    { id: 1, displayName: '订单明细', enable: true, columnCount: 8, enabledColumnCount: 6 },
    { id: 2, displayName: '旧版报表数据', enable: false },
  ],
  pages: [
    { id: 1, code: 'order-list', displayName: '销售订单查询', kind: 'query', enable: true },
    { id: 2, code: 'portal-home', displayName: '客户门户首页', kind: 'custom', enable: false },
  ],
  pendingSuggestions: [
    { id: 101, kind: 'sql', targetName: '订单明细', createTime: new Date().toISOString(), prompt: '按状态汇总' },
  ],
  disabledQueries: [
    {
      id: 201,
      pageId: 1,
      pageCode: 'order-list',
      pageDisplayName: '销售订单查询',
      name: 'order_status_summary',
      displayName: '按状态汇总',
      enable: false,
    },
  ],
  pendingVersions: [
    {
      id: 301,
      pageId: 2,
      pageCode: 'portal-home',
      pageDisplayName: '客户门户首页',
      version: 5,
      status: 'Draft',
      createUser: '陈主任',
    },
  ],
  recents: [
    { type: 'page', title: '销售订单查询', description: '页面配置已更新', time: new Date().toISOString(), link: '/DataStudio/StudioPage?focus=1' },
  ],
};

function mountWorkbench() {
  return mount(WorkbenchView, { global: { plugins: [ElementPlus] } });
}

describe('WorkbenchView 数据工坊工作台', () => {
  beforeEach(() => {
    apiMocks.fetchWorkbenchOverview.mockReset();
    routerMocks.push.mockReset();
  });

  it('渲染统计卡、待办、快捷入口、工作流、安全边界与最近更新', async () => {
    apiMocks.fetchWorkbenchOverview.mockResolvedValue(overview);
    const wrapper = mountWorkbench();
    await flushPromises();

    expect(wrapper.findAll('.wb-stat')).toHaveLength(4);
    const text = wrapper.text();
    expect(text).toContain('元数据驱动建页');
    expect(text).toContain('数据连接');
    expect(text).toContain('数据表');
    expect(text).toContain('待办与提醒');
    expect(text).toContain('快捷入口');
    expect(text).toContain('数据工坊工作流');
    expect(text).toContain('安全边界');
    expect(text).toContain('最近更新');
    expect(text).toContain('自动同步 1 · 手工连接 1');
    expect(text).toContain('1 已启用 · 1 已停用');
    expect(text).toContain('字段覆盖 6 / 8');
    expect(text).toContain('1 条 AI 草稿等待人工接受');
    expect(text).toContain('1 条停用的查询草稿等待复核');
    expect(text).toContain('1 个 HTML 草稿版本等待审批');
    expect(text).toContain('1 张数据表已停用');
    expect(text).toContain('只读 SQL 模板、参数与结果字段白名单；查询跟随所属页面授权。');
    expect(text).toContain('AI 只生成草稿');
    expect(text).toContain('行级权限在服务端拼接');
    expect(text).toContain('销售订单查询');
  });

  it('统计卡与待办明细点击后跳转到对应处理位置', async () => {
    apiMocks.fetchWorkbenchOverview.mockResolvedValue(overview);
    const wrapper = mountWorkbench();
    await flushPromises();

    await wrapper.findAll('.wb-stat')[0].trigger('click');
    expect(routerMocks.push).toHaveBeenLastCalledWith('/DataStudio/StudioDatabase');
    await wrapper.findAll('.wb-stat')[3].trigger('click');
    expect(routerMocks.push).toHaveBeenLastCalledWith('/DataStudio/Ai');

    const aiEntry = wrapper.findAll('.wb-entry').find((item) => item.text().includes('订单明细'));
    expect(aiEntry).toBeDefined();
    await aiEntry!.trigger('click');
    expect(routerMocks.push).toHaveBeenLastCalledWith('/DataStudio/Ai?focus=101');

    const quickPage = wrapper.findAll('.wb-quick').find((item) => item.text().includes('新建页面'));
    expect(quickPage).toBeDefined();
    await quickPage!.trigger('click');
    expect(routerMocks.push).toHaveBeenLastCalledWith('/DataStudio/StudioPage?create=1');
  });

  it('空概览显示友好空状态', async () => {
    apiMocks.fetchWorkbenchOverview.mockResolvedValue({});
    const wrapper = mountWorkbench();
    await flushPromises();

    const text = wrapper.text();
    expect(text).toContain('待办已清空');
    expect(text).toContain('暂无最近更新');
    expect(text).toContain('全部处理完毕，暂无待审草稿');
  });

  it('加载失败显示错误与重新加载按钮', async () => {
    apiMocks.fetchWorkbenchOverview.mockRejectedValue(new Error('概览接口异常'));
    const wrapper = mountWorkbench();
    await flushPromises();

    const text = wrapper.text();
    expect(text).toContain('概览接口异常');
    expect(text).toContain('重新加载');
    expect(text).not.toContain('待办已清空');
  });
});
