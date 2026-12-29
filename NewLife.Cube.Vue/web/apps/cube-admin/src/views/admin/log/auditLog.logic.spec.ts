import { describe, expect, it } from 'vitest';
import {
  addDaysIso,
  buildAuditQuery,
  buildCopySummary,
  buildListParams,
  countHiddenAuditFilters,
  emptyAuditLogFilters,
  formatClock,
  formatCount,
  formatDetailTime,
  formatLogTime,
  groupAuditLogRowViews,
  groupAuditLogRows,
  hasActiveAuditFilters,
  initialOf,
  normalizeAuditLogMeta,
  normalizeAuditLogRow,
  normalizeAuditOverview,
  normalizeAuditTrend,
  normalizeDateRange,
  normalizeIsoDate,
  parseAuditQuery,
  parseMetricNumber,
  parseStructuredRemark,
  recentDateRange,
  resolveTraceUrl,
  shortenMiddle,
  summarizeRemark,
  toSparkBars,
  type AuditLogRow,
  type CopySummaryLabels,
} from './auditLog.logic';

function row(overrides: Partial<AuditLogRow> = {}): AuditLogRow {
  return {
    id: '7543318958536347648',
    category: '用户',
    action: '修改',
    success: true,
    remark: 'Id=1,登录次数=5045 -> 5046,最后登录=2026-12-28 21:56:26 -> 2026-12-28 21:56:46',
    traceId: '0a0000031798466156583000138e8014',
    userName: '管理员',
    createIP: '127.0.0.1',
    createAddress: '环回地址',
    createTime: '21:56:46',
    ...overrides,
  };
}

describe('审计日志日期与查询参数', () => {
  it('归一各种日期写法并拒绝非法日期', () => {
    expect(normalizeIsoDate('2026-12-28')).toBe('2026-12-28');
    expect(normalizeIsoDate('2026/1/9 21:56:46')).toBe('2026-01-09');
    expect(normalizeIsoDate(new Date(2026, 11, 28, 12))).toBe('2026-12-28');
    expect(normalizeIsoDate('2026-02-30')).toBe('');
    expect(normalizeIsoDate('not-a-date')).toBe('');
  });

  it('按 UTC 加减日期避免夏令时偏移', () => {
    expect(addDaysIso('2026-12-31', 1)).toBe('2027-01-01');
    expect(addDaysIso('2026-03-01', -1)).toBe('2026-02-28');
    expect(addDaysIso('invalid', 1)).toBe('');
  });

  it('生成闭区间最近 N 天并兼容逆序日期', () => {
    const now = new Date(2026, 11, 28, 22);
    expect(recentDateRange(7, now)).toEqual(['2026-12-22', '2026-12-28']);
    expect(recentDateRange(1, now)).toEqual(['2026-12-28', '2026-12-28']);
    expect(normalizeDateRange(['2026-12-28', '2026-12-25'])).toEqual(['2026-12-25', '2026-12-28']);
    expect(normalizeDateRange(['2026-12-25'])).toBeNull();
    expect(normalizeDateRange(null)).toBeNull();
  });

  it('解析带全部筛选条件的深链并忽略未知参数', () => {
    const state = parseAuditQuery({
      userId: '1',
      category: '访问',
      success: 'false',
      q: ' admin ',
      dtStart: '2026-12-25',
      dtEnd: '2026-12-28',
      action: ['删除', '修改'],
      page: '3',
      size: '50',
      unknown: 'ignored',
    });
    expect(state).toEqual({
      filters: {
        keyword: 'admin',
        category: '访问',
        action: '删除',
        outcome: 'failed',
        dateRange: ['2026-12-25', '2026-12-28'],
        userId: '1',
      },
      page: 3,
      pageSize: 50,
    });
  });

  it('空查询回落到第一页二十条且非法分页参数不生效', () => {
    expect(parseAuditQuery({})).toEqual({
      filters: emptyAuditLogFilters(),
      page: 1,
      pageSize: 20,
    });
    const state = parseAuditQuery({
      success: 'oops',
      dtStart: 'bad',
      dtEnd: '2026-12-28',
      page: '-2',
      size: '33',
      userId: 'u-12x',
    });
    expect(state.page).toBe(1);
    expect(state.pageSize).toBe(20);
    expect(state.filters.outcome).toBe('all');
    expect(state.filters.dateRange).toBeNull();
    expect(state.filters.userId).toBe('12');
  });

  it('查询参数在地址栏与页面状态之间可往返，默认分页不写入地址', () => {
    const state = parseAuditQuery({
      q: 'admin',
      category: '用户',
      action: '修改',
      success: 'true',
      dtStart: '2026-12-25',
      dtEnd: '2026-12-28',
      userId: '1',
    });
    expect(buildAuditQuery(state)).toEqual({
      q: 'admin',
      category: '用户',
      action: '修改',
      success: 'true',
      dtStart: '2026-12-25',
      dtEnd: '2026-12-28',
      userId: '1',
    });
    expect(buildAuditQuery({ ...state, page: 2, pageSize: 50 })).toMatchObject({
      page: '2',
      size: '50',
    });
  });

  it('列表请求使用 1 起始 pageIndex，并把结束日转为次日零点', () => {
    const state = parseAuditQuery({
      q: ' admin ',
      category: '访问',
      action: '拒绝',
      success: 'false',
      dtStart: '2026-12-25',
      dtEnd: '2026-12-28',
      userId: '1',
      page: '2',
      size: '50',
    });
    expect(buildListParams(state)).toEqual({
      pageIndex: 2,
      pageSize: 50,
      Q: 'admin',
      category: '访问',
      action: '拒绝',
      success: 'false',
      userId: '1',
      dtStart: '2026-12-25',
      dtEnd: '2026-12-29',
    });
    expect(buildListParams({ filters: emptyAuditLogFilters(), page: 1, pageSize: 20 })).toEqual({
      pageIndex: 1,
      pageSize: 20,
    });
  });

  it('判断是否仍有筛选条件', () => {
    expect(hasActiveAuditFilters(emptyAuditLogFilters())).toBe(false);
    expect(hasActiveAuditFilters({ ...emptyAuditLogFilters(), keyword: '   ' })).toBe(false);
    expect(hasActiveAuditFilters({ ...emptyAuditLogFilters(), outcome: 'failed' })).toBe(true);
    expect(
      hasActiveAuditFilters({ ...emptyAuditLogFilters(), dateRange: ['2026-12-25', '2026-12-28'] }),
    ).toBe(true);
    expect(hasActiveAuditFilters({ ...emptyAuditLogFilters(), userId: '1' })).toBe(true);
  });

  it('统计折叠区里仍生效的隐藏条件数量', () => {
    expect(countHiddenAuditFilters(emptyAuditLogFilters())).toBe(0);
    expect(
      countHiddenAuditFilters({ ...emptyAuditLogFilters(), keyword: 'x', outcome: 'failed' }),
    ).toBe(0);
    expect(countHiddenAuditFilters({ ...emptyAuditLogFilters(), category: '访问' })).toBe(1);
    expect(
      countHiddenAuditFilters({
        ...emptyAuditLogFilters(),
        category: '访问',
        action: '拒绝',
      }),
    ).toBe(2);
  });
});

