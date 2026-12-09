/**
 * 关联字段（Map）远程模糊搜索的公共逻辑
 *
 * 字段带 `mapField` + `mapProvider` 时，提交的是关联键而不是显示名；关联表很大（用户、租户、部门）
 * 时后端不下发 `dataSource`，前端按关键字远程检索。各皮肤此前各写一份，文件名与接口都不同
 * （`mapSearch.ts` / `mapProvider.ts` / `map-search.ts` / `map-provider.ts`），语义却是同一套。
 * 本模块收敛其中的纯计算部分，皮肤只负责把结果绑到自己的选择组件上。
 *
 * 后端 `/meta` 下发的 `mapProvider` 结构见 `NewLife.Cube/ViewModels/DataField.cs`：
 * `{ entity, key, display, table, area }`。
 */

/** 关联表信息（后端 `/meta` 的 `mapProvider`） */
export interface MapProvider {
  /** 实体名，如 User / Tenant / Department */
  entity?: string;
  /** 关联键字段名 */
  key?: string;
  /** 关联表主显示字段名 */
  display?: string;
  /** 关联表名 */
  table?: string;
  /** 关联实体所在控制器区域，用于拼接口地址；缺省按 Admin 处理 */
  area?: string;
}

/** 远程检索返回的一行，键名不做约定 */
export type MapRow = Record<string, unknown>;

/** 下拉选项 */
export interface MapOption {
  /** 提交给后端的关联键 */
  value: number | string;
  /** 展示文字 */
  label: string;
}

/** 远程检索的接口形态：用户走专用模糊接口，其余实体走标准列表接口 */
export type MapSearchKind = 'user' | 'entity';

/** 一次远程检索的请求描述 */
export interface MapSearchRequest {
  /** 检索类型 */
  kind: MapSearchKind;
  /** 请求地址（不带查询串） */
  url: string;
  /** 查询参数 */
  params: Record<string, unknown>;
}

/** 只读取与搜索有关的字段，避免把整个 DataField 依赖进来 */
export interface MapSearchField {
  name?: string;
  mapField?: string;
  mapProvider?: MapProvider | null;
}
/** 用户实体的模糊检索接口。与 MVC `_SelectUser` 同源，落点在 Cube 区域 */
export const USER_SEARCH_PATH = '/Cube/UserSearch';

/** 远程检索返回条数上限。与后端默认分页配合，避免一次拉太多 */
export const MAP_SEARCH_LIMIT = 20;

/** 实体名大小写不敏感比较 */
function sameEntity(a: string | undefined, b: string): boolean {
  return (a ?? '').trim().toLowerCase() === b;
}

/**
 * 关联表项是否为用户实体。
 *
 * @param provider 关联表信息
 * @returns `entity` 为 User（大小写不敏感）时返回 true
 */
export function isUserProvider(provider: MapProvider | null | undefined): boolean {
  return sameEntity(provider?.entity, 'user');
}

/**
 * 读出字段的关联表信息。
 *
 * 后端下发的是 camelCase（`{ entity, key, display, table, area }`），但元数据可能被序列化成
 * JSON 字符串，也可能因历史配置写成 PascalCase，取值一律容错。
 *
 * @param field 字段元数据
 * @returns 关联表信息；字段没有 `mapProvider` 时返回 null
 * @example readMapProvider({ name: 'TenantName', mapField: 'TenantId', mapProvider: { entity: 'Tenant' } })
 */
export function readMapProvider(field: MapSearchField | null | undefined): MapProvider | null {
  const raw = (field as Record<string, unknown> | null | undefined)?.mapProvider;
  if (!raw) return null;

  let source: Record<string, unknown>;
  if (typeof raw === 'string') {
    try {
      const parsed: unknown = JSON.parse(raw);
      if (!parsed || typeof parsed !== 'object') return null;
      source = parsed as Record<string, unknown>;
    } catch {
      return null;
    }
  } else if (typeof raw === 'object') {
    source = raw as Record<string, unknown>;
  } else {
    return null;
  }

  const pick = (...names: string[]): string | undefined => {
    for (const name of names) {
      const value = source[name];
      if (value !== undefined && value !== null && String(value).trim() !== '') return String(value).trim();
    }
    return undefined;
  };

  const provider: MapProvider = {
    entity: pick('entity', 'Entity'),
    key: pick('key', 'Key'),
    display: pick('display', 'Display'),
    table: pick('table', 'Table'),
    area: pick('area', 'Area'),
  };
  // 至少要有实体或表名，否则无法推导列表接口，按「没有映射」处理
  if (!provider.entity && !provider.table) return null;
  return provider;
}

