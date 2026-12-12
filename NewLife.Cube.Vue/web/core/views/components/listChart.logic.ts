/**
 * 列表页图表的纯逻辑
 *
 * 把「按钮该出现吗」「按钮叫什么」「哪些声明属于这个按钮」「拼装弹窗条目」从组件里抽出来，
 * 便于单测，也让用户页/审计页可以按声明把图表按钮拆成多个。
 */

/** 后端图表声明（`meta.charts[]` 子集） */
export interface ChartDeclaration {
  key: string;
  title?: string;
  /** dialog：工具栏按钮 + 弹窗；card：常驻卡片；缺省按 dialog 处理 */
  mode?: string;
  /** 按钮分组：同组声明合成一个按钮 */
  group?: string;
}

/** 弹窗内一张图：声明标识、标题与 option 本体 */
export interface ChartEntry {
  key: string;
  title: string;
  option: Record<string, unknown>;
}

/** 取弹窗类声明（`mode` 缺省视为 dialog） */
export function dialogCharts<T extends ChartDeclaration>(items: T[] | undefined): T[] {
  return (items ?? []).filter((item) => (item.mode ?? 'dialog') === 'dialog');
}

/**
 * 按钮文案：单张图直接用图名（如「登录趋势」），多张图用默认「图表」或调用方给的文案。
 * 多图共用一个按钮时再用图名会误导用户以为按钮只打开那一张。
 */
export function chartButtonLabel(
  charts: ChartDeclaration[],
  fallback: string,
  override?: string,
): string {
  if (override) return override;
  if (charts.length === 1) return charts[0]?.title || charts[0]?.key || fallback;
  return fallback;
}

/** 声明是否有可用的 option（后端无数据时返回 null，弹窗里不出现空图） */
function hasOption(value: unknown): value is Record<string, unknown> {
  return value !== null && value !== undefined && typeof value === 'object';
}

/** 图表按钮分组：一个按钮承载若干张图 */
export interface ChartGroup<T extends ChartDeclaration = ChartDeclaration> {
  /** 分组标识；独立分组用 group 名，未分组时为默认分组 */
  key: string;
  /** 按钮文案：单图取图名，多图取第一张图名或默认文案 */
  label: string;
  /** 本组合内的图表声明 */
  charts: T[];
}

/**
 * 把弹窗类声明按 `group` 分组。
 *
 * 同一 `group` 的声明合成一个按钮（按钮文案取组内第一张图标题），
 * 组内多张图在弹窗里并排显示；没有 `group` 的声明合到默认分组，
 * 与原先「一个图表按钮打开全部弹窗图」的行为一致。
 *
 * @param items 全部图表声明
 * @param fallback 默认分组的按钮文案
 */
export function groupDialogCharts<T extends ChartDeclaration>(
  items: T[] | undefined,
  fallback: string,
): ChartGroup<T>[] {
  const groups = new Map<string, T[]>();
  for (const item of dialogCharts(items)) {
    const key = item.group?.trim() || '';
    groups.set(key, [...(groups.get(key) ?? []), item]);
  }

  return [...groups.entries()].map(([key, charts]) => ({
    key: key || '__default__',
    // 未分组：单图取图名，多图用默认文案；分组：多图用分组名（组名是共用语义），单图用图名
    label: key ? (charts.length > 1 ? key : chartButtonLabel(charts, fallback)) : chartButtonLabel(charts, fallback),
    charts,
  }));
}

/** 按声明顺序拼装弹窗条目，过滤掉无数据的图 */
export function buildChartEntries(
  charts: ChartDeclaration[],
  responses: unknown[],
): ChartEntry[] {
  const entries: ChartEntry[] = [];
  charts.forEach((item, index) => {
    const option = responses[index];
    if (!hasOption(option)) return;
    entries.push({ key: item.key, title: item.title || item.key, option });
  });
  return entries;
}
