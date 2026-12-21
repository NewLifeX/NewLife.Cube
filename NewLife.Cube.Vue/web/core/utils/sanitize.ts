/**
 * HTML 安全清洗
 *
 * 列表富文本列、站点版权等后台下发的 HTML 在 v-html 渲染前统一走本工具。
 * 以 DOMPurify 作为安全边界，只放行富文本所需的 HTML 标签，禁用 SVG/MathML、
 * 表单与其它主动内容，并按用途限制 URL 与内联样式。
 */
import DOMPurify from 'dompurify';
import type { Config, DOMPurify as Purifier } from 'dompurify';

/** 允许的富文本标签：排版、表格、链接与图片；不含 SVG/MathML/表单/媒体 */
const ALLOWED_TAGS = [
  'a', 'abbr', 'b', 'blockquote', 'br', 'caption', 'cite', 'code', 'col', 'colgroup',
  'dd', 'del', 'div', 'dl', 'dt', 'em', 'figcaption', 'figure', 'h1', 'h2', 'h3', 'h4',
  'h5', 'h6', 'hr', 'i', 'img', 'ins', 'li', 'mark', 'ol', 'p', 'pre', 'q', 's', 'small',
  'span', 'strong', 'sub', 'sup', 'table', 'tbody', 'td', 'tfoot', 'th', 'thead', 'time',
  'tr', 'u', 'ul',
];

/** 允许的属性：排版、表格、链接与图片所需；srcset / class 等可影响宿主或绕过检查的属性不放行 */
const ALLOWED_ATTR = [
  'href', 'target', 'rel', 'title', 'src', 'alt', 'width', 'height',
  'style', 'colspan', 'rowspan', 'align', 'valign', 'datetime',
];

/** 白名单内的富文本只能保留这些常用排版样式 */
const SAFE_STYLE_PROPERTIES = new Set([
  'color', 'background-color', 'font-weight', 'font-style', 'font-size',
  'font-family', 'text-align', 'text-decoration', 'text-decoration-line',
  'line-height', 'text-indent', 'letter-spacing', 'vertical-align',
]);

