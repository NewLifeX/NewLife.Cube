/**
 * AI 工作台纯逻辑：URL 查询解析、配额进度、建议详情归一化、底部动作与 HTML 版本动作。
 * 不依赖 Vue / DOM，页面组件只负责渲染与请求。
 */
import type {
  DataStudioAiSuggestion,
  DataStudioHtmlVersion,
  DataStudioPageDefinition,
  DataStudioPageModel,
  DataStudioQuota,
} from '../api';
import {
  formatDateTime,
  parseDdlSuggestion,
  parseHtmlSuggestion,
  parseJsonObject,
  parseSqlSuggestion,
  versionStatusLabel,
  type MetadataSuggestionColumn,
} from '../datastudio.logic';

/** AI 工作台视图页签。URL 使用相同取值 */
export type AiTab = 'suggestions' | 'generate' | 'versions';

export interface AiQueryState {
  tab: AiTab;
  focusId: number | null;
}

function firstQueryValue(value: unknown): string | undefined {
  if (Array.isArray(value)) return firstQueryValue(value[0]);
  if (typeof value === 'string') return value;
  if (typeof value === 'number') return String(value);
  return undefined;
}

/** 归一 URL 页签取值，未知或缺省时回到 AI 建议 */
export function normalizeAiTab(value: unknown): AiTab {
  const text = (firstQueryValue(value) ?? '').trim().toLowerCase();
  return text === 'generate' || text === 'versions' || text === 'suggestions' ? text : 'suggestions';
}

/** 解析 focus=id，仅接受正整数 */
export function parseFocusId(value: unknown): number | null {
  const text = firstQueryValue(value)?.trim();
  if (!text || !/^\d+$/.test(text)) return null;
  const id = Number(text);
  return Number.isSafeInteger(id) && id > 0 ? id : null;
}

/** 读取 AI 工作台 URL 查询：tab 定位页签，focus 选中建议 */
export function readAiQuery(query: Record<string, unknown>): AiQueryState {
  return { tab: normalizeAiTab(query.tab), focusId: parseFocusId(query.focus) };
}

/** 实体编号比较：接口可能返回数字或字符串 */
export function sameId(a: unknown, b: unknown): boolean {
  if (a === null || a === undefined || b === null || b === undefined) return false;
  return String(a) === String(b);
}

export interface QuotaMeterView {
  label: string;
  valueText: string;
  percent: number;
  low: boolean;
  unlimited: boolean;
  remaining: number;
  limit: number;
}

export interface QuotaView {
  known: boolean;
  day: QuotaMeterView;
  minute: QuotaMeterView;
  exhausted: boolean;
}

function clampPercent(value: number): number {
  if (!Number.isFinite(value)) return 0;
  return Math.min(100, Math.max(0, Math.round(value)));
}

function quotaMeter(label: string, limit: number | undefined, remaining: number | undefined, lowThreshold: number): QuotaMeterView {
  const total = Number(limit);
  const remain = Number(remaining);
  if (!Number.isFinite(total) || !Number.isFinite(remain)) {
    return { label, valueText: '—', percent: 0, low: false, unlimited: false, remaining: -1, limit: 0 };
  }
  if (total <= 0 || remain < 0) {
    return { label, valueText: '不限', percent: 100, low: false, unlimited: true, remaining: -1, limit: total };
  }
  const safeRemain = Math.max(0, remain);
  return {
    label,
    valueText: `${safeRemain} / ${total}`,
    percent: clampPercent((safeRemain / Math.max(1, total)) * 100),
    low: safeRemain <= lowThreshold,
    unlimited: false,
    remaining: safeRemain,
    limit: total,
  };
}

/** 把 GET quota 的日/分钟额度转为进度条模型。0 或负数剩余表示不限 */
export function quotaView(quota: DataStudioQuota | null | undefined): QuotaView {
  if (!quota) {
    return {
      known: false,
      day: quotaMeter('今日剩余', undefined, undefined, 20),
      minute: quotaMeter('每分钟剩余', undefined, undefined, 2),
      exhausted: false,
    };
  }
  const day = quotaMeter('今日剩余', quota.perDay, quota.dayRemaining, 20);
  const minute = quotaMeter('每分钟剩余', quota.perMinute, quota.minuteRemaining, 2);
  return {
    known: true,
    day,
    minute,
    exhausted: (!day.unlimited && day.remaining <= 0) || (!minute.unlimited && minute.remaining <= 0),
  };
}

