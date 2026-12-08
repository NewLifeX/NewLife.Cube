/**
 * 字段 → 控件 统一映射（全项目唯一真理源）
 *
 * 规则（优先级）：
 *   1. ItemType 优先于 TypeName（后端显式声明想要的控件，如 image / json / color / mail …）
 *   2. Guid → readonly，且永不进搜索（主键 Id 仍走数值编辑）
 *   3. 枚举 / singleSelect / multipleSelect → 一律走 LOV：有 lovCode 远程拉值集，仅有 dataSource 时用本地选项，单选 lov / 多选 lovMulti
 *   4. 数值（Int32/Int64/Decimal/Double/Single）→ inputNumber
 *   5. 大文本（String 且 Length >= 300）→ textarea
 *   6. 未知类型兜底 input，永不白屏
 *
 * 本模块是 index.vue / form.vue / FormContent / ListTableContent / ListSearchBar
 * 共用的唯一映射函数，禁止在以上组件中再写本地 TYPE_TO_*_TYPE 映射。
 */

import type {
  FieldMeta,
  ControlType,
  SearchControlType,
  ListControlType,
} from '../types/field';

/** 数值类型集合 */
const NUMERIC_TYPES: ReadonlySet<string> = new Set([
  'Int32',
  'Int64',
  'Decimal',
  'Double',
  'Single',
]);

/** ItemType（小写） → 表单控件类型 的精确映射表（唯一真理表） */
const ITEM_TYPE_TO_CONTROL: Record<string, ControlType> = {
  file: 'upload',
  image: 'image',
  json: 'json',
  html: 'richHtml',
  richtext: 'richHtml',
  markdown: 'richMarkdown',
  color: 'color',
  icon: 'icon',
  mail: 'email',
  email: 'email',
  mobile: 'tel',
  phone: 'tel',
  fax: 'tel',
  password: 'password',
  url: 'url',
  textarea: 'textarea',
  number: 'inputNumber',
  avatar: 'image',
  attachment: 'upload',
  percent: 'inputNumber',
  percentage: 'inputNumber',
  money: 'inputNumber',
  area: 'area',
  area1: 'area',
  area2: 'area',
  area3: 'area',
  area4: 'area',
  timespan: 'timeSpan',
  singleselect: 'lov',
  multipleselect: 'lovMulti',
  lovtable: 'lov',
  lovtablemulti: 'lovMulti',
  user: 'user',
  cron: 'cron',
};

/** 解析 decimal(p,s) 形式的 ItemType */
export function parseDecimalItemType(itemType?: string): { precision: number; scale: number } | null {
  const match = /^decimal\(\s*(\d+)\s*,\s*(\d+)\s*\)$/i.exec((itemType ?? '').trim());
  return match ? { precision: Number(match[1]), scale: Number(match[2]) } : null;
}

/** 是否百分比字段 */
export function isPercentItemType(itemType?: string): boolean {
  const text = (itemType ?? '').trim().toLowerCase();
  return text === 'percent' || text === 'percentage';
}

/** 是否金额字段 */
export function isMoneyItemType(itemType?: string): boolean {
  return (itemType ?? '').trim().toLowerCase() === 'money';
}

/** 地区字段层级。area1~area4 对应省/市/区/街道，未声明默认三级 */
export function areaLevel(field: FieldMeta): number {
  const match = /^area([1-4])$/i.exec((field.itemType ?? '').trim());
  return match ? Number(match[1]) : 3;
}

/** 解析小写 ItemType */
function normalizeItemType(field: FieldMeta): string {
  return (field.itemType ?? '').trim().toLowerCase();
}

/** 后端是否下发了取值字典（枚举 / 关联表） */
export function hasDataSource(field: FieldMeta): boolean {
  return !!field.dataSource && Object.keys(field.dataSource).length > 0;
}

/**
 * 表单实际读写的模型键。
 *
 * 映射字段（`RoleName` 通过 Map 指向 `RoleId`）在元数据里是只读展示名，
 * 真正要提交的是关联键，因此读写键取 `mapField`，其余字段就是自身名称。
 *
 * @param field 字段元数据
 * @returns 模型键
 */
