/**
 * 后端字段元数据 → 前端 `FieldMeta` 归一（唯一实现处）
 *
 * 这段逻辑原先内联在 `core/views/index.vue:153-173`，只有默认列表页能用。
 * 本文件把它提为公共纯函数，供 `core/engine/createCubeEngine.ts` 与业务页共用，
 * **不改动 `index.vue`**（保持既有页面行为零变化）。
 *
 * 契约要点：
 * - 字段 → 控件的映射一律走 `core/utils/fieldControl.ts`（唯一真理源），本文件不做控件判定；
 * - 搜索字段过滤口径与 `index.vue:192-197` 完全一致：主键与 `Guid` 永不进搜索；
 * - 表单字段过滤口径与 `index.vue:171-173` 一致：主键与只读字段不进可编辑表单。
 */
import type { FieldMeta } from '../types/field';
import type {
  BackendField,
  CubePageMeta,
  NormalizedPageFields,
  PageSetting,
} from '../engine/types';

/**
 * 后端字段 → 统一 `FieldMeta`，保留表单必填配置。
 * @param field 后端字段定义
 * @returns 用于页面渲染的字段元数据
 */
export function toFieldMeta(field: BackendField): FieldMeta {
  return {
    name: field.name,
    // 查询参数用小驼峰（后端下发），缺省时退回字段名
    queryName: field.queryName,
    displayName: field.displayName,
    description: field.description,
    category: field.category,
    visible: field.visible,
    header: field.header,
    headerTitle: field.headerTitle,
    url: field.url,
    target: field.target,
    text: field.text,
    title: field.title,
    dataAction: field.dataAction,
    valueField: field.valueField,
    textAlign: field.textAlign,
    // 列宽区间：漏传会让后端声明的 MinWidth/MaxWidth 失效，列宽退回默认
    minWidth: field.minWidth,
    maxWidth: field.maxWidth,
    class: field.class,
    typeName: field.typeName,
    itemType: field.itemType,
    length: field.length,
    precision: field.precision,
    scale: field.scale,
    nullable: field.nullable,
    // 保留显式 false，也保留旧接口缺少 required 时的 undefined。
    required: field.required,
    primaryKey: field.primaryKey,
    readOnly: field.readOnly,
    lovCode: field.lovCode,
    multiple: field.multiple,
    dataSource: field.dataSource,
    // 映射字段：漏了这一项，RoleName→RoleId 这类关联字段就退化成普通文本框
    mapField: field.mapField,
    mapTypeName: field.mapTypeName,
    // 关联表信息：漏传会让 map 搜索控件无法渲染，大基数关联（租户/部门）退回隐藏或数字区间
    mapProvider: field.mapProvider,
    // 关联表信息：漏传会让 map 搜索控件无法渲染，大基数关联（租户/部门）退回隐藏或数字区间
    // 级联子字典：漏了这一项，表单里的 LovSelect 就拿不到 :parent，「父变过滤子」静默失效
    parentField: field.parentField,
    view: field.view,
    props: field.props,
    virtual: field.virtual,
    kind: field.kind,
    end: field.end,
    field: field.field,
  };
}

/** 服务器写入时自动填充的审计字段：新增表单不该展示，否则非空约束会把「创建者/创建时间」变成必填卡死提交 */
const AuditFields = new Set([
  'CreateUser',
  'CreateUserId',
  'CreateTime',
  'CreateIP',
  'UpdateUser',
  'UpdateUserId',
  'UpdateTime',
  'UpdateIP',
  'TraceId',
]);

/** 是否为服务器自动填充的审计字段 */
export function isAuditField(name?: string): boolean {
  return !!name && AuditFields.has(name);
}

/** 后端字段 → 表单字段（过滤主键与只读） */
export function backendFieldsToFormFields(fields: BackendField[]): FieldMeta[] {
  // 映射字段（RoleName→RoleId）虽然属性只读，但它是可编辑的关联关系，详情视图也要显示名称，故保留
  return fields.filter((f) => !f.primaryKey && (!f.readOnly || f.mapField)).map(toFieldMeta);
}

/** 后端字段 → 新增表单字段（在通用过滤上再剔除自动填充的审计字段） */
export function backendFieldsToAddFormFields(fields: BackendField[]): FieldMeta[] {
  return backendFieldsToFormFields(fields.filter((f) => !isAuditField(f.name)));
}

/** 后端字段 → 搜索字段（过滤主键与 Guid） */
export function backendFieldsToSearchFields(fields: BackendField[]): FieldMeta[] {
  return fields
    // keyword 查询项由独立关键字框处理，不再生成重复输入框
    .filter((f) => f.kind !== 'keyword' && !f.primaryKey && f.typeName !== 'Guid')
    .map(toFieldMeta);
}

/** 后端字段 → 列表字段（保留全部，Guid/主键按只读文本渲染） */
export function backendFieldsToListFields(fields: BackendField[]): FieldMeta[] {
  return fields.map(toFieldMeta);
}

/** 把前端手写的 `FieldMeta[]` 当作覆盖字段时，补齐搜索/表单的过滤口径 */
export function normalizeOverrideFields(
  fields: FieldMeta[],
  kind: 'list' | 'search' | 'form',
): FieldMeta[] {
  if (kind === 'search') {
    return fields.filter((f) => !f.primaryKey && f.typeName !== 'Guid');
  }
  if (kind === 'form') {
    return fields.filter((f) => !f.primaryKey && !f.readOnly);
  }
  return fields;
}

/**
 * `meta` 元数据 → 归一字段集合。
 * 缺组按空数组处理，`setting` 缺省为 `{}`，保证视图侧可无条件消费。
 */
export function normalizePageMeta(meta?: CubePageMeta | null): NormalizedPageFields {
  const setting: PageSetting = meta?.setting ?? {};
  const listFields = backendFieldsToListFields(meta?.list ?? []);

  const rawSearch = meta?.search ?? [];
  const keywordField = rawSearch.find((f) => f.kind === 'keyword');

  // 兼容服务端原始结构（form/add）与 api-core 展开后的结构（editForm/addForm）
  const form = meta?.editForm ?? meta?.form ?? [];
  const add = meta?.addForm ?? meta?.add ?? form;

  return {
    setting,
    listFields,
    searchFields: backendFieldsToSearchFields(rawSearch),
    keyword: keywordField ? toFieldMeta(keywordField) : undefined,
    addFields: backendFieldsToAddFormFields(add),
    editFields: backendFieldsToFormFields(form),
    detailFields: backendFieldsToFormFields(meta?.detail ?? form),
    ui: meta?.ui ?? {},
    charts: meta?.charts ?? [],
    cards: meta?.cards ?? [],
  };
}
