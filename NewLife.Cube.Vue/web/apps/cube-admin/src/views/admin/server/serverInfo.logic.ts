import { request } from '@newlifex/cube-vue/core/utils/request';
import { unwrapApiData } from '@newlifex/cube-vue/core/utils/response';
import type { CubeCardItem, CubeChartItem } from '@newlifex/cube-vue/core/engine/types';
import { readHttpStatus } from './serverInfo.format';

export { readHttpStatus };

/** 服务器信息页的可视化声明：`/Admin/Index/meta` 下发，页面自行取数 */
export interface ServerVisual {
  cards: CubeCardItem[];
  charts: CubeChartItem[];
}

export interface NamedValue {
  name: string;
  value: string;
}

export interface ServerPageModel {
  system: Record<string, string>;
  headers: NamedValue[];
  requestInfo: NamedValue[];
  modules: Record<string, string>[];
  assemblies: Record<string, string>[];
  sessions: NamedValue[];
  cacheCount: number;
  /** 后端声明的数字卡片与图表；`/Admin/Index/meta` 取不到时为空 */
  visual?: ServerVisual;
}

function asRecord(value: unknown): Record<string, string> {
  if (!value || typeof value !== 'object') return {};
  const out: Record<string, string> = {};
  for (const [key, item] of Object.entries(value as Record<string, unknown>)) {
    out[key] = item == null ? '' : String(item);
  }
  return out;
}

function asRows(value: unknown): NamedValue[] {
  if (!Array.isArray(value)) return [];
  return value.map((item) => {
    const row = item as { name?: unknown; value?: unknown };
    return { name: String(row?.name ?? ''), value: row?.value == null ? '' : String(row.value) };
  });
}

function asObjects(value: unknown): Record<string, string>[] {
  if (!Array.isArray(value)) return [];
  return value.map((item) => asRecord(item));
}

/** 解析 `/Admin/Index/meta` 的 cards/charts；缺失或格式异常按"无可视化区"处理，不影响整页 */
export function readServerVisual(meta: unknown): ServerVisual {
  const body = unwrapApiData<Record<string, unknown>>(meta);
  const pick = (value: unknown): Record<string, unknown>[] =>
    Array.isArray(value) ? value.filter((item): item is Record<string, unknown> => !!item && typeof item === 'object') : [];
  return {
    cards: pick(body?.cards) as unknown as CubeCardItem[],
    charts: pick(body?.charts) as unknown as CubeChartItem[],
  };
}

/** 拉取服务器信息各块。任一接口失败则整页失败，由页面区分无权限和可重试错误；meta 失败只丢可视化区 */
export async function loadServerPage(): Promise<ServerPageModel> {
  const [main, vars, modules, assemblies, session, cache, meta] = await Promise.all([
    request.get('/Admin/Index/Main'),
    request.get('/Admin/Index/ServerVarList'),
    request.get('/Admin/Index/ProcessList'),
    request.get('/Admin/Index/AssemblyList'),
    request.get('/Admin/Index/SessionList'),
    request.get('/Admin/Index/CacheList'),
    request.get('/Admin/Index/meta').catch(() => undefined),
  ]);

  const varBody = unwrapApiData<{ server?: unknown; request?: unknown }>(vars) ?? {};
  const sessionBody = unwrapApiData<{ items?: unknown; extra?: unknown; count?: number }>(session) ?? {};
  const cacheBody = unwrapApiData<{ count?: number }>(cache) ?? {};

  return {
    system: asRecord(unwrapApiData(main)),
    headers: asRows(varBody.server),
    requestInfo: asRows(varBody.request),
    modules: asObjects(unwrapApiData(modules)),
    assemblies: asObjects(unwrapApiData(assemblies)),
    sessions: [...asRows(sessionBody.items), ...asRows(sessionBody.extra)],
    cacheCount: Number(cacheBody.count ?? 0),
    visual: readServerVisual(meta),
  };
}
