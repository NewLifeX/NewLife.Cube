/**
 * 数据表设置与新建数据表的纯逻辑：草稿比较、校验、提交载荷与行级权限说明。
 */
import type { StudioDatabase, StudioTable } from '../api';

/** 表设置草稿。资源编码与所属连接在设置页只读，不参与草稿比较与提交 */
export interface TableSettingsDraft {
  displayName: string;
  name: string;
  tableName: string;
  databaseId: number;
  sort: number;
  enable: boolean;
  description: string;
  rowFilter: string;
  systemRoles: string;
}

/** 新建数据表表单模型 */
export interface TableCreateForm {
  databaseId?: number;
  name: string;
  displayName: string;
  tableName: string;
  description: string;
  enable: boolean;
}

export type TableFieldErrorMap = Record<string, string>;

export const ROW_FILTER_PLACEHOLDER = '例如 TenantId = {#TenantId}';
export const TABLE_NAME_PATTERN = /^[A-Za-z][A-Za-z0-9_]*$/;

function asText(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

function asNumber(value: unknown, fallback = 0): number {
  const n = Number(value);
  return Number.isFinite(n) ? n : fallback;
}

/** 由服务端数据生成表设置草稿 */
export function createTableSettingsDraft(table: StudioTable): TableSettingsDraft {
  return {
    displayName: asText(table.displayName),
    name: asText(table.name),
    tableName: asText(table.tableName),
    databaseId: asNumber(table.databaseId),
    sort: asNumber(table.sort),
    enable: Boolean(table.enable),
    description: asText(table.description),
    rowFilter: asText(table.rowFilter),
    systemRoles: asText(table.systemRoles),
  };
}

/** 复制表设置草稿 */
export function cloneTableSettingsDraft(draft: TableSettingsDraft): TableSettingsDraft {
  return { ...draft };
}

/** 表设置是否有未保存更改（只读字段不参与比较） */
export function isTableSettingsDirty(
  work: TableSettingsDraft,
  original: TableSettingsDraft,
): boolean {
  return (
    work.displayName !== original.displayName ||
    work.tableName !== original.tableName ||
    work.sort !== original.sort ||
    work.enable !== original.enable ||
    work.description !== original.description ||
    work.rowFilter !== original.rowFilter ||
    work.systemRoles !== original.systemRoles
  );
}

/** 校验表设置；键名与表单字段对应，便于内联展示 */
export function validateTableSettings(draft: TableSettingsDraft): TableFieldErrorMap {
  const errors: TableFieldErrorMap = {};
  const displayName = draft.displayName.trim();
  if (!displayName) errors.displayName = '显示名不能为空';
  else if (displayName.length > 100) errors.displayName = '显示名不能超过 100 个字符';

  const tableName = draft.tableName.trim();
  if (!tableName) errors.tableName = '物理表或视图名不能为空';
  else if (tableName.length > 200) errors.tableName = '物理表或视图名不能超过 200 个字符';

  if (!Number.isInteger(draft.sort) || draft.sort < 0) errors.sort = '排序需为不小于 0 的整数';
  if (draft.description.trim().length > 500) errors.description = '说明不能超过 500 个字符';
  if (draft.rowFilter.trim().length > 1000) errors.rowFilter = '过滤表达式不能超过 1000 个字符';
  if (draft.systemRoles.trim().length > 500) errors.systemRoles = '豁免角色不能超过 500 个字符';
  return errors;
}

/** 表设置提交载荷：只包含本页可编辑字段，资源编码与所属连接不提交 */
export function buildTableSettingsPayload(draft: TableSettingsDraft): Record<string, unknown> {
  return {
    DisplayName: draft.displayName.trim(),
    TableName: draft.tableName.trim(),
    Sort: Number.isInteger(draft.sort) ? draft.sort : 0,
    Enable: Boolean(draft.enable),
    Description: draft.description.trim(),
    RowFilter: draft.rowFilter.trim(),
    SystemRoles: draft.systemRoles.trim(),
  };
}

/** 新建数据表默认表单；优先带入当前筛选的连接 */
export function createDefaultTableForm(
  databases: readonly StudioDatabase[],
  preferredDatabaseId?: number | string | null,
): TableCreateForm {
  const preferred =
    preferredDatabaseId == null
      ? undefined
      : databases.find((database) => String(database.id) === String(preferredDatabaseId));
  const first = preferred ?? databases[0];
  return {
    databaseId: first ? Number(first.id) : undefined,
    name: '',
    displayName: '',
    tableName: '',
    description: '',
    enable: true,
  };
}

/** 校验新建数据表表单；同一连接下资源编码不可重复 */
export function validateTableCreateForm(
  form: TableCreateForm,
  databases: readonly StudioDatabase[],
  existingTables: readonly StudioTable[],
): TableFieldErrorMap {
  const errors: TableFieldErrorMap = {};
  const databaseId = form.databaseId == null ? undefined : Number(form.databaseId);
  const connectionExists =
    databaseId != null && databases.some((database) => Number(database.id) === databaseId);
  if (!connectionExists)
    errors.databaseId = databases.length ? '请选择所属连接' : '请先创建数据连接';

  const name = form.name.trim();
  if (!name) errors.name = '请填写资源编码';
  else if (name.length > 100) errors.name = '资源编码不能超过 100 个字符';
  else if (!TABLE_NAME_PATTERN.test(name))
    errors.name = '资源编码需以字母开头，仅含字母、数字与下划线';
  else if (
    connectionExists &&
    existingTables.some(
      (table) =>
        Number(table.databaseId) === databaseId &&
        asText(table.name).trim().toLowerCase() === name.toLowerCase(),
    )
  ) {
    errors.name = `资源编码「${name}」在当前连接下已被占用，请更换`;
  }

  const displayName = form.displayName.trim();
  if (!displayName) errors.displayName = '请填写显示名';
  else if (displayName.length > 100) errors.displayName = '显示名不能超过 100 个字符';

  const tableName = form.tableName.trim();
  if (!tableName) errors.tableName = '请填写物理表或视图名';
  else if (tableName.length > 200) errors.tableName = '物理表或视图名不能超过 200 个字符';

  if (asText(form.description).trim().length > 500) errors.description = '说明不能超过 500 个字符';
  return errors;
}

/** 新建数据表提交载荷 */
export function buildTableCreatePayload(form: TableCreateForm): Record<string, unknown> {
  return {
    DatabaseId: Number(form.databaseId),
    Name: form.name.trim(),
    DisplayName: form.displayName.trim(),
    TableName: form.tableName.trim(),
    Description: form.description.trim(),
    Enable: Boolean(form.enable),
  };
}

/** 拆分豁免角色：允许中英文逗号、顿号、分号与换行分隔 */
export function splitRoleNames(value: string | null | undefined): string[] {
  return asText(value)
    .split(/[,，、;；\n]+/)
    .map((item) => item.trim())
    .filter(Boolean);
}

/** 行级权限摘要说明，供表设置页实时展示 */
export function describeRowPermission(
  rowFilter: string | null | undefined,
  systemRoles: string | null | undefined,
): string {
  const filter = asText(rowFilter).trim();
  const roles = splitRoleNames(systemRoles);
  const expression = filter ? `当前表达式：${filter}` : '未配置过滤表达式（返回全部行）';
  const roleText = roles.length ? `豁免角色：${roles.join('、')}` : '无豁免角色';
  const reserved =
    !filter && roles.length > 0
      ? '；表达式留空而填写了豁免角色时，仅表示配置预留，不改变默认全量可见'
      : '';
  return `${expression}；${roleText}${reserved}。`;
}
