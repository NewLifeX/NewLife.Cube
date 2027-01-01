/**
 * 字段配置抽屉的纯逻辑：草稿构建、比较、校验、提交载荷与字段展示辅助。
 */
import type { StudioColumn } from '../api';

/** 字段草稿。key 为客户端稳定标识（已有字段用编号，新建字段用临时 key） */
export interface FieldDraft {
  key: string;
  id: number | null;
  name: string;
  displayName: string;
  dataType: string;
  itemType: string;
  length: number;
  nullable: boolean;
  primaryKey: boolean;
  isRequired: boolean;
  isReadOnly: boolean;
  sensitive: boolean;
  showInList: boolean;
  showInSearch: boolean;
  showInAddForm: boolean;
  showInEditForm: boolean;
  showInDetailForm: boolean;
  enable: boolean;
  sort: number;
  width: string;
}

export type FieldErrorMap = Record<string, string>;

export interface FieldValidationResult {
  valid: boolean;
  errors: Record<string, FieldErrorMap>;
  firstInvalidKey: string | null;
}

export interface FieldItemTypeOption {
  value: string;
  label: string;
}

/** 字段名规则：字母或下划线开头，仅含字母、数字与下划线 */
export const FIELD_NAME_PATTERN = /^[A-Za-z_][A-Za-z0-9_]*$/;

/** 控件类型选项，对齐现有字段控件（ItemType 映射见 core/utils/fieldControl.ts） */
export const ITEM_TYPE_OPTIONS: readonly FieldItemTypeOption[] = [
  { value: '', label: '默认（按数据类型）' },
  { value: 'text', label: '文本' },
  { value: 'textarea', label: '多行文本' },
  { value: 'number', label: '数字' },
  { value: 'money', label: '金额' },
  { value: 'percent', label: '百分比' },
  { value: 'password', label: '密码' },
  { value: 'singleselect', label: '下拉选择（值集）' },
  { value: 'multipleselect', label: '下拉多选（值集）' },
  { value: 'date', label: '日期' },
  { value: 'datetime', label: '日期时间' },
  { value: 'switch', label: '开关' },
  { value: 'json', label: 'JSON' },
  { value: 'html', label: '富文本' },
  { value: 'markdown', label: 'Markdown' },
  { value: 'image', label: '图片' },
  { value: 'file', label: '文件' },
  { value: 'color', label: '颜色' },
  { value: 'icon', label: '图标' },
  { value: 'mail', label: '邮箱' },
  { value: 'mobile', label: '手机号' },
  { value: 'url', label: '网址' },
  { value: 'timespan', label: '时长' },
  { value: 'area', label: '地区' },
  { value: 'cron', label: 'Cron 表达式' },
  { value: 'user', label: '用户选择' },
];

/** 新建字段可选数据类型 */
export const DATA_TYPE_OPTIONS: readonly string[] = [
  'String',
  'Int32',
  'Int64',
  'Decimal',
  'Double',
  'Single',
  'Boolean',
  'DateTime',
  'Guid',
  'Byte[]',
];

