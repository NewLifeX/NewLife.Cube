/**
 * Cube 引擎纯函数集（不依赖 Vue / DOM / 网络，可被 Vitest 直接单测）
 *
 * 规范要求「任何数据转换、复杂计算、提交前拼装必须提取为 `*.logic.ts` 纯函数」
 * （见 `docs/standards/code-conventions.md` 关注点分离）。视图组件只调用本文件与引擎行为，
 * 不再自行拼参数、算文件名、判导入结果。
 */
import { getValueByKey, resolveKey } from '../utils/url';
import { formFieldValue, isFormFieldVisible, isRequiredField } from '../utils/fieldControl';
import type { FieldMeta } from '../types/field';
import type { ImportFailureRow, ImportResult } from './types';

/** 关键字查询参数名（后端 EntityController 的模糊查询入参） */
export const KEYWORD_PARAM = 'q';

/** 导出格式参数名（后端 `export` 取 `format`，大写亦兼容） */
export const EXPORT_FORMAT_PARAM = 'format';

/**
 * 丢弃空筛选条件：`undefined` / `null` / `''` 不参与请求。
 * 与 `core/views/index.vue:300` 的判定口径一致 —— `0` 与 `false` 必须保留，
 * 否则「数值=0」「布尔=否」这两类条件永远查不出来。
 */
export function dropEmptyParams(
  params: Record<string, unknown>,
): Record<string, unknown> {
  const out: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(params)) {
    if (value === undefined || value === null || value === '') continue;
    out[key] = value;
  }
  return out;
}

/**
 * 列表/导出的查询条件（关键字 + 搜索模型，空值已剔除）。
 *
 * 不含分页参数：`pageIndex` / `pageSize` 由引擎发请求时按默认值省略规则补上，
 * 「查询条件」与「分页」因此只有一个拼装点。
 * 草案 §4.2 的写法把分页参数整个丢了，表现就是「点第 2 页请求的仍是第 1 页」。
 */
export function buildQueryParams(options: {
  keyword?: string;
  filters?: Record<string, unknown>;
  /** 是否把关键字并入 `q`（引擎 options.keyword） */
  keywordEnabled?: boolean;
  /** 多选字段名；数组值统一转逗号分隔，避免生成 Field[0] 形式 */
  multiKeys?: Iterable<string>;
}): Record<string, unknown> {
  const params: Record<string, unknown> = {};
  if (options.keywordEnabled !== false) {
    const kw = (options.keyword ?? '').trim();
    if (kw) params[KEYWORD_PARAM] = kw;
  }
  return joinMultiParams({ ...params, ...dropEmptyParams(options.filters ?? {}) }, options.multiKeys);
}

/**
 * 合并两层查询条件。
 *
 * 页面搜索覆盖 URL 下钻条件；同一参数只保留一种大小写，避免 `tenantId` 与 `TenantId` 同时提交。
 * 空值不覆盖，下钻范围（如租户）在搜索区留空时仍然生效。
 */
export function mergeQueryFilters(
  base?: Record<string, unknown> | null,
  overlay?: Record<string, unknown> | null,
): Record<string, unknown> {
  const out: Record<string, unknown> = { ...base };
  for (const [key, value] of Object.entries(overlay ?? {})) {
    if (value === undefined || value === null || value === '') continue;
    if (Array.isArray(value) && value.length === 0) continue;
    const dup = Object.keys(out).find((name) => name !== key && name.toLowerCase() === key.toLowerCase());
    if (dup) delete out[dup];
    out[key] = value;
  }
  return out;
}

/** 固定 URL 条件覆盖同名搜索控件，关键词仍由搜索区控制。 */
export function lockQueryParams(
  params: Record<string, unknown>,
  values: Record<string, unknown>,
): Record<string, unknown> {
  const result: Record<string, unknown> = {};
  const locked = Object.fromEntries(
    Object.entries(values).filter(([name]) => name.toLowerCase() !== KEYWORD_PARAM),
  );
  for (const [name, value] of Object.entries(params)) {
    if (Object.keys(locked).some((key) => key.toLowerCase() === name.toLowerCase())) continue;
    result[name] = value;
  }
  return { ...result, ...locked };
}

