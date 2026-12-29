/**
 * 审计日志工作区纯逻辑：路由查询同步、接口数据归一、备注结构化与时间分组。
 *
 * 只在这里做数据转换，页面、组件与 composable 不直接拼装业务文本，
 * 便于在不启动浏览器与后端的情况下逐项测试边界。
 */

export const DEFAULT_PAGE_SIZE = 20;
export const PAGE_SIZE_OPTIONS = [10, 20, 50, 100] as const;
export const AUDIT_LOG_ENDPOINT = '/api/Admin/Log';

export type AuditOutcome = 'all' | 'success' | 'failed';

/** 后端审计日志列表行（字段名按接口实际返回的 camelCase 口径）。 */
export interface AuditLogRow {
  id: string;
  category: string;
  action: string;
  success: boolean;
  remark: string;
  traceId: string;
  userName: string;
  createIP: string;
  createAddress: string;
  createTime: string;
}

export interface AuditLogFilters {
  keyword: string;
  category: string;
  action: string;
  outcome: AuditOutcome;
  /** 界面与地址栏均使用闭区间（含首尾两天）；请求接口时再把结束日转为次日零点。 */
  dateRange: [string, string] | null;
  userId: string;
}

export function emptyAuditLogFilters(): AuditLogFilters {
  return {
    keyword: '',
    category: '',
    action: '',
    outcome: 'all',
    dateRange: null,
    userId: '',
  };
}

export interface AuditPageState {
  filters: AuditLogFilters;
  page: number;
  pageSize: number;
}

export interface FilterOption {
  value: string;
  label: string;
  count: number | null;
  countText: string;
}

export interface AuditLogMeta {
  categories: FilterOption[];
  actions: FilterOption[];
  traceUrlTemplate: string;
  loaded: boolean;
}

export function emptyAuditLogMeta(): AuditLogMeta {
  return {
    categories: [],
    actions: [],
    traceUrlTemplate: '',
    loaded: false,
  };
}

export interface AuditLogOverview {
  total: number | null;
  users: number | null;
  failed: number | null;
  rate: number | null;
}

export interface AuditTrend {
  labels: string[];
  total: number[];
  failed: number[];
}

export interface SparkBar {
  value: number;
  height: number;
}

export interface RemarkPart {
  label: string;
  /** 无箭头时为单值；有箭头时为变更前后值。 */
  value?: string;
  before?: string;
  after?: string;
  changed: boolean;
}

export interface AuditLogDateGroup {
  key: string;
  year: number;
  month: number;
  day: number;
  shortDate: string;
  fullDate: string;
  isCurrentYear: boolean;
  isToday: boolean;
  isYesterday: boolean;
  rows: AuditLogRow[];
}

/** 事件账本一行的展示派生字段；原始字段保持不变，供详情继续使用。 */
export interface AuditLogRowView extends AuditLogRow {
  summary: string;
  initial: string;
  timeText: string;
}

export interface AuditLogDateGroupView extends Omit<AuditLogDateGroup, 'rows'> {
  rows: AuditLogRowView[];
}

export interface CopySummaryLabels {
  title: string;
  eventId: string;
  time: string;
  actor: string;
  category: string;
  action: string;
  result: string;
  success: string;
  failed: string;
  source: string;
  detail: string;
  unknownUser: string;
  unknownCategory: string;
  unknownAction: string;
  unknownSource: string;
  emptyRemark: string;
  today: string;
  trace: string;
}

type LooseRecord = Record<string, unknown>;

function asRecord(value: unknown): LooseRecord {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as LooseRecord)
    : {};
}

function textOf(value: unknown): string {
  if (value === null || value === undefined) return '';
  return String(value);
}

function firstQueryValue(value: unknown): string | undefined {
  const picked = Array.isArray(value)
    ? value.find((item) => item !== null && item !== undefined)
    : value;
  if (picked === null || picked === undefined) return undefined;
  return String(picked);
}

function pad2(value: number): string {
  return String(value).padStart(2, '0');
}

function localDateKey(date: Date): string {
  return `${date.getFullYear()}-${pad2(date.getMonth() + 1)}-${pad2(date.getDate())}`;
}