export function mapValueKey(field: FieldMeta): string {
  return field.mapField || field.name;
}

/**
 * 映射下拉的回显值。优先读关联键，缺键时用展示名反查 dataSource。
 * 纯数字键转 number，与选项值类型对齐。
 * 展示名重复时无法唯一确定关联键，返回 undefined，避免回显或提交错误的选项。
 *
 * @param field 字段元数据
 * @param read 按模型键取值（调用方负责大小写翻转）
 * @returns 与选项同型的值；无有效关联键且无法唯一匹配展示名时返回 undefined
 */
export function resolveMapSelectValue(field: FieldMeta, read: (key: string) => unknown): string | number | undefined {
  const raw = read(mapValueKey(field));
  const ds = field.dataSource ?? {};
  if (raw !== null && raw !== undefined && raw !== '') {
    const text = String(raw);
    if (text in ds) return enumOptionValue(text);
    if (typeof raw === 'number' || typeof raw === 'string') return raw;
    return undefined;
  }

  const label = read(field.name);
  if (label === null || label === undefined || label === '') return undefined;
  // 展示名可能重复，仅在唯一匹配时反查关联键。
  const matches = Object.entries(ds).filter(([, name]) => String(name) === String(label));
  return matches.length === 1 ? enumOptionValue(matches[0][0]) : undefined;
}

/** 映射键是否为数值类型。无数据源时据此退回数字输入而非文本 */
export function isNumericMapKey(field: FieldMeta): boolean {
  return NUMERIC_TYPES.has((field.mapTypeName ?? '').trim());
}

/**
 * 解析表单 / 编辑控件类型。
 *
 * @param field 字段元数据
 * @returns 控件类型（ControlType）
 */
export function resolveControl(field: FieldMeta): ControlType {
  // 1. ItemType 优先
  const itemType = normalizeItemType(field);
  if (itemType && ITEM_TYPE_TO_CONTROL[itemType]) {
    const control = ITEM_TYPE_TO_CONTROL[itemType];
    // singleSelect / multipleSelect 没有 lovCode 就没有远程值集，退回内联字典下拉（多选保持多选）
    if ((control === 'lov' || control === 'lovMulti') && !field.lovCode && hasDataSource(field)) {
      return control === 'lovMulti' ? 'multiSelect' : 'select';
    }
    return control;
  }
  // 带参数的 decimal(p,s) 与 file-zip / image-xxx 等前缀形式
  if (parseDecimalItemType(itemType)) return 'inputNumber';
  if (itemType.startsWith('file')) return 'upload';
  if (itemType.startsWith('image')) return 'image';
  if (itemType.startsWith('timespan')) return 'timeSpan';

  // 2. 映射字段（RoleName→RoleId 等）：值集码优先走远程 LOV；有关联表数据源时渲染下拉并提交关联键；
  //    关联表过大未下发数据源时，整型键退回键值输入；
  //    字符串/复合键（如 RoleNames→RoleIds）没有可编辑语义，按只读文本展示虚拟值
  if (field.mapField) {
    if (field.lovCode) return field.multiple ? 'lovMulti' : 'lov';
    if (hasDataSource(field)) return 'mapSelect';
    return isNumericMapKey(field) ? 'mapInput' : 'readonly';
  }

  const typeName = field.typeName;

  // 2. Guid → 只读（主键 Id 不在此列，仍走数值/主键编辑）
  if (typeName === 'Guid') {
    return 'readonly';
  }

  // 3. 枚举 / 单选 / 多选：lovCode 由后端下发，统一走 LOV
  if (field.lovCode) {
    return field.multiple || itemType === 'multipleselect' ? 'lovMulti' : 'lov';
  }

  // 3.1 无 lovCode 但后端下发 dataSource（枚举字典 / 关联表）→ 本地下拉，提交数字避免枚举反序列化失败
  if (hasDataSource(field)) {
    // 多选字典（如角色组 RoleIds）必须渲染多选，否则只能选出一个角色
    return field.multiple || itemType === 'multipleselect' ? 'multiSelect' : 'select';
  }

  // 4. 已知 CLR 类型
  if (typeName === 'Boolean') return 'switch';
  if (typeName === 'DateTime') return 'datePicker';
  if (typeName === 'TimeSpan') return 'timePicker';
  if (NUMERIC_TYPES.has(typeName)) return 'inputNumber';

  // 枚举类型名（非标准基元，且无 lovCode 兜底）按 lov 渲染
  if (typeName === 'Enum') return 'lov';

  // 5. 字符串：大文本 → textarea
  if (typeName === 'String') {
    const len = field.length ?? 0;
    if (len >= 300) return 'textarea';
    return 'input';
  }

  // 6. 兜底：普通文本输入，永不白屏
  return 'input';
}

