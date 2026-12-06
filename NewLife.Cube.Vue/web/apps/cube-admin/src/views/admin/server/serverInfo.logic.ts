import { request } from '@newlifex/cube-vue/core/utils/request';
import { unwrapApiData } from '@newlifex/cube-vue/core/utils/response';
import { readHttpStatus } from './serverInfo.format';

export { readHttpStatus };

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

/** 拉取服务器信息各块。任一接口失败则整页失败，由页面区分无权限和可重试错误 */
export async function loadServerPage(): Promise<ServerPageModel> {
  const [main, vars, modules, assemblies, session, cache] = await Promise.all([
    request.get('/Admin/Index/Main'),
    request.get('/Admin/Index/ServerVarList'),
    request.get('/Admin/Index/ProcessList'),
    request.get('/Admin/Index/AssemblyList'),
    request.get('/Admin/Index/SessionList'),
    request.get('/Admin/Index/CacheList'),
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
  };
}
