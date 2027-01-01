import { describe, expect, it } from 'vitest';
import {
  WORKBENCH_FLOW_NOTE,
  WORKBENCH_FLOW_STEPS,
  WORKBENCH_QUICK_ENTRIES,
  WORKBENCH_SAFETY_ITEMS,
  buildWorkbenchRecents,
  buildWorkbenchStats,
  buildWorkbenchTodos,
} from './workbench.logic';
import type { DataStudioWorkbenchOverview } from '../api';

const now = new Date(2027, 0, 1, 12, 0, 0);
const at = (hour: number, minute: number): string => new Date(2027, 0, 1, hour, minute, 0).toISOString();

const overview: DataStudioWorkbenchOverview = {
  databaseCount: 4,
  manualDatabaseCount: 1,
  tableCount: 3,
  enabledTableCount: 1,
  pageCount: 4,
  queryPageCount: 1,
  dashboardPageCount: 1,
  customPageCount: 2,
  pendingSuggestionCount: 6,
  pendingMetadataCount: 2,
  pendingSqlCount: 2,
  pendingHtmlCount: 1,
  pendingDdlCount: 1,
  databases: [
    { id: 1, name: 'prod', enable: true, isManual: false },
    { id: 2, name: 'crm', enable: true, isManual: false },
    { id: 3, name: 'bi', enable: true, isManual: false },
    { id: 4, name: 'legacy', enable: false, isManual: true },
  ],
  tables: [
    { id: 1, displayName: '订单明细', databaseName: '生产订单库', enable: true, columnCount: 8, enabledColumnCount: 6 },
    { id: 2, displayName: '回访记录', enable: false, columnCount: 4, enabledColumnCount: 4, updateTime: at(11, 0) },
    {
      id: 3,
      displayName: '旧版报表数据',
      databaseName: '生产订单库',
      enable: false,
      columnCount: 2,
      enabledColumnCount: 1,
    },
  ],
  pages: [
    { id: 1, code: 'order-list', displayName: '销售订单查询', kind: 'query', enable: true },
    { id: 2, code: 'visit-board', displayName: '客户回访看板', kind: 'dashboard', enable: true },
    { id: 3, code: 'portal-home', displayName: '客户门户首页', kind: 'custom', enable: false },
    { id: 4, code: 'legacy-report', displayName: '旧版客户报表', kind: 'custom', enable: false },
  ],
  pendingSuggestions: [
    { id: 101, kind: 'metadata', targetName: '订单明细', createTime: at(11, 10), prompt: '补齐字段展示与搜索配置' },
    { id: 102, kind: 'sql', targetName: '订单明细', createTime: at(11, 20), prompt: '按状态与下单时间查询订单明细' },
    { id: 103, kind: 'html', targetName: '客户门户首页', createTime: at(10, 30), prompt: '首页布局改版' },
    { id: 104, kind: 'ddl', targetName: '待办事项', createTime: at(10, 20), prompt: '新增待办事项表' },
    { id: 105, kind: 'metadata', targetName: '回访记录', createTime: at(10, 10), prompt: '为回访记录补齐显示名' },
    { id: 106, kind: 'sql', targetName: '回访统计', createTime: at(10, 0), prompt: '统计各负责人回访数量' },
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
      updateTime: at(10, 12),
    },
  ],
  pendingVersions: [
    {
      id: 301,
      pageId: 3,
      pageCode: 'portal-home',
      pageDisplayName: '客户门户首页',
      version: 5,
      status: 'Draft',
      createUser: '陈主任',
      createTime: at(9, 30),
      remark: '更新首页布局',
    },
  ],
};