/**
 * 解析动态搜索控件类型。
 *
 * @param field 字段元数据（Guid / 主键已在上游过滤，不会进入搜索）
 * @returns 搜索控件类型（SearchControlType）
 */
export function resolveSearchControl(field: FieldMeta): SearchControlType {
  const itemType = normalizeItemType(field);

  // ItemType 优先
  if (itemType.startsWith('file') || itemType.startsWith('image')) return 'fileExists';
  if (isPercentItemType(itemType) || isMoneyItemType(itemType) || parseDecimalItemType(itemType)) return 'numberRange';
  if (itemType === 'area' || itemType === 'area1' || itemType === 'area2' || itemType === 'area3' || itemType === 'area4') return 'area';
  if (itemType === 'singleselect') return 'lov';
  if (itemType === 'multipleselect') return 'lovMulti';
  if (itemType === 'lovtable') return 'lov';
  if (itemType === 'lovtablemulti') return 'lovMulti';

  // 大基数关联（用户等）：远程模糊选择，提交关联编号
  if (itemType === 'user') return 'user';

  const typeName = field.typeName;

  // Guid / 主键：上游已过滤，这里兜底不进搜索
  if (typeName === 'Guid') return 'text';

  // LOV 驱动：优先值集编码（远程拉取），其次后端已下发的 dataSource（本地选项）
  if (field.lovCode || hasDataSource(field)) {
    return field.multiple || itemType === 'multipleselect' ? 'lovMulti' : 'lov';
  }

  // 关联表映射（`mapField` + `mapProvider`）：大基数关联按远程模糊选择，其余由 LOV/dataSource 覆盖
  if (field.mapField && field.mapProvider) return 'map';

  // 已知 CLR 类型
  if (typeName === 'Boolean') return 'switch';
  // ItemType=date 只到年月日，搜索用日期区间，避免要求用户填时分秒
  if (typeName === 'DateTime') return itemType === 'date' ? 'dateRange' : 'datetimeRange';
  if (typeName === 'TimeSpan') return 'timeRange';
  // 无数据源、无映射的数值列：区间查询对运维无意义，按约定不提供该搜索项
  if (NUMERIC_TYPES.has(typeName)) return 'hidden';

  // 默认模糊文本
  return 'text';
}

/**
 * 解析列表单元格渲染类型。
 *
 * @param field 字段元数据
 * @returns 列表渲染类型（ListControlType）
 */
export function resolveListControl(field: FieldMeta): ListControlType {
  const itemType = normalizeItemType(field);

  // 带后缀的附件类型（image-jpg / file-zip 等）与 MVC `IsAttachment` 同口径
  if (itemType.startsWith('image')) return 'image';
  if (itemType.startsWith('file')) return 'file';

  // ItemType 优先
  switch (itemType) {
    case 'image':
      return 'image';
    case 'file':
      return 'file';
    case 'color':
      return 'color';
    case 'icon':
      return 'icon';
    case 'json':
      return 'json';
    case 'html':
    case 'markdown':
      return 'html';
    case 'mail':
    case 'mobile':
    case 'url':
      return 'text';
    case 'singleselect':
    case 'multipleselect':
      return 'lov';
    case 'percent':
    case 'percentage':
    case 'money':
      return 'number';
  }
  if (parseDecimalItemType(itemType)) return 'number';

  const typeName = field.typeName;

  if (typeName === 'Guid') return 'readonly';
  if (typeName === 'Boolean') return 'boolean';
  if (typeName === 'DateTime') return 'date';
  if (typeName === 'TimeSpan') return 'time';
  if (NUMERIC_TYPES.has(typeName)) return 'number';

  // 枚举 / LOV
  if (field.lovCode || typeName === 'Enum') return 'lov';

  // 默认文本
  return 'text';
}