/** 生成按钮底部提示：消耗一次配额与今日剩余 */
export function generationQuotaHint(
  quota: DataStudioQuota | null | undefined,
  hasTarget: boolean,
  noTargetText: string,
): string {
  if (!hasTarget) return noTargetText;
  const view = quotaView(quota);
  if (!view.known) return '本次生成消耗 1 次 · 配额未知';
  if (view.exhausted) return '配额已用尽，请稍后再试';
  const remainText = view.day.unlimited ? '今日不限' : `今日剩余 ${view.day.remaining} / ${view.day.limit}`;
  return `本次生成消耗 1 次 · ${remainText}`;
}

/** 今日或每分钟剩余额度耗尽时禁用生成 */
export function quotaExhausted(quota: DataStudioQuota | null | undefined): boolean {
  return quotaView(quota).exhausted;
}

export type SuggestionKind = 'metadata' | 'sql' | 'html' | 'ddl';
export type UiTone = 'primary' | 'success' | 'warning' | 'danger' | 'info';

/** 归一建议类型，未知类型返回空串 */
export function normalizeSuggestionKind(kind: string | null | undefined): SuggestionKind | '' {
  const text = (kind || '').trim().toLowerCase();
  return text === 'metadata' || text === 'sql' || text === 'html' || text === 'ddl' ? text : '';
}

/** 建议类型对应的语义色调（图标与标签共用） */
export function suggestionKindTone(kind: string | null | undefined): UiTone {
  switch (normalizeSuggestionKind(kind)) {
    case 'sql':
      return 'primary';
    case 'html':
      return 'success';
    case 'ddl':
      return 'warning';
    case 'metadata':
      return 'info';
    default:
      return 'info';
  }
}

export interface MetadataFlagView {
  label: string;
  on: boolean;
}

/** 元数据字段的展示配置：五个展示位始终给出开关状态，其余仅在建议出现时列出 */
export function metadataColumnFlags(column: MetadataSuggestionColumn): MetadataFlagView[] {
  const flags: MetadataFlagView[] = [
    { label: '列表', on: !!column.showInList },
    { label: '搜索', on: !!column.showInSearch },
    { label: '新增', on: !!column.showInAddForm },
    { label: '编辑', on: !!column.showInEditForm },
    { label: '详情', on: !!column.showInDetailForm },
  ];
  if (column.itemType) flags.push({ label: `控件 ${column.itemType}`, on: true });
  if (column.width) flags.push({ label: `宽 ${column.width}`, on: true });
  if (column.dataSource) flags.push({ label: '数据源', on: true });
  return flags;
}

export interface SqlParameterView {
  name: string;
  label: string;
  type: string;
  required: boolean;
  defaultText?: string;
  description?: string;
}

export interface SqlFieldView {
  name: string;
  label: string;
  type?: string;
}

export interface SqlSuggestionView {
  sql: string;
  notes: string;
  parameters: SqlParameterView[];
  fields: SqlFieldView[];
}

function asRecord(value: unknown): Record<string, unknown> | null {
  return value && typeof value === 'object' && !Array.isArray(value) ? (value as Record<string, unknown>) : null;
}

function textOf(value: unknown): string {
  return typeof value === 'string' ? value.trim() : typeof value === 'number' && Number.isFinite(value) ? String(value) : '';
}

function truthyFlag(value: unknown): boolean {
  if (typeof value === 'boolean') return value;
  if (typeof value === 'number') return value !== 0;
  if (typeof value === 'string') return value.trim().toLowerCase() === 'true' || value.trim() === '1';
  return false;
}

/** 解析 SQL 建议结果，把参数与字段的 JSON 数组归一为可渲染模型 */
export function parseSqlSuggestionView(resultJson: string | null | undefined): SqlSuggestionView {
  const parsed = parseSqlSuggestion(resultJson);
  const parameters: SqlParameterView[] = [];
  for (const raw of parsed.parameters) {
    const record = asRecord(raw);
    if (!record) {
      const name = textOf(raw);
      if (name) parameters.push({ name, label: name, type: 'String', required: false });
      continue;
    }
    const name = textOf(record.name);
    if (!name) continue;
    const parameter: SqlParameterView = {
      name,
      label: textOf(record.label) || textOf(record.displayName) || name,
      type: textOf(record.type) || 'String',
      required: truthyFlag(record.required),
    };
    const defaultValue = record.default;
    if (
      defaultValue !== null &&
      defaultValue !== undefined &&
      (typeof defaultValue === 'string' || typeof defaultValue === 'number' || typeof defaultValue === 'boolean')
    ) {
      parameter.defaultText = String(defaultValue);
    }
    const description = textOf(record.description);
    if (description) parameter.description = description;
    parameters.push(parameter);
  }

  const fields: SqlFieldView[] = [];
  for (const raw of parsed.fields) {
    const record = asRecord(raw);
    if (!record) {
      const name = textOf(raw);
      if (name) fields.push({ name, label: name });
      continue;
    }
    const name = textOf(record.name);
    if (!name) continue;
    const field: SqlFieldView = { name, label: textOf(record.label) || textOf(record.displayName) || name };
    const type = textOf(record.type) || textOf(record.typeName);
    if (type) field.type = type;
    fields.push(field);
  }

  return { sql: parsed.sql || '', notes: parsed.notes || '', parameters, fields };
}