/**
 * 判定字段是否走关联远程搜索。
 *
 * @param field 字段元数据
 * @returns 同时具备 `mapField` 与 `mapProvider` 时返回 true
 */
export function hasMapProvider(field: MapSearchField | null | undefined): boolean {
  return !!field?.mapField && !!readMapProvider(field);
}

/**
 * 关联表落在哪个控制器区域。后端已下发 `area`，缺失时退回 Admin。
 *
 * @param provider 关联表信息
 * @returns 区域名
 */
export function mapProviderArea(provider: MapProvider | null | undefined): string {
  const area = (provider?.area ?? '').trim();
  return area || 'Admin';
}

/**
 * 关联表检索的接口地址。
 *
 * 用户实体走 `/Cube/UserSearch`（按用户名/昵称/手机号模糊匹配，属于跨表搜索），
 * 其余实体走标准列表接口 `/api/{area}/{entity}`。
 *
 * @param provider 关联表信息
 * @returns 不带查询串的地址
 * @example mapProviderPath({ entity: 'Tenant' }) // '/api/Admin/Tenant'
 * @example mapProviderPath({ entity: 'User' }) // '/Cube/UserSearch'
 */
export function mapProviderPath(provider: MapProvider | null | undefined): string {
  const entity = (provider?.entity ?? '').trim();
  if (sameEntity(entity, 'user')) return USER_SEARCH_PATH;
  if (!entity) return '';
  return `/api/${mapProviderArea(provider)}/${entity}`;
}

/**
 * 关联表检索的查询参数。
 *
 * 关键字参数统一用 `key`，与 MVC `_SelectUser` 及各皮肤既有实现同一口径
 * （实测 `/api/Admin/Department?q=admin` 返回 0 条，`key=admin` 才命中）。
 *
 * @param provider 关联表信息
 * @param keyword 用户输入的关键字
 * @returns 查询参数对象；关键字为空时不带该参数（表示取默认首页）
 * @example mapProviderParams({ entity: 'Tenant' }, 'ZT05') // { key: 'ZT05', pageSize: 20 }
 */
export function mapProviderParams(
  provider: MapProvider | null | undefined,
  keyword: string | null | undefined,
): Record<string, unknown> {
  const text = (keyword ?? '').trim();
  if (sameEntity(provider?.entity, 'user')) return text ? { key: text } : {};
  return text ? { key: text, pageSize: MAP_SEARCH_LIMIT } : { pageSize: MAP_SEARCH_LIMIT };
}

/**
 * 生成一次关联检索的完整请求描述，皮肤直接拿去请求。
 *
 * @param provider 关联表信息
 * @param keyword 关键字
 * @returns 请求描述；无实体信息时 `url` 为空串
 * @example buildMapSearchRequest({ entity: 'Tenant' }, 'ZT05')
 */
export function buildMapSearchRequest(
  provider: MapProvider | null | undefined,
  keyword: string | null | undefined,
): MapSearchRequest {
  return {
    kind: sameEntity(provider?.entity, 'user') ? 'user' : 'entity',
    url: mapProviderPath(provider),
    params: mapProviderParams(provider, keyword),
  };
}

/**
 * 关联键归一成可提交的值。
 *
 * 整型键以数字提交（后端强类型属性拒收字符串）；空值返回 undefined 表示「不筛选」。
 *
 * @param value 原始值
 * @returns 数字、字符串或 undefined
 * @example toMapKey('12') // 12
 * @example toMapKey('') // undefined
 */
export function toMapKey(value: unknown): number | string | undefined {
  if (value === undefined || value === null || value === '') return undefined;
  if (typeof value === 'number') return Number.isFinite(value) ? value : undefined;

  const text = String(value).trim();
  if (!text) return undefined;

  const num = Number(text);
  return Number.isFinite(num) ? num : text;
}

