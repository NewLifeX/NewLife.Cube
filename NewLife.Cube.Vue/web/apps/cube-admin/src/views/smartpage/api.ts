/**
 * 魔方智页接口适配层。请求统一走框架 request，请求体类型引用生成的 OpenAPI 契约。
 */
import { request } from '@newlifex/cube-vue/core/utils/request';
import { unwrapApiData } from '@newlifex/cube-vue/core/utils/response';
import type { components as BaseComponents } from '@newlifex/cube/openapi/base';

type Schemas = BaseComponents['schemas'];

export type SmartPageAiSuggestion = Schemas['ModelAiSuggestionModel'];
export type SmartPagePage = Schemas['ModelPage'];
export type SmartPageQuery = Schemas['ModelQuery'];
export type SmartPageTable = Schemas['ModelTable'];
export type SmartPageColumn = Schemas['ModelColumn'];
export type SmartPageDatabase = Schemas['ModelDatabase'];
type GeneratedQueryResult = Schemas['SmartPageQueryResult'];
/** 生成器把 Object 值字典映射为 never，这里按运行时实际返回的行结构修正 */
export type SmartPageQueryResult = Omit<GeneratedQueryResult, 'rows'> & {
  rows?: Record<string, unknown>[] | null;
};
export type SmartPageQueryField = Schemas['SmartPageQueryField'];
export type SmartPageQueryRunRequest = Schemas['SmartPageQueryRunRequest'];
export type SmartPageAiAcceptRequest = Schemas['SmartPageAiAcceptRequest'];
export type SmartPageAiMetadataRequest = Schemas['SmartPageAiMetadataRequest'];
export type SmartPageAiSqlRequest = Schemas['SmartPageAiSqlRequest'];
export type SmartPageAiHtmlRequest = Schemas['SmartPageAiHtmlRequest'];
export type SmartPageAiDdlRequest = Schemas['SmartPageAiDdlRequest'];
export type SmartPageHtmlDraftRequest = Schemas['SmartPageHtmlDraftRequest'];
export type SmartPageHtmlVersionRequest = Schemas['SmartPageHtmlVersionRequest'];
export type SmartPageHtmlRemarkRequest = Schemas['SmartPageHtmlRemarkRequest'];

export interface SmartPagePageModel {
  fields?: SmartPageQueryField[];
  parameters?: SmartPageQueryParameterDef[];
  name: string;
  displayName?: string;
  id?: number | string;
  maxRows?: number;
  timeout?: number;
  cacheSeconds?: number;
}

export type SmartPageQueryDef = SmartPagePageModel;

export interface SmartPageQueryParameterDef {
  name: string;
  label?: string;
  type?: string;
  required?: boolean;
  default?: unknown;
  description?: string;
}

export interface SmartPageWidget {
  query: string;
  type?: 'table' | 'stat' | 'bar' | 'line' | 'pie' | string;
  title?: string;
  x?: string;
  y?: string | string[];
  columns?: string[];
  unit?: string;
  span?: number;
}

export interface SmartPageLayout {
  widgets?: SmartPageWidget[];
}

export interface SmartPagePageDefinition {
  code: string;
  name?: string;
  displayName?: string;
  kind?: string;
  route?: string;
  layout?: SmartPageLayout | null;
  publishedVersion?: number;
  queries?: SmartPagePageModel[];
}

export interface SmartPageHtmlRuntime {
  code: string;
  name?: string;
  displayName?: string;
  version: number;
  content: string;
  actionAllowList: string[];
  layout?: unknown;
}

export interface SmartPageHtmlVersion {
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

export interface SmartPageQuota {
  perMinute: number;
  perDay: number;
  minuteUsed: number;
  dayUsed: number;
  minuteRemaining: number;
  dayRemaining: number;
}

export interface SmartPageList<T> {
  data: T[];
  total: number;
}

function asList<T>(response: unknown): SmartPageList<T> {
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
): Promise<SmartPageList<T>> {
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
} = {}): Promise<SmartPageList<SmartPageAiSuggestion>> {
  const response = await request({ url: '/api/SmartPage/Ai', method: 'get', params });
  return asList<SmartPageAiSuggestion>(response);
}

export async function fetchAiQuota(): Promise<SmartPageQuota> {
  const response = await request({ url: '/api/SmartPage/Ai/quota', method: 'get' });
  return unwrapApiData<SmartPageQuota>(response) ?? { perMinute: 0, perDay: 0, minuteUsed: 0, dayUsed: 0, minuteRemaining: 0, dayRemaining: 0 };
}

export async function suggestMetadata(payload: SmartPageAiMetadataRequest): Promise<SmartPageAiSuggestion> {
  const response = await request({ url: '/api/SmartPage/Ai/metadata', method: 'post', data: payload });
  return unwrapApiData<SmartPageAiSuggestion>(response) as SmartPageAiSuggestion;
}

export async function suggestSql(payload: SmartPageAiSqlRequest): Promise<SmartPageAiSuggestion> {
  const response = await request({ url: '/api/SmartPage/Ai/sql', method: 'post', data: payload });
  return unwrapApiData<SmartPageAiSuggestion>(response) as SmartPageAiSuggestion;
}

