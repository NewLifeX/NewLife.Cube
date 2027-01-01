/**
 * 数据工坊页面运行与工作台的纯逻辑：定义归一、参数拼装、图表配置与状态文案。
 */
import type {
  DataStudioPageDefinition,
  DataStudioQueryDef,
  DataStudioQueryParameterDef,
  DataStudioQueryResult,
  DataStudioWidget,
} from './api';

export interface QueryFieldView {
  name: string;
  label: string;
  type?: string;
}

function normalizeFields(result: DataStudioQueryResult | undefined): QueryFieldView[] {
  return (result?.fields ?? [])
    .filter((field) => typeof field.name === 'string' && field.name.length > 0)
    .map((field) => ({
      name: field.name as string,
      label: field.label || (field.name as string),
      type: field.type || undefined,
    }));
}

/** 标准数据页 API 前缀 */
export function buildDataApiPrefix(tableName: string): string {
  return `/api/DataStudio/Data/${encodeURIComponent(tableName || '')}`;
}

/** 安全解析 JSON 对象文本 */
export function parseJsonObject(text: string | null | undefined): Record<string, unknown> {
  if (!text) return {};
  try {
    const value = JSON.parse(text) as unknown;
    return value && typeof value === 'object' && !Array.isArray(value) ? (value as Record<string, unknown>) : {};
  } catch {
    return {};
  }
}

function asString(value: unknown): string | undefined {
  return typeof value === 'string' ? value : undefined;
}

function asStringArray(value: unknown): string[] {
  return Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string') : [];
}

export interface MetadataSuggestionColumn {
  name: string;
  displayName?: string;
  description?: string;
  showInList?: boolean;
  showInSearch?: boolean;
  showInAddForm?: boolean;
  showInEditForm?: boolean;
  showInDetailForm?: boolean;
  itemType?: string;
  width?: string;
  dataSource?: string;
}

export interface MetadataSuggestion {
  table: { displayName?: string; description?: string };
  columns: MetadataSuggestionColumn[];
}

/** 解析元数据建议并归一为可选项 */
export function parseMetadataSuggestion(resultJson: string | null | undefined): MetadataSuggestion {
  const root = parseJsonObject(resultJson);
  const tableRaw = root.table && typeof root.table === 'object' ? (root.table as Record<string, unknown>) : {};
  const table = {
    displayName: asString(tableRaw.displayName),
    description: asString(tableRaw.description),
  };
  const columns: MetadataSuggestionColumn[] = [];
  if (Array.isArray(root.columns)) {
    for (const item of root.columns) {
      if (!item || typeof item !== 'object') continue;
      const raw = item as Record<string, unknown>;
      const name = asString(raw.name);
      if (!name) continue;
      const column: MetadataSuggestionColumn = { name };
      if (typeof raw.displayName === 'string') column.displayName = raw.displayName;
      if (typeof raw.description === 'string') column.description = raw.description;
      for (const key of ['showInList', 'showInSearch', 'showInAddForm', 'showInEditForm', 'showInDetailForm'] as const) {
        if (typeof raw[key] === 'boolean') column[key] = raw[key] as boolean;
      }
      if (typeof raw.itemType === 'string') column.itemType = raw.itemType;
      if (typeof raw.width === 'string') column.width = raw.width;
      if (typeof raw.dataSource === 'string') column.dataSource = raw.dataSource;
      columns.push(column);
    }
  }
  return { table, columns };
}

export interface SqlSuggestion {
  sql?: string;
  parameters: unknown[];
  fields: unknown[];
  notes?: string;
}

/** 解析 SQL 建议 */
export function parseSqlSuggestion(resultJson: string | null | undefined): SqlSuggestion {
  const root = parseJsonObject(resultJson);
  return {
    sql: asString(root.sql),
    parameters: Array.isArray(root.parameters) ? root.parameters : [],
    fields: Array.isArray(root.fields) ? root.fields : [],
    notes: asString(root.notes),
  };
}

export interface HtmlSuggestion {
  html?: string;
  notes?: string;
}