/** 从一行数据里按大小写不敏感取键值 */
function readRowValue(row: MapRow, key: string): unknown {
  if (!row || !key) return undefined;
  if (row[key] !== undefined) return row[key];

  const lower = key.toLowerCase();
  for (const k in row) {
    if (k.toLowerCase() === lower) return row[k];
  }
  return undefined;
}

/**
 * 把一行关联数据转成下拉选项。
 *
 * 键取 `mapProvider.key`（缺省 Id）；显示字段取 `mapProvider.display`（缺省 Name），
 * 都缺失时依次退回 displayName / name / 键本身，保证选项永远有可读文字。
 *
 * @param provider 关联表信息
 * @param row 关联表返回的一行
 * @returns 选项；键为空时返回 null
 * @example toMapOption({ key: 'Id', display: 'Name' }, { Id: 3, Name: '管理员' }) // { value: 3, label: '管理员' }
 */
export function toMapOption(provider: MapProvider | null | undefined, row: MapRow | null | undefined): MapOption | null {
  if (!row) return null;

  // 关联键先按键名取（大小写不敏感），取不到再退回 Id/id；命中值为空才算无效行
  const rawKey = readRowValue(row, (provider?.key ?? '').trim() || 'Id') ?? readRowValue(row, 'id');
  const key = toMapKey(rawKey);
  if (key === undefined) return null;

  const displayName = (provider?.display ?? '').trim() || 'Name';
  const candidates = [
    readRowValue(row, displayName),
    readRowValue(row, 'displayName'),
    readRowValue(row, 'name'),
  ];
  const label = candidates.find((one) => one !== undefined && one !== null && String(one).trim() !== '');

  return { value: key, label: label === undefined ? String(key) : String(label) };
}

/**
 * 列表响应转选项，顺带剔除无键的行。
 *
 * 响应形态在不同接口间有差异（裸数组 / `{ data: [] }` / `{ items: [] }`），统一在这里剥壳。
 *
 * @param provider 关联表信息
 * @param payload 接口响应
 * @returns 选项数组；无有效行时返回空数组
 * @example normalizeMapOptions({ entity: 'Tenant' }, { data: [{ Id: 1, Name: '默认' }] })
 */
export function normalizeMapOptions(provider: MapProvider | null | undefined, payload: unknown): MapOption[] {
  const rows = extractMapRows(payload);
  const list: MapOption[] = [];
  for (const row of rows) {
    const option = toMapOption(provider, row);
    if (option) list.push(option);
  }
  return list;
}

/**
 * 从各种响应形态里取出数据行数组。
 *
 * @param payload 接口响应
 * @returns 数据行数组；无法识别时返回空数组
 */
export function extractMapRows(payload: unknown): MapRow[] {
  if (Array.isArray(payload)) return payload as MapRow[];
  if (!payload || typeof payload !== 'object') return [];

  const box = payload as Record<string, unknown>;
  for (const key of ['data', 'items', 'rows', 'list']) {
    const value = box[key];
    if (Array.isArray(value)) return value as MapRow[];
    // 魔方统一响应体是 { code, data: { data: [] } }，再剥一层
    if (value && typeof value === 'object') {
      const inner = value as Record<string, unknown>;
      for (const innerKey of ['data', 'items', 'rows', 'list']) {
        if (Array.isArray(inner[innerKey])) return inner[innerKey] as MapRow[];
      }
    }
  }
  return [];
}

/**
 * 合并候选与已选项，保证回显不丢。
 *
 * 远程搜索只在关键字变化时返回一批候选，已选中的项可能不在这一批里；
 * 不合并的话选中值会退化成编号或空白。
 *
 * @param next 新一批候选
 * @param previous 上一批候选
 * @param selected 当前选中值
 * @returns 合并后的候选
 * @example mergeMapOptions([{ value: 2, label: 'B' }], [{ value: 1, label: 'A' }], 1)
 */
export function mergeMapOptions(
  next: MapOption[],
  previous: MapOption[],
  selected?: number | string | undefined,
): MapOption[] {
  const merged = [...next];
  const key = selected === undefined || selected === null ? '' : String(selected);
  if (!key) return merged;

  if (merged.some((one) => String(one.value) === key)) return merged;

  const hit = previous.find((one) => String(one.value) === key);
  if (hit) merged.unshift(hit);
  return merged;
}
