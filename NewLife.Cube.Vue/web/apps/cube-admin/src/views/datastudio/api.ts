/**
 * 数据工坊接口适配层。请求统一走框架 request，请求体类型引用生成的 OpenAPI 契约。
 */
import { request } from '@newlifex/cube-vue/core/utils/request';
import { unwrapApiData } from '@newlifex/cube-vue/core/utils/response';
import type { components as BaseComponents } from '@newlifex/cube/openapi/base';

type Schemas = BaseComponents['schemas'];

export type DataStudioAiSuggestion = Schemas['StudioAiSuggestionModel'];
export type DataStudioPage = Schemas['StudioPage'];
export type DataStudioQuery = Schemas['StudioQuery'];
export type StudioTable = Schemas['StudioTable'];
export type StudioColumn = Schemas['StudioColumn'];
export type StudioDatabase = Schemas['StudioDatabase'];
export type StudioPage = Schemas['StudioPage'];
export type StudioQuery = Schemas['StudioQuery'];
type GeneratedQueryResult = Schemas['DataStudioQueryResult'];
/** 生成器把 Object 值字典映射为 never，这里按运行时实际返回的行结构修正 */
export type DataStudioQueryResult = Omit<GeneratedQueryResult, 'rows'> & {
  rows?: Record<string, unknown>[] | null;
};
export type DataStudioQueryField = Schemas['DataStudioQueryField'];
export type DataStudioQueryRunRequest = Schemas['DataStudioQueryRunRequest'];
export type DataStudioAiAcceptRequest = Schemas['DataStudioAiAcceptRequest'];
export type DataStudioAiMetadataRequest = Schemas['DataStudioAiMetadataRequest'];
export type DataStudioAiSqlRequest = Schemas['DataStudioAiSqlRequest'];
export type DataStudioAiHtmlRequest = Schemas['DataStudioAiHtmlRequest'];
export type DataStudioAiDdlRequest = Schemas['DataStudioAiDdlRequest'];
export type DataStudioHtmlDraftRequest = Schemas['DataStudioHtmlDraftRequest'];
export type DataStudioHtmlVersionRequest = Schemas['DataStudioHtmlVersionRequest'];
export type DataStudioHtmlRemarkRequest = Schemas['DataStudioHtmlRemarkRequest'];

export interface DataStudioPageModel {
  fields?: DataStudioQueryField[];
  parameters?: DataStudioQueryParameterDef[];
  name: string;
  displayName?: string;
  id?: number | string;
  maxRows?: number;
  timeout?: number;
  cacheSeconds?: number;
}

export type DataStudioQueryDef = DataStudioPageModel;

export interface DataStudioQueryParameterDef {
  name: string;
  label?: string;
  type?: string;
  required?: boolean;
  default?: unknown;
  description?: string;
}

export interface DataStudioWidget {
  query: string;
  type?: 'table' | 'stat' | 'bar' | 'line' | 'pie' | string;
  title?: string;
  x?: string;
  y?: string | string[];
  columns?: string[];
  unit?: string;
  span?: number;
}

export interface DataStudioLayout {
  widgets?: DataStudioWidget[];
}

export interface DataStudioPageDefinition {
  code: string;
  name?: string;
  displayName?: string;
  kind?: string;
  route?: string;
  layout?: DataStudioLayout | null;
  publishedVersion?: number;
  queries?: DataStudioPageModel[];
}

export interface DataStudioHtmlRuntime {
  code: string;
  name?: string;
  displayName?: string;
  version: number;
  content: string;
  actionAllowList: string[];
  layout?: unknown;
}

export interface DataStudioHtmlVersion {
  id: number | string;
  version: number;
  status: 'Draft' | 'Approved' | 'Rejected' | string;
  content: string;
  actionAllowList: string[];
  approvedBy?: string | null;
  approvedTime?: string | null;
  remark?: string | null;
  createUser?: string | null;
  createTime?: string | null;
  updateTime?: string | null;
  published: boolean;
}

export interface DataStudioQuota {
  perMinute: number;
  perDay: number;
  minuteUsed: number;
  dayUsed: number;
  minuteRemaining: number;
  dayRemaining: number;
}