describe('审计日志接口数据归一', () => {
  it('兼容大小写字段、数字布尔值与缺失值', () => {
    const normalized = normalizeAuditLogRow({
      Id: 12,
      Category: '用户',
      Action: '登录',
      Success: 'false',
      Remark: '登录失败',
      TraceId: 'abc',
      UserName: '管理员',
      CreateIP: '::1',
      CreateAddress: '环回地址',
      CreateTime: '21:56:46',
    });
    expect(normalized).toEqual({
      id: '12',
      category: '用户',
      action: '登录',
      success: false,
      remark: '登录失败',
      traceId: 'abc',
      userName: '管理员',
      createIP: '::1',
      createAddress: '环回地址',
      createTime: '21:56:46',
    });
    expect(normalizeAuditLogRow(null)).toMatchObject({ id: '', action: '', success: true });
  });

  it('从元数据读取类别、操作计数与追踪链接模板', () => {
    const meta = normalizeAuditLogMeta({
      search: [
        { name: 'Category', dataSource: { 用户: '用户 (1,807)', 访问: '访问 (15)', 其他: '其他' } },
        { name: 'Action', dataSource: { 修改: '修改 (1,024)', 拒绝: '拒绝 (14)' } },
      ],
      list: [{ name: 'TraceId', url: 'http://star.example/trace?id={TraceId}' }],
    });
    expect(meta.loaded).toBe(true);
    expect(meta.categories).toEqual([
      { value: '用户', label: '用户', count: 1807, countText: '1,807' },
      { value: '访问', label: '访问', count: 15, countText: '15' },
      { value: '其他', label: '其他', count: null, countText: '' },
    ]);
    expect(meta.actions[0]).toMatchObject({ value: '修改', count: 1024 });
    expect(meta.traceUrlTemplate).toBe('http://star.example/trace?id={TraceId}');
    expect(normalizeAuditLogMeta(null)).toEqual({
      categories: [],
      actions: [],
      traceUrlTemplate: '',
      loaded: true,
    });
  });

  it('归一概览与趋势接口数据', () => {
    expect(
      normalizeAuditOverview({
        total: { value: '1,744' },
        users: { value: '568' },
        fail: { value: '880' },
        rate: { value: '49.5%' },
      }),
    ).toEqual({
      total: 1744,
      users: 568,
      failed: 880,
      rate: 49.5,
    });
    expect(normalizeAuditOverview({ total: { value: '—' }, rate: null })).toEqual({
      total: null,
      users: null,
      failed: null,
      rate: null,
    });
    const trend = normalizeAuditTrend({
      xAxis: { data: ['12-27', '12-28'] },
      series: [{ data: [10, '20'] }, { data: [1, 0] }],
    });
    expect(trend).toEqual({ labels: ['12-27', '12-28'], total: [10, 20], failed: [1, 0] });
    expect(normalizeAuditTrend({ series: [] })).toEqual({ labels: [], total: [], failed: [] });
  });

  it('格式化数量和指标，处理千分位与空值', () => {
    expect(formatCount(1744)).toBe('1,744');
    expect(formatCount(null)).toBe('—');
    expect(formatCount(Number.NaN)).toBe('—');
    expect(parseMetricNumber('1,744')).toBe(1744);
    expect(parseMetricNumber('49.5%')).toBe(49.5);
    expect(parseMetricNumber('—')).toBeNull();
  });

  it('把趋势值归一成 8% 到 100% 的柱高', () => {
    expect(toSparkBars([])).toEqual([]);
    expect(toSparkBars([0, 0])).toEqual([
      { value: 0, height: 8 },
      { value: 0, height: 8 },
    ]);
    expect(toSparkBars([5, 10, 0, -3])).toEqual([
      { value: 5, height: 50 },
      { value: 10, height: 100 },
      { value: 0, height: 8 },
      { value: 0, height: 8 },
    ]);
  });

  it('填充追踪链接并安全编码、截短长编号', () => {
    expect(resolveTraceUrl('http://star.example/trace?id={TraceId}', 'a/b')).toBe(
      'http://star.example/trace?id=a%2Fb',
    );
    expect(resolveTraceUrl('http://star.example/trace?id={traceid}', 'abc')).toBe(
      'http://star.example/trace?id=abc',
    );
    expect(resolveTraceUrl('', 'abc')).toBe('');
    expect(resolveTraceUrl('http://star.example/{TraceId}', '')).toBe('');
    expect(shortenMiddle('0123456789abcdef', 9)).toBe('0123…cdef');
    expect(shortenMiddle('short', 9)).toBe('short');
  });
});