/**
 * 把多选字段的数组值转成后端约定的逗号字符串。
 * 字段名按大小写不敏感匹配，兼容元数据 `name`（PascalCase）与 `queryName`（camelCase）。
 * 空数组直接移除，避免生成 `roleId=` 这类没有意义的参数。
 */
export function joinMultiParams(
  params: Record<string, unknown>,
  keys?: Iterable<string>,
): Record<string, unknown> {
  if (!keys) return params;
  const names = new Set(Array.from(keys, (key) => key.toLowerCase()));
  for (const [key, value] of Object.entries(params)) {
    if (!names.has(key.toLowerCase()) || !Array.isArray(value)) continue;
    const joined = value.map(String).join(',');
    if (joined) params[key] = joined;
    else delete params[key];
  }
  return params;
}

/** 默认页码（1-based） */
export const DEFAULT_PAGE_INDEX = 1;

/** 后端默认每页条数 */
export const DEFAULT_PAGE_SIZE = 20;

/** 页码统一口径：小于等于 1、非数字一律视为第一页 */
export function normalizePageIndex(value: number): number {
  return Number.isFinite(value) && value > DEFAULT_PAGE_INDEX ? Math.trunc(value) : DEFAULT_PAGE_INDEX;
}

/**
 * 业务页绕开引擎 `refresh()` 自行发请求时，用它补分页参数（保持同一口径）。
 * 页码 1 与每页 20 条是后端默认值，不写进 URL；其余情况只带发生变化的那一项。
 */
export function withPagination(
  params: Record<string, unknown>,
  pageIndex: number,
  pageSize: number,
): Record<string, unknown> {
  const page = normalizePageIndex(pageIndex);
  const out: Record<string, unknown> = { ...params };
  if (page > DEFAULT_PAGE_INDEX) out.pageIndex = page;
  else delete out.pageIndex;
  if (Number.isFinite(pageSize) && pageSize > 0 && Math.trunc(pageSize) !== DEFAULT_PAGE_SIZE) out.pageSize = Math.trunc(pageSize);
  else delete out.pageSize;
  return out;
}

/**
 * 当前是否带有有效查询条件。
 *
 * 用于「删除全部 / 清空数据表」这类危险操作的显隐：空串、null、空数组不算条件，
 * `0` 与 `false` 算条件（与 `dropEmptyParams` 同口径）。
 */
export function hasActiveSearch(
  keyword?: string,
  filters?: Record<string, unknown>,
): boolean {
  if ((keyword ?? '').trim()) return true;

  return Object.values(filters ?? {}).some((value) => {
    if (value === null || value === undefined || value === '') return false;
    if (Array.isArray(value)) return value.length > 0;
    return true;
  });
}

/** 导出请求参数：格式 + 当前关键字与筛选（保证「导出当前筛选结果」语义） */
export function buildExportParams(options: {
  format: string;
  keyword?: string;
  filters?: Record<string, unknown>;
  keywordEnabled?: boolean;
  /** 多选字段名；数组值统一转逗号分隔 */
  multiKeys?: Iterable<string>;
}): Record<string, unknown> {
  return {
    [EXPORT_FORMAT_PARAM]: options.format,
    ...buildQueryParams(options),
  };
}

/**
 * 依响应 `Content-Type` 推断导出文件扩展名。
 * 修正 `core/views/index.vue:387-392` 的缺口：该实现未识别 xlsx
 * （`spreadsheetml` / `officedocument`），导出 Excel 会落成 `.bin` 打不开。
 */
