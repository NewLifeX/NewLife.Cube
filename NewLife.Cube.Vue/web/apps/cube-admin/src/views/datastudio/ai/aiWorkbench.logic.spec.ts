import { describe, expect, it } from 'vitest';
import type { DataStudioQuota } from '../api';
import {
  acceptActionLabel,
  acceptSuccessMessage,
  currentPublishedVersion,
  draftQueryOptions,
  generationQuotaHint,
  isDialogDismissed,
  joinDdlStatements,
  metadataColumnFlags,
  normalizeAiTab,
  normalizeSuggestionKind,
  parseDdlSuggestionView,
  parseFocusId,
  parseHtmlSuggestionView,
  parseSqlSuggestionView,
  quotaView,
  quotaExhausted,
  readAiQuery,
  sameId,
  sortVersionRows,
  suggestionFooter,
  suggestionKindTone,
  versionActor,
  versionDisplayLabel,
  versionRowActions,
} from './aiWorkbench.logic';
import type { DataStudioHtmlVersion, DataStudioPageDefinition } from '../api';

const quota: DataStudioQuota = {
  perMinute: 10,
  perDay: 200,
  minuteUsed: 2,
  dayUsed: 13,
  minuteRemaining: 8,
  dayRemaining: 187,
};

function version(partial: Partial<DataStudioHtmlVersion>): DataStudioHtmlVersion {
  return {
    id: 1,
    version: 1,
    status: 'Draft',
    content: '',
    actionAllowList: [],
    published: false,
    ...partial,
  };
}

describe('aiWorkbench.logic URL 查询', () => {
  it('归一页签取值，未知或数组回退到 AI 建议', () => {
    expect(normalizeAiTab('generate')).toBe('generate');
    expect(normalizeAiTab(' Versions ')).toBe('versions');
    expect(normalizeAiTab(['suggestions', 'generate'])).toBe('suggestions');
    expect(normalizeAiTab('AI')).toBe('suggestions');
    expect(normalizeAiTab(undefined)).toBe('suggestions');
  });

  it('focus 只接受正整数，数字与字符串都兼容', () => {
    expect(parseFocusId('12')).toBe(12);
    expect(parseFocusId(' 7 ')).toBe(7);
    expect(parseFocusId(3)).toBe(3);
    expect(parseFocusId(['5'])).toBe(5);
    expect(parseFocusId('0')).toBeNull();
    expect(parseFocusId('-1')).toBeNull();
    expect(parseFocusId('1.5')).toBeNull();
    expect(parseFocusId('abc')).toBeNull();
    expect(parseFocusId(undefined)).toBeNull();
  });

  it('读取工作台 URL 查询', () => {
    expect(readAiQuery({ tab: 'generate', focus: '9' })).toEqual({ tab: 'generate', focusId: 9 });
    expect(readAiQuery({})).toEqual({ tab: 'suggestions', focusId: null });
    expect(readAiQuery({ tab: 'versions' })).toEqual({ tab: 'versions', focusId: null });
  });
});