export interface DataStudioList<T> {
  data: T[];
  total: number;
}

export interface DataStudioOverviewDatabase {
  id: number;
  name?: string;
  displayName?: string;
  isManual?: boolean;
  dbType?: string;
  enable?: boolean;
  tableCount?: number;
  enabledTableCount?: number;
  updateTime?: string;
}

export interface DataStudioOverviewTable {
  id: number;
  name?: string;
  displayName?: string;
  tableName?: string;
  databaseId?: number;
  databaseName?: string;
  enable?: boolean;
  columnCount?: number;
  enabledColumnCount?: number;
  hasRowFilter?: boolean;
  updateTime?: string;
}

export interface DataStudioOverviewPage {
  id: number;
  code?: string;
  name?: string;
  displayName?: string;
  kind?: string;
  enable?: boolean;
  queryCount?: number;
  publishedVersion?: number;
  updateTime?: string;
}

export interface DataStudioOverviewSuggestion {
  id: number;
  kind?: string;
  targetId?: number;
  targetName?: string;
  status?: string;
  model?: string;
  createUser?: string;
  createTime?: string;
  prompt?: string;
}

export interface DataStudioOverviewQuery {
  id: number;
  pageId?: number;
  pageCode?: string;
  pageDisplayName?: string;
  name?: string;
  displayName?: string;
  enable?: boolean;
  updateTime?: string;
}

export interface DataStudioOverviewVersion {
  id: number;
  pageId?: number;
  pageCode?: string;
  pageDisplayName?: string;
  version?: number;
  status?: string;
  createUser?: string;
  createTime?: string;
  remark?: string;
}

export interface DataStudioOverviewRecent {
  type?: string;
  title?: string;
  description?: string;
  time?: string;
  link?: string;
}

export interface DataStudioWorkbenchOverview {
  databaseCount?: number;
  manualDatabaseCount?: number;
  tableCount?: number;
  enabledTableCount?: number;
  pageCount?: number;
  queryPageCount?: number;
  dashboardPageCount?: number;
  customPageCount?: number;
  pendingSuggestionCount?: number;
  pendingMetadataCount?: number;
  pendingSqlCount?: number;
  pendingHtmlCount?: number;
  pendingDdlCount?: number;
  databases?: DataStudioOverviewDatabase[];
  tables?: DataStudioOverviewTable[];
  pages?: DataStudioOverviewPage[];
  pendingSuggestions?: DataStudioOverviewSuggestion[];
  disabledQueries?: DataStudioOverviewQuery[];
  pendingVersions?: DataStudioOverviewVersion[];
  recents?: DataStudioOverviewRecent[];
}

export interface DataStudioConnectionTestResult {
  success?: boolean;
  elapsedMs?: number;
  message?: string;
}

export const dataStudioApi = {
  databases: '/api/DataStudio/StudioDatabase',
  tables: '/api/DataStudio/StudioTable',
  columns: '/api/DataStudio/StudioColumn',
  queries: '/api/DataStudio/StudioQuery',
  pages: '/api/DataStudio/StudioPage',
  ai: '/api/DataStudio/Ai',
  workbench: '/api/DataStudio/Workbench',
} as const;

/** 读取集合（实体控制器或兼容 /meta 的接口），返回列表与总数 */
export async function fetchCollection<T>(
  endpoint: string,
  params: Record<string, unknown> = {},
): Promise<DataStudioList<T>> {
  return fetchEntityList<T>(endpoint, params);
}

/** 新增实体 */
export async function createEntity<T>(endpoint: string, payload: Record<string, unknown>): Promise<T> {
  const response = await request({ url: endpoint, method: 'post', data: payload });
  return unwrapApiData<T>(response) as T;
}

/** 修改实体 */
export async function updateEntity<T>(endpoint: string, id: number | string, payload: Record<string, unknown>): Promise<T> {
  const response = await request({
    url: `${endpoint}/${encodeURIComponent(String(id))}`,
    method: 'put',
    data: payload,
  });
  return unwrapApiData<T>(response) as T;
}

/** 删除实体 */
export async function deleteEntity(endpoint: string, id: number | string): Promise<void> {
  await request({ url: `${endpoint}/${encodeURIComponent(String(id))}`, method: 'delete' });
}