const SAFE_COLOR = /^(?:#[0-9a-f]{3,8}|rgba?\(\s*[\d\s.,%/]+\)|hsla?\(\s*[\d\s.,%deg]+\)|[a-z]+)$/i;
const SAFE_FONT_FAMILY = /^[a-z0-9\s,'"-]+$/i;
const SAFE_FONT_SIZE_KEYWORD = /^(?:xx-small|x-small|small|medium|large|x-large|xx-large)$/i;

type StyleRange = readonly [number, number];

/** 读取「数值 + 单位」形式的长度，非长度返回 null */
function readLength(value: string): { amount: number; unit: string } | null {
  const match = /^(-?\d+(?:\.\d+)?)(px|pt|em|rem|%)$/.exec(value);
  if (!match) return null;
  return { amount: Number(match[1]), unit: match[2] };
}

/** 长度是否落在对应单位的合理区间内 */
function inRanges(value: string, ranges: Record<string, StyleRange>): boolean {
  const length = readLength(value);
  if (!length) return false;
  const range = ranges[length.unit];
  return !!range && length.amount >= range[0] && length.amount <= range[1];
}

/** 无单位数值是否在区间内（行高倍率） */
function isNumberInRange(value: string, min: number, max: number): boolean {
  if (!/^\d+(?:\.\d+)?$/.test(value)) return false;
  const amount = Number(value);
  return amount >= min && amount <= max;
}

/** 每个保留属性允许的取值形态与上限；定位、资源引用、函数表达式都不会命中 */
const SAFE_STYLE_VALUES: Record<string, (value: string) => boolean> = {
  'background-color': (value) => value.length <= 64 && SAFE_COLOR.test(value),
  color: (value) => value.length <= 64 && SAFE_COLOR.test(value),
  'font-family': (value) => value.length <= 200 && SAFE_FONT_FAMILY.test(value),
  // 只允许绝对单位与关键字：em/rem/% 会随嵌套层级累乘，导致字号失控
  'font-size': (value) =>
    SAFE_FONT_SIZE_KEYWORD.test(value) ||
    inRanges(value, { px: [8, 72], pt: [6, 54] }),
  'font-style': (value) => /^(?:normal|italic|oblique)$/i.test(value),
  'font-weight': (value) => /^(?:normal|bold|bolder|lighter|[1-9]00)$/i.test(value),
  'letter-spacing': (value) =>
    value === 'normal' ||
    inRanges(value, { px: [-2, 8], pt: [-1.5, 6], em: [-0.1, 0.5], rem: [-0.1, 0.5] }),
  'line-height': (value) =>
    value === 'normal' ||
    isNumberInRange(value, 0.8, 3) ||
    inRanges(value, { px: [10, 96], pt: [8, 72], em: [0.8, 4], rem: [0.8, 4], '%': [80, 400] }),
  'text-align': (value) => /^(?:left|right|center|justify|start|end)$/i.test(value),
  'text-decoration': (value) =>
    /^(?:none|underline|line-through|overline)(?:\s+(?:underline|line-through|overline))?$/i.test(value),
  'text-decoration-line': (value) =>
    /^(?:none|underline|line-through|overline)(?:\s+(?:underline|line-through|overline))?$/i.test(value),
  // 缩进不使用百分比：宽容器下 900% 可直接把文字推出可视区
  'text-indent': (value) =>
    inRanges(value, { px: [0, 240], pt: [0, 180], em: [0, 4], rem: [0, 4] }),
  'vertical-align': (value) => /^(?:baseline|sub|super|top|text-top|middle|bottom|text-bottom)$/i.test(value),
};

/** 浏览器解析 URL 前会移除的制表/换行符，`ht\ttp:` 因此仍按 http: 处理 */
const URL_TAB_OR_NEWLINE = /[\t\n\r]/g;
/** 浏览器解析 URL 前会剥掉的首尾控制字符与空格（U+0000–U+0020） */
function trimUrlEdgeControls(value: string): string {
  let start = 0;
  let end = value.length;
  while (start < end && value.charCodeAt(start) <= 0x20) start++;
  while (end > start && value.charCodeAt(end - 1) <= 0x20) end--;
  return value.slice(start, end);
}
/** 链接允许的协议；无协议的相对地址另行放行 */
const SAFE_LINK = /^(?:https?:|mailto:|tel:)/i;
/** 图片 data URL 仅放行常见位图；SVG 等可执行内容不放行 */
const SAFE_IMAGE_DATA = /^data:image\/(?:png|jpe?g|gif|webp|bmp|avif);base64,[a-z0-9+/=\s]*$/i;
/** 图片固定尺寸上限：超过后按比例收缩，避免窄容器（如登录版权）被撑破 */
const MAX_IMAGE_DIMENSION = 1024;
/** 按浏览器口径归一 URL：先去内部制表/换行，再剥首尾控制字符与空格 */
function normalizeUrl(value: string): string {
  return trimUrlEdgeControls(value.replace(URL_TAB_OR_NEWLINE, ''));
}

/** 是否带协议（不带协议视为相对地址 / 锚点） */
function hasScheme(value: string): boolean {
  return /^[a-z][a-z0-9+.-]*:/i.test(value);
}

/** 链接是否安全：允许 http(s)/mailto/tel 与相对地址 */
function isSafeLink(value: string): boolean {
  const url = normalizeUrl(value);
  return !hasScheme(url) || SAFE_LINK.test(url);
}

/** 图片是否安全：允许 http(s)、相对地址与常见位图 data URL */
function isSafeImage(value: string): boolean {
  const url = normalizeUrl(value);
  return !hasScheme(url) || /^https?:/i.test(url) || SAFE_IMAGE_DATA.test(url);
}

/** 解析 HTML 宽高属性：仅接受有限正整数（可带 px），溢出值直接判为无效 */
function readDimension(value: string | null): number | null {
  if (value === null || !/^\d+(?:px)?$/i.test(value.trim())) return null;

  const amount = Number.parseInt(value, 10);
  return Number.isFinite(amount) && amount > 0 ? amount : null;
}

/** 限制图片声明宽高：无效尺寸移除，超限时按同一比例收缩以保持宽高比 */
function clampImageDimensions(element: Element): void {
  const widthAttr = element.getAttribute('width');
  const heightAttr = element.getAttribute('height');
  const width = readDimension(widthAttr);
  const height = readDimension(heightAttr);
  if (widthAttr !== null && width === null) element.removeAttribute('width');
  if (heightAttr !== null && height === null) element.removeAttribute('height');

  let finalWidth = element.hasAttribute('width') ? width : null;
  let finalHeight = element.hasAttribute('height') ? height : null;
  const max = Math.max(finalWidth ?? 0, finalHeight ?? 0);
  if (max <= MAX_IMAGE_DIMENSION) return;

  const scale = MAX_IMAGE_DIMENSION / max;
  if (finalWidth !== null) {
    finalWidth = Math.max(1, Math.round(finalWidth * scale));
    element.setAttribute('width', String(finalWidth));
  }
  if (finalHeight !== null) {
    finalHeight = Math.max(1, Math.round(finalHeight * scale));
    element.setAttribute('height', String(finalHeight));
  }
}
/** 重写内联样式：只保留白名单属性与合理取值，其余（定位/资源/超大数值）丢弃 */
function sanitizeStyle(element: Element): void {
  const style = element.getAttribute('style');
  if (style === null) return;

  if (!(element instanceof HTMLElement)) {
    element.removeAttribute('style');
    return;
  }

  const css = element.style;
  const safe: string[] = [];
  for (let i = 0; i < css.length; i++) {
    const name = css.item(i);
    const rule = SAFE_STYLE_VALUES[name];
    if (!rule || !SAFE_STYLE_PROPERTIES.has(name) || css.getPropertyPriority(name)) continue;

    const value = css.getPropertyValue(name).trim();
    if (value && rule(value)) safe.push(`${name}: ${value}`);
  }

  if (safe.length) element.setAttribute('style', safe.join('; '));
  else element.removeAttribute('style');
}

/** DOMPurify 之后的兜底校验：按用途收窄链接、图片与内联样式 */
function sanitizeAttributes(node: Node): void {
  if (!(node instanceof Element)) return;
  const element = node;

  const href = element.getAttribute('href');
  if (href !== null && !isSafeLink(href)) element.removeAttribute('href');

  const src = element.getAttribute('src');
  if (src !== null && !isSafeImage(src)) element.removeAttribute('src');

  // srcset 的候选地址难以逐个校验，富文本场景直接移除
  if (element.hasAttribute('srcset')) element.removeAttribute('srcset');

  if (element.tagName.toLowerCase() === 'img') clampImageDimensions(element);

  sanitizeStyle(element);
}

const SANITIZE_CONFIG: Config = {
  ALLOWED_TAGS,
  ALLOWED_ATTR,
  ALLOW_ARIA_ATTR: false,
  ALLOW_DATA_ATTR: false,
  ALLOW_UNKNOWN_PROTOCOLS: false,
};

let purifier: Purifier | null = null;

/** 仅在浏览器环境创建 DOMPurify 实例并注册一次 hook；无 DOM 的 Node 导入保持惰性 */
function getPurifier(): Purifier | null {
  if (purifier) return purifier;
  if (typeof window === 'undefined' || typeof DOMParser === 'undefined') return null;

  let instance: Purifier;
  try {
    instance = DOMPurify(window);
  } catch (error) {
    const detail = error instanceof Error ? error.message : String(error);
    throw new Error(`DOMPurify init failed: ${detail}`);
  }
  if (!instance || typeof instance.sanitize !== 'function' || typeof instance.addHook !== 'function') {
    throw new Error('DOMPurify init failed: sanitizer instance is missing required methods');
  }

  instance.addHook('afterSanitizeAttributes', sanitizeAttributes);
  purifier = instance;
  return instance;
}

/**
 * 清洗不可信 HTML
 *
 * @param html 原始 HTML
 * @returns 仅保留安全富文本后的 HTML；非浏览器环境下返回空串
 */
export function sanitizeHtml(html: string | null | undefined): string {
  const text = String(html ?? '');
  if (!text) return '';

  const instance = getPurifier();
  if (!instance) return '';

  return instance.sanitize(text, SANITIZE_CONFIG);
}