describe('workbench.logic', () => {
  it('四张统计卡展示总数、分布与进度，并指向处理入口', () => {
    const stats = buildWorkbenchStats(overview);
    expect(stats.map((item) => item.key)).toEqual(['databases', 'tables', 'pages', 'ai']);
    expect(stats[0]).toMatchObject({
      label: '数据连接',
      value: 4,
      unit: '个',
      detail: '自动同步 3 · 手工连接 1',
      progress: 75,
      tone: 'primary',
      icon: 'database',
      link: '/DataStudio/StudioDatabase',
    });
    expect(stats[1]).toMatchObject({
      label: '数据表',
      value: 3,
      unit: '张',
      detail: '1 已启用 · 2 已停用',
      note: '字段覆盖 11 / 14',
      progress: 79,
      link: '/DataStudio/StudioTable',
    });
    expect(stats[2]).toMatchObject({
      label: '页面',
      value: 4,
      unit: '个',
      detail: '1 查询页 · 1 看板 · 2 自定义 HTML',
      progress: 50,
      link: '/DataStudio/StudioPage',
    });
    expect(stats[3]).toMatchObject({
      label: '待审 AI 建议',
      value: 6,
      unit: '条',
      detail: '元数据 2 · SQL 2 · HTML 1 · DDL 1；接受前不会改动数据',
      progress: null,
      link: '/DataStudio/Ai',
    });
  });

  it('空概览显示零值与友好提示，缺失统计时按明细回退', () => {
    const empty = buildWorkbenchStats({});
    expect(empty.map((item) => item.value)).toEqual([0, 0, 0, 0]);
    expect(empty[0].detail).toBe('自动同步 0 · 手工连接 0');
    expect(empty[0].progress).toBeNull();
    expect(empty[1].note).toBe('');
    expect(empty[1].progress).toBeNull();
    expect(empty[2].detail).toBe('0 查询页 · 0 看板 · 0 自定义 HTML');
    expect(empty[3].detail).toBe('全部处理完毕，暂无待审草稿');

    const fallback = buildWorkbenchStats({
      databases: [
        { id: 1, enable: true },
        { id: 2, enable: false },
      ],
      tables: [{ id: 1, enable: false }],
      pages: [{ id: 1, kind: 'dashboard', enable: true }],
      pendingSuggestions: [{ id: 1, kind: 'sql' }],
    });
    expect(fallback[0]).toMatchObject({ value: 2, detail: '自动同步 2 · 手工连接 0', progress: 50 });
    expect(fallback[1]).toMatchObject({ value: 1, detail: '0 已启用 · 1 已停用', note: '尚未配置字段', progress: 0 });
    expect(fallback[2]).toMatchObject({ value: 1, detail: '0 查询页 · 1 看板 · 0 自定义 HTML', progress: 100 });
    expect(fallback[3]).toMatchObject({ value: 1, detail: 'SQL 1；接受前不会改动数据' });
  });

  it('待办按优先级分组，附明细跳转与未展示数量', () => {
    const todos = buildWorkbenchTodos(overview, now);
    expect(todos.map((item) => item.key)).toEqual(['suggestions', 'tables', 'queries', 'versions']);

    const suggestions = todos[0];
    expect(suggestions).toMatchObject({
      title: '6 条 AI 草稿等待人工接受',
      count: 6,
      actionLabel: '去处理',
      link: '/DataStudio/Ai?focus=101',
      moreCount: 1,
    });
    expect(suggestions.description).toBe('元数据 2 · SQL 2 · HTML 1 · DDL 1；AI 只生成草稿，接受前不会改动任何数据。');
    expect(suggestions.entries).toHaveLength(5);
    expect(suggestions.entries[0]).toMatchObject({
      title: '订单明细',
      subtitle: '补齐字段展示与搜索配置',
      tag: '元数据',
      time: '50 分钟前',
      link: '/DataStudio/Ai?focus=101',
    });
    expect(suggestions.entries[1]).toMatchObject({ tag: 'SQL 草稿', time: '40 分钟前', link: '/DataStudio/Ai?focus=102' });

    const tables = todos[1];
    expect(tables).toMatchObject({
      title: '2 张数据表已停用',
      count: 2,
      actionLabel: '查看数据表',
      link: '/DataStudio/StudioTable?focus=2',
      moreCount: 0,
    });
    expect(tables.description).toBe('回访记录、旧版报表数据。停用后前台查询与页面不能再引用这些表。');
    expect(tables.entries[0]).toMatchObject({
      title: '回访记录',
      subtitle: '字段 4/4',
      tag: '已停用',
      link: '/DataStudio/StudioTable?focus=2',
    });
    expect(tables.entries[1].subtitle).toBe('生产订单库 · 字段 1/2');

    const queries = todos[2];
    expect(queries).toMatchObject({
      title: '1 条停用的查询草稿等待复核',
      count: 1,
      actionLabel: '去复核',
      link: '/DataStudio/StudioPage?focus=1',
    });
    expect(queries.description).toBe('销售订单查询 / 按状态汇总；确认只读 SQL 后再启用。');
    expect(queries.entries[0]).toMatchObject({
      title: '销售订单查询 / 按状态汇总',
      subtitle: '查询编码 order_status_summary · 停用草稿，复核只读 SQL 后再启用',
      tag: '停用',
      time: '今天 10:12',
      link: '/DataStudio/StudioPage?focus=1',
    });

    const versions = todos[3];
    expect(versions).toMatchObject({
      title: '1 个 HTML 草稿版本等待审批',
      count: 1,
      actionLabel: '去审批',
      link: '/DataStudio/Ai?tab=versions',
    });
    expect(versions.description).toBe('客户门户首页 v5；发布前必须人工审批。');
    expect(versions.entries[0]).toMatchObject({
      title: '客户门户首页 v5',
      subtitle: '陈主任 提交 · 更新首页布局',
      tag: '待审批',
      time: '今天 09:30',
      link: '/DataStudio/Ai?focus=301',
    });
  });

  it('没有待办时返回空数组；只有统计数量时仍提示停用数据表', () => {
    expect(buildWorkbenchTodos({}, now)).toEqual([]);
    const todos = buildWorkbenchTodos({ tableCount: 2, enabledTableCount: 1 }, now);
    expect(todos).toHaveLength(1);
    expect(todos[0]).toMatchObject({
      key: 'tables',
      title: '1 张数据表已停用',
      count: 1,
      description: '停用后前台查询与页面不能再引用这些表。',
      link: '/DataStudio/StudioTable',
      entries: [],
      moreCount: 1,
    });
  });

  it('最近更新使用相对时间并按类型补全图标与兜底跳转', () => {
    const items = buildWorkbenchRecents(
      {
        recents: [
          {
            type: 'database',
            title: '生产订单库',
            description: '自动同步连接已更新',
            time: at(11, 30),
            link: '/DataStudio/StudioDatabase',
          },
          { type: 'suggestion', title: '订单明细', time: at(9, 0) },
          { type: 'version', title: '客户门户首页 v5', time: at(8, 0) },
          { type: 'mystery', link: '' },
        ],
      },
      now,
    );
    expect(items).toHaveLength(4);
    expect(items[0]).toMatchObject({
      typeLabel: '数据连接',
      title: '生产订单库',
      description: '自动同步连接已更新',
      time: '30 分钟前',
      link: '/DataStudio/StudioDatabase',
      tone: 'primary',
      icon: 'database',
    });
    expect(items[1]).toMatchObject({
      typeLabel: 'AI 建议',
      time: '今天 09:00',
      link: '/DataStudio/Ai',
      tone: 'warning',
      icon: 'suggestion',
    });
    expect(items[2]).toMatchObject({
      typeLabel: 'HTML 版本',
      time: '今天 08:00',
      link: '/DataStudio/Ai?tab=versions',
      icon: 'version',
    });
    expect(items[3]).toMatchObject({
      typeLabel: '更新',
      title: '更新',
      time: '—',
      link: '/DataStudio/Workbench',
      tone: 'info',
      icon: 'history',
    });
    expect(buildWorkbenchRecents({}, now)).toEqual([]);
  });

  it('静态工作流、安全边界与快捷入口保持设计稿约定', () => {
    expect(WORKBENCH_QUICK_ENTRIES.map((item) => item.link)).toEqual([
      '/DataStudio/StudioTable?create=1',
      '/DataStudio/StudioDatabase?create=1',
      '/DataStudio/StudioPage?create=1',
      '/DataStudio/Ai?tab=generate',
    ]);
    expect(WORKBENCH_FLOW_STEPS.map((item) => item.title)).toEqual(['数据连接', '数据表', '字段配置', '查询', '页面']);
    expect(WORKBENCH_FLOW_STEPS[2].tag).toBe('收进数据表');
    expect(WORKBENCH_FLOW_STEPS[3].tag).toBe('跟随页面');
    expect(WORKBENCH_FLOW_NOTE).toContain('字段从属于数据表，查询从属于页面');
    expect(WORKBENCH_SAFETY_ITEMS.map((item) => item.title)).toEqual([
      'AI 只生成草稿',
      'SQL 只读',
      'HTML 先审后发',
      '行级权限在服务端拼接',
    ]);
  });
});
