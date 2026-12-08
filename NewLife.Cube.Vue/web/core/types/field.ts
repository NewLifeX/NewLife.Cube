/**
 * 字段映射共享类型定义（全项目唯一契约来源）
 *
 * 后端 meta 下发的字段元数据（NewLife.Cube `DataField`）经前端归一为 `FieldMeta`，
 * 由 `web/core/utils/fieldControl.ts` 统一解析为控件类型，驱动
 * 列表渲染 / 动态搜索 / 表单编辑 三处视图。
 *
 * 后端 `DataField` 序列化为 camelCase：name / displayName / typeName / itemType /
 * length / nullable / primaryKey / readOnly / lovCode / description。
 */

/** 表单 / 编辑控件类型（全项目唯一枚举） */
export type ControlType =
  | 'input' // 普通文本输入
  | 'textarea' // 大文本多行
  | 'inputNumber' // 数值输入
  | 'switch' // 布尔开关
  | 'datePicker' // 日期时间选择
  | 'timePicker' // 时间选择（HH:mm:ss）
  | 'lov' // 值集单选（枚举 / 单选）
  | 'lovMulti' // 值集多选
  | 'upload' // 文件上传
  | 'image' // 图片上传 + 预览
  | 'json' // Json 编辑器
  | 'richHtml' // 富文本（html）
  | 'richMarkdown' // 富文本（markdown）
  | 'color' // 颜色选择器
  | 'icon' // 图标选择器
  | 'email' // 邮箱（带校验）
  | 'tel' // 手机（带校验）
  | 'url' // 网址（带校验）
  | 'password' // 密码（遮蔽显示，ItemType=password）
  | 'readonly' // 只读文本（Guid 等）
  | 'select' // 枚举 / 字典下拉（后端下发 dataSource）
  | 'multiSelect' // 字典多选（后端下发 dataSource + multiple）
  | 'mapSelect' // 映射下拉（RoleName→RoleId 等，按关联表数据源选择并提交关联键）
  | 'mapInput' // 映射键值输入（关联表过大、无数据源时退回）
  | 'timeSpan' // 时长（时:分:秒 分栏输入，ItemType=TimeSpan）
  | 'area' // 地区级联（ItemType=area1~4）
  | 'user' // 大基数用户（ItemType=user）：远程模糊选择，提交用户编号
  | 'cron'; // Cron 表达式（ItemType=cron）：六段编辑 + 模板 + 人话预览

/** 动态搜索控件类型（搜索区子集） */
export type SearchControlType =
  | 'text' // 模糊文本
  | 'numberRange' // 数值范围
  | 'dateRange' // 日期范围
  | 'datetimeRange' // 日期时间范围
  | 'timeRange' // 时间范围
  | 'lov' // 值集单选
  | 'lovMulti' // 值集多选
  | 'switch' // 布尔（是 / 否）
  | 'fileExists' // 附件存在性（有 / 无）
  | 'user' // 大基数关联（用户）：远程模糊选择，提交用户编号
  | 'map' // 关联表映射（mapField + mapProvider）：远程模糊选择，提交关联键
  | 'hidden' // 不提供搜索：无数据源、无映射的数值列
  | 'area'; // 地区级联（ItemType=area1~4）

/** 列表单元格渲染类型 */
export type ListControlType =
  | 'text' // 普通文本
  | 'number' // 数值（右对齐）
  | 'boolean' // 布尔（开关 / 标签）
  | 'date' // 日期
  | 'time' // 时间（HH:mm:ss）
  | 'color' // 颜色色块
  | 'icon' // 图标预览
  | 'image' // 图片缩略图
  | 'json' // Json 折叠展示
  | 'html' // 富文本摘要
  | 'lov' // 值集翻译（标签）
  | 'file' // 文件链接
  | 'readonly'; // 只读文本（Guid）

/** 选项（保留字段，LOV 模式下前端经 lovCode 从接口拉取，不再前端硬编码） */
export interface FieldOption {
  value: string | number;
  label: string;
}

/**
 * 统一字段元数据。后端 `DataField` 前端归一结构。
 */
