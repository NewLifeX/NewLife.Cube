import { describe, expect, it } from 'vitest';
import {
  buildDataApiPrefix,
  buildEChartsOption,
  buildQueryParams,
  collectQueryParams,
  formatCellValue,
  normalizeWidgets,
  parseDdlSuggestion,
  parseHtmlSuggestion,
  parseMetadataSuggestion,
  parseSqlSuggestion,
  prettyJson,
  statValue,
  suggestionKindLabel,
  suggestionStatusLabel,
  suggestionStatusTag,
  versionStatusLabel,
  versionStatusTag,
  widgetFields,
  widgetSpan,
} from './datastudio.logic';
import type { DataStudioPageDefinition, DataStudioQueryResult } from './api';

const definition: DataStudioPageDefinition = {
  code: 'orders-board',
  displayName: '订单看板',
  kind: 'dashboard',
  layout: {
    widgets: [
      { query: 'orders', type: 'stat', title: '订单数', y: 'Total', span: 6 },
      { query: 'orders', type: 'bar', title: '按状态', x: 'Status', y: ['Total'] },
    ],
  },
  queries: [
    {
      name: 'orders',
      displayName: '订单查询',
      parameters: [
        { name: 'status', label: '状态', type: 'String' },
        { name: 'minAmount', type: 'Decimal', required: true },
      ],
    },
  ],
};

const result: DataStudioQueryResult = {
  name: 'orders',
  displayName: '订单查询',
  fields: [
    { name: 'Status', label: '状态', type: 'String' },
    { name: 'Total', label: '数量', type: 'Int32' },
  ],
  rows: [
    { Status: 'Open', Total: 2 },
    { Status: 'Closed', Total: 1 },
  ],
  total: 2,
  truncated: false,
  pageIndex: 1,
  pageSize: 0,
  elapsedMs: 8,
  cached: false,
  maxRows: 1000,
};

describe('datastudio.logic', () => {
  it('标准数据 API 前缀会编码表名', () => {
    expect(buildDataApiPrefix('Orders')).toBe('/api/DataStudio/Data/Orders');
    expect(buildDataApiPrefix('a b')).toBe('/api/DataStudio/Data/a%20b');
  });

  it('未配置 layout 时每个查询生成一个表格部件', () => {
    const widgets = normalizeWidgets({ code: 'p', queries: [definition.queries![0]] });
    expect(widgets).toHaveLength(1);
    expect(widgets[0]).toMatchObject({ query: 'orders', type: 'table', title: '订单查询' });
  });

  it('配置了 layout 时只取有效部件', () => {
    const widgets = normalizeWidgets(definition);
    expect(widgets).toHaveLength(2);
    expect(widgetSpan(widgets[0])).toBe(6);
    expect(widgetSpan(widgets[1])).toBe(12);
  });

  it('汇总参数按名称去重，拼装参数跳过空值并转字符串', () => {
    const params = collectQueryParams(definition);
    expect(params.map((p) => p.name)).toEqual(['status', 'minAmount']);
    expect(buildQueryParams(definition.queries![0], { status: 'Open', minAmount: 100 })).toEqual({
      status: 'Open',
      minAmount: '100',
    });
    expect(buildQueryParams(definition.queries![0], { status: '' })).toEqual({});
    expect(buildQueryParams(undefined, { status: 'Open' })).toEqual({});
  });

  it('统计卡片与图表配置来自查询结果', () => {
    expect(statValue({ query: 'orders', type: 'stat', y: 'Total', unit: ' 单' }, result)).toEqual({
      value: '2 单',
      label: '数量',
    });
    const option = buildEChartsOption({ query: 'orders', type: 'bar', x: 'Status', y: ['Total'] }, result) as {
      xAxis: { data: string[] };
      series: Array<{ type: string; data: number[] }>;
    };
    expect(option.xAxis.data).toEqual(['Open', 'Closed']);
    expect(option.series[0].type).toBe('bar');
    expect(option.series[0].data).toEqual([2, 1]);
    expect(buildEChartsOption({ query: 'orders', type: 'table' }, result)).toBeNull();

    const pie = buildEChartsOption({ query: 'orders', type: 'pie', x: 'Status', y: 'Total' }, result) as {
      series: Array<{ type: string; data: Array<{ name: string; value: number }> }>;
    };
    expect(pie.series[0].type).toBe('pie');
    expect(pie.series[0].data[0]).toEqual({ name: 'Open', value: 2 });
  });

  it('字段白名单与单元格格式化', () => {
    expect(widgetFields({ query: 'orders', type: 'table', columns: ['total'] }, result)).toEqual([
      { name: 'Total', label: '数量', type: 'Int32' },
    ]);
    expect(formatCellValue(null)).toBe('—');
    expect(formatCellValue(true)).toBe('是');
    expect(formatCellValue(1234)).toBe('1234');
  });

  it('解析各类建议结果，非法 JSON 降级为空结构', () => {
    const metadata = parseMetadataSuggestion(
      JSON.stringify({
        table: { displayName: '销售订单' },
        columns: [
          { name: 'CustomerName', displayName: '客户', showInSearch: true, itemType: 'input' },
          { bad: true },
        ],
      }),
    );
    expect(metadata.table.displayName).toBe('销售订单');
    expect(metadata.columns).toHaveLength(1);
    expect(metadata.columns[0]).toMatchObject({ name: 'CustomerName', showInSearch: true, itemType: 'input' });

    expect(parseSqlSuggestion('{"sql":"SELECT 1","parameters":[],"fields":[]}').sql).toBe('SELECT 1');
    expect(parseHtmlSuggestion('{"html":"<div/>","notes":"ok"}').html).toBe('<div/>');
    expect(parseDdlSuggestion('{"statements":["CREATE TABLE x (Id INTEGER)"],"rollback":["DROP TABLE x"]}').statements).toHaveLength(1);
    expect(parseMetadataSuggestion('not json')).toEqual({ table: {}, columns: [] });
    expect(prettyJson('{"a":1}')).toBe('{\n  "a": 1\n}');
    expect(prettyJson('not json')).toBe('not json');
  });

  it('状态与类型文案稳定', () => {
    expect(suggestionKindLabel('metadata')).toBe('元数据建议');
    expect(suggestionStatusLabel('Pending')).toBe('待处理');
    expect(suggestionStatusTag('Failed')).toBe('danger');
    expect(versionStatusLabel('Approved')).toBe('已审批');
    expect(versionStatusTag('Draft')).toBe('warning');
  });
});