/** 解析 HTML 建议 */
export function parseHtmlSuggestion(resultJson: string | null | undefined): HtmlSuggestion {
  const root = parseJsonObject(resultJson);
  return { html: asString(root.html), notes: asString(root.notes) };
}

export interface DdlSuggestion {
  tableName?: string;
  summary?: string;
  statements: string[];
  rollback: string[];
  databaseName?: string;
  dbType?: string;
}

/** 解析 DDL 建议 */
export function parseDdlSuggestion(resultJson: string | null | undefined): DdlSuggestion {
  const root = parseJsonObject(resultJson);
  return {
    tableName: asString(root.tableName),
    summary: asString(root.summary),
    statements: asStringArray(root.statements),
    rollback: asStringArray(root.rollback),
    databaseName: asString(root.databaseName) || asString(root.dbType),
    dbType: asString(root.dbType),
  };
}

/** 建议 JSON 的原样格式化 */
export function prettyJson(text: string | null | undefined): string {
  if (!text) return '';
  try {
    return JSON.stringify(JSON.parse(text), null, 2);
  } catch {
    return text;
  }
}

/** 归一页面上的部件。未配置 layout 时每个查询生成一张表格卡片 */
export function normalizeWidgets(definition: DataStudioPageDefinition): DataStudioWidget[] {
  const configured = definition.layout?.widgets;
  if (Array.isArray(configured) && configured.length > 0) {
    return configured.filter((item): item is DataStudioWidget => !!item && typeof item.query === 'string' && item.query.length > 0);
  }
  return (definition.queries ?? []).map((query) => ({
    query: query.name,
    type: 'table',
    title: query.displayName || query.name,
    span: 24,
  }));
}

/** 汇总页面所有查询的参数声明（按名称去重） */
export function collectQueryParams(definition: DataStudioPageDefinition): DataStudioQueryParameterDef[] {
  const map = new Map<string, DataStudioQueryParameterDef>();
  for (const query of definition.queries ?? []) {
    for (const param of query.parameters ?? []) {
      if (param?.name && !map.has(param.name)) map.set(param.name, param);
    }
  }
  return [...map.values()];
}

/** 按查询声明从共享参数模型中取值。空字符串与 undefined 视为未传 */
export function buildQueryParams(
  query: DataStudioQueryDef | undefined,
  shared: Record<string, unknown>,
): Record<string, string> {
  const result: Record<string, string> = {};
  if (!query) return result;
  for (const param of query.parameters ?? []) {
    const value = shared[param.name];
    if (value === undefined || value === null || value === '') continue;
    if (typeof value === 'string' || typeof value === 'number' || typeof value === 'boolean') {
      result[param.name] = String(value);
    } else if (value instanceof Date) {
      result[param.name] = value.toISOString();
    }
  }
  return result;
}

/** 把部件映射到查询定义 */
export function findQuery(
  definition: DataStudioPageDefinition,
  queryName: string,
): DataStudioQueryDef | undefined {
  return (definition.queries ?? []).find((item) => item.name === queryName);
}

/** 部件标题 */
export function widgetTitle(widget: DataStudioWidget, definition: DataStudioPageDefinition): string {
  return widget.title || findQuery(definition, widget.query)?.displayName || widget.query;
}

/** 部件栅格跨度（24 栅格） */
export function widgetSpan(widget: DataStudioWidget): number {
  const span = Number(widget.span);
  if (Number.isFinite(span) && span > 0) return Math.min(24, Math.max(1, Math.round(span)));
  if (widget.type === 'stat') return 6;
  if (widget.type === 'bar' || widget.type === 'line' || widget.type === 'pie') return 12;
  return 24;
}

/** 部件展示的字段白名单 */
export function widgetFields(widget: DataStudioWidget, result: DataStudioQueryResult | undefined): QueryFieldView[] {
  const fields = normalizeFields(result);
  if (!Array.isArray(widget.columns) || widget.columns.length === 0) return fields;
  const byName = new Map(fields.map((field) => [field.name.toLowerCase(), field]));
  return widget.columns
    .map((name) => byName.get(String(name).toLowerCase()) ?? { name: String(name), label: String(name) })
    .filter(Boolean);
}