export interface FieldMeta {
  /** 字段名（与后端属性名一致，如 Id / Name / Kind） */
  name: string;
  /** 查询参数名（小驼峰，如 parentId）。缺省时用 name，兼容尚未下发该字段的后端 */
  queryName?: string;
  /** 显示名（中文标签） */
  displayName?: string;
  /** CLR 类型名：String / Int32 / Int64 / Decimal / Double / Single / Boolean / DateTime / TimeSpan / Enum / Guid / 枚举真实类型名 */
  typeName: string;
  /** 后端 ItemType：image / file / json / html / markdown / color / icon / mail / mobile / url / singleSelect / multipleSelect / date / time 等 */
  itemType?: string;
  /** 字段长度（String 大文本判定依据，Length >= 300 视为大文本） */
  length?: number;
  /** 数值精度（后端 BindColumn.Precision，总位数） */
  precision?: number;
  /** 小数位数（后端 BindColumn.Scale，用于 el-input-number 的 step/precision） */
  scale?: number;
  /** 是否允许空 */
  nullable?: boolean;
  /** 新增或编辑表单的必填标记，由元数据提供。缺省时兼容旧规则，false 表示选填 */
  required?: boolean;
  /** 是否主键 */
  primaryKey?: boolean;
  /** 是否只读 */
  readOnly?: boolean;
  /** 描述（用作表单占位提示） */
  description?: string;
  /** 字段分类（表单分组） */
  category?: string;
  /** 是否显示（列表列） */
  visible?: boolean;
  /** 表头文字。优先于 displayName */
  header?: string;
  /** 表头提示文字 */
  headerTitle?: string;
  /** 单元格链接。支持 {字段名} 与 {page:参数名} 占位符 */
  url?: string;
  /** 链接目标。_blank / _self */
  target?: string;
  /** 单元格文字。支持 {字段名} 与 {page:参数名} 占位符 */
  text?: string;
  /** 单元格提示文字。支持占位符 */
  title?: string;
  /** 数据动作。action 表示点击链接走 AJAX 请求后刷新列表 */
  dataAction?: string;
  /** 取值字段。列表单元格优先取该字段值，为空时回退本字段 */
  valueField?: string;
  /** 文本对齐。后端 TextAligns 枚举值（1/2/3）或 left/center/right */
  textAlign?: string | number;
  /** 列宽。preset 覆盖，数字为像素，'auto' 为自适应 */
  width?: number | 'auto';
  /** 列最小宽度（像素）。与 maxWidth 搭配时列宽随内容在两者之间撑开 */
  minWidth?: number;
  /** 列最大宽度（像素）。超出上限才省略 */
  columnMaxWidth?: number;
  /** 固定列。preset 覆盖 */
  fixed?: 'left' | 'right';
  /** 是否隐藏。preset 覆盖 */
  hidden?: boolean;
  /** 溢出提示开关。preset 覆盖：false 关闭引擎 show-overflow-tooltip（自定义插槽自带 el-tooltip 时防双提示叠加） */
  overflowTooltip?: boolean;
  /** 行/模型级显示条件。preset 覆盖 */
  visibleWhen?: (model: Record<string, unknown>) => boolean;
  /** 行/模型级必填条件。preset 覆盖 */
  requiredWhen?: (model: Record<string, unknown>) => boolean;
  /**
   * 默认值。preset 覆盖：新增表单初始值，且留空提交时按此值回填。
   * 用于把后端“非空数值列”（如 Int32 的 Logins/OnlineTime）在表单上呈现为可留空、留空即取默认值。
   */
  defaultValue?: unknown;
  /** 最大宽度。超长文本截断到该字符数 */
  maxWidth?: number;
  /** 单元格样式类 */
  class?: string;
  /** 值集编码（枚举 / singleSelect / multipleSelect 由后端静态构造下发，前端绝不硬编码） */
  lovCode?: string;
  /** 映射键字段名（如 `RoleId`）。有值时表单渲染为关联下拉，提交的是该键而不是本字段 */
  mapField?: string;
  /** 关联表信息（实体/主键/显示字段）。大基数关联用它做远程模糊选择 */
  mapProvider?: { entity?: string; key?: string; display?: string; table?: string };
  /** 映射键的类型名（如 `Int32`）。无数据源时用于退回数字/文本键值输入 */
  mapTypeName?: string;
  /** 是否多选（multipleSelect 为 true；亦可由前端在映射时推导） */
  multiple?: boolean;
  /** 选项（保留，LOV 模式一般留空） */
  options?: FieldOption[];
  /**
   * 后端下发的取值字典（枚举 / 字典字段，如 { "1": "小时", "2": "班次" }）。
   * 与 lovCode 二选一：有 lovCode 走 LOV 远程拉取；否则用本地 dataSource 渲染下拉。
   */
  dataSource?: Record<string, string>;
  /**
   * 级联父字段名（后端对带 [Parent] 的枚举子字典下发，如 OrderType → "Section"）。
   * 有值时表单渲染 LovSelect 并把同级该字段的当前值作为 :parent 传入，实现"父变过滤子"。
   */
  parentField?: string;
  /** 渲染器名（对应控制器 View/ItemView/GroupView） */
  view?: string;
  /** 扩展属性，核心不解释 */
  props?: Record<string, unknown>;
  /** 是否非实体列 */
  virtual?: boolean;
  /** 搜索项类型 */
  kind?: 'keyword' | 'range';
  /** 区间结束参数名（kind=range） */
  end?: string;
  /** 区间对应的实体字段名（kind=range） */
  field?: string;
}

/** 搜索字段（列表搜索区消费，继承 FieldMeta 并附带解析后的搜索控件类型） */
export interface SearchFieldMeta extends FieldMeta {
  /** 搜索控件类型（由 resolveSearchControl 解析） */
  searchType: SearchControlType;
}

/**
 * 字段的查询参数名
 *
 * Web 习惯用小驼峰传参（parentId 而非 ParentId）。后端在 /meta 里下发的 queryName 优先，
 * 未下发时退回字段名，保证与旧后端兼容。
 *
 * @param field 字段元数据
 * @returns 提交到地址栏与请求参数的键名
 */
export function queryKeyOf(field: Pick<FieldMeta, 'name' | 'queryName'>): string {
  return field.queryName || field.name;
}