export interface HtmlSuggestionView {
  html: string;
  notes: string;
  allowList: string[];
}

/** 解析 HTML 建议结果，兼容未来可能的 suggest 白名单字段 allowList/allow */
export function parseHtmlSuggestionView(resultJson: string | null | undefined): HtmlSuggestionView {
  const parsed = parseHtmlSuggestion(resultJson);
  const root = parseJsonObject(resultJson);
  const rawList = Array.isArray(root.allowList) ? root.allowList : Array.isArray(root.allow) ? root.allow : [];
  const allowList = rawList.filter((item): item is string => typeof item === 'string' && item.length > 0);
  return { html: parsed.html || '', notes: parsed.notes || '', allowList };
}

export interface DdlSuggestionView {
  tableName: string;
  summary: string;
  statements: string[];
  rollback: string[];
  databaseName: string;
  dbType: string;
}

/** 解析 DDL 建议结果，补上后端实际字段 databaseName/dbType */
export function parseDdlSuggestionView(resultJson: string | null | undefined): DdlSuggestionView {
  const parsed = parseDdlSuggestion(resultJson);
  const root = parseJsonObject(resultJson);
  return {
    tableName: parsed.tableName || '',
    summary: parsed.summary || '',
    statements: parsed.statements,
    rollback: parsed.rollback,
    databaseName: textOf(root.databaseName) || '',
    dbType: parsed.dbType || textOf(root.dbType) || '',
  };
}

/** 展示用 DDL 文本：去掉句尾分号后按语句分隔，最后补一个分号 */
export function joinDdlStatements(statements: readonly string[] | null | undefined): string {
  const cleaned = (statements ?? [])
    .map((item) => String(item ?? '').trim().replace(/;+\s*$/, ''))
    .filter(Boolean);
  return cleaned.length ? `${cleaned.join(';\n\n')};` : '';
}

export type SuggestionFooterAction =
  | 'reject'
  | 'accept'
  | 'execute-ddl'
  | 'goto-generate'
  | 'goto-versions'
  | 'goto-tables'
  | 'goto-queries';

export interface SuggestionFooterModel {
  note: string;
  actions: SuggestionFooterAction[];
  acceptLabel?: string;
}

/** 按类型给出接受按钮文案 */
export function acceptActionLabel(kind: string | null | undefined): string {
  switch (normalizeSuggestionKind(kind)) {
    case 'sql':
      return '接受草稿';
    case 'html':
      return '创建草稿版本';
    case 'ddl':
      return '审批通过';
    default:
      return '接受建议';
  }
}

/** 接受成功后的提示，强调仍需人工完成下一步 */
export function acceptSuccessMessage(kind: string | null | undefined): string {
  switch (normalizeSuggestionKind(kind)) {
    case 'sql':
      return 'SQL 草稿已写入停用查询，请人工复核后启用';
    case 'html':
      return '已创建 HTML 草稿版本，仍需人工审批与发布';
    case 'ddl':
      return 'DDL 草稿已审批，请确认后再执行';
    default:
      return '已接受元数据建议';
  }
}

const PENDING_NOTES: Record<SuggestionKind, string> = {
  metadata: '接受后更新字段展示配置，不改动物理表结构。',
  sql: '接受后只写入停用的查询草稿，不会自动启用或发布。',
  html: '接受后创建草稿版本，仍需人工审批与发布。',
  ddl: '审批不等于执行：还需单独执行 DDL 并二次确认，执行前自动备份。',
};

