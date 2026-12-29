/**
 * 审计日志接口适配层。
 *
 * 网络请求统一走框架 request；本文件只负责把既有接口响应交给纯逻辑归一。
 * 不新增后端接口：列表、元数据、概览与趋势都复用 Admin/Log 已有端点。
 */
import { request } from '@newlifex/cube-vue/core/utils/request';
import { unwrapApiData } from '@newlifex/cube-vue/core/utils/response';
import {
  AUDIT_LOG_ENDPOINT,
  buildListParams,
  normalizeAuditLogMeta,
  normalizeAuditLogRow,
  normalizeAuditOverview,
  normalizeAuditTrend,
  type AuditLogMeta,
  type AuditLogOverview,
  type AuditLogRow,
  type AuditPageState,
  type AuditTrend,
} from './auditLog.logic';

export interface AuditLogListResult {
  rows: AuditLogRow[];
  total: number;
}

function readTotalCount(response: unknown, fallback: number): number {
  if (!response || typeof response !== 'object') return fallback;
  const page = (response as { page?: { totalCount?: unknown } }).page;
  const total = Number(page?.totalCount);
  return Number.isFinite(total) && total >= 0 ? total : fallback;
}

/** 获取当前筛选与页码下的审计日志。 */
export async function fetchAuditLogs(state: AuditPageState): Promise<AuditLogListResult> {
  const response = await request({
    url: AUDIT_LOG_ENDPOINT,
    method: 'get',
    params: buildListParams(state),
  });
  const rawRows = unwrapApiData<unknown>(response);
  const rows = Array.isArray(rawRows) ? rawRows.map(normalizeAuditLogRow) : [];
  return {
    rows,
    total: readTotalCount(response, rows.length),
  };
}

/** 获取筛选项与调用链链接模板；失败时由调用方使用空结构降级。 */
export async function fetchAuditLogMeta(): Promise<AuditLogMeta> {
  const response = await request({
    url: `${AUDIT_LOG_ENDPOINT}/meta`,
    method: 'get',
  });
  return normalizeAuditLogMeta(unwrapApiData<unknown>(response));
}

/** 获取近 7 天概览指标。 */
export async function fetchAuditOverview(): Promise<AuditLogOverview> {
  const response = await request({
    url: `${AUDIT_LOG_ENDPOINT}/stats/overview`,
    method: 'get',
  });
  return normalizeAuditOverview(unwrapApiData<unknown>(response));
}

/** 获取近 7 天日志趋势（概览卡片迷你柱图数据源）。 */
export async function fetchAuditTrend(): Promise<AuditTrend> {
  const response = await request({
    url: `${AUDIT_LOG_ENDPOINT}/chart/trend`,
    method: 'get',
  });
  return normalizeAuditTrend(unwrapApiData<unknown>(response));
}
