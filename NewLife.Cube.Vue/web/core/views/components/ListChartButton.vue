<script setup lang="ts">
/**
 * 列表页「图表」按钮 + 弹窗
 *
 * 显隐完全由后端 `meta.charts` 决定：存在 `mode: 'dialog'` 的声明才显示按钮，
 * 页面挂载时不再探测 `/charts`（旧实现的额外请求）。点击后按各图自己的地址并发取数。
 */
import { computed, defineAsyncComponent, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { DataLine } from '@element-plus/icons-vue';
import request from '../../utils/request';
import type { CubeChartItem } from '../../engine/types';
import { chartUrl, mergeQuery, stripQuery, unwrapData } from '../../utils/visual';

const ChartDialog = defineAsyncComponent(() => import('./ListChartDialog.vue'));

const props = withDefaults(
  defineProps<{
    /** 实体前缀；缺省按当前路由推导，由调用方传入 */
    api?: string;
    /** 后端图表声明 */
    items?: CubeChartItem[];
    /** 页面当前查询条件 */
    query?: Record<string, unknown>;
    /** 按钮文案 */
    label?: string;
  }>(),
  { api: '', items: () => [], query: undefined, label: undefined },
);

const { t } = useI18n();
const labelText = computed(() => props.label ?? t('listChart.title'));
const dialogs = computed(() => props.items.filter((item) => (item.mode ?? 'dialog') === 'dialog'));
const visible = ref(false);
const charts = ref<Record<string, unknown>[]>([]);
const loading = ref(false);

async function open(): Promise<void> {
  if (!props.api) return;
  loading.value = true;
  try {
    const results = await Promise.allSettled(
      dialogs.value.map(async (item) => {
        const url = chartUrl(props.api, item);
        const res = await request.get(stripQuery(url), { params: mergeQuery(props.query, url) });
        return unwrapData<Record<string, unknown>>(res);
      }),
    );
    charts.value = results
      .filter((r): r is PromiseFulfilledResult<Record<string, unknown> | null> => r.status === 'fulfilled')
      .map((r) => r.value)
      .filter((r): r is Record<string, unknown> => r != null);
    if (!charts.value.length) {
      ElMessage.warning(t('listChart.empty'));
      return;
    }
    visible.value = true;
  } catch (err) {
    ElMessage.error(err instanceof Error ? err.message : t('listChart.loadFailed'));
  } finally {
    loading.value = false;
  }
}
</script>

<template>
  <el-button v-if="dialogs.length" :icon="DataLine" :loading="loading" @click="open">{{ labelText }}</el-button>
  <ChartDialog v-model:visible="visible" :charts="charts" />
</template>