/** 表单全宽控件（占满整行） */
const FULL_WIDTH_CONTROLS: ReadonlySet<ControlType> = new Set([
  'textarea',
  'json',
  'richHtml',
  'richMarkdown',
  'upload',
  'image',
  'lovMulti',
]);

/** 判断某控件是否应占满整行 */
export function isFullWidthControl(control: ControlType): boolean {
  return FULL_WIDTH_CONTROLS.has(control);
}

/**
 * XCode 审计 auto-fill 列名单（精确名，匹配时大小写不敏感）。
 *
 * 这些列由 XCode 实体基类在落库时自动填充（创建人/创建时间/创建 IP/更新人/更新时间/更新 IP），
 * 旧版 /meta 若未标注 readOnly 或 required，客户端必须在默认推导中排除这些列，
 * 否则表单出现「用户不可见却必填」的死锁（区域级多个页面同因）。
 * 新版 /meta 已直接下发 required，此名单仅用于兼容旧版元数据和手写字段。
 * 名单为精确名匹配：前缀命中（如 CreateUserIdEx）不算。
 */
export const SERVER_AUDIT_FILL_FIELDS: ReadonlySet<string> = new Set([
  'createuserid',
  'createtime',
  'createip',
  'updateuserid',
  'updatetime',
  'updateip',
]);

/** 判断字段是否为服务端审计 auto-fill 列（精确名，大小写不敏感） */
export function isServerAuditFillField(field: FieldMeta): boolean {
  return SERVER_AUDIT_FILL_FIELDS.has(field.name.trim().toLowerCase());
}

/**
 * 表单渲染和提交校验使用相同的显隐条件。
 * @param field 字段元数据
 * @param model 当前表单模型，用于求值 visibleWhen
 * @returns 字段是否应显示
 */
export function isFormFieldVisible(field: FieldMeta, model: Record<string, unknown>): boolean {
  return !field.hidden && (field.visibleWhen?.(model) ?? true);
}

/**
 * 判断字段是否必填（表单星号展示与提交前校验共用同一判定，避免两处口径漂移）。
 *
 * 主键和只读控件不参与必填。preset 的 requiredWhen 动态必填优先于静态判定，
 * 传入 model 时按其返回值覆盖；未传 model（静态场景）则使用后端 required。
 *
 * 旧版元数据和手写字段缺少 required 时，沿用非可空且可编辑的默认规则：
 * Boolean 开关天然有值（false=否 即默认态），无需强制用户操作。
 * 映射字段（RoleName→RoleId）的取值取决于关联键，虚拟属性不可空不代表必须选择。
 * XCode 审计 auto-fill 列（见 SERVER_AUDIT_FILL_FIELDS）由后端落库时填充，
 * 避免用户在扩展分组看不到这些字段时也被提交校验拦死。
 *
 * @param field 字段元数据
 * @param model 表单模型；提供时用于求值 `requiredWhen`
 * @returns true 表示必填
 */
export function isRequiredField(field: FieldMeta, model?: Record<string, unknown>): boolean {
  // 主键及只读控件无法通过用户输入满足必填要求。
  if (field.primaryKey || (field.readOnly && !field.mapField) || resolveControl(field) === 'readonly') return false;
  // preset 的动态必填优先：FormContent 展示星号与提交前校验共用同一口径。
  if (model !== undefined && field.requiredWhen) return field.requiredWhen(model);
  // 显式 false 是有效配置，只有缺少 required 才进入旧规则。
  if (field.required !== undefined) return field.required === true;
  // 兼容旧元数据：开关、映射字段（与 MVC _Form_Map 同口径）、审计 auto-fill 列默认选填。
  return !field.nullable && field.typeName !== 'Boolean' && !field.mapField && !isServerAuditFillField(field);
}