describe('aiWorkbench.logic 配额', () => {
  it('计算今日与每分钟剩余百分比', () => {
    const view = quotaView(quota);
    expect(view.known).toBe(true);
    expect(view.day).toMatchObject({ valueText: '187 / 200', percent: 94, low: false, unlimited: false });
    expect(view.minute).toMatchObject({ valueText: '8 / 10', percent: 80, low: false, unlimited: false });
    expect(view.exhausted).toBe(false);
  });

  it('配额为 0、负数剩余或缺失时按不限/未知处理', () => {
    const unlimited = quotaView({ ...quota, perDay: 0, dayRemaining: -1, perMinute: 0, minuteRemaining: -1 });
    expect(unlimited.day).toMatchObject({ valueText: '不限', percent: 100, unlimited: true });
    expect(unlimited.minute).toMatchObject({ valueText: '不限', percent: 100, unlimited: true });
    expect(unlimited.exhausted).toBe(false);

    const missing = quotaView(null);
    expect(missing.known).toBe(false);
    expect(missing.day.valueText).toBe('—');
    expect(missing.minute.percent).toBe(0);
    expect(missing.exhausted).toBe(false);
  });

  it('低额度与用尽状态', () => {
    const low = quotaView({ ...quota, dayRemaining: 20, minuteRemaining: 2 });
    expect(low.day.low).toBe(true);
    expect(low.minute.low).toBe(true);
    expect(low.exhausted).toBe(false);
    expect(quotaView({ ...quota, dayRemaining: 0 }).exhausted).toBe(true);
    expect(quotaView({ ...quota, minuteRemaining: 0 }).exhausted).toBe(true);
  });

  it('生成按钮底部配额提示', () => {
    expect(generationQuotaHint(quota, false, '需要先准备自定义页面')).toBe('需要先准备自定义页面');
    expect(generationQuotaHint(quota, true, '')).toBe('本次生成消耗 1 次 · 今日剩余 187 / 200');
    expect(generationQuotaHint(null, true, '')).toBe('本次生成消耗 1 次 · 配额未知');
    expect(generationQuotaHint({ ...quota, dayRemaining: 0 }, true, '')).toBe('配额已用尽，请稍后再试');
    expect(generationQuotaHint({ ...quota, perDay: 0, dayRemaining: -1 }, true, '')).toBe('本次生成消耗 1 次 · 今日不限');
    expect(quotaExhausted(quota)).toBe(false);
    expect(quotaExhausted({ ...quota, minuteRemaining: 0 })).toBe(true);
    expect(quotaExhausted(null)).toBe(false);
  });
});

describe('aiWorkbench.logic 建议展示', () => {
  it('建议类型归一、色调与编号比较', () => {
    expect(normalizeSuggestionKind('SQL')).toBe('sql');
    expect(normalizeSuggestionKind('unknown')).toBe('');
    expect(suggestionKindTone('metadata')).toBe('info');
    expect(suggestionKindTone('sql')).toBe('primary');
    expect(suggestionKindTone('html')).toBe('success');
    expect(suggestionKindTone('ddl')).toBe('warning');
    expect(sameId(1, '1')).toBe(true);
    expect(sameId(null, '1')).toBe(false);
  });

  it('元数据字段展示位与额外配置', () => {
    const flags = metadataColumnFlags({
      name: 'Total',
      showInList: true,
      showInSearch: false,
      showInAddForm: true,
      showInEditForm: false,
      showInDetailForm: true,
      itemType: 'input',
      width: '120px',
      dataSource: 'key=value',
    });
    expect(flags).toEqual([
      { label: '列表', on: true },
      { label: '搜索', on: false },
      { label: '新增', on: true },
      { label: '编辑', on: false },
      { label: '详情', on: true },
      { label: '控件 input', on: true },
      { label: '宽 120px', on: true },
      { label: '数据源', on: true },
    ]);
  });

  it('SQL 参数与结果字段归一，非法 JSON 降级为空结构', () => {
    const view = parseSqlSuggestionView(
      JSON.stringify({
        sql: 'SELECT 1',
        notes: '只读查询',
        parameters: [
          { name: 'TenantId', label: '租户编号', type: 'number', required: true, default: 0, description: '服务端注入' },
          { name: 'Status', required: 'true' },
          { name: 'Flag', required: 1 },
          { label: '缺少名称' },
          'PlainParam',
        ],
        fields: [{ name: 'Status', label: '订单状态', type: 'enum' }, 'OrderNo', { name: 'Count', typeName: 'Int32' }, { label: '缺少名称' }],
      }),
    );
    expect(view.sql).toBe('SELECT 1');
    expect(view.notes).toBe('只读查询');
    expect(view.parameters).toHaveLength(4);
    expect(view.parameters[0]).toEqual({
      name: 'TenantId',
      label: '租户编号',
      type: 'number',
      required: true,
      defaultText: '0',
      description: '服务端注入',
    });
    expect(view.parameters[1]).toMatchObject({ name: 'Status', label: 'Status', type: 'String', required: true });
    expect(view.parameters[2].required).toBe(true);
    expect(view.parameters[3]).toMatchObject({ name: 'PlainParam', required: false });
    expect(view.fields).toEqual([
      { name: 'Status', label: '订单状态', type: 'enum' },
      { name: 'OrderNo', label: 'OrderNo' },
      { name: 'Count', label: 'Count', type: 'Int32' },
    ]);

    expect(parseSqlSuggestionView('not json')).toEqual({ sql: '', notes: '', parameters: [], fields: [] });
  });

  it('HTML 建议结果读取内容、说明与可选白名单', () => {
    expect(parseHtmlSuggestionView(JSON.stringify({ html: '<div/>', notes: 'ok', allowList: ['a', 1, 'b'] }))).toEqual({
      html: '<div/>',
      notes: 'ok',
      allowList: ['a', 'b'],
    });
    expect(parseHtmlSuggestionView(JSON.stringify({ html: '<p/>', allow: ['q1'] })).allowList).toEqual(['q1']);
    expect(parseHtmlSuggestionView('not json')).toEqual({ html: '', notes: '', allowList: [] });
  });

  it('DDL 建议结果补齐连接与库类型，语句文本补分号', () => {
    const view = parseDdlSuggestionView(
      JSON.stringify({
        databaseName: '生产订单库',
        dbType: 'SqlServer',
        tableName: 'dbo.OrdersArchive',
        summary: '新建归档表',
        statements: ['CREATE TABLE dbo.OrdersArchive (Id INT)', 'CREATE INDEX IX_Closed ON dbo.OrdersArchive (ClosedTime)'],
        rollback: ['DROP TABLE dbo.OrdersArchive'],
      }),
    );
    expect(view).toEqual({
      tableName: 'dbo.OrdersArchive',
      summary: '新建归档表',
      statements: ['CREATE TABLE dbo.OrdersArchive (Id INT)', 'CREATE INDEX IX_Closed ON dbo.OrdersArchive (ClosedTime)'],
      rollback: ['DROP TABLE dbo.OrdersArchive'],
      databaseName: '生产订单库',
      dbType: 'SqlServer',
    });
    expect(parseDdlSuggestionView(JSON.stringify({ dbType: 'MySql', statements: [], rollback: [] }))).toMatchObject({
      databaseName: '',
      dbType: 'MySql',
    });
    expect(joinDdlStatements(['CREATE TABLE a (Id INT);', 'DROP TABLE b'])).toBe('CREATE TABLE a (Id INT);\n\nDROP TABLE b;');
    expect(joinDdlStatements([])).toBe('');
  });
});