/** 读取工作台概览 */
export async function fetchWorkbenchOverview(): Promise<DataStudioWorkbenchOverview> {
  const response = await request({ url: `${dataStudioApi.workbench}/overview`, method: 'get' });
  return (unwrapApiData<DataStudioWorkbenchOverview>(response) ?? {}) as DataStudioWorkbenchOverview;
}

/** 测试数据连接可用性 */
export async function testDatabaseConnection(id: number | string): Promise<DataStudioConnectionTestResult> {
  const response = await request({ url: `${dataStudioApi.databases}/${encodeURIComponent(String(id))}/test`, method: 'post' });
  return (unwrapApiData<DataStudioConnectionTestResult>(response) ?? {}) as DataStudioConnectionTestResult;
}

function asList<T>(response: unknown): DataStudioList<T> {
  const data = (unwrapApiData<T[]>(response) ?? []) as T[];
  const page = (response as { page?: { totalCount?: unknown } } | null)?.page;
  const total = Number(page?.totalCount);
  return { data: Array.isArray(data) ? data : [], total: Number.isFinite(total) ? total : data.length };
}

/** 从错误对象提取可读消息（请求层已统一提示，此处只用于页面内联错误） */
export function errorMessage(error: unknown): string {
  if (!error) return '操作失败';
  const anyError = error as {
    response?: { data?: { message?: string } };
    data?: { message?: string };
    message?: string;
  };
  return anyError.response?.data?.message || anyError.data?.message || anyError.message || '操作失败';
}

export async function fetchEntityList<T>(
  endpoint: string,
  params: Record<string, unknown> = {},
): Promise<DataStudioList<T>> {
  const response = await request({
    url: endpoint,
    method: 'get',
    params: { pageIndex: 1, pageSize: 500, ...params },
  });
  return asList<T>(response);
}

export async function fetchAiSuggestions(params: {
  kind?: string;
  status?: string;
  targetId?: number;
  pageIndex?: number;
  pageSize?: number;
} = {}): Promise<DataStudioList<DataStudioAiSuggestion>> {
  const response = await request({ url: '/api/DataStudio/Ai', method: 'get', params });
  return asList<DataStudioAiSuggestion>(response);
}

export async function fetchAiQuota(): Promise<DataStudioQuota> {
  const response = await request({ url: '/api/DataStudio/Ai/quota', method: 'get' });
  return unwrapApiData<DataStudioQuota>(response) ?? { perMinute: 0, perDay: 0, minuteUsed: 0, dayUsed: 0, minuteRemaining: 0, dayRemaining: 0 };
}

export async function suggestMetadata(payload: DataStudioAiMetadataRequest): Promise<DataStudioAiSuggestion> {
  const response = await request({ url: '/api/DataStudio/Ai/metadata', method: 'post', data: payload });
  return unwrapApiData<DataStudioAiSuggestion>(response) as DataStudioAiSuggestion;
}

export async function suggestSql(payload: DataStudioAiSqlRequest): Promise<DataStudioAiSuggestion> {
  const response = await request({ url: '/api/DataStudio/Ai/sql', method: 'post', data: payload });
  return unwrapApiData<DataStudioAiSuggestion>(response) as DataStudioAiSuggestion;
}

export async function suggestHtml(payload: DataStudioAiHtmlRequest): Promise<DataStudioAiSuggestion> {
  const response = await request({ url: '/api/DataStudio/Ai/html', method: 'post', data: payload });
  return unwrapApiData<DataStudioAiSuggestion>(response) as DataStudioAiSuggestion;
}

export async function suggestDdl(payload: DataStudioAiDdlRequest): Promise<DataStudioAiSuggestion> {
  const response = await request({ url: '/api/DataStudio/Ai/ddl', method: 'post', data: payload });
  return unwrapApiData<DataStudioAiSuggestion>(response) as DataStudioAiSuggestion;
}

export async function acceptAiSuggestion(
  id: number | string,
  options?: DataStudioAiAcceptRequest,
): Promise<DataStudioAiSuggestion> {
  const response = await request({
    url: `/api/DataStudio/Ai/${encodeURIComponent(String(id))}/accept`,
    method: 'post',
    data: options ?? {},
  });
  return unwrapApiData<DataStudioAiSuggestion>(response) as DataStudioAiSuggestion;
}