/**
 * 校验值与映射下拉的回显值使用相同规则。
 * @param field 字段元数据
 * @param read 按模型键取值的函数
 * @returns 映射下拉的关联键或普通控件的提交值
 */
export function formFieldValue(field: FieldMeta, read: (key: string) => unknown): unknown {
  return resolveControl(field) === 'mapSelect' ? resolveMapSelectValue(field, read) : read(mapValueKey(field));
}

/**
 * 提交前序列化：将多选字段（后端以 String 列存储）的 string[] 合并为逗号分隔字符串，
 * 避免 System.Text.Json 将数组绑定到 String 属性时报错。
 *
 * 判定多选：field.multiple 为 true，或 itemType 为 'multipleSelect'（lovMulti 控件来源）。
 * 仅当值为数组时才合并，其它类型原样透传。
 * 后续补齐可唯一反查的必填关联键，处理 preset 默认值及选填的非空数值。
 *
 * @param model 表单数据对象
 * @param fields 字段元数据（用于判定多选、关联键、默认值及必填）
 * @returns 序列化后的提交对象（多选字段已转为逗号分隔字符串，空的选填非空数值已按规则处理）
 */
export function serializeSubmitModel(
  model: Record<string, unknown>,
  fields: FieldMeta[],
): Record<string, unknown> {
  const multiNames = new Set(
    fields
      .filter((f) => f.multiple || f.itemType === 'multipleSelect')
      .map((f) => f.name.toLowerCase()),
  );
  const out: Record<string, unknown> = {};
  for (const [k, v] of Object.entries(model)) {
    if (multiNames.has(k.toLowerCase()) && Array.isArray(v)) {
      out[k] = (v as unknown[]).map(String).join(',');
    } else {
      out[k] = v;
    }
  }

  // 模型键可能来自详情 PascalCase 或前端 camelCase，按大小写不敏感的索引读取。
  const keys = new Map(Object.keys(out).map((key) => [key.toLowerCase(), key]));
  const read = (key: string) => out[keys.get(key.toLowerCase()) ?? key];
  for (const field of fields) {
    const valueKey = mapValueKey(field);
    const key = keys.get(valueKey.toLowerCase());
    const required = isRequiredField(field, model);
    // 详情只返回映射显示名时，必填控件可能已正确回显。唯一反查成功后补齐实际提交的关联键。
    if (required && field.mapField && isFormFieldVisible(field, model) && (key === undefined || out[key] == null || out[key] === '')) {
      const value = formFieldValue(field, read);
      if (value !== undefined) {
        out[key ?? valueKey] = value;
        continue;
      }
    }
    if (key === undefined) continue;
    const value = out[key];
    if (value !== null && value !== undefined && value !== '') continue;

    // preset 默认值兜底：可空化展示的数值字段留空时，提交 ''/null 会被后端
    // 不可空 Int32 等属性拒收，按其声明的 defaultValue 回填（键名大小写不敏感）。
    if (field.defaultValue !== undefined) {
      out[key] = field.defaultValue;
    } else if (!required && !field.nullable && !field.mapField && NUMERIC_TYPES.has(field.typeName)) {
      // 清空选填的不可空数值时省略键，让新增使用默认值，编辑保留原值。
      delete out[key];
    }
  }

  return out;
}

/**
 * 提交前把文本字段的空值（null/undefined）归一为空串。
 *
 * 单对象配置页的模型属性多是不可空 `String`（如 `SysConfig.Name`），请求体中的 null 会触发
 * ASP.NET Core 对不可空引用类型的隐式 `[Required]` 校验，返回 code=-2「xxx field is required」，
 * 表现为「留空即使用默认值」的配置项永远保存失败。空串不触发该校验，与 MVC 表单提交语义一致。
 *
 * @param model 表单数据
 * @param fields 字段元数据（用于判定哪些字段是文本字段）
 * @returns 归一后的新对象，不修改入参
 */
