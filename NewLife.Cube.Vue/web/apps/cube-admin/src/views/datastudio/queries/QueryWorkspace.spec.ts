import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import QueryWorkspace from '../components/QueryWorkspace.vue';
import type { DataStudioHtmlVersion, DataStudioPage, StudioQuery } from '../api';

const apiMocks = vi.hoisted(() => ({
  fetchEntityList: vi.fn(),
  fetchHtmlVersions: vi.fn(),
  createEntity: vi.fn(),
  updateEntity: vi.fn(),
  deleteEntity: vi.fn(),
}));

vi.mock('../api', () => ({
  dataStudioApi: {
    pages: '/api/DataStudio/StudioPage',
    queries: '/api/DataStudio/StudioQuery',
    databases: '/api/DataStudio/StudioDatabase',
    tables: '/api/DataStudio/StudioTable',
  },
  errorMessage: (error: unknown) => (error instanceof Error ? error.message : '操作失败'),
  ...apiMocks,
}));

const routerMocks = vi.hoisted(() => ({
  push: vi.fn(),
  route: { query: {} as Record<string, unknown> },
}));

vi.mock('vue-router', () => ({
  useRoute: () => routerMocks.route,
  useRouter: () => ({ push: routerMocks.push }),
}));

const pages: DataStudioPage[] = [
  {
    id: 1,
    code: 'order-list',
    name: '销售订单查询',
    displayName: '销售订单查询',
    kind: 'query',
    enable: true,
    sort: 1,
    updateTime: new Date(2027, 0, 1, 11, 30, 0).toISOString(),
    description: '面向销售与财务的订单明细查询',
  },
  {
    id: 3,
    code: 'portal-home',
    name: '客户门户首页',
    displayName: '客户门户首页',
    kind: 'custom',
    enable: true,
    publishedVersion: 4,
    sort: 2,
    updateTime: new Date(2027, 0, 1, 9, 0, 0).toISOString(),
  },
];

const queries: StudioQuery[] = [
  {
    id: 11,
    pageId: 1,
    databaseId: 1,
    name: 'order_detail',
    displayName: '订单明细列表',
    sql: 'SELECT o.OrderNo FROM dbo.Orders o WHERE o.Status = @Status',
    parameters: '[{"name":"Status","label":"订单状态","type":"String","required":false,"description":"不选则查询全部状态"}]',
    fields: '[{"name":"OrderNo","label":"订单号","type":"String"}]',
    timeout: 15,
    maxRows: 500,
    cacheSeconds: 60,
    enable: true,
    sort: 1,
  },
  {
    id: 12,
    pageId: 1,
    databaseId: 1,
    name: 'order_status_summary',
    displayName: '按状态汇总',
    sql: 'SELECT 1',
    enable: false,
    sort: 2,
  },
];

const versions: DataStudioHtmlVersion[] = [
  { id: 2, version: 5, status: 'Draft', content: '', actionAllowList: [], published: false },
  { id: 1, version: 4, status: 'Approved', content: '', actionAllowList: [], published: true },
];

function mountWorkspace() {
  return mount(QueryWorkspace, { global: { plugins: [ElementPlus] } });
}

