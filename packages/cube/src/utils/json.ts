/**
 * JSON 文本工具（零框架依赖）
 *
 * 供各皮肤的表单编辑器、只读详情与列表摘要复用：
 * 统一格式化/压缩口径、语法校验与行列定位，避免每个皮肤各写一套。
 *
 * 约定：
 * - 空字符串视为合法空值；
 * - 非法文本原样保留，不抛异常、不重置为 `{}`；
 * - 只接受严格 JSON，不接受注释与尾逗号。
 */

/** JSON 解析成功 */
export interface JsonParseSuccess {
  /** 解析成功标记 */
  ok: true;
  /** 解析后的值。空文本为 undefined，字面量 null 为 null */
  value: unknown;
}

/** JSON 解析失败 */
export interface JsonParseFailure {
  /** 解析失败标记 */
  ok: false;
  /** 浏览器原始错误消息 */
  message: string;
  /** 出错行号（可从消息定位时提供） */
  line?: number;
  /** 出错列号（可从消息定位时提供） */
  column?: number;
}

/** JSON 解析结果 */
export type JsonParseResult = JsonParseSuccess | JsonParseFailure;

/** 把任意值转成待解析文本 */
function toText(value: unknown): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'string') return value;
  try {
    return JSON.stringify(value) ?? '';
  } catch {
    return String(value);
  }
}

/** 从浏览器 JSON 错误消息中定位行列 */
function locate(text: string, message: string): { line: number; column: number } | undefined {
  const lineColumn = /line\s+(\d+)\s+column\s+(\d+)/i.exec(message);
  if (lineColumn) return { line: Number(lineColumn[1]), column: Number(lineColumn[2]) };

  const position = /position\s+(\d+)/i.exec(message);
  if (!position) return undefined;

  const index = Number(position[1]);
  const before = text.slice(0, index);
  const lastNewline = before.lastIndexOf('\n');

  return { line: before.split('\n').length, column: index - lastNewline };
}

/**
 * 解析 JSON 文本
 *
 * @param value 待解析文本（也接受对象/数组）
 * @returns 成功值或带行列的错误
 * @example parseJsonText('{"a":1}').ok // true
 */
export function parseJsonText(value: unknown): JsonParseResult {
  const text = toText(value);
  if (!text.trim()) return { ok: true, value: undefined };

  try {
    return { ok: true, value: JSON.parse(text) };
  } catch (error) {
    const message = error instanceof Error ? error.message : String(error);
    return { ok: false, message, ...locate(text, message) };
  }
}

/**
 * 判断文本是否为合法 JSON。空字符串视为合法
 *
 * @param value 待判断文本
 * @returns 是否合法
 */
export function isValidJsonText(value: unknown): boolean {
  return parseJsonText(value).ok;
}

/**
 * 格式化 JSON 文本（2 空格缩进）。空值返回空串，非法文本原样返回
 *
 * @param value 待格式化文本
 * @param indent 缩进空格数，默认 2
 * @returns 格式化后的文本
 * @example formatJsonText('{"a":1}') // '{\n  "a": 1\n}'
 */
export function formatJsonText(value: unknown, indent = 2): string {
  const text = toText(value);
  if (!text.trim()) return '';

  const result = parseJsonText(text);
  if (!result.ok) return text;

  try {
    const formatted = JSON.stringify(result.value, null, Math.max(0, indent));
    return formatted === undefined ? text : formatted;
  } catch {
    return text;
  }
}

/**
 * 压缩 JSON 文本（去掉无意义空白）。空值返回空串，非法文本原样返回
 *
 * @param value 待压缩文本
 * @returns 单行 JSON
 */
export function compactJsonText(value: unknown): string {
  const text = toText(value);
  if (!text.trim()) return '';

  const result = parseJsonText(text);
  if (!result.ok) return text;

  try {
    const compact = JSON.stringify(result.value);
    return compact === undefined ? text : compact;
  } catch {
    return text;
  }
}

/**
 * 生成列表用单行摘要。合法 JSON 先压缩，非法文本原样处理
 *
 * @param value JSON 文本
 * @param maxLength 最大长度，默认 120
 * @returns 单行摘要
 */
export function jsonPreview(value: unknown, maxLength = 120): string {
  if (maxLength <= 0) return '';

  const line = compactJsonText(value).replace(/[\r\n\t]+/g, ' ');
  return line.length > maxLength ? `${line.slice(0, maxLength)}…` : line;
}

/**
 * 返回非法 JSON 的错误提示（含行列）。合法或空值返回 null
 *
 * @param value JSON 文本
 * @returns 错误消息或 null
 * @example jsonErrorMessage('{bad') // '位置 2:2: ...'
 */
export function jsonErrorMessage(value: unknown): string | null {
  const result = parseJsonText(value);
  if (result.ok) return null;

  const position = result.line && result.column ? `(${result.line}:${result.column})` : '';
  return `JSON${position}: ${result.message}`;
}