export function inferBlobExtension(contentType?: string): string {
  const type = (contentType ?? '').toLowerCase();
  if (type.includes('spreadsheetml') || type.includes('excel')) return '.xlsx';
  if (type.includes('csv')) return '.csv';
  if (type.includes('json')) return '.json';
  if (type.includes('xml')) return '.xml';
  if (type.includes('gzip')) return '.gz';
  if (type.includes('zip')) return '.zip';
  return '.xlsx';
}

/** 时间戳文件名片段（`yyyyMMddHHmmss`）；时钟可注入便于测试 */
export function dateStamp(now: Date = new Date()): string {
  const p = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}${p(now.getMonth() + 1)}${p(now.getDate())}${p(
    now.getHours(),
  )}${p(now.getMinutes())}${p(now.getSeconds())}`;
}

/** 从实体前缀取业务名（`/api/Equipments/Equipment` → `Equipment`），用作文件名前缀 */
export function entityNameFromPrefix(prefix: string): string {
  const seg = prefix.split('/').filter(Boolean).pop();
  return seg || 'export';
}

/** 拼装下载文件名：`{前缀}_{时间戳}{扩展名}` */
export function buildDownloadName(prefix: string, stamp: string, ext: string): string {
  return `${prefix}_${stamp}${ext}`;
}

/**
 * 导入「0 行」判定。
 *
 * 后端 `import` 的 `message` 有两套文案口径：
 * - 外层汇总：`导入[xxx.xlsx] 共0行`
 * - 内层细分：`导入[xxx.csv]，共[10]行，成功[0]行，1行无效！`
 *
 * 0 行意味着数据没有落库（表头与字段名/显示名不匹配，或全部被合并策略跳过）。
 * 此时仍按绿色「成功」提示，就会出现「提示导入成功但列表没多一条」的误导，
 * 必须降级为警示。默认口径来自 Cube 后端 `ImportData` 的既有文案。
 */
export const ZERO_ROW_PATTERNS: ReadonlyArray<RegExp> = [
  /共\s*0\s*行/,
  /成功\s*\[\s*0\s*\]\s*行/,
];

/** 是否「0 行导入」；`patterns` 可注入以适配自定义导入 Action 的文案 */
export function isZeroRowImport(
  message?: string | null,
  patterns: ReadonlyArray<RegExp> = ZERO_ROW_PATTERNS,
): boolean {
  if (!message) return false;
  return patterns.some((p) => p.test(message));
}

/** 从 ApiResponse 读取导入结果，优先采用报告中的实际写入行数。 */
export function parseImportResult(res: unknown): ImportResult {
  const body = (res ?? {}) as { code?: number; message?: string; data?: unknown };
  const message = typeof body.message === 'string' ? body.message : undefined;
  const report = body.data as Record<string, unknown> | null | undefined;
  const success = importCount(report?.success);
  const total = importCount(report?.total);
  const counts = success == null || total == null ? undefined : {
    total,
    success,
    failed: importCount(report?.failed) ?? 0,
    notWritten: importCount(report?.notWritten) ?? Math.max(0, total - success),
    unchanged: importCount(report?.unchanged) ?? 0,
  };
  return {
    ok: body.code === undefined || body.code === 0,
    message,
    rows: success ?? (message ? extractImportRows(message) ?? (isZeroRowImport(message) ? 0 : null) : null),
    counts,
    failures: readImportFailures(res),
    raw: res,
  };
}

function importCount(value: unknown): number | undefined {
  return typeof value === 'number' && Number.isSafeInteger(value) && value >= 0 ? value : undefined;
}

/** 从导入响应里取出失败行。结构化列表优先，多行文案退化为逐行原因 */
export function readImportFailures(res: unknown): ImportFailureRow[] {
  const body = (res ?? {}) as { data?: unknown; message?: string };
  const data = body.data;
  const bags: unknown[] = [];
  if (data && typeof data === 'object') {
    const record = data as Record<string, unknown>;
    for (const key of ['errors', 'failures', 'failedRows']) {
      if (Array.isArray(record[key])) bags.push(...record[key]);
    }
  }
  const structured = bags
    .map((item) => toImportFailure(item))
    .filter((item): item is ImportFailureRow => item != null);
  if (structured.length) return structured;

  const message = typeof body.message === 'string' ? body.message : '';
  const lines = message.split(/\r?\n/).map((line) => line.trim()).filter(Boolean);
  if (lines.length < 2) return [];
  if (!/无效|失败|error|fail/i.test(message)) return [];
  return lines.map((line) => ({ message: line }));
}

function toImportFailure(item: unknown): ImportFailureRow | null {
  if (typeof item === 'string' && item.trim()) return { message: item.trim() };
  if (!item || typeof item !== 'object') return null;
  const record = item as Record<string, unknown>;
  const message = String(record.message ?? record.error ?? record.reason ?? '').trim();
  if (!message) return null;
  const index = record.row ?? record.line ?? record.index;
  const row = index == null || index === '' ? NaN : Number(index);
  return {
    row: Number.isSafeInteger(row) && row > 0 ? row : undefined,
    batch: Number.isSafeInteger(row) && row <= 0 ? true : undefined,
    sheet: typeof record.sheet === 'string' ? record.sheet : undefined,
    column: typeof record.column === 'string' ? record.column : undefined,
    message,
  };
}

/** 批次错误、可定位的行或多条原因单独展示 */
export function shouldShowImportDetail(failures?: ImportFailureRow[] | null): boolean {
  if (!failures?.length) return false;
  return failures.length > 1 || failures.some((item) => item.batch || item.row != null);
}

/** 解析文案里的落库行数：优先「成功[N]行」，其次「共N行」；解析不出返回 null */
export function extractImportRows(message: string): number | null {
  const succeeded = /成功\s*\[\s*(\d+)\s*\]\s*行/.exec(message);
  if (succeeded) return Number(succeeded[1]);
  const total = /共\s*(\d+)\s*行/.exec(message);
  if (total) return Number(total[1]);
  return null;
}

/** 列显隐项 */
export interface ColumnVisibilityItem {
  /** 列标识（与字段名对应） */
  key: string;
  /** 列显示名 */
  label: string;
  /** 是否显示；缺省显示 */
  visible?: boolean;
}

/** 默认显示态：字段声明 false 时默认隐藏 */
export function defaultColumnVisibility(
  columns: ColumnVisibilityItem[],
): Record<string, boolean> {
  const out: Record<string, boolean> = {};
  for (const c of columns) out[c.key] = c.visible !== false;
  return out;
}

/**
 * 合并已存配置与当前列定义：
 * 只接受布尔值，未知 key 丢弃，新增列默认显示（避免升级后某列永久消失）。
 */
export function mergeColumnVisibility(
  columns: ColumnVisibilityItem[],
  saved?: Record<string, unknown> | null,
): Record<string, boolean> {
  const out = defaultColumnVisibility(columns);
  if (!saved || typeof saved !== 'object') return out;
  for (const c of columns) {
    const value = saved[c.key];
    if (typeof value === 'boolean') out[c.key] = value;
  }
  return out;
}

/** 列固定：left / right；空字符串表示用户取消了元数据上的固定 */
export type ColumnPin = 'left' | 'right' | '';

/** 解析已存列固定 JSON。非法值丢弃 */
export function parseColumnFixed(raw: string | null): Record<string, ColumnPin> | null {
  if (!raw) return null;
  try {
    const parsed = JSON.parse(raw) as unknown;
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return null;
    const out: Record<string, ColumnPin> = {};
    for (const [key, value] of Object.entries(parsed as Record<string, unknown>)) {
      if (value === 'left' || value === 'right' || value === '') out[key] = value;
    }
    return out;
  } catch {
    return null;
  }
}

/** 解析已存列显隐 JSON（坏数据一律退回默认，不抛错） */
export function parseColumnVisibility(
  raw: string | null,
): Record<string, boolean> | null {
  if (!raw) return null;
  try {
    const parsed = JSON.parse(raw) as unknown;
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return null;
    return parsed as Record<string, boolean>;
  } catch {
    return null;
  }
}

/**
 * 取行主键：显式 `idKey` 优先（来自元数据 `primaryKey`），
 * 依次容错 `id` / `ID` / `Id`（后端 JSON 为 camelCase，元数据为 PascalCase）。
 */
export function resolveRowId(
  row: Record<string, unknown>,
  idKey?: string,
): number | string | undefined {
  const candidates = [idKey, 'id', 'ID', 'Id'].filter(
    (k): k is string => typeof k === 'string' && k.length > 0,
  );
  for (const key of candidates) {
    const value = getValueByKey(row, key);
    if (value !== undefined && value !== null && value !== '') return value as number | string;
  }
  return undefined;
}

/** 主键字段名（取元数据里 `primaryKey` 的那个，缺省 `id`） */
export function primaryKeyFromFields(
  fields: Array<{ primaryKey?: boolean; name: string }>,
): string {
  return fields.find((f) => f.primaryKey)?.name ?? 'id';
}

/**
 * 找出第一个未填的必填字段。
 *
 * 必填口径唯一来源是 `core/utils/fieldControl.ts` 的 `isRequiredField()`，
 * 读取元数据的 required，兼容缺失标记的旧字段。映射控件按提交键及唯一回显值校验。
 * 取值用 `resolveKey` 做大小写容错：详情接口可能返回 `Id` 而模型键是 `id`。
 *
 * 命令式 openListFormDialog 与 CubeTable 表单共用此方法，避免重复维护必填校验。
 * 校验失败时调用方可使用返回字段的显示名提示用户，避免空值直接提交后再弹 fieldErrors。
 * @param model 表单数据
 * @param fields 字段元数据
 * @returns 第一个未填写的可见必填字段；全部通过时返回 null
 */
export function findMissingRequiredField(
  model: Record<string, unknown>,
  fields: FieldMeta[],
): FieldMeta | null {
  for (const field of fields) {
    // 传入 model 以让 preset 的显隐条件、requiredWhen 动态必填在提交前校验同样生效。
    if (!isFormFieldVisible(field, model) || !isRequiredField(field, model)) continue;
    const value = formFieldValue(field, (key) => model[resolveKey(model, key)]);
    if (value === undefined || value === null || (typeof value === 'string' && value.trim() === '')) return field;
    if (Array.isArray(value) && value.length === 0) return field;
  }
  return null;
}

/**
 * 清洗「列表行 → 可回传载荷」。
 *
 * Cube 列表/详情回包里同一字段可能同时带 camelCase 与 PascalCase 两个键
 * （如 `enable:true` 与 `Enable:1`，`aiSwitch` 与 `AISwitch`）。整行铺开后覆盖目标字段再 PUT 时，
 * 反序列化按出现顺序取到旧值，实体与库里一致 → XCode 判定「无变化」→ **更新被静默忽略**
 * （接口仍返回成功文案）。故 PUT 前按忽略大小写分组，只保留小写开头的规范键。
 *
 * 说明：仅在没有小写版本时保留原键（新增模式表单模型统一用元数据 PascalCase 键，不受影响）。
 */
export function cleanRowForUpdate(row: Record<string, unknown>): Record<string, unknown> {
  // 先按小写聚合同名键，确定每个字段要保留的规范键（优先首字母小写，其次首个出现）
  const groups = new Map<string, string[]>();
  for (const key of Object.keys(row)) {
    const lower = key.toLowerCase();
    const keys = groups.get(lower);
    if (keys) keys.push(key);
    else groups.set(lower, [key]);
  }

  const drop = new Set<string>();
  for (const keys of groups.values()) {
    if (keys.length < 2) continue;
    const canonical = keys.find((k) => k.charAt(0) === k.charAt(0).toLowerCase()) ?? keys[0];
    for (const key of keys) if (key !== canonical) drop.add(key);
  }

  const out: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(row)) {
    if (!drop.has(key)) out[key] = value;
  }
  return out;
}

/**
 * 是否后端「未填写」的日期值（.NET `DateTime.MinValue` 序列化为 `0001-01-01T00:00:00`）
 *
 * 列表/详情应留空，而不是显示 0001-01-01（对齐 MVC 不显示）。
 */
export function isMinDateTime(value: unknown): boolean {
  if (value instanceof Date) {
    const year = value.getFullYear();
    return !Number.isNaN(year) && year <= 1;
  }

  const text = typeof value === 'string' ? value.trim() : '';
  if (!text) return false;

  // 常见形态直接看年份，避免 `0001-01-01 00:00:00` 在某些引擎解析失败后漏判
  const head = /^(\d{4})-/.exec(text);
  if (head) return Number(head[1]) <= 1;

  const date = new Date(text);
  return !Number.isNaN(date.getTime()) && date.getFullYear() <= 1;
}

/**
 * 单元格文本格式化（列表渲染用，纯函数）。
 *
 * `ListTableContent.vue` 对 `date` / `time` 两类没有分支，直接透出后端原始串
 * （`2026-10-19T08:30:00` 这类 ISO 值很难读）。引擎侧统一按
 * 日期 `YYYY-MM-DD`、日期时间 `YYYY-MM-DD HH:mm:ss`、时间 `HH:mm[:ss]` 归一。
 */
export function formatCellDateTime(value: unknown, mode: 'date' | 'datetime' | 'time'): string {
  const raw = typeof value === 'string' ? value.trim() : '';
  if (!raw) return '';
  // 后端 DateTime.MinValue 表示未填写，留空
  if (isMinDateTime(raw)) return '';
  // 已是 `YYYY-MM-DD[ T]HH:mm` 形态时直接切片，避免引入日期库依赖
  const match = /^(\d{4}-\d{2}-\d{2})[T ](\d{2}:\d{2})(:\d{2})?/.exec(raw);
  if (mode === 'date') {
    if (match) return match[1];
    return raw.slice(0, 10);
  }
  if (mode === 'time') {
    if (match) return match[3] ? match[2] : `${match[2]}:00`;
    const onlyTime = /^(\d{2}:\d{2})(:\d{2})?$/.exec(raw);
    if (onlyTime) return onlyTime[2] ? onlyTime[1] : `${onlyTime[1]}:00`;
    return raw;
  }
  if (match) return `${match[1]} ${match[2]}${match[3] ?? ''}`;
  return raw.replace('T', ' ');
}

/** 丢掉 hash。页内锚点不改变查询，不能因此把页码打回第 1 页 */
function withoutHash(path: string): string {
  const hash = path.indexOf('#');
  return hash < 0 ? path : path.slice(0, hash);
}

/**
 * 同一列表只改了查询时，要回到第 1 页再取数。
 * 换路径、换分享凭据或只改 hash 都返回 false：前两种由另一条监听整页重载，hash 保持当前页。
 */
export function shouldResetPageForQuery(prevFullPath: string | undefined, nextFullPath: string): boolean {
  if (!prevFullPath) return false;
  const prev = withoutHash(prevFullPath);
  const next = withoutHash(nextFullPath);
  if (prev === next) return false;
  if (next.split('?')[0] !== prev.split('?')[0]) return false;
  const share = (path: string) => new URLSearchParams(path.split('?')[1] ?? '').get('token') ?? '';
  if (share(next) !== share(prev)) return false;
  return true;
}

/** 是否「空值」（列表单元格显示 `—` 的判定，0 与 false 不算空） */
export function isBlankCell(value: unknown): boolean {
  if (value === undefined || value === null) return true;
  if (typeof value === 'string') return value.trim() === '';
  return false;
}
