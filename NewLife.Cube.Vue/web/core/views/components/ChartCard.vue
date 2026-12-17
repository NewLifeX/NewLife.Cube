<script setup lang="ts">
/**
 * 单张图表卡片
 *
 * 按 `meta.charts` 的一条声明渲染：进入视口才取数、`refresh` 秒轮询自身地址、
 * 独立的 loading / 空数据 / 错误状态。echarts 由画布组件懒加载，未出现图表时不进首屏包。
 */
import { computed, defineAsyncComponent, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { Refresh } from '@element-plus/icons-vue';
import request from '../../utils/request';
import type { CubeChartItem } from '../../engine/types';
import { chartUrl, layoutStyle, mergeQuery, stripQuery, unwrapData } from '../../utils/visual';
import { localizeChartData, translateChartDeclaration } from './listChart.logic';
import { resolveRenderer } from './renderers';

const ChartCanvas = defineAsyncComponent(() => import('./ChartCanvas.vue'));

const props = withDefaults(
  defineProps<{
    item: CubeChartItem;
    /** 实体前缀，用于推导缺省取数地址 */
    api?: string;
    /** 页面当前查询条件；声明 `follow: 'list'` 时才携带 */
    query?: Record<string, unknown>;
  }>(),
  { api: '', query: undefined },
);

const { t } = useI18n();
const root = ref<HTMLElement | null>(null);
const option = ref<Record<string, unknown> | null>(null);
const loading = ref(false);
const failed = ref(false);
const visible = ref(false);

let observer: IntersectionObserver | null = null;
let timer: number | undefined;
let inflight = false;
let failures = 0;

const title = computed(() => translateChartDeclaration(props.item, (key) => t(key)).title || props.item.key);
// 在展示前翻译：后端声明和 option 共用同一批界面词条，且可能已经按请求语言返回。
const chartOption = computed(() => localizeChartData(option.value, (key) => t(key)));
const url = computed(() => chartUrl(props.api, props.item));
const params = computed<Record<string, unknown>>(() => mergeQuery(props.item.follow === 'list' && props.query ? { ...props.query } : undefined, url.value));
const style = computed(() => layoutStyle(props.item.layout));
/** 按声明选渲染器；未登记的名字返回 null，该卡显示「不支持的渲染器」而不牵连整页 */
const Renderer = computed(() => resolveRenderer(props.item.renderer));
const unsupported = computed(() => Renderer.value == null);

function stopTimer() {
  if (timer !== undefined) {
    window.clearTimeout(timer);
    timer = undefined;
  }
}

function scheduleNext() {
  stopTimer();
  const seconds = props.item.refresh ?? 0;
  if (seconds <= 0 || !visible.value || document.hidden) return;
  // 失败退避：5s → 10s → 20s，成功后复位
  const delay = failures > 0 ? Math.min(20000, 5000 * 2 ** (failures - 1)) : seconds * 1000;
  timer = window.setTimeout(() => void load(), delay);
}

async function load(): Promise<void> {
  if (inflight || !props.api) return;
  inflight = true;
  loading.value = true;
  try {
    const res = await request.get(stripQuery(url.value), { params: params.value });
    option.value = unwrapData<Record<string, unknown>>(res);
    failed.value = false;
    failures = 0;
  } catch {
    failed.value = true;
    failures++;
  } finally {
    loading.value = false;
    inflight = false;
    scheduleNext();
  }
}

function observe() {
  if (!root.value || typeof IntersectionObserver === 'undefined') {
    visible.value = true;
    void load();
    return;
  }
  observer?.disconnect();
  observer = new IntersectionObserver((entries) => {
    for (const entry of entries) {
      if (entry.isIntersecting && !visible.value) {
        visible.value = true;
        void load();
      }
    }
  });
  observer.observe(root.value);
}

function onVisibilityChange() {
  if (document.hidden) {
    stopTimer();
  } else if (visible.value) {
    // 切回页面立即刷新一次再计时，避免看到过旧数据
    void load();
  }
}

onMounted(() => {
  observe();
  document.addEventListener('visibilitychange', onVisibilityChange);
});

onBeforeUnmount(() => {
  observer?.disconnect();
  observer = null;
  document.removeEventListener('visibilitychange', onVisibilityChange);
  stopTimer();
});

watch(
  () => props.item.key,
  () => {
    failures = 0;
    failed.value = false;
    visible.value = false;
    option.value = null;
    observe();
  },
);
const paramsKey = computed(() => JSON.stringify(Object.entries(params.value).sort(([a], [b]) => a.localeCompare(b))));
watch(
  [url, paramsKey],
  () => {
    if (!visible.value || inflight) return;
    failed.value = false;
    void load();
  },
);

// api 前缀可能晚于组件挂载才就绪（首屏 meta 未返回时为空）。
// 之前只在 load() 里判空直接 return，之后再也不会重试，
// 表现为「首次进页面图表空白，刷新整页才有数据」。
watch(
  () => props.api,
  (api) => {
    if (!api) return;
    failures = 0;
    void load();
  },
);
</script>

<template>
  <section ref="root" class="cv-card" :style="style">
    <header class="cv-card__head">
      <span class="cv-card__title">{{ title }}</span>
      <el-button v-if="item.refresh" text size="small" :icon="Refresh" :title="t('grid.refresh')" @click="load" />
    </header>
    <div class="cv-card__body">
      <el-empty v-if="unsupported" :description="t('chart.unsupportedRenderer')" :image-size="60" />
      <el-empty v-else-if="failed" :description="t('chart.loadFailed')" :image-size="60" />
      <el-empty v-else-if="visible && !loading && !option" :description="t('chart.empty')" :image-size="60" />
      <component :is="Renderer" v-else-if="chartOption" :option="chartOption" />
      <el-skeleton v-else :rows="4" animated />
    </div>
  </section>
</template>

<style scoped>
.cv-card {
  min-width: 0;
  display: flex;
  flex-direction: column;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  background: var(--el-bg-color);
  overflow: hidden;
}
.cv-card__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 8px 12px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}
.cv-card__title {
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}
.cv-card__body {
  flex: 1;
  min-height: 200px;
  display: flex;
  align-items: center;
  justify-content: center;
}
</style>
