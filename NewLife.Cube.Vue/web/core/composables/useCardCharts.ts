/**
 * 卡片点开图表
 *
 * 用户希望「先看数字，点进去看趋势」：卡片本身仍按 `meta.cards` 渲染，
 * 但点击时不跳页面，而是打开该卡片声明的图表（`card.chart` → `meta.charts` 的 key）。
 *
 * 这里只负责「取哪张图的声明、并发取数、给弹窗拼条目」，组件层只管展示。
 */
import { computed, ref, watch } from 'vue';
import request from '../utils/request';
import type { CubeCardItem, CubeChartItem } from '../engine/types';
import { chartUrl, mergeQuery, stripQuery, unwrapData } from '../utils/visual';
import { buildChartEntries, type ChartEntry } from '../views/components/listChart.logic';

export function useCardCharts(
  api: () => string,
  charts: () => CubeChartItem[] | undefined,
  query: () => Record<string, unknown> | undefined,
) {
  const visible = ref(false);
  const entries = ref<ChartEntry[]>([]);
  const loadingKey = ref('');
  const failed = ref<boolean | null>(null);
  let latest = 0;

  /** 有绑定图表的卡片：卡片 key → 图表声明 */
  const byKey = computed(() => {
    const map = new Map<string, CubeChartItem>();
    for (const chart of charts() ?? []) {
      if (!chart.key) continue;
      map.set(chart.key, chart);
    }
    return map;
  });

  /** 卡片是否可点开图表 */
  function hasChart(card: CubeCardItem): boolean {
    return Boolean(card.chart && byKey.value.has(card.chart));
  }

  /** 打开卡片绑定的图表；返回 false 表示该卡片没有绑定图表（调用方继续走跳转链接） */
  async function open(card: CubeCardItem): Promise<boolean> {
    const items = card.chart ? lookupItems(card.chart) : [];
    if (!items.length) return false;

    const requestId = ++latest;
    loadingKey.value = card.key;
    failed.value = null;
    try {
      const responses = await Promise.all(
        items.map(async (item) => {
          const url = chartUrl(api(), item);
          try {
            const res = await request.get(stripQuery(url), { params: mergeQuery(query(), url) });
            return { ok: true as const, data: unwrapData<Record<string, unknown>>(res) };
          } catch (error) {
            return { ok: false as const, error };
          }
        }),
      );
      if (requestId !== latest) return true;
      if (responses.every((res) => !res.ok)) {
        failed.value = true;
        entries.value = [];
        visible.value = true;
        return true;
      }
      entries.value = buildChartEntries(items, responses.map((res) => res.ok ? res.data : null));
      visible.value = true;
      return true;
    } finally {
      if (requestId === latest) loadingKey.value = '';
    }
  }

  /**
   * 一个图表 key 可以对应多张图（如用户统计页「趋势」组含主折线与箱线），
   * 优先按 key 精确匹配；再回退到同 group 的其它图，一次展示完整上下文。
   */
  function lookupItems(key: string): CubeChartItem[] {
    const all = charts() ?? [];
    const main = all.find((item) => item.key === key);
    if (!main) return [];
    if (!main.group) return [main];
    return all.filter((item) => item.group === main.group);
  }

  watch(visible, (shown) => {
    if (shown) return;
    latest++;
    loadingKey.value = '';
    failed.value = null;
  });

  return { visible, entries, loadingKey, failed, hasChart, open };
}