/** 把 YYYY-MM-DD / YYYY/MM/DD 或带时间的字符串归一为合法日期，不合法返回空串。 */
export function normalizeIsoDate(value: unknown): string {
  if (value instanceof Date) {
    return Number.isNaN(value.getTime()) ? '' : localDateKey(value);
  }
  const text = textOf(value).trim();
  const match = /^(\d{4})[-/](\d{1,2})[-/](\d{1,2})(?:$|[T\s])/.exec(text);
  if (!match) return '';
  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  const probe = new Date(Date.UTC(year, month - 1, day));
  if (
    probe.getUTCFullYear() !== year ||
    probe.getUTCMonth() !== month - 1 ||
    probe.getUTCDate() !== day
  ) {
    return '';
  }
  return `${year}-${pad2(month)}-${pad2(day)}`;
}

/** 在日期字符串上加减天数；用 UTC 计算，避免夏令时导致日期偏移。 */
export function addDaysIso(isoDate: string, days: number): string {
  const normalized = normalizeIsoDate(isoDate);
  if (!normalized) return '';
  const [year, month, day] = normalized.split('-').map(Number);
  const shifted = new Date(Date.UTC(year, month - 1, day + days));
  return `${shifted.getUTCFullYear()}-${pad2(shifted.getUTCMonth() + 1)}-${pad2(shifted.getUTCDate())}`;
}

/** 最近 N 天（含今天）的闭区间日期范围，供快捷筛选使用。 */
export function recentDateRange(days: number, now: Date = new Date()): [string, string] | null {
  const safeDays = Math.max(1, Math.floor(days));
  const end = localDateKey(now);
  const startDate = new Date(now.getFullYear(), now.getMonth(), now.getDate() - (safeDays - 1));
  return [localDateKey(startDate), end];
}

/** 把日期选择器的值归一为 [开始, 结束] 闭区间（自动交换逆序输入）。 */
export function normalizeDateRange(value: unknown): [string, string] | null {
  if (!Array.isArray(value) || value.length < 2) return null;
  let start = normalizeIsoDate(value[0]);
  let end = normalizeIsoDate(value[1]);
  if (!start || !end) return null;
  if (start > end) [start, end] = [end, start];
  return [start, end];
}

/** 把地址栏查询参数解析为页面状态；未知参数被忽略，空值不会污染筛选。 */
export function parseAuditQuery(query: Record<string, unknown> | null | undefined): AuditPageState {
  const source = query ?? {};
  const keyword = (
    firstQueryValue(source.q) ??
    firstQueryValue(source.Q) ??
    firstQueryValue(source.keyword) ??
    ''
  ).trim();
  const category = (firstQueryValue(source.category) ?? '').trim();
  const action = (firstQueryValue(source.action) ?? '').trim();
  const rawSuccess = (firstQueryValue(source.success) ?? '').trim().toLowerCase();
  const outcome: AuditOutcome =
    rawSuccess === 'true' ? 'success' : rawSuccess === 'false' ? 'failed' : 'all';
  const start = normalizeIsoDate(firstQueryValue(source.dtStart));
  const end = normalizeIsoDate(firstQueryValue(source.dtEnd));
  const dateRange = start && end ? normalizeDateRange([start, end]) : null;
  const userIdRaw =
    firstQueryValue(source.userId) ??
    firstQueryValue(source.userid) ??
    firstQueryValue(source.createUserId) ??
    '';
  const userId = userIdRaw.replace(/\D/g, '');
  const parsedPage = Number(firstQueryValue(source.page) ?? '');
  const page = Number.isFinite(parsedPage) && parsedPage >= 1 ? Math.floor(parsedPage) : 1;
  const parsedSize = Number(firstQueryValue(source.size) ?? firstQueryValue(source.pageSize) ?? '');
  const pageSize = (PAGE_SIZE_OPTIONS as readonly number[]).includes(parsedSize)
    ? parsedSize
    : DEFAULT_PAGE_SIZE;

  return {
    filters: {
      keyword,
      category,
      action,
      outcome,
      dateRange,
      userId,
    },
    page,
    pageSize,
  };
}