/** 建议详情底部提示与按钮：随类型和状态变化 */
export function suggestionFooter(
  suggestion: Pick<DataStudioAiSuggestion, 'kind' | 'status'> | null | undefined,
): SuggestionFooterModel {
  if (!suggestion) return { note: '', actions: [] };
  const kind = normalizeSuggestionKind(suggestion.kind);
  const status = (suggestion.status || '').trim().toLowerCase();
  if (status === 'pending') {
    return {
      note: (kind && PENDING_NOTES[kind]) || '接受后才会写入，仍需人工确认。',
      actions: ['reject', 'accept'],
      acceptLabel: acceptActionLabel(kind),
    };
  }
  if (status === 'accepted') {
    if (kind === 'ddl') {
      return { note: '已审批通过，尚未执行。执行前自动备份表结构与回滚语句。', actions: ['execute-ddl'] };
    }
    if (kind === 'sql') return { note: 'SQL 已写入停用草稿，不会自动启用或发布。', actions: ['goto-queries'] };
    if (kind === 'html') return { note: '草稿版本已创建，仍需人工审批与发布。', actions: ['goto-versions'] };
    if (kind === 'metadata') {
      return { note: '字段展示配置已更新，可到数据表字段抽屉继续调整。', actions: ['goto-tables'] };
    }
    return { note: '建议已接受。', actions: [] };
  }
  if (status === 'executed') {
    return { note: 'DDL 已执行并生成备份，请前往数据表登记新表结构。', actions: ['goto-tables'] };
  }
  if (status === 'rejected') {
    return { note: '已驳回的建议不会写入任何数据，也不会消耗配额。', actions: ['goto-generate'] };
  }
  if (status === 'failed') {
    return { note: '执行失败，未完成物理变更。请查看错误信息并重新生成或联系管理员。', actions: [] };
  }
  return { note: '', actions: [] };
}

/** HTML 版本状态文案：草稿在列表中明确提示待审批 */
export function versionDisplayLabel(status: string | null | undefined): string {
  return (status || '').trim().toLowerCase() === 'draft' ? '草稿 · 待审批' : versionStatusLabel(status);
}

export type VersionRowAction = 'approve' | 'reject' | 'publish' | 'rollback';

/** 版本行可用操作：草稿可审批/驳回；已审批可发布，或回滚到早于当前发布的版本 */
export function versionRowActions(
  row: Pick<DataStudioHtmlVersion, 'status' | 'published' | 'version'>,
  publishedVersion: number | null,
): VersionRowAction[] {
  const status = (row.status || '').trim().toLowerCase();
  if (status === 'draft') return ['approve', 'reject'];
  if (status === 'approved' && !row.published) {
    const version = Number(row.version);
    if (publishedVersion !== null && Number.isFinite(publishedVersion) && version < publishedVersion) return ['rollback'];
    return ['publish'];
  }
  return [];
}

/** 当前已发布版本号：优先已发布行，其次页面上的 publishedVersion */
export function currentPublishedVersion(
  page: { publishedVersion?: number | string | null } | null | undefined,
  versions: readonly DataStudioHtmlVersion[],
): number | null {
  const published = versions.find((item) => item.published);
  if (published) {
    const version = Number(published.version);
    return Number.isFinite(version) && version > 0 ? version : null;
  }
  const fallback = Number(page?.publishedVersion);
  return Number.isFinite(fallback) && fallback > 0 ? fallback : null;
}

export interface VersionActorView {
  name: string;
  time: string;
}

/** 版本行「审批 / 创建」列：已审批（含驳回）显示审批人与时间，否则显示创建人与时间 */
export function versionActor(
  row: Pick<DataStudioHtmlVersion, 'approvedBy' | 'approvedTime' | 'createUser' | 'createTime'>,
): VersionActorView {
  if (row.approvedBy) return { name: row.approvedBy, time: formatDateTime(row.approvedTime) };
  return { name: row.createUser || '—', time: formatDateTime(row.createTime) };
}

/** 版本按版本号倒序，不修改入参 */
export function sortVersionRows(versions: readonly DataStudioHtmlVersion[]): DataStudioHtmlVersion[] {
  return [...versions].sort((a, b) => Number(b.version) - Number(a.version));
}

export interface QueryOptionView {
  name: string;
  label: string;
}

/** 新建草稿的动作白名单：只列出页面已启用的查询（页面定义接口已按启用与权限过滤） */
export function draftQueryOptions(definition: DataStudioPageDefinition | null | undefined): QueryOptionView[] {
  const queries = (definition?.queries ?? []) as Array<DataStudioPageModel & { enable?: boolean | null }>;
  return queries
    .filter((query) => query.enable !== false)
    .map((query) => {
      const name = typeof query.name === 'string' ? query.name : '';
      return { name, label: (typeof query.displayName === 'string' && query.displayName) || name };
    })
    .filter((query) => query.name.length > 0);
}

/** Element Plus 确认框/输入框取消时以 cancel/close 拒绝 */
export function isDialogDismissed(error: unknown): boolean {
  return error === 'cancel' || error === 'close';
}
