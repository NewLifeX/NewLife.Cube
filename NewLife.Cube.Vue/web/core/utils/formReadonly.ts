/**
 * 查看模式（只读资料）的值格式化。
 *
 * 查看页只读取详情值并按字段元数据格式化，不创建任何编辑控件。
 * 枚举仍显示 `/meta` 字典文案（包括用户未填写时后端返回的“未知”），
 * 不复用列表层的“性别未知显示 —”展示口径。
 */
import {
  formatDecimalCell,
  formatMoneyCell,
  formatPercentCell,
  formatTimeSpanCell,
} from '../components/CubeTable/cubeTable.logic';
import { formatCellDateTime } from '../engine/logic';
import type { FieldMeta } from '../types/field';
import { isMoneyItemType, isPercentItemType, resolveControl } from './fieldControl';

/** 只读字段的展示形态 */
export type ReadonlyFieldKind =
  | 'empty'
  | 'text'
  | 'boolean'
  | 'tags'
  | 'image'
  | 'file'
  | 'html'
  | 'color';

/** 一个字段在查看模式下的展示数据 */
export interface ReadonlyFieldView {
  /** 值的种类；模板按种类选择语义节点，不生成输入控件 */
  kind: ReadonlyFieldKind;
  /** 文本或标签的回退文本 */
  text?: string;
  /** Boolean 字段的原始判定结果 */
  bool?: boolean;
  /** 多选 / 多值字典的显示标签 */
  items?: string[];
  /** 图片、附件的原始地址（展示前由资源地址工具解析） */
  url?: string;
  /** 颜色字段的合法样式值 */
  color?: string;
}

/** 格式化可选依赖 */
export interface ReadonlyFormatOptions {
  /** 值集远程标签读取；未命中时回退原始值，由调用方异步补全 */
  lovLabel?: (lovCode: string, value: unknown) => string;
}

const COLOR_VALUE =
  /^(?:#[0-9a-f]{3,8}|rgba?\(\s*[\d\s.,%/]+\)|hsla?\(\s*[\d\s.,%deg]+\)|[a-z]+)$/i;
const PASSWORD_MASK = '••••••••';

function isBlankValue(raw: unknown): boolean {
  if (raw === null || raw === undefined) return true;
  if (typeof raw === 'string') return raw.trim() === '';
  if (Array.isArray(raw)) return raw.every((item) => isBlankValue(item));
  return false;
}

/** 把数组、逗号 / 分号分隔串与 JSON 数组统一成字符串数组 */
function normalizeValues(raw: unknown): string[] {
  if (Array.isArray(raw)) {
    return raw.filter((item) => item !== null && item !== undefined && item !== '').map(String);
  }
  if (typeof raw === 'string') {
    const text = raw.trim();
    if (!text) return [];
    if (text.startsWith('[')) {
      try {
        const parsed: unknown = JSON.parse(text);
        if (Array.isArray(parsed)) return normalizeValues(parsed);
      } catch {
        /* 不是合法的 JSON 数组，按分隔符继续拆分 */
      }
    }
    return text
      .split(/[,;，；]/)
      .map((item) => item.trim())
      .filter(Boolean);
  }
  return [String(raw)];
}

function optionText(field: FieldMeta, value: unknown, options: ReadonlyFormatOptions): string {
  const text = String(value);
  const mapped = field.dataSource?.[text];
  if (typeof mapped === 'string' && mapped) return mapped;
  if (field.lovCode && options.lovLabel) {
    const label = options.lovLabel(field.lovCode, value);
    if (label) return label;
  }
  return text;
}

function fileNameOf(raw: string): string {
  const withoutQuery = raw.split(/[?#]/)[0] ?? raw;
  const name = withoutQuery.split(/[\\/]/).pop() || raw;
  try {
    return decodeURIComponent(name);
  } catch {
    return name;
  }
}

/**
 * 将字段值转换成只读展示描述。
 *
 * @param field 字段元数据
 * @param raw 详情接口返回的原始值
 * @param options 可选的值集标签读取
 * @returns 不含交互控件的展示数据；空值统一为 `empty`
 */
export function formatReadonlyField(
  field: FieldMeta,
  raw: unknown,
  options: ReadonlyFormatOptions = {},
): ReadonlyFieldView {
  if (isBlankValue(raw)) return { kind: 'empty' };

  const control = resolveControl(field);
  // 地区编号与映射显示名的 0 都是后端“未选择”的哨兵值，不当作真实文本展示。
  if (
    (control === 'area' || (control === 'readonly' && field.mapField)) &&
    (raw === 0 || raw === '0')
  ) {
    return { kind: 'empty' };
  }
  if (control === 'switch') {
    const bool = raw === true || raw === 'true' || raw === 'True' || raw === 1 || raw === '1';
    return { kind: 'boolean', bool };
  }
  if (control === 'select' || control === 'mapSelect' || control === 'lov') {
    return {
      kind: 'text',
      text: optionText(field, Array.isArray(raw) ? raw[0] : raw, options),
    };
  }
  if (control === 'multiSelect' || control === 'lovMulti') {
    const items = normalizeValues(raw).map((value) => optionText(field, value, options));
    return items.length ? { kind: 'tags', items } : { kind: 'empty' };
  }
  if (control === 'datePicker') {
    const dateOnly = (field.itemType ?? '').trim().toLowerCase() === 'date';
    const text = formatCellDateTime(raw, dateOnly ? 'date' : 'datetime');
    return text ? { kind: 'text', text } : { kind: 'empty' };
  }
  if (control === 'timePicker') {
    const text = formatCellDateTime(raw, 'time');
    return text ? { kind: 'text', text } : { kind: 'empty' };
  }
  if (control === 'timeSpan') {
    const text = formatTimeSpanCell(field, raw);
    return text ? { kind: 'text', text } : { kind: 'empty' };
  }
  if (control === 'inputNumber') {
    if (isPercentItemType(field.itemType))
      return { kind: 'text', text: formatPercentCell(field, raw) };
    if (isMoneyItemType(field.itemType)) return { kind: 'text', text: formatMoneyCell(field, raw) };
    if ((field.scale ?? 0) > 0 || /^\s*decimal\s*\(/i.test(field.itemType ?? '')) {
      return { kind: 'text', text: formatDecimalCell(field, raw) };
    }
    return { kind: 'text', text: String(raw) };
  }
  if (control === 'image') {
    return { kind: 'image', url: String(raw), text: String(raw) };
  }
  if (control === 'upload') {
    return { kind: 'file', url: String(raw), text: fileNameOf(String(raw)) };
  }
  if (control === 'richHtml') {
    return { kind: 'html', text: String(raw) };
  }
  if (control === 'color') {
    const value = String(raw);
    return COLOR_VALUE.test(value)
      ? { kind: 'color', text: value, color: value }
      : { kind: 'text', text: value };
  }
  if (control === 'password') {
    return { kind: 'text', text: PASSWORD_MASK };
  }
  if (control === 'json' && typeof raw === 'object') {
    return { kind: 'text', text: JSON.stringify(raw, null, 2) };
  }
  return { kind: 'text', text: String(raw) };
}
