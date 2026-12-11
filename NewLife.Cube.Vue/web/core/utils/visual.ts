/**
 * 页面可视化区（图表 / 数字卡片）的纯逻辑工具
 *
 * 后端 `/meta` 下发 `charts` 与 `cards` 声明，数据由各卡片自己的接口按需取。
 * 本文件只做「地址解析 + 参数合并 + 布局计算」，不发请求、不依赖组件。
 */
import type { CubeCardItem, CubeCardValue, CubeChartItem, CubeVisualLayout } from '../engine/types';

/** 相对地址补齐：`{实体前缀}/{segment}/{路径}`；已以 segment/ 开头时不再重复 */
function resolveUrl(url: string | undefined, fallback: string, segment: string): string {
  const trimmed = (url ?? '').trim();
  if (!trimmed) return fallback;
  if (/^(https?:)?\/\//i.test(trimmed)) return trimmed;
  if (trimmed.startsWith('/')) return trimmed;

  const prefix = fallback.replace(/\/[^/]+$/, '').replace(new RegExp(`/${segment}$`), '');
  const rest = trimmed.replace(/^\/+/, '');
  if (rest.startsWith(`${segment}/`)) return `${prefix}/${rest}`;
  return `${prefix}/${segment}/${rest}`;
}

/** 图表取数地址 */
export function chartUrl(apiPrefix: string, item: CubeChartItem): string {
  return resolveUrl(item.url, `${apiPrefix}/chart/${item.key}`, 'chart');
}

/** 数字卡片取数地址 */
export function cardUrl(apiPrefix: string, item: CubeCardItem): string {
  return resolveUrl(item.url, `${apiPrefix}/stats/${item.key}`, 'stats');
}

/**
 * 合并查询参数：以页面当前查询（关键字/搜索条件/附加条件）为底，
 * 再叠加卡片自己固定在 url 里的查询串。
 */
export function mergeQuery(base: Record<string, unknown> | undefined, url: string): Record<string, unknown> {
  const params: Record<string, unknown> = { ...(base ?? {}) };
  const index = url.indexOf('?');
  if (index < 0) return params;

  const search = new URLSearchParams(url.slice(index + 1));
  search.forEach((value, key) => {
    params[key] = value;
  });
  return params;
}

/** 去掉 url 的查询串，请求层负责带上合并后的 params */
export function stripQuery(url: string): string {
  const index = url.indexOf('?');
  return index < 0 ? url : url.slice(0, index);
}

/**
 * 布局 → CSS Grid 样式。24 栅格，`span` 缺省 8；
 * 未声明 row/col 时交给自动流式排版（不写 grid-row/grid-column）。
 */
export function layoutStyle(layout: CubeVisualLayout | undefined): Record<string, string> {
  const span = clamp(layout?.span ?? 8, 1, 24);
  const style: Record<string, string> = { gridColumn: `span ${span}` };
  if (layout?.row != null && layout.row >= 0) style.gridRow = `${layout.row + 1}`;
  if (layout?.col != null && layout.col >= 0) style.gridColumn = `${layout.col + 1} / span ${span}`;
  const height = layout?.height;
  if (height && height > 0) style.height = `${height}px`;
  return style;
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

/** 按 mode 拆分图表声明：弹窗与常驻卡片 */
export function splitCharts(items: CubeChartItem[] | undefined): {
  dialogs: CubeChartItem[];
  cards: CubeChartItem[];
} {
  const list = items ?? [];
  return {
    dialogs: list.filter((item) => (item.mode ?? 'dialog') === 'dialog'),
    cards: list.filter((item) => item.mode === 'card'),
  };
}

/**
 * 按区域挑选声明：`zone` 为空视为 top。
 * 同一份 meta 可同时在列表上方与下方渲染，页面上不必各自维护两套声明。
 */
export function pickZone<T extends { zone?: string }>(items: T[] | undefined, zone: 'top' | 'bottom'): T[] {
  return (items ?? []).filter((item) => ((item.zone ?? 'top') === 'bottom' ? 'bottom' : 'top') === zone);
}

/**
 * 取数并解包为业务数据。`/stats` 返回对象，`/chart` 返回 option。
 * 后端统一信封 `{ code, data }`，也兼容请求层已解包的形态。
 */
export function unwrapData<T>(res: unknown): T | null {
  if (res == null) return null;
  const body = res as { data?: unknown };
  const value = body && typeof body === 'object' && 'data' in body ? body.data : res;
  return (value ?? null) as T | null;
}

/** 解析数字卡片的链接占位符：`{id}` 与 `{cards.key.value}` */
export function resolveCardLink(
  link: string | undefined,
  values: Record<string, CubeCardValue> | undefined,
  scope?: Record<string, unknown>,
): string | undefined {
  if (!link) return undefined;
  return link.replace(/\{([^}]+)\}/g, (match, expression: string) => {
    const key = expression.trim();
    const cardMatch = /^cards\.(.+)\.(value|change)$/.exec(key);
    if (cardMatch) {
      const value = values?.[cardMatch[1]];
      const picked = cardMatch[2] === 'value' ? value?.value : value?.change;
      return picked == null ? '' : String(picked);
    }
    const scoped = scope?.[key];
    return scoped == null ? '' : String(scoped);
  });
}