/** 把页面状态写回地址栏；默认分页不写入地址，保持链接简洁。 */
export function buildAuditQuery(state: AuditPageState): Record<string, string> {
  const query: Record<string, string> = {};
  const { filters } = state;
  const keyword = filters.keyword.trim();
  if (keyword) query.q = keyword;
  if (filters.category) query.category = filters.category;
  if (filters.action) query.action = filters.action;
  if (filters.outcome === 'success') query.success = 'true';
  else if (filters.outcome === 'failed') query.success = 'false';
  if (filters.dateRange) {
    query.dtStart = filters.dateRange[0];
    query.dtEnd = filters.dateRange[1];
  }
  if (filters.userId) query.userId = filters.userId;
  if (state.page > 1) query.page = String(state.page);
  if (state.pageSize !== DEFAULT_PAGE_SIZE) query.size = String(state.pageSize);
  return query;
}

/** 构造 /api/Admin/Log 列表请求参数，参数名与后端 LogController.Search 对齐。 */
export function buildListParams(state: AuditPageState): Record<string, string | number> {
  const params: Record<string, string | number> = {
    // 后端 Pager 的 pageIndex 为 1 起始（与 Cube 引擎 withPagination 同口径）：1=第一页、2=第二页。
    pageIndex: Math.max(1, state.page),
    pageSize: state.pageSize,
  };
  const { filters } = state;
  const keyword = filters.keyword.trim();
  if (keyword) params.Q = keyword;
  if (filters.category) params.category = filters.category;
  if (filters.action) params.action = filters.action;
  if (filters.outcome === 'success') params.success = 'true';
  else if (filters.outcome === 'failed') params.success = 'false';
  if (filters.userId) params.userId = filters.userId;
  if (filters.dateRange) {
    params.dtStart = filters.dateRange[0];
    // 后端按时间区间比较；结束日取次日零点，确保结束日全天都被包含。
    params.dtEnd = addDaysIso(filters.dateRange[1], 1);
  }
  return params;
}

export function hasActiveAuditFilters(filters: AuditLogFilters): boolean {
  return Boolean(
    filters.keyword.trim() ||
      filters.category ||
      filters.action ||
      filters.outcome !== 'all' ||
      filters.dateRange ||
      filters.userId,
  );
}

/** 折叠区里仍生效的隐藏条件数量：目前只有类别与操作会收进“更多条件”。 */
export function countHiddenAuditFilters(filters: AuditLogFilters): number {
  return (filters.category ? 1 : 0) + (filters.action ? 1 : 0);
}

function toBoolean(value: unknown, fallback: boolean): boolean {
  if (value === null || value === undefined || value === '') return fallback;
  if (typeof value === 'boolean') return value;
  if (typeof value === 'number') return value !== 0;
  const normalized = String(value).trim().toLowerCase();
  if (['false', '0', 'no', 'off'].includes(normalized)) return false;
  if (['true', '1', 'yes', 'on'].includes(normalized)) return true;
  return fallback;
}

/** 将接口原始行归一成稳定结构，兼容字段大小写与布尔字符串。 */
export function normalizeAuditLogRow(raw: unknown): AuditLogRow {
  const row = asRecord(raw);
  return {
    id: textOf(row.id ?? row.Id),
    category: textOf(row.category ?? row.Category).trim(),
    action: textOf(row.action ?? row.Action).trim(),
    success: toBoolean(row.success ?? row.Success, true),
    remark: textOf(row.remark ?? row.Remark),
    traceId: textOf(row.traceId ?? row.TraceId).trim(),
    userName: textOf(row.userName ?? row.UserName).trim(),
    createIP: textOf(row.createIP ?? row.CreateIP ?? row.createIp).trim(),
    createAddress: textOf(row.createAddress ?? row.CreateAddress).trim(),
    createTime: textOf(row.createTime ?? row.CreateTime).trim(),
  };
}

function parseFilterOptions(dataSource: unknown): FilterOption[] {
  if (!dataSource || typeof dataSource !== 'object' || Array.isArray(dataSource)) return [];
  return Object.entries(dataSource as LooseRecord)
    .map(([rawValue, rawLabel]) => {
      const value = rawValue.trim();
      const labelWithCount = textOf(rawLabel).trim() || value;
      const match = /^(.*?)\s*\(([\d,]+)\)\s*$/.exec(labelWithCount);
      const label = (match?.[1] ?? labelWithCount).trim() || value;
      const count = match ? Number(match[2].replace(/,/g, '')) : null;
      return {
        value,
        label,
        count: Number.isFinite(count) ? count : null,
        countText: count !== null && Number.isFinite(count) ? formatCount(count) : '',
      };
    })
    .filter((item) => item.value.length > 0);
}