describe('aiWorkbench.logic 建议底部动作', () => {
  it('待处理按类型给出文案与接受按钮', () => {
    const metadata = suggestionFooter({ kind: 'metadata', status: 'Pending' });
    expect(metadata).toMatchObject({ actions: ['reject', 'accept'], acceptLabel: '接受建议' });
    expect(metadata.note).toContain('字段展示配置');
    expect(suggestionFooter({ kind: 'sql', status: 'Pending' })).toMatchObject({
      actions: ['reject', 'accept'],
      acceptLabel: '接受草稿',
    });
    expect(suggestionFooter({ kind: 'html', status: 'Pending' })).toMatchObject({
      actions: ['reject', 'accept'],
      acceptLabel: '创建草稿版本',
    });
    expect(suggestionFooter({ kind: 'ddl', status: 'Pending' })).toMatchObject({
      actions: ['reject', 'accept'],
      acceptLabel: '审批通过',
    });
    expect(acceptActionLabel('unknown')).toBe('接受建议');
    expect(acceptSuccessMessage('sql')).toContain('请人工复核');
    expect(acceptSuccessMessage('html')).toContain('仍需人工审批');
    expect(acceptSuccessMessage('ddl')).toContain('请确认后再执行');
    expect(acceptSuccessMessage('metadata')).toBe('已接受元数据建议');
  });

  it('已接受按类型给出下一步，DDL 可继续执行', () => {
    expect(suggestionFooter({ kind: 'ddl', status: 'Accepted' })).toMatchObject({ actions: ['execute-ddl'] });
    expect(suggestionFooter({ kind: 'sql', status: 'Accepted' })).toMatchObject({ actions: ['goto-queries'] });
    expect(suggestionFooter({ kind: 'html', status: 'Accepted' })).toMatchObject({ actions: ['goto-versions'] });
    expect(suggestionFooter({ kind: 'metadata', status: 'Accepted' })).toMatchObject({ actions: ['goto-tables'] });
    expect(suggestionFooter({ kind: 'sql', status: 'Accepted' }).note).toContain('停用草稿');
  });

  it('已执行、已驳回、失败与其他状态', () => {
    expect(suggestionFooter({ kind: 'ddl', status: 'Executed' })).toMatchObject({ actions: ['goto-tables'] });
    expect(suggestionFooter({ kind: 'sql', status: 'Rejected' })).toMatchObject({ actions: ['goto-generate'] });
    expect(suggestionFooter({ kind: 'ddl', status: 'Failed' })).toMatchObject({ actions: [] });
    expect(suggestionFooter({ kind: 'ddl', status: 'Failed' }).note).toContain('执行失败');
    expect(suggestionFooter({ kind: 'sql', status: 'Unknown' })).toEqual({ note: '', actions: [] });
    expect(suggestionFooter(null)).toEqual({ note: '', actions: [] });
  });
});

