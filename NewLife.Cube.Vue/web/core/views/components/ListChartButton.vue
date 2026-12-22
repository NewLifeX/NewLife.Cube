<script setup lang="ts">
/**
 * 列表页「图表」按钮 + 弹窗
 *
 * 显隐完全由后端 `meta.charts` 决定：存在 `mode: 'dialog'` 的声明才显示按钮，
 * 页面挂载时不再探测 `/charts`（旧实现的额外请求）。点击后按各图自己的地址并发取数。
 *
 * 按钮按声明里的 `group` 分组：不同 group 各出一个按钮（文案取组名或图名），
 * 同组多张图在一个弹窗里并排显示；没有 group 的图共用一个默认按钮。
 * 页面也可以用 `charts` 只承载指定的几张图。
 */
import { computed, defineAsyncComponent, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { DataLine } from '@element-plus/icons-vue';
import request from '../../utils/request';
import type { CubeChartItem } from '../../engine/types';
import { chartUrl, mergeQuery, stripQuery, unwrapData } from '../../utils/visual';
import {
  buildChartEntries,
  chartButtonLabel,
  groupDialogCharts,
  localizeChartData,
  translateChartDeclaration,
  type ChartEntry,
} from './listChart.logic';

const ChartDialog = defineAsyncComponent(() => import('./ListChartDialog.vue'));

const props = withDefaults(
  defineProps<{
    /** 实体前缀；缺省按当前路由推导，由调用方传入 */
    api?: string;
    /** 后端全部图表声明，按钮按 group 自动切分 */
    items?: CubeChartItem[];
    /** 只承载指定的图表声明（不再按 group 切分）。用于页面自定义按钮 */
    charts?: CubeChartItem[];
    /** 页面当前查询条件 */
    query?: Record<string, unknown>;
    /** 按钮文案；给出时只渲染一个按钮承载全部弹窗类图表 */
    label?: string;
  }>(),
  { api: '', items: () => [], charts: undefined, query: undefined, label: undefined },
);

const { t } = useI18n();

interface ChartButton {
  key: string;
  label: string;
  charts: CubeChartItem[];
}

/** 按钮列表：显式 charts 时只有一个按钮，否则按 group 切分 */
const buttons = computed<ChartButton[]>(() => {
  const translate = (key: string) => t(key);
  const items = props.items.map((item) => translateChartDeclaration(item, translate));
  if (props.charts) {
    const charts = props.charts.map((item) => translateChartDeclaration(item, translate));
    return [
      {
        key: 'custom',
        label: chartButtonLabel(charts, t('listChart.title'), props.label),
        charts,
      },
    ];
  }
  if (props.label) {
    return [
      {
        key: 'default',
        label: props.label,
        charts: groupDialogCharts(items, t('listChart.title')).flatMap((group) => group.charts),
      },
    ];
  }
  return groupDialogCharts(items, t('listChart.title'));
});

const visible = ref(false);
const chartEntries = ref<ChartEntry[]>([]);
/** 正在取数的按钮分组，让 loading 只作用在被点的那个按钮上 */
const loadingKey = ref('');
let latest = 0;

type ChartResult = { ok: true; data: unknown; } | { ok: false; error: unknown; };

async function open(key: string, declarations: CubeChartItem[]): Promise<void> {
  if (!props.api || !declarations.length) return;
  const requestId = ++latest;
  loadingKey.value = key;
  try {
    const responses = await Promise.all(
      declarations.map(async (item): Promise<ChartResult> => {
        const url = chartUrl(props.api ?? '', item);
        try {
          const res = await request.get(stripQuery(url), { params: mergeQuery(props.query, url) });
          return { ok: true, data: unwrapData<Record<string, unknown>>(res) };
        } catch (error) {
          return { ok: false, error };
        }
      }),
    );
    if (requestId !== latest) return;
    if (responses.every((res) => !res.ok)) {
      const error = responses[0].error as { message?: string; response?: { data?: { message?: string; }; }; };
      ElMessage.error(error?.response?.data?.message || error?.message || t('listChart.loadFailed'));
      return;
    }
    const localized = declarations.map((item) => translateChartDeclaration(item, (key) => t(key)));
    chartEntries.value = buildChartEntries(
      localized,
      responses.map((res) => res.ok ? localizeChartData(res.data, (key) => t(key)) : null),
    );
    if (!chartEntries.value.length) {
      ElMessage.warning(t('listChart.empty'));
      return;
    }
    visible.value = true;
  } finally {
    if (requestId === latest) loadingKey.value = '';
  }
}
</script>

<template>
  <el-button
    v-for="button in buttons"
    :key="button.key"
    :icon="DataLine"
    :loading="loadingKey === button.key"
    :disabled="loadingKey !== '' && loadingKey !== button.key"
    @click="open(button.key, button.charts)"
  >
    {{ button.label }}
  </el-button>
  <ChartDialog v-model:visible="visible" :charts="chartEntries" />
</template>