describe('QueryWorkspace 查询与看板', () => {
  beforeEach(() => {
    apiMocks.fetchEntityList.mockReset();
    apiMocks.fetchHtmlVersions.mockReset();
    apiMocks.createEntity.mockReset();
    apiMocks.updateEntity.mockReset();
    apiMocks.deleteEntity.mockReset();
    routerMocks.push.mockReset();
    apiMocks.fetchEntityList.mockImplementation(async (endpoint: string) => {
      if (endpoint === '/api/DataStudio/StudioPage') return { data: pages, total: pages.length };
      if (endpoint === '/api/DataStudio/StudioQuery') return { data: queries, total: queries.length };
      return { data: [], total: 0 };
    });
    apiMocks.fetchHtmlVersions.mockResolvedValue([]);
  });

  it('加载页面与查询，只读展示 SQL、参数、字段白名单与限制说明', async () => {
    const wrapper = mountWorkspace();
    await flushPromises();

    expect(apiMocks.fetchEntityList).toHaveBeenCalledWith('/api/DataStudio/StudioPage');
    expect(apiMocks.fetchEntityList).toHaveBeenCalledWith('/api/DataStudio/StudioQuery');
    expect(wrapper.find('.query-page-title').text()).toBe('销售订单查询');
    expect(wrapper.findAll('.query-page-item')).toHaveLength(2);
    expect(wrapper.text()).toContain('面向销售与财务的订单明细查询');

    const tabs = wrapper.findAll('.query-tab');
    expect(tabs).toHaveLength(2);
    expect(tabs[0].text()).toContain('订单明细列表');
    expect(tabs[0].text()).toContain('order_detail');
    expect(tabs[0].text()).toContain('只读 SELECT');
    expect(tabs[0].text()).toContain('已启用');
    expect(tabs[1].text()).toContain('按状态汇总');
    expect(tabs[1].text()).toContain('只读 SELECT');
    expect(tabs[1].text()).toContain('停用');

    expect(wrapper.find('pre.ds-code-block').text()).toContain('SELECT o.OrderNo FROM dbo.Orders o');
    const text = wrapper.text();
    expect(text).toContain('@Status');
    expect(text).toContain('订单状态');
    expect(text).toContain('不选则查询全部状态');
    expect(text).toContain('订单号');
    expect(text).toContain('OrderNo');
    expect(text).toContain('超时 15 秒');
    expect(text).toContain('最多 500 行');
    expect(text).toContain('缓存 60 秒');
    expect(text).toContain('权限跟随页面菜单');
    expect(text).toContain('只读 SQL 保护与查询权限');
    expect(text).toContain('新查询默认停用，不会自动启用');
  });

  it('类型筛选切换到自定义页面后展示发布版本与待审批草稿数', async () => {
    apiMocks.fetchHtmlVersions.mockResolvedValue(versions);
    const wrapper = mountWorkspace();
    await flushPromises();

    const filters = wrapper.findAll('.query-seg-item');
    expect(filters).toHaveLength(4);
    expect(filters.map((item) => item.text())).toEqual([
      '全部 2',
      '标准查询页 1',
      '数据看板 0',
      '自定义 HTML 1',
    ]);
    await filters[3].trigger('click');
    await flushPromises();

    expect(wrapper.find('.query-page-title').text()).toBe('客户门户首页');
    expect(apiMocks.fetchHtmlVersions).toHaveBeenCalledWith('portal-home');
    const text = wrapper.text();
    expect(text).toContain('已发布版本 v4');
    expect(text).toContain('待审批草稿 1 个');
    expect(text).toContain('这个页面还没有查询');
  });

  it('参数或字段 JSON 非法时显示原文与提醒，不崩溃', async () => {
    const originalParameters = queries[0].parameters;
    const originalFields = queries[0].fields;
    queries[0].parameters = '{bad json';
    queries[0].fields = '{"name":"OrderNo"}';
    try {
      const wrapper = mountWorkspace();
      await flushPromises();
      const text = wrapper.text();
      expect(text).toContain('参数定义不是合法的 JSON');
      expect(text).toContain('{bad json');
      expect(text).toContain('结果字段定义必须是 JSON 数组');
      expect(text).toContain('{"name":"OrderNo"}');
      expect(wrapper.find('pre.ds-code-block').text()).toContain('SELECT o.OrderNo FROM dbo.Orders o');
    } finally {
      queries[0].parameters = originalParameters;
      queries[0].fields = originalFields;
    }
  });

  it('首次加载失败显示错误与重试入口，不伪装为空数据', async () => {
    apiMocks.fetchEntityList.mockRejectedValue(new Error('网络异常'));
    const wrapper = mountWorkspace();
    await flushPromises();

    expect(wrapper.text()).toContain('网络异常');
    expect(wrapper.text()).toContain('重新加载');
    expect(wrapper.text()).not.toContain('还没有页面');
  });
});