describe('aiWorkbench.logic HTML 版本', () => {
  it('状态文案、当前发布与操作按钮', () => {
    expect(versionDisplayLabel('Draft')).toBe('草稿 · 待审批');
    expect(versionDisplayLabel('Approved')).toBe('已审批');
    expect(versionDisplayLabel('Rejected')).toBe('已驳回');
    expect(versionRowActions(version({ status: 'Draft' }), 4)).toEqual(['approve', 'reject']);
    expect(versionRowActions(version({ status: 'Approved', version: 3 }), 4)).toEqual(['rollback']);
    expect(versionRowActions(version({ status: 'Approved', version: 5 }), 4)).toEqual(['publish']);
    expect(versionRowActions(version({ status: 'Approved', version: 1 }), null)).toEqual(['publish']);
    expect(versionRowActions(version({ status: 'Approved', version: 4, published: true }), 4)).toEqual([]);
    expect(versionRowActions(version({ status: 'Rejected' }), 4)).toEqual([]);

    expect(currentPublishedVersion({ publishedVersion: 3 }, [version({ version: 2, status: 'Approved' })])).toBe(3);
    expect(currentPublishedVersion({ publishedVersion: 3 }, [version({ version: 4, status: 'Approved', published: true })])).toBe(4);
    expect(currentPublishedVersion({ publishedVersion: 0 }, [])).toBeNull();
    expect(currentPublishedVersion(undefined, [])).toBeNull();
  });

  it('审批 / 创建人列与版本排序', () => {
    expect(
      versionActor({ approvedBy: '陈主任', approvedTime: '2027-01-01T16:20:00', createUser: '管理员', createTime: '2027-01-01T10:00:00' }),
    ).toEqual({ name: '陈主任', time: '2027-01-01 16:20' });
    expect(versionActor({ createUser: '管理员', createTime: '2027-01-01T10:00:00' })).toEqual({
      name: '管理员',
      time: '2027-01-01 10:00',
    });
    expect(versionActor({})).toEqual({ name: '—', time: '—' });

    const input = [version({ version: 2 }), version({ version: 5 }), version({ version: 3 })];
    expect(sortVersionRows(input).map((item) => item.version)).toEqual([5, 3, 2]);
    expect(input.map((item) => item.version)).toEqual([2, 5, 3]);
  });

  it('新建草稿白名单只保留页面已启用查询', () => {
    const definition = {
      code: 'customer-portal',
      queries: [
        { name: 'portal_orders', displayName: '订单概览', enable: true },
        { name: 'portal_visit_stats', displayName: '回访数据', enable: false },
        { name: 'portal_plain' },
        { name: '', displayName: '无编码' },
      ],
    } as unknown as DataStudioPageDefinition;
    expect(draftQueryOptions(definition)).toEqual([
      { name: 'portal_orders', label: '订单概览' },
      { name: 'portal_plain', label: 'portal_plain' },
    ]);
    expect(draftQueryOptions(null)).toEqual([]);
  });

  it('确认框取消状态识别', () => {
    expect(isDialogDismissed('cancel')).toBe(true);
    expect(isDialogDismissed('close')).toBe(true);
    expect(isDialogDismissed('confirm')).toBe(false);
    expect(isDialogDismissed(new Error('boom'))).toBe(false);
  });
});