function numeric(value: unknown): number {
  const n = Number(value);
  return Number.isFinite(n) ? n : 0;
}

/** 数值单元格格式化 */
export function formatCellValue(value: unknown): string {
  if (value === null || value === undefined) return '—';
  if (typeof value === 'boolean') return value ? '是' : '否';
  if (typeof value === 'number') {
    return Number.isInteger(value) ? String(value) : value.toLocaleString('zh-CN', { maximumFractionDigits: 4 });
  }
  if (typeof value === 'object') return JSON.stringify(value);
  const text = String(value);
  return text.length > 200 ? `${text.slice(0, 200)}…` : text;
}

/** 统计卡片取值：优先使用 widget.y 指定字段，否则取首个字段 */
export function statValue(widget: DataStudioWidget, result: DataStudioQueryResult | undefined): { value: string; label: string } {
  const rows = result?.rows ?? [];
  const fields = normalizeFields(result);
  const yField = Array.isArray(widget.y) ? widget.y[0] : widget.y;
  const field = yField ? fields.find((item) => item.name === yField) : fields[0];
  const raw = field ? rows[0]?.[field.name] : rows.length;
  const value = typeof raw === 'number' ? raw.toLocaleString('zh-CN', { maximumFractionDigits: 2 }) : formatCellValue(raw);
  return { value: `${value}${widget.unit ?? ''}`, label: field?.label || field?.name || '行数' };
}

/** 把查询结果转为 ECharts 配置。表格或无法识别时返回 null */
export function buildEChartsOption(widget: DataStudioWidget, result: DataStudioQueryResult | undefined): Record<string, unknown> | null {
  const type = widget.type || 'table';
  if (!result || (type !== 'bar' && type !== 'line' && type !== 'pie')) return null;

  const rows = result.rows ?? [];
  const fields = normalizeFields(result);
  if (fields.length === 0) return null;

  const xField = widget.x && fields.some((field) => field.name === widget.x) ? widget.x : fields[0].name;
  const yCandidates = Array.isArray(widget.y) ? widget.y : widget.y ? [widget.y] : [];
  const yFields = (yCandidates.length > 0 ? yCandidates : fields.filter((field) => field.name !== xField).map((field) => field.name)).slice(0, 6);
  if (yFields.length === 0) return null;

  const labelOf = (name: string) => fields.find((field) => field.name === name)?.label || name;

  if (type === 'pie') {
    const yField = yFields[0];
    return {
      tooltip: { trigger: 'item' },
      legend: { type: 'scroll', bottom: 0 },
      series: [
        {
          name: labelOf(yField),
          type: 'pie',
          radius: ['35%', '68%'],
          data: rows.slice(0, 100).map((row) => ({
            name: String(row[xField] ?? ''),
            value: numeric(row[yField]),
          })),
        },
      ],
    };
  }

  return {
    tooltip: { trigger: 'axis' },
    legend: { type: 'scroll', bottom: 0 },
    grid: { left: 16, right: 16, top: 24, bottom: 36, containLabel: true },
    xAxis: { type: 'category', data: rows.slice(0, 200).map((row) => String(row[xField] ?? '')) },
    yAxis: { type: 'value' },
    series: yFields.map((yField) => ({
      name: labelOf(yField),
      type: type === 'line' ? 'line' : 'bar',
      smooth: type === 'line',
      data: rows.slice(0, 200).map((row) => numeric(row[yField])),
    })),
  };
}

/** 建议状态文案 */
export function suggestionStatusLabel(status: string | null | undefined): string {
  switch ((status || '').toLowerCase()) {
    case 'pending':
      return '待处理';
    case 'accepted':
      return '已接受';
    case 'rejected':
      return '已驳回';
    case 'executed':
      return '已执行';
    case 'failed':
      return '失败';
    default:
      return status || '未知';
  }
}