describe('审计备注结构化与摘要', () => {
  it('解析字段变更并保留变更前后值', () => {
    expect(
      parseStructuredRemark(
        'Id=1,登录次数=5045 -> 5046,最后登录=2026-12-28 21:56:26 -> 2026-12-28 21:56:46',
      ),
    ).toEqual([
      { label: 'Id', value: '1', changed: false },
      { label: '登录次数', before: '5045', after: '5046', changed: true },
      {
        label: '最后登录',
        before: '2026-12-28 21:56:26',
        after: '2026-12-28 21:56:46',
        changed: true,
      },
    ]);
  });

  it('支持中文冒号、全角逗号与多种箭头', () => {
    expect(parseStructuredRemark('用户：admin')).toEqual([
      { label: '用户', value: 'admin', changed: false },
    ]);
    expect(parseStructuredRemark('在线=False => True，部门=0 → 1')).toEqual([
      { label: '在线', before: 'False', after: 'True', changed: true },
      { label: '部门', before: '0', after: '1', changed: true },
    ]);
    expect(parseStructuredRemark('甲=空 --> 有')).toEqual([
      { label: '甲', before: '空', after: '有', changed: true },
    ]);
  });

  it('无法可靠拆分时返回 null，不篡改原始证据', () => {
    expect(parseStructuredRemark('')).toBeNull();
    expect(parseStructuredRemark('   ')).toBeNull();
    expect(parseStructuredRemark('用户管理员访问资源[Cube/Index]需要查看权限。')).toBeNull();
    expect(parseStructuredRemark('第一行=1\n第二行=2')).toBeNull();
    expect(parseStructuredRemark('http://example.com/a?x=1')).toBeNull();
    expect(parseStructuredRemark('A=1 -> 2 -> 3')).toBeNull();
  });

  it('摘要优先展示变更项，丢弃技术性 Id 后再截断', () => {
    expect(summarizeRemark(row().remark)).toBe(
      '登录次数 5045 → 5046 · 最后登录 2026-12-28 21:56:26 → 2026-12-28 21:56:46',
    );
    expect(summarizeRemark('用户：admin')).toBe('用户：admin');
    expect(summarizeRemark('  第一行\n  第二行  ')).toBe('第一行 第二行');
    expect(summarizeRemark('  ')).toBe('');
    expect(summarizeRemark(row({ remark: 'Id=1,部门=0 -> 1' }).remark)).toBe('部门 0 → 1');
  });

  it('处理头像首字与不存在的姓名', () => {
    expect(initialOf('管理员')).toBe('管');
    expect(initialOf('admin')).toBe('A');
    expect(initialOf('')).toBe('?');
    expect(initialOf(null)).toBe('?');
  });
});