/** 从 /meta 提取类别、操作选项与追踪链接模板；元数据不可用时返回安全空结构。 */
export function normalizeAuditLogMeta(raw: unknown): AuditLogMeta {
  const payload = asRecord(raw);
  const search = Array.isArray(payload.search) ? payload.search.map(asRecord) : [];
  const list = Array.isArray(payload.list) ? payload.list.map(asRecord) : [];
  const findField = (fields: LooseRecord[], name: string) =>
    fields.find((item) => textOf(item.name).toLowerCase() === name);
  const categoryField = findField(search, 'category');
  const actionField = findField(search, 'action');
  const traceField = findField(list, 'traceid');
  const traceUrlTemplate = textOf(traceField?.url ?? traceField?.Url).trim();
  return {
    categories: parseFilterOptions(categoryField?.dataSource),
    actions: parseFilterOptions(actionField?.dataSource),
    traceUrlTemplate,
    loaded: true,
  };
}

/** 数字千分位格式化；空值显示破折号。 */
export function formatCount(value: number | null | undefined): string {
  if (value === null || value === undefined || !Number.isFinite(value)) return '—';
  const rounded = Math.round(value);
  return String(rounded).replace(/\B(?=(\d{3})+(?!\d))/g, ',');
}

/** 解析接口返回的数值或带千分位/百分号的字符串。 */
export function parseMetricNumber(raw: unknown): number | null {
  if (typeof raw === 'number') return Number.isFinite(raw) ? raw : null;
  if (typeof raw !== 'string') return null;
  const cleaned = raw
    .replace(/,/g, '')
    .replace(/[%％\s]/g, '')
    .trim();
  if (!cleaned) return null;
  const value = Number(cleaned);
  return Number.isFinite(value) ? value : null;
}

function readOverviewMetric(entry: unknown): number | null {
  if (entry !== null && typeof entry === 'object' && !Array.isArray(entry)) {
    return parseMetricNumber((entry as LooseRecord).value);
  }
  return parseMetricNumber(entry);
}

/** 归一 stats/overview 响应；失败字段返回 null，由界面显示破折号。 */
export function normalizeAuditOverview(raw: unknown): AuditLogOverview {
  const data = asRecord(raw);
  return {
    total: readOverviewMetric(data.total ?? data.Total),
    users: readOverviewMetric(data.users ?? data.Users),
    failed: readOverviewMetric(data.fail ?? data.Fail),
    rate: readOverviewMetric(data.rate ?? data.Rate),
  };
}

function numericArray(value: unknown): number[] {
  if (!Array.isArray(value)) return [];
  return value.map((item) => {
    const parsed = parseMetricNumber(item);
    return parsed ?? 0;
  });
}

/** 归一 chart/trend 的 ECharts option：第一条序列为总量，第二条为失败量。 */
export function normalizeAuditTrend(raw: unknown): AuditTrend {
  const data = asRecord(raw);
  const xAxis = asRecord(data.xAxis ?? data.XAxis);
  const labels = Array.isArray(xAxis.data) ? xAxis.data.map((item) => textOf(item)) : [];
  const series = Array.isArray(data.series) ? data.series.map(asRecord) : [];
  return {
    labels,
    total: numericArray(series[0]?.data),
    failed: numericArray(series[1]?.data),
  };
}

/** 把趋势值归一为 8%–100% 的柱高，供概览卡片里的迷你柱图使用。 */
export function toSparkBars(values: number[]): SparkBar[] {
  if (!values.length) return [];
  const max = Math.max(...values.map((value) => (Number.isFinite(value) ? Math.max(0, value) : 0)));
  return values.map((rawValue) => {
    const value = Number.isFinite(rawValue) ? Math.max(0, rawValue) : 0;
    return {
      value,
      height: max > 0 ? Math.max(8, Math.round((value / max) * 100)) : 8,
    };
  });
}