export async function rejectAiSuggestion(id: number | string, remark?: string): Promise<DataStudioAiSuggestion> {
  const response = await request({
    url: `/api/DataStudio/Ai/${encodeURIComponent(String(id))}/reject`,
    method: 'post',
    data: { remark } satisfies DataStudioAiRemarkPayload,
  });
  return unwrapApiData<DataStudioAiSuggestion>(response) as DataStudioAiSuggestion;
}

export interface DataStudioAiRemarkPayload {
  remark?: string;
}

export async function executeDdl(id: number | string): Promise<DataStudioAiSuggestion> {
  const response = await request({
    url: `/api/DataStudio/Ddl/${encodeURIComponent(String(id))}/execute`,
    method: 'post',
  });
  return unwrapApiData<DataStudioAiSuggestion>(response) as DataStudioAiSuggestion;
}

export async function fetchPageDefinition(code: string): Promise<DataStudioPageDefinition> {
  const response = await request({
    url: `/api/DataStudio/Page/${encodeURIComponent(code)}`,
    method: 'get',
  });
  return (unwrapApiData<DataStudioPageDefinition>(response) ?? { code }) as DataStudioPageDefinition;
}

export async function runQuery(
  pageCode: string,
  queryName: string,
  payload: DataStudioQueryRunRequest,
): Promise<DataStudioQueryResult> {
  const response = await request({
    url: `/api/DataStudio/Query/${encodeURIComponent(pageCode)}/${encodeURIComponent(queryName)}/run`,
    method: 'post',
    data: payload,
  });
  const result = unwrapApiData<DataStudioQueryResult>(response);
  if (!result) throw new Error('查询返回为空');
  return result;
}

export async function fetchHtmlRuntime(pageCode: string): Promise<DataStudioHtmlRuntime> {
  const response = await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/runtime`,
    method: 'get',
  });
  return unwrapApiData<DataStudioHtmlRuntime>(response) as DataStudioHtmlRuntime;
}

export async function fetchHtmlVersions(pageCode: string): Promise<DataStudioHtmlVersion[]> {
  const response = await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/versions`,
    method: 'get',
  });
  return (unwrapApiData<DataStudioHtmlVersion[]>(response) ?? []) as DataStudioHtmlVersion[];
}

export async function createHtmlDraft(
  pageCode: string,
  payload: DataStudioHtmlDraftRequest,
): Promise<DataStudioHtmlVersion> {
  const response = await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/versions`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<DataStudioHtmlVersion>(response) as DataStudioHtmlVersion;
}

export async function approveHtmlVersion(
  pageCode: string,
  version: number,
  remark?: string,
): Promise<DataStudioHtmlVersion> {
  const payload: DataStudioHtmlRemarkRequest = { remark };
  const response = await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/versions/${version}/approve`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<DataStudioHtmlVersion>(response) as DataStudioHtmlVersion;
}

export async function rejectHtmlVersion(
  pageCode: string,
  version: number,
  remark?: string,
): Promise<DataStudioHtmlVersion> {
  const payload: DataStudioHtmlRemarkRequest = { remark };
  const response = await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/versions/${version}/reject`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<DataStudioHtmlVersion>(response) as DataStudioHtmlVersion;
}

export async function publishHtmlVersion(
  pageCode: string,
  version: number,
): Promise<DataStudioHtmlVersion> {
  const payload: DataStudioHtmlVersionRequest = { version };
  const response = await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/publish`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<DataStudioHtmlVersion>(response) as DataStudioHtmlVersion;
}

export async function rollbackHtmlVersion(
  pageCode: string,
  version: number,
): Promise<DataStudioHtmlVersion> {
  const payload: DataStudioHtmlVersionRequest = { version };
  const response = await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/rollback`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<DataStudioHtmlVersion>(response) as DataStudioHtmlVersion;
}

export async function offlineHtmlPage(pageCode: string): Promise<void> {
  await request({
    url: `/api/DataStudio/Html/${encodeURIComponent(pageCode)}/offline`,
    method: 'post',
  });
}