export function normalizeEmptyTextValues(
  model: Record<string, unknown>,
  fields: FieldMeta[],
): Record<string, unknown> {
  if (!model) return {};

  // 后端字段名为 PascalCase，模型键为 camelCase，按不区分大小写匹配
  const textNames = new Set(
    fields
      .filter((field) => (field.typeName ?? '').trim().toLowerCase() === 'string')
      .map((field) => field.name.toLowerCase()),
  );
  const out: Record<string, unknown> = { ...model };
  if (textNames.size === 0) return out;

  for (const key of Object.keys(out)) {
    if (!textNames.has(key.toLowerCase())) continue;
    if (out[key] === null || out[key] === undefined) out[key] = '';
  }

  return out;
}

/**
 * 枚举选项值归一：dataSource 的键为字符串（如 "1"），而提交目标模型可能是枚举 / Int32，
 * 纯数字键转 number（System.Text.Json 把数字转枚举）；非数字键（如名称型字典）原样返回。
 *
 * @param key dataSource 的键
 * @returns number（纯数字键）或原字符串
 */
export function enumOptionValue(key: string): string | number {
  if (/^-?\d+$/.test(key)) return Number(key);
  return key;
}

/**
 * 推导数值控件的小数精度（传给 el-input-number 的 :precision）。
 *
 * 规则（与后端约定一致）：
 *   - 后端返回了有效精度（scale > 0，如 Decimal Scale=2）→ 直接用返回的精度；
 *   - 后端返回 0 精度或根本没下发 scale（即「该有精度却没配」）→ 按 CLR 类型给默认精度：
 *       · 单精度 Single  → 4 位
 *       · 双精度 Double  → 8 位
 *       · 十进制 Decimal → 2 位
 *       · 整数 Int32/Int64 → 0 位（本就无小数）
 *   - 未识别类型兜底 undefined（不限制）。
 *
 * 注意：scale === 0 一律视为「未配置精度」，不会真的用 0（否则浮点字段丢失小数位）。
 *
 * @param field 字段元数据
 * @returns 小数位数（0=整数），undefined 表示不限制
 */
export function resolveNumberPrecision(field: FieldMeta): number | undefined {
  // itemType=decimal(p,s) 声明的精度优先于 BindColumn.Scale
  const decimalType = parseDecimalItemType(field.itemType);
  if (decimalType) return decimalType.scale;

  // 后端显式返回了有效精度 → 直接用返回的精度
  const scale = field.scale ?? 0;
  if (scale > 0) return scale;

  // scale 为 0 或未下发 → 按 CLR 类型给默认精度（整数固定 0 位）
  switch (field.typeName) {
    case 'Int32':
    case 'Int64':
      return 0;
    case 'Single':
      return 4;
    case 'Double':
      return 8;
    case 'Decimal':
      return 2;
    default:
      return undefined;
  }
}

/**
 * 推导数值控件的步进值（el-input-number 的 :step）。
 * 与 resolveNumberPrecision 配合使用，避免步进超过精度范围。
 *
 * 规则同 resolveNumberPrecision：返回了精度（scale>0）按精度算步进，
 * 否则按类型给合理默认步进（浮点 0.1 / 十进制 0.01 / 整数 1）。
 *
 * @param field 字段元数据
 * @returns 步进值
 */
export function resolveNumberStep(field: FieldMeta): number {
  const decimalType = parseDecimalItemType(field.itemType);
  const scale = decimalType?.scale ?? field.scale ?? 0;
  if (scale > 0) return Math.pow(10, -scale);
  if (field.typeName === 'Single' || field.typeName === 'Double') return 0.1;
  if (field.typeName === 'Decimal') return 0.01;
  return 1; // 整数默认步进 1
}