export function resolveTraceUrl(
  template: string | null | undefined,
  traceId: string | null | undefined,
): string {
  const id = (traceId ?? '').trim();
  const tpl = (template ?? '').trim();
  if (!id || !tpl) return '';
  return tpl.replace(/\{traceId\}/gi, encodeURIComponent(id));
}

export function shortenMiddle(value: string, maxLength = 26): string {
  const text = value.trim();
  if (text.length <= maxLength) return text;
  const head = Math.ceil((maxLength - 1) / 2);
  const tail = Math.floor((maxLength - 1) / 2);
  return `${text.slice(0, head)}…${text.slice(text.length - tail)}`;
}

/**
 * 把审计备注解析成结构化字段。
 *
 * 典型输入：`Id=1,登录次数=5045 -> 5046,最后登录=... -> ...`。
 * 只要存在一段无法可靠拆分的文本就返回 null，交由界面按原样展示，
 * 宁可不美化，也不错误改写任何审计证据。
 */
export function parseStructuredRemark(remark: string | null | undefined): RemarkPart[] | null {
  const source = (remark ?? '').trim();
  if (!source || /[\r\n]/.test(source)) return null;
  // 只在逗号/分号后紧跟「短键 + = / :」时拆分，避免把自然语言里的逗号误当字段分隔。
  const segments = source.split(/\s*[,，;；]\s*(?=[^,，;；=:：]{1,32}\s*[=:：])/);
  const parts: RemarkPart[] = [];
  for (const rawSegment of segments) {
    const segment = rawSegment.trim();
    const match = /^([^\s=:：,，;；]{1,32})\s*[=:：]\s*(.+)$/.exec(segment);
    if (!match) return null;
    const label = match[1].trim();
    const rawValue = match[2].trim();
    if (!label || !rawValue || rawValue.startsWith('//')) return null;
    const arrowParts = rawValue.split(/\s*(?:-->|->|=>|→)\s*/);
    if (arrowParts.length === 2) {
      parts.push({
        label,
        before: arrowParts[0].trim(),
        after: arrowParts[1].trim(),
        changed: true,
      });
    } else if (arrowParts.length === 1) {
      parts.push({ label, value: rawValue, changed: false });
    } else {
      return null;
    }
  }
  return parts.length ? parts : null;
}

export function collapseWhitespace(value: string): string {
  return value.replace(/\s+/g, ' ').trim();
}

function formatPartCompact(part: RemarkPart): string {
  if (part.changed) return `${part.label} ${part.before || '—'} → ${part.after || '—'}`;
  return `${part.label}：${part.value ?? ''}`;
}

/** 给事件账本一行用的紧凑摘要；无结构化字段时返回压缩后的原文。 */
export function summarizeRemark(remark: string | null | undefined): string {
  const source = (remark ?? '').trim();
  if (!source) return '';
  const parts = parseStructuredRemark(source);
  if (!parts?.length) return collapseWhitespace(source);
  // 技术性 Id 只在没有其它字段时才展示；其余字段优先展示真正发生变更的项。
  const informative = parts.filter((part) => part.label.toLowerCase() !== 'id');
  const primary = informative.length ? informative : parts;
  const ordered = [
    ...primary.filter((part) => part.changed),
    ...primary.filter((part) => !part.changed),
  ];
  const head = ordered.slice(0, 2).map(formatPartCompact);
  const restCount = ordered.length - head.length;
  return restCount > 0 ? `${head.join(' · ')} …` : head.join(' · ');
}

/** 取名字首字符作为轻量头像占位。 */
export function initialOf(name: string | null | undefined): string {
  const trimmed = (name ?? '').trim();
  if (!trimmed) return '?';
  return (Array.from(trimmed)[0] ?? '?').toUpperCase();
}

export function isTimeOnly(raw: string | null | undefined): boolean {
  return /^\d{1,2}:\d{2}(?::\d{2})?$/.test((raw ?? '').trim());
}