describe('审计时间与分组', () => {
  it('识别仅时刻并补零展示', () => {
    expect(formatLogTime('9:05')).toBe('09:05');
    expect(formatLogTime('21:56:46')).toBe('21:56:46');
    expect(formatLogTime('2026-12-26 23:55:17')).toBe('23:55:17');
    expect(formatLogTime('2026-12-28T08:07:09')).toBe('08:07:09');
    expect(formatLogTime('')).toBe('—');
  });

  it('详情时间对今天补“今天”，历史记录保留日期', () => {
    expect(formatDetailTime('21:56:46', '今天')).toBe('今天 21:56:46');
    expect(formatDetailTime('2026-12-26 23:55:17', '今天')).toBe('2026-12-26 23:55:17');
    expect(formatDetailTime('', '今天')).toBe('—');
  });

  it('按自然日分组并标记今天、昨天与跨年', () => {
    const now = new Date(2026, 11, 28, 22, 30);
    const groups = groupAuditLogRows(
      [
        row({ id: 'a', createTime: '21:56:46' }),
        row({ id: 'b', createTime: '20:00:00' }),
        row({ id: 'c', createTime: '2026-12-27 23:55:17' }),
        row({ id: 'd', createTime: '2025-12-31 08:00:00' }),
      ],
      now,
    );
    expect(groups.map((group) => group.key)).toEqual(['2026-12-28', '2026-12-27', '2025-12-31']);
    expect(groups[0]).toMatchObject({
      shortDate: '12-28',
      fullDate: '2026-12-28',
      isToday: true,
      isYesterday: false,
      isCurrentYear: true,
    });
    expect(groups[0].rows.map((item) => item.id)).toEqual(['a', 'b']);
    expect(groups[1]).toMatchObject({ isToday: false, isYesterday: true, isCurrentYear: true });
    expect(groups[2]).toMatchObject({ isToday: false, isYesterday: false, isCurrentYear: false });
  });

  it('给列表行预生成摘要、首字与时刻', () => {
    const groups = groupAuditLogRowViews([row()], new Date(2026, 11, 28, 22));
    expect(groups).toHaveLength(1);
    expect(groups[0].rows[0]).toMatchObject({ id: row().id, initial: '管', timeText: '21:56:46' });
    expect(groups[0].rows[0].summary).toContain('登录次数 5045 → 5046');
  });
});

describe('事件摘要复制与更新时间', () => {
  const labels: CopySummaryLabels = {
    title: '事件摘要',
    eventId: '事件编号',
    time: '发生时间',
    actor: '操作人',
    category: '类别',
    action: '操作',
    result: '结果',
    success: '成功',
    failed: '失败',
    source: '来源',
    detail: '操作内容',
    unknownUser: '未知用户',
    unknownCategory: '未分类',
    unknownAction: '未命名操作',
    unknownSource: '未知来源',
    emptyRemark: '无详情',
    today: '今天',
    trace: '调用链',
  };

  it('生成包含完整上下文的纯文本摘要', () => {
    const summary = buildCopySummary(row(), labels);
    expect(summary).toContain('事件摘要: 修改');
    expect(summary).toContain('事件编号: 7543318958536347648');
    expect(summary).toContain('发生时间: 今天 21:56:46');
    expect(summary).toContain('操作人: 管理员');
    expect(summary).toContain('结果: 成功');
    expect(summary).toContain('来源: 环回地址 · 127.0.0.1');
    expect(summary).toContain('调用链: 0a0000031798466156583000138e8014');
    expect(summary).toContain('操作内容: Id=1,登录次数=5045 -> 5046');
  });

  it('失败、未知用户与缺失详情都能生成稳定摘要', () => {
    const failed = buildCopySummary(
      row({
        success: false,
        userName: '',
        category: '',
        action: '',
        remark: '',
        traceId: '',
        createIP: '',
        createAddress: '',
        createTime: '2026-12-26 23:55:17',
      }),
      labels,
    );
    expect(failed).toContain('结果: 失败');
    expect(failed).toContain('操作人: 未知用户');
    expect(failed).toContain('类别: 未分类');
    expect(failed).toContain('操作: 未命名操作');
    expect(failed).toContain('来源: 未知来源');
    expect(failed).toContain('发生时间: 2026-12-26 23:55:17');
    expect(failed).toContain('操作内容: 无详情');
    expect(failed).not.toContain('调用链');
  });

  it('格式化概览更新时刻并兼容无效日期', () => {
    expect(formatClock(new Date(2026, 11, 28, 9, 5))).toBe('09:05');
    expect(formatClock(null)).toBe('');
    expect(formatClock(new Date('bad'))).toBe('');
  });
});