function asText(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

function asNonNegativeInt(value: unknown): number {
  const n = Math.floor(Number(value));
  return Number.isFinite(n) && n > 0 ? n : 0;
}

/** 由服务端字段生成草稿 */
export function createFieldDraft(column: StudioColumn, index: number): FieldDraft {
  const id = column.id == null ? null : Number(column.id);
  return {
    key: id == null ? `new-column-${index}` : `column-${id}`,
    id: id != null && Number.isFinite(id) ? id : null,
    name: asText(column.name),
    displayName: asText(column.displayName),
    dataType: asText(column.dataType),
    itemType: asText(column.itemType),
    length: asNonNegativeInt(column.length),
    nullable: Boolean(column.nullable),
    primaryKey: Boolean(column.primaryKey),
    isRequired: Boolean(column.isRequired),
    isReadOnly: Boolean(column.isReadOnly),
    sensitive: Boolean(column.sensitive),
    showInList: Boolean(column.showInList),
    showInSearch: Boolean(column.showInSearch),
    showInAddForm: Boolean(column.showInAddForm),
    showInEditForm: Boolean(column.showInEditForm),
    showInDetailForm: Boolean(column.showInDetailForm),
    enable: Boolean(column.enable),
    sort: asNonNegativeInt(column.sort),
    width: asText(column.width),
  };
}

/** 按 Sort 升序稳定排序字段草稿 */
export function sortFieldDrafts(drafts: readonly FieldDraft[]): FieldDraft[] {
  return drafts
    .map((draft, index) => ({ draft, index }))
    .sort((a, b) => a.draft.sort - b.draft.sort || a.index - b.index)
    .map((item) => item.draft);
}

/** 把服务端字段归一为指定数据表的草稿列表（按 Sort 排序） */
export function buildFieldDrafts(
  columns: readonly StudioColumn[],
  tableId?: number | string,
): FieldDraft[] {
  const target = tableId == null ? '' : String(tableId);
  const drafts = columns
    .filter((column) => !target || column.tableId == null || String(column.tableId) === target)
    .map((column, index) => createFieldDraft(column, index));
  return sortFieldDrafts(drafts);
}

/** 新建字段草稿：默认启用、列表显示、三个表单都显示，排序排在当前末尾 */
export function createNewFieldDraft(existing: readonly FieldDraft[], key: string): FieldDraft {
  const sort = existing.reduce((max, draft) => Math.max(max, draft.sort), 0) + 1;
  return {
    key,
    id: null,
    name: '',
    displayName: '',
    dataType: 'String',
    itemType: 'text',
    length: 0,
    nullable: true,
    primaryKey: false,
    isRequired: false,
    isReadOnly: false,
    sensitive: false,
    showInList: true,
    showInSearch: false,
    showInAddForm: true,
    showInEditForm: true,
    showInDetailForm: true,
    enable: true,
    sort,
    width: '',
  };
}

/** 复制字段草稿列表 */
export function cloneFieldDrafts(drafts: readonly FieldDraft[]): FieldDraft[] {
  return drafts.map((draft) => ({ ...draft }));
}

/** 单个字段是否有未保存更改（新字段没有原始草稿，始终视为未保存） */
export function isFieldDraftDirty(draft: FieldDraft, original: FieldDraft | undefined): boolean {
  if (!original) return true;
  return (
    draft.name !== original.name ||
    draft.displayName !== original.displayName ||
    draft.dataType !== original.dataType ||
    draft.itemType !== original.itemType ||
    draft.length !== original.length ||
    draft.nullable !== original.nullable ||
    draft.isRequired !== original.isRequired ||
    draft.isReadOnly !== original.isReadOnly ||
    draft.sensitive !== original.sensitive ||
    draft.showInList !== original.showInList ||
    draft.showInSearch !== original.showInSearch ||
    draft.showInAddForm !== original.showInAddForm ||
    draft.showInEditForm !== original.showInEditForm ||
    draft.showInDetailForm !== original.showInDetailForm ||
    draft.enable !== original.enable ||
    draft.sort !== original.sort ||
    draft.width !== original.width
  );
}

/** 未保存字段的 key 集合（含新建字段） */
export function dirtyFieldKeys(
  work: readonly FieldDraft[],
  originals: readonly FieldDraft[],
): Set<string> {
  const byKey = new Map(originals.map((draft) => [draft.key, draft]));
  const dirty = new Set<string>();
  for (const draft of work) {
    const original = byKey.get(draft.key);
    if (!original || isFieldDraftDirty(draft, original)) dirty.add(draft.key);
  }
  return dirty;
}

/** 未保存字段数量 */
export function countDirtyFields(
  work: readonly FieldDraft[],
  originals: readonly FieldDraft[],
): number {
  return dirtyFieldKeys(work, originals).size;
}

/**
 * 已有字段的更新载荷：只包含实际变化的可编辑字段，字段名为服务端 PascalCase。
 */
export function diffFieldDraft(draft: FieldDraft, original: FieldDraft): Record<string, unknown> {
  const payload: Record<string, unknown> = {};
  if (draft.name !== original.name) payload.Name = draft.name.trim();
  if (draft.displayName !== original.displayName) payload.DisplayName = draft.displayName.trim();
  if (draft.dataType !== original.dataType) payload.DataType = draft.dataType.trim();
  if (draft.itemType !== original.itemType) payload.ItemType = draft.itemType.trim();
  if (draft.length !== original.length) payload.Length = asNonNegativeInt(draft.length);
  if (draft.nullable !== original.nullable) payload.Nullable = Boolean(draft.nullable);
  if (draft.isRequired !== original.isRequired) payload.IsRequired = Boolean(draft.isRequired);
  if (draft.isReadOnly !== original.isReadOnly) payload.IsReadOnly = Boolean(draft.isReadOnly);
  if (draft.sensitive !== original.sensitive) payload.Sensitive = Boolean(draft.sensitive);
  if (draft.showInList !== original.showInList) payload.ShowInList = Boolean(draft.showInList);
  if (draft.showInSearch !== original.showInSearch)
    payload.ShowInSearch = Boolean(draft.showInSearch);
  if (draft.showInAddForm !== original.showInAddForm)
    payload.ShowInAddForm = Boolean(draft.showInAddForm);
  if (draft.showInEditForm !== original.showInEditForm)
    payload.ShowInEditForm = Boolean(draft.showInEditForm);
  if (draft.showInDetailForm !== original.showInDetailForm)
    payload.ShowInDetailForm = Boolean(draft.showInDetailForm);
  if (draft.enable !== original.enable) payload.Enable = Boolean(draft.enable);
  if (draft.sort !== original.sort) payload.Sort = asNonNegativeInt(draft.sort);
  if (draft.width !== original.width) payload.Width = draft.width.trim();
  return payload;
}

/** 新建字段提交载荷 */
export function buildFieldCreatePayload(
  draft: FieldDraft,
  tableId: number | string,
): Record<string, unknown> {
  return {
    TableId: Number(tableId),
    Name: draft.name.trim(),
    DisplayName: draft.displayName.trim(),
    DataType: draft.dataType.trim(),
    ItemType: draft.itemType.trim(),
    Length: asNonNegativeInt(draft.length),
    Nullable: Boolean(draft.nullable),
    PrimaryKey: false,
    IsRequired: Boolean(draft.isRequired),
    IsReadOnly: Boolean(draft.isReadOnly),
    Sensitive: Boolean(draft.sensitive),
    ShowInList: Boolean(draft.showInList),
    ShowInSearch: Boolean(draft.showInSearch),
    ShowInAddForm: Boolean(draft.showInAddForm),
    ShowInEditForm: Boolean(draft.showInEditForm),
    ShowInDetailForm: Boolean(draft.showInDetailForm),
    Enable: Boolean(draft.enable),
    Sort: asNonNegativeInt(draft.sort),
    Width: draft.width.trim(),
  };
}

/** 校验单个字段 */
export function validateFieldDraft(
  draft: FieldDraft,
  allDrafts: readonly FieldDraft[],
): FieldErrorMap {
  const errors: FieldErrorMap = {};
  const isNew = draft.id == null;
  const name = draft.name.trim();
  const sameNames = name
    ? allDrafts.filter((item) => item.name.trim().toLowerCase() === name.toLowerCase())
    : [];
  if (!name) errors.name = '字段名不能为空';
  else if (name.length > 100) errors.name = '字段名不能超过 100 个字符';
  else if (isNew && !FIELD_NAME_PATTERN.test(name))
    errors.name = '字段名需以字母或下划线开头，仅含字母、数字与下划线';
  else if (isNew && sameNames.length > 1) errors.name = `字段名「${name}」重复，请更换`;

  const dataType = draft.dataType.trim();
  if (isNew && !dataType) errors.dataType = '请填写数据类型';
  else if (dataType.length > 50) errors.dataType = '数据类型不能超过 50 个字符';

  const displayName = draft.displayName.trim();
  if (!displayName) errors.displayName = '显示名不能为空';
  else if (displayName.length > 100) errors.displayName = '显示名不能超过 100 个字符';

  if (!Number.isInteger(draft.length) || draft.length < 0)
    errors.length = '长度需为不小于 0 的整数';
  if (!Number.isInteger(draft.sort) || draft.sort < 0) errors.sort = '排序需为不小于 0 的整数';
  if (draft.width.trim().length > 50) errors.width = '列宽不能超过 50 个字符';
  if (draft.itemType.trim().length > 50) errors.itemType = '控件类型不能超过 50 个字符';
  return errors;
}

/** 校验全部字段；返回第一个出错字段的 key 便于定位 */
export function validateAllFieldDrafts(drafts: readonly FieldDraft[]): FieldValidationResult {
  const errors: Record<string, FieldErrorMap> = {};
  let firstInvalidKey: string | null = null;
  for (const draft of drafts) {
    const fieldErrors = validateFieldDraft(draft, drafts);
    if (Object.keys(fieldErrors).length > 0) {
      errors[draft.key] = fieldErrors;
      if (firstInvalidKey == null) firstInvalidKey = draft.key;
    }
  }
  return { valid: firstInvalidKey == null, errors, firstInvalidKey };
}

/** 字段列表搜索：按字段名、显示名与数据类型模糊匹配 */
export function filterFieldDrafts(drafts: readonly FieldDraft[], keyword: string): FieldDraft[] {
  const kw = keyword.trim().toLowerCase();
  if (!kw) return [...drafts];
  return drafts.filter((draft) =>
    `${draft.name} ${draft.displayName} ${draft.dataType}`.toLowerCase().includes(kw),
  );
}

/** 编辑器头部类型文案 */
export function fieldTypeLabel(draft: Pick<FieldDraft, 'dataType' | 'length'>): string {
  const type = draft.dataType.trim();
  if (!type) return '未指定类型';
  const length = Number.isFinite(draft.length) && draft.length > 0 ? Math.trunc(draft.length) : 0;
  const lower = type.toLowerCase();
  if (lower === 'string') return `String(${length || 'max'})`;
  if (lower === 'decimal') return length ? `Decimal(${length})` : 'Decimal';
  return type;
}

/** 控件类型下拉选项；当前值不在预设内时追加一个自定义选项，避免回显空白 */
export function itemTypeOptionsWith(value: string): FieldItemTypeOption[] {
  const current = asText(value).trim();
  if (!current || ITEM_TYPE_OPTIONS.some((option) => option.value === current))
    return [...ITEM_TYPE_OPTIONS];
  return [...ITEM_TYPE_OPTIONS, { value: current, label: `自定义：${current}` }];
}

/** 数据类型下拉选项；当前值不在预设内时追加，避免回显空白 */
export function dataTypeOptionsWith(value: string): string[] {
  const current = asText(value).trim();
  if (!current || DATA_TYPE_OPTIONS.includes(current)) return [...DATA_TYPE_OPTIONS];
  return [...DATA_TYPE_OPTIONS, current];
}