/** 提取显示用时刻：HH:mm 或 HH:mm:ss。 */
export function formatLogTime(raw: string | null | undefined): string {
  const source = (raw ?? '').trim();
  if (!source) return '—';
  if (isTimeOnly(source)) {
    const [hour, minute, second] = source.split(':');
    return `${pad2(Number(hour))}:${pad2(Number(minute))}${second !== undefined ? `:${pad2(Number(second))}` : ''}`;
  }
  const clock = /[T\s](\d{1,2}):(\d{2})(?::(\d{2}))?/.exec(source);
  if (!clock) return source;
  return `${pad2(Number(clock[1]))}:${pad2(Number(clock[2]))}${clock[3] !== undefined ? `:${pad2(Number(clock[3]))}` : ''}`;
}

/** 提取备注时间里的日期部分（含时区偏移的 ISO 也取字面日期，不擅自换时区）。 */
export function dateOfLogTime(raw: string | null | undefined): string {
  const source = (raw ?? '').trim();
  if (!source || isTimeOnly(source)) return '';
  return normalizeIsoDate(source);
}

/** 详情里的时间：今天的后端只给时刻，补上“今天”提示；其余保留完整日期时间。 */
export function formatDetailTime(raw: string | null | undefined, todayLabel: string): string {
  const source = (raw ?? '').trim();
  if (!source) return '—';
  if (isTimeOnly(source)) return `${todayLabel} ${formatLogTime(source)}`;
  const datePart = dateOfLogTime(source);
  if (datePart) return `${datePart} ${formatLogTime(source)}`;
  return source;
}

/** 把列表按自然日分组；服务端对当天记录仅返回 HH:mm:ss，这里归入本地今天。 */
export function groupAuditLogRows(
  rows: AuditLogRow[],
  now: Date = new Date(),
): AuditLogDateGroup[] {
  const todayKey = localDateKey(now);
  const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1);
  const yesterdayKey = localDateKey(yesterday);
  const groups = new Map<string, AuditLogDateGroup>();
  for (const row of rows) {
    const key = dateOfLogTime(row.createTime) || todayKey;
    const [year, month, day] = key.split('-').map(Number);
    let group = groups.get(key);
    if (!group) {
      group = {
        key,
        year,
        month,
        day,
        shortDate: `${pad2(month)}-${pad2(day)}`,
        fullDate: key,
        isCurrentYear: year === now.getFullYear(),
        isToday: key === todayKey,
        isYesterday: key === yesterdayKey,
        rows: [],
      };
      groups.set(key, group);
    }
    group.rows.push(row);
  }
  return Array.from(groups.values());
}

/** 给列表行补上摘要、头像首字与时刻，避免模板里做文本转换。 */
export function toAuditLogRowView(row: AuditLogRow): AuditLogRowView {
  return {
    ...row,
    summary: summarizeRemark(row.remark),
    initial: initialOf(row.userName),
    timeText: formatLogTime(row.createTime),
  };
}

export function groupAuditLogRowViews(
  rows: AuditLogRow[],
  now: Date = new Date(),
): AuditLogDateGroupView[] {
  return groupAuditLogRows(rows, now).map((group) => ({
    ...group,
    rows: group.rows.map(toAuditLogRowView),
  }));
}

/** 生成可复制的事件摘要，字段标题由界面词表传入以跟随语言。 */
export function buildCopySummary(row: AuditLogRow, labels: CopySummaryLabels): string {
  const source =
    [row.createAddress, row.createIP].filter(Boolean).join(' · ') || labels.unknownSource;
  const lines = [
    `${labels.title}: ${row.action || labels.unknownAction}`,
    `${labels.eventId}: ${row.id}`,
    `${labels.time}: ${formatDetailTime(row.createTime, labels.today)}`,
    `${labels.actor}: ${row.userName || labels.unknownUser}`,
    `${labels.category}: ${row.category || labels.unknownCategory}`,
    `${labels.action}: ${row.action || labels.unknownAction}`,
    `${labels.result}: ${row.success ? labels.success : labels.failed}`,
    `${labels.source}: ${source}`,
    row.traceId ? `${labels.trace}: ${row.traceId}` : '',
    `${labels.detail}: ${row.remark || labels.emptyRemark}`,
  ];
  return lines.filter(Boolean).join('\n');
}

/** 把字符串时间格式化为摘要里的 HH:mm；用于概览更新时间等纯展示场景。 */
export function formatClock(date: Date | null | undefined): string {
  if (!date || Number.isNaN(date.getTime())) return '';
  return `${pad2(date.getHours())}:${pad2(date.getMinutes())}`;
}
