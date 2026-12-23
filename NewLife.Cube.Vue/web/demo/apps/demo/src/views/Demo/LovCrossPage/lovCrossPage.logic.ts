import type { LovListConfig, LovListDataRequest, LovListDataResponse, LovMetaResponse } from '@newlifex/cube-vue/core/types/lov';

type DemoListDataRequest = LovListDataRequest & { selectedValues?: Array<string | number> };
type DemoListDataResponse = LovListDataResponse & { selectedRows?: Record<string, unknown>[] };
import { registerRows } from '@newlifex/cube-vue/core/components/LovSelect/lovStore';

export const demoLovCode = 'List.CubeDemo.Role';

const demoMeta = {
  lovCode: demoLovCode,
  type: 'LIST' as const,
  name: '角色',
  valueField: 'id',
  labelField: 'name',
  listConfig: {
  requestUrl: '/Admin/Role',
    method: 'GET',
    pageable: true,
    pageNumField: 'pageIndex',
    pageSizeField: 'pageSize',
    dataPath: 'data',
    totalPath: 'total',
    fixedParams: null,
  },
  searchFields: [{ field: 'name', title: '角色名', componentType: 'input', paramType: 'QUERY', required: false, defaultValue: null, refLovCode: null }],
  tableColumns: [
    { field: 'id', title: '编号', width: 80, align: 'left', sortable: false, refLovCode: null, formatType: null },
    { field: 'name', title: '角色名', width: 200, align: 'left', sortable: false, refLovCode: null, formatType: null },
  ],
};

export async function fetchDemoListData(
  _config: LovListConfig,
  request: DemoListDataRequest,
): Promise<DemoListDataResponse> {
  const params = new URLSearchParams({
    pageIndex: String(request.pageNum ?? 1),
    pageSize: String(request.pageSize ?? 10),
  });
  const name = request.params?.name;
  if (name) params.set('name', String(name));
  const configuredBase = String(import.meta.env.VITE_API_URL || 'http://127.0.0.1:5050/api').replace(/\/$/, '');
  const apiUrl = configuredBase.toLowerCase().endsWith('/api')
    ? `${configuredBase}/Admin/Role?${params.toString()}`
    : `${configuredBase}/api/Admin/Role?${params.toString()}`;
  const response = await fetch(apiUrl, { credentials: 'include' });
  if (!response.ok) throw new Error(`角色列表请求失败：${response.status}`);
  const body = await response.json() as {
    data?: Record<string, unknown>[];
    page?: { totalCount?: number };
  };
  const rows = (body.data ?? []).map((row) => ({
    ...row,
    id: row.id ?? row.ID,
    name: row.name ?? row.Name,
  }));
  const selected = new Set((request.selectedValues ?? []).map(String));
  return {
    data: rows,
    total: body.page?.totalCount ?? rows.length,
    selectedRows: rows.filter((row) => selected.has(String(row.id ?? row.ID))),
  };
}

export async function fetchDemoMeta(): Promise<LovMetaResponse> {
  const allRows = await fetchDemoListData(demoMeta.listConfig, { lovCode: demoLovCode, params: {}, pageNum: 1, pageSize: 1000 });
  registerRows(demoLovCode, allRows.data, { valueField: 'id', labelField: 'name' });
  return { meta: [demoMeta], inlineEnums: {} };
}
