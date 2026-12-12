/**
 * 页面可视化区（图表 / 数字卡片）的纯逻辑
 *
 * 后端 `/meta` 下发 `charts` 与 `cards` 声明，数据由各卡片自己的接口按需取。
 * 本文件只做「地址解析 + 参数合并 + 布局计算 + 解包」，不发请求、不依赖任何框架，
 * Vue 与 React 皮肤共用这一份，避免两套实现漂移。
 */

/** 布局声明。24 栅格，与后端 ChartLayout 对齐 */
export interface CubeVisualLayout {
  /** 起始行；缺省 -1 表示自动流式 */
  row?: number;
  /** 起始列；缺省 -1 表示自动流式 */
  col?: number;
  /** 占格数，24 为整行 */
  span?: number;
  /** 高度（px） */
  height?: number;
}

/** 图表声明（`meta.charts[]`） */
export interface CubeChartItem {
  key: string;
  title?: string;
  /** 取数地址；缺省 `{type}/chart/{key}` */
  url?: string;
  /** dialog：工具栏按钮 + 弹窗；card：常驻卡片 */
  mode?: 'dialog' | 'card' | string;
  layout?: CubeVisualLayout;
  /** 自动刷新间隔（秒），0 不刷新 */
  refresh?: number;
  /** 数据可能分多批返回 */
  dynamic?: boolean;
  /** 跟随列表页搜索条件重取 */
  follow?: string;
  /** 所在区域：top 列表上方（默认）、bottom 列表下方 */
  zone?: 'top' | 'bottom' | string;
  /**
   * 图表按钮分组。同组的多张弹窗图合成一个按钮，按钮文案取组名；
   * 缺省时这些图共用一个默认「图表」按钮。
   */
  group?: string;
  /**
   * 渲染器。缺省走页面默认渲染器（ECharts）；
   * 只有该图**必须**用别的库才可能更好时才写，写了就缩小启用范围。
   */
  renderer?: string;
}

/** 数字卡片声明（`meta.cards[]`） */
export interface CubeCardItem {
  key: string;
  title?: string;
  icon?: string;
  color?: string;
  /** 取数地址；缺省 `{type}/stats/{key}` */
  url?: string;
  /** 点击跳转，支持 {id} / {cards.xxx.value} */
  link?: string;
  layout?: CubeVisualLayout;
  refresh?: number;
  /** 静态卡固定值 */
  value?: string;
  /** 所在区域：top 列表上方（默认）、bottom 列表下方 */
  zone?: 'top' | 'bottom' | string;
  /**
   * 点击卡片时打开的图表标识（同页 `meta.charts[]` 的 key）。
   * 配上以后卡片本身不跳转，改为弹层展示该图表；同组图表一起展示。
   */
  chart?: string;
  /**
   * 渲染器。缺省走页面默认渲染器（ECharts）；
   * 只有该卡片**必须**用别的库才可能更好时才写，写了就缩小启用范围。
   */
  renderer?: string;
}

/** 指标卡数据项（`stats` 响应里的值） */
export interface CubeCardValue {
  value?: string | number;
  change?: string;
  changeType?: 'up' | 'down' | 'warning' | string;
  url?: string;
}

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
  const url = resolveUrl(item.url, `${apiPrefix}/chart/${item.key}`, 'chart');
  // 声明了渲染器就带上：后端按它返回对应库的配置（同一接口可被不同渲染器复用）
  if (!item.renderer) return url;
  const param = `renderer=${encodeURIComponent(item.renderer)}`;
  return url.includes('?') ? `${url}&${param}` : `${url}?${param}`;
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

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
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