/** 建议状态标签类型 */
export function suggestionStatusTag(status: string | null | undefined): 'primary' | 'success' | 'warning' | 'info' | 'danger' {
  switch ((status || '').toLowerCase()) {
    case 'pending':
      return 'warning';
    case 'accepted':
      return 'primary';
    case 'executed':
      return 'success';
    case 'failed':
      return 'danger';
    default:
      return 'info';
  }
}

/** 建议类型文案 */
export function suggestionKindLabel(kind: string | null | undefined): string {
  switch ((kind || '').toLowerCase()) {
    case 'metadata':
      return '元数据建议';
    case 'sql':
      return 'SQL 草稿';
    case 'html':
      return 'HTML 草稿';
    case 'ddl':
      return 'DDL 草稿';
    default:
      return kind || '未知';
  }
}

/** 版本状态文案 */
export function versionStatusLabel(status: string | null | undefined): string {
  switch ((status || '').toLowerCase()) {
    case 'draft':
      return '草稿';
    case 'approved':
      return '已审批';
    case 'rejected':
      return '已驳回';
    default:
      return status || '未知';
  }
}

/** 版本状态标签类型 */
export function versionStatusTag(status: string | null | undefined): 'primary' | 'success' | 'warning' | 'info' | 'danger' {
  switch ((status || '').toLowerCase()) {
    case 'approved':
      return 'success';
    case 'rejected':
      return 'danger';
    case 'draft':
      return 'warning';
    default:
      return 'info';
  }
}

/** 查询参数类型是否布尔 */
export function isBooleanParam(param: DataStudioQueryParameterDef): boolean {
  const type = (param.type || '').toLowerCase();
  return type === 'bool' || type === 'boolean';
}

/** 查询参数类型是否日期时间 */
export function isDateParam(param: DataStudioQueryParameterDef): boolean {
  const type = (param.type || '').toLowerCase();
  return type === 'date' || type === 'datetime';
}

/** 把页面编码列表转为可读文本 */
export function joinNames(names: readonly string[] | null | undefined): string {
  return (names ?? []).filter(Boolean).join('、');
}

/** 页面类型显示名 */
export function pageKindLabel(kind: string | null | undefined): string {
  switch ((kind || '').toLowerCase()) {
    case 'query':
      return '标准查询页';
    case 'dashboard':
      return '数据看板';
    case 'custom':
      return '自定义 HTML';
    default:
      return '标准查询页';
  }
}

/** 页面类型标签色 */
export function pageKindTag(kind: string | null | undefined): 'primary' | 'success' | 'warning' | 'info' {
  switch ((kind || '').toLowerCase()) {
    case 'custom':
      return 'warning';
    case 'dashboard':
      return 'success';
    default:
      return 'primary';
  }
}

function parseDate(value: string | number | Date | null | undefined): Date | null {
  if (!value) return null;
  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? null : date;
}

function pad(value: number): string {
  return value < 10 ? `0${value}` : String(value);
}

/** 格式化日期时间（YYYY-MM-DD HH:mm） */
export function formatDateTime(value: string | number | Date | null | undefined): string {
  const date = parseDate(value);
  if (!date) return '—';
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/** 格式化为相对时间，超过 7 天显示日期 */
export function formatRelativeTime(value: string | number | Date | null | undefined, now: Date = new Date()): string {
  const date = parseDate(value);
  if (!date) return '—';
  const diff = now.getTime() - date.getTime();
  if (diff >= 0 && diff < 60_000) return '刚刚';
  if (diff >= 0 && diff < 3_600_000) return `${Math.floor(diff / 60_000)} 分钟前`;
  const sameDay = date.getFullYear() === now.getFullYear() && date.getMonth() === now.getMonth() && date.getDate() === now.getDate();
  if (sameDay) return `今天 ${pad(date.getHours())}:${pad(date.getMinutes())}`;
  const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1);
  if (date.getFullYear() === yesterday.getFullYear() && date.getMonth() === yesterday.getMonth() && date.getDate() === yesterday.getDate()) {
    return `昨天 ${pad(date.getHours())}:${pad(date.getMinutes())}`;
  }
  if (diff >= 0 && diff < 7 * 86_400_000) return `${Math.floor(diff / 86_400_000)} 天前`;
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