export async function suggestHtml(payload: SmartPageAiHtmlRequest): Promise<SmartPageAiSuggestion> {
  const response = await request({ url: '/api/SmartPage/Ai/html', method: 'post', data: payload });
  return unwrapApiData<SmartPageAiSuggestion>(response) as SmartPageAiSuggestion;
}

export async function suggestDdl(payload: SmartPageAiDdlRequest): Promise<SmartPageAiSuggestion> {
  const response = await request({ url: '/api/SmartPage/Ai/ddl', method: 'post', data: payload });
  return unwrapApiData<SmartPageAiSuggestion>(response) as SmartPageAiSuggestion;
}

export async function acceptAiSuggestion(
  id: number | string,
  options?: SmartPageAiAcceptRequest,
): Promise<SmartPageAiSuggestion> {
  const response = await request({
    url: `/api/SmartPage/Ai/${encodeURIComponent(String(id))}/accept`,
    method: 'post',
    data: options ?? {},
  });
  return unwrapApiData<SmartPageAiSuggestion>(response) as SmartPageAiSuggestion;
}

export async function rejectAiSuggestion(id: number | string, remark?: string): Promise<SmartPageAiSuggestion> {
  const response = await request({
    url: `/api/SmartPage/Ai/${encodeURIComponent(String(id))}/reject`,
    method: 'post',
    data: { remark } satisfies SmartPageAiRemarkPayload,
  });
  return unwrapApiData<SmartPageAiSuggestion>(response) as SmartPageAiSuggestion;
}

export interface SmartPageAiRemarkPayload {
  remark?: string;
}

export async function executeDdl(id: number | string): Promise<SmartPageAiSuggestion> {
  const response = await request({
    url: `/api/SmartPage/Ddl/${encodeURIComponent(String(id))}/execute`,
    method: 'post',
  });
  return unwrapApiData<SmartPageAiSuggestion>(response) as SmartPageAiSuggestion;
}

export async function fetchPageDefinition(code: string): Promise<SmartPagePageDefinition> {
  const response = await request({
    url: `/api/SmartPage/Page/${encodeURIComponent(code)}`,
    method: 'get',
  });
  return (unwrapApiData<SmartPagePageDefinition>(response) ?? { code }) as SmartPagePageDefinition;
}

export async function runQuery(
  pageCode: string,
  queryName: string,
  payload: SmartPageQueryRunRequest,
): Promise<SmartPageQueryResult> {
  const response = await request({
    url: `/api/SmartPage/Query/${encodeURIComponent(pageCode)}/${encodeURIComponent(queryName)}/run`,
    method: 'post',
    data: payload,
  });
  const result = unwrapApiData<SmartPageQueryResult>(response);
  if (!result) throw new Error('查询返回为空');
  return result;
}

export async function fetchHtmlRuntime(pageCode: string): Promise<SmartPageHtmlRuntime> {
  const response = await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/runtime`,
    method: 'get',
  });
  return unwrapApiData<SmartPageHtmlRuntime>(response) as SmartPageHtmlRuntime;
}

export async function fetchHtmlVersions(pageCode: string): Promise<SmartPageHtmlVersion[]> {
  const response = await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/versions`,
    method: 'get',
  });
  return (unwrapApiData<SmartPageHtmlVersion[]>(response) ?? []) as SmartPageHtmlVersion[];
}

export async function createHtmlDraft(
  pageCode: string,
  payload: SmartPageHtmlDraftRequest,
): Promise<SmartPageHtmlVersion> {
  const response = await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/versions`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<SmartPageHtmlVersion>(response) as SmartPageHtmlVersion;
}

export async function approveHtmlVersion(
  pageCode: string,
  version: number,
  remark?: string,
): Promise<SmartPageHtmlVersion> {
  const payload: SmartPageHtmlRemarkRequest = { remark };
  const response = await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/versions/${version}/approve`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<SmartPageHtmlVersion>(response) as SmartPageHtmlVersion;
}

export async function rejectHtmlVersion(
  pageCode: string,
  version: number,
  remark?: string,
): Promise<SmartPageHtmlVersion> {
  const payload: SmartPageHtmlRemarkRequest = { remark };
  const response = await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/versions/${version}/reject`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<SmartPageHtmlVersion>(response) as SmartPageHtmlVersion;
}

export async function publishHtmlVersion(
  pageCode: string,
  version: number,
): Promise<SmartPageHtmlVersion> {
  const payload: SmartPageHtmlVersionRequest = { version };
  const response = await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/publish`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<SmartPageHtmlVersion>(response) as SmartPageHtmlVersion;
}

export async function rollbackHtmlVersion(
  pageCode: string,
  version: number,
): Promise<SmartPageHtmlVersion> {
  const payload: SmartPageHtmlVersionRequest = { version };
  const response = await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/rollback`,
    method: 'post',
    data: payload,
  });
  return unwrapApiData<SmartPageHtmlVersion>(response) as SmartPageHtmlVersion;
}

export async function offlineHtmlPage(pageCode: string): Promise<void> {
  await request({
    url: `/api/SmartPage/Html/${encodeURIComponent(pageCode)}/offline`,
    method: 'post',
  });
}
