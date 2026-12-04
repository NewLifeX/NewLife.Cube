/**
 * HTML 安全清洗
 *
 * 列表富文本列、站点版权等后台下发的 HTML 在 v-html 渲染前统一走本工具，
 * 去掉脚本、内嵌框架、事件属性与 javascript: 协议，避免存储型 XSS。
 */
const BLOCKED_TAGS = new Set(['script', 'iframe', 'object', 'embed', 'link', 'meta', 'base', 'form']);

/**
 * 清洗不可信 HTML
 *
 * @param html 原始 HTML
 * @returns 去掉危险标签、事件属性与脚本协议后的 HTML；非浏览器环境下返回空串
 */
export function sanitizeHtml(html: string | null | undefined): string {
  const text = String(html ?? '');
  if (!text) return '';
  if (typeof window === 'undefined' || typeof DOMParser === 'undefined') return '';

  const doc = new DOMParser().parseFromString(text, 'text/html');
  const elements = Array.from(doc.body.querySelectorAll('*'));
  for (const element of elements) {
    const tag = element.tagName.toLowerCase();
    if (BLOCKED_TAGS.has(tag)) {
      element.remove();
      continue;
    }

    for (const attr of Array.from(element.attributes)) {
      const name = attr.name.toLowerCase();
      const value = attr.value.trim();
      if (name.startsWith('on') || name === 'srcdoc') {
        element.removeAttribute(attr.name);
      } else if ((name === 'href' || name === 'src' || name === 'xlink:href') && /^javascript:/i.test(value)) {
        element.removeAttribute(attr.name);
      }
    }
  }

  return doc.body.innerHTML;
}